using System.Collections.Concurrent;
using System.Diagnostics;
using System.Net;
using System.Net.Sockets;
using ExitGames.Client.Photon;
using Hash = ExitGames.Client.Photon.Hashtable;

partial class Checks
{
    // Independent client types: the host runs in a separate OS process, so the
    // test client's registrations cannot accidentally fix the server registry.
    sealed record WireValue<T>(byte[] Bytes);
    sealed class Player;
    sealed class Rotation;
    sealed class Rpc;
    sealed class Unsigned;
    sealed class Position3;
    sealed class Position2;
    sealed class Floor;
    sealed class Appearance;

    static void RegisterClientType<T>(byte code) =>
        Check(PhotonPeer.RegisterType(typeof(WireValue<T>), code,
            new SerializeMethod(value => ((WireValue<T>)value).Bytes),
            new DeserializeMethod(bytes => new WireValue<T>(bytes))), "native client type " + code + " registered independently");

    static async Task CustomTypeChecks()
    {
        byte[] captured = Convert.FromHexString("FD0003F462C8F568000462006900000BB76202690057D83262056B012962047A000379000263500004000000010004000000027900026900000000000000007900046900000002000000000000000000000000FC7900016900000002");
        var protocol = new Protocol16();
        bool missing = false;
        try { protocol.DeserializeOperationRequest(new StreamBuffer(captured)); }
        catch (Exception e) { missing = e.Message.Contains("custom type: 80"); }
        Check(missing, "user's exact captured RPC reproduces the unregistered type80 failure");
        RegisterClientType<Player>(80); RegisterClientType<Rotation>(81); RegisterClientType<Rpc>(82);
        RegisterClientType<Unsigned>(85); RegisterClientType<Position3>(86); RegisterClientType<Position2>(87);
        RegisterClientType<Floor>(70); RegisterClientType<Appearance>(67);
        var request = protocol.DeserializeOperationRequest(new StreamBuffer(captured));
        var output = new StreamBuffer(128);
        protocol.SerializeOperationRequest(output, request.OperationCode, request.Parameters, false);
        Check(output.ToArray().SequenceEqual(captured), "captured PhotonPlayer typed array and nested RPC payload round-trip byte for byte");

        int port; using (var reserve = new UdpClient(0)) port = ((IPEndPoint)reserve.Client.LocalEndPoint).Port;
        var logs = new ConcurrentQueue<string>();
        var start = new ProcessStartInfo("dotnet") { RedirectStandardOutput = true, RedirectStandardError = true, UseShellExecute = false };
        start.ArgumentList.Add(typeof(TE2_LanServer.Program).Assembly.Location);
        foreach (var arg in new[] { "--port", port.ToString(), "--advertise-address", "127.0.0.1" }) start.ArgumentList.Add(arg);
        using var process = new Process { StartInfo = start };
        process.OutputDataReceived += (_, e) => { if (e.Data != null) logs.Enqueue(e.Data); };
        process.ErrorDataReceived += (_, e) => { if (e.Data != null) logs.Enqueue(e.Data); };
        process.Start(); process.BeginOutputReadLine(); process.BeginErrorReadLine();
        try
        {
            var timeout = Stopwatch.StartNew();
            while (!logs.Any(s => s.Contains(" READY ")) && !process.HasExited && timeout.ElapsedMilliseconds < 7000) await Task.Delay(20);
            Check(logs.Any(s => s.Contains("1.0.4 READY")), "real standalone entry starts with its own custom type registry");
            string endpoint = "127.0.0.1:" + port;
            using var host = Enter(endpoint, "custom-host", true);
            using var guest = Enter(endpoint, "custom-guest", false);
            // Actual failing RPC from production, including player1/player2 references.
            host.Peer.OpCustom(request.OperationCode, request.Parameters, true, 0, false);
            NativeClient.Until(() => guest.Events.Any(e => e.Code == 200));
            Check(Protocol.Serialize(guest.Events.Last(e => e.Code == 200)[245]).SequenceEqual(Protocol.Serialize(request.Parameters[245])),
                "exact failing RPC crosses separate standalone process unchanged and reaches guest");

            object[] values = {
                new WireValue<Player>(new byte[] { 0, 0, 0, 2 }),
                new WireValue<Rotation>(Enumerable.Range(0, 16).Select(i => (byte)i).ToArray()),
                new WireValue<Rpc>(Enumerable.Range(0, 4096).Select(i => (byte)i).ToArray()),
                new WireValue<Unsigned>(new byte[] { 255, 255, 255, 255, 255, 255, 255, 255 }),
                new WireValue<Position3>(Enumerable.Range(0, 12).Select(i => (byte)(128 + i)).ToArray()),
                new WireValue<Position2>(new byte[] { 0, 0, 128, 63, 0, 0, 0, 192 }),
                new WireValue<Floor>(Enumerable.Range(0, 16000).Select(i => (byte)i).ToArray()),
                new WireValue<Appearance>(new byte[] { 0, 1, 255, 2, 0 })
            };
            // All custom scalar and typed-array forms, nested in normal Photon
            // containers. The relay must not interpret nested game data.
            object[] arrays = values.Select(v => { var a = Array.CreateInstance(v.GetType(), 2); a.SetValue(v, 0); a.SetValue(v, 1); return (object)a; }).ToArray();
            var data = new Hash { { (byte)4, values }, { "arrays", arrays }, { "null", null } };
            host.Peer.OpCustom(253, new() { { 244, (byte)200 }, { 245, data }, { 246, (byte)1 }, { 247, (byte)4 } }, true, 18, false);
            byte[] expected = Protocol.Serialize(data);
            NativeClient.Until(() => guest.Events.Count(e => e.Code == 200) == 2);
            Check(Protocol.Serialize(guest.Events.Last(e => e.Code == 200)[245]).SequenceEqual(expected),
                "all eight native type IDs and typed arrays survive fragmented channel18 RPC relay byte for byte");
            using var late = Enter(endpoint, "custom-late", false);
            NativeClient.Until(() => late.Events.Any(e => e.Code == 200));
            Check(Protocol.Serialize(late.Events.Last(e => e.Code == 200)[245]).SequenceEqual(expected),
                "late join replays cached RPC with all native custom types intact");
            guest.Peer.EstablishEncryption(); NativeClient.Until(() => guest.Encrypted);
            guest.Peer.OpCustom(253, new() { { 244, (byte)200 }, { 245, data }, { 252, new[] { host.Actor } } }, true, 17, true);
            NativeClient.Until(() => host.Events.Count(e => e.Code == 200) == 2);
            Check(Protocol.Serialize(host.Events.Last(e => e.Code == 200)[245]).SequenceEqual(expected),
                "encrypted client-to-host native custom payload also survives channel17");
            Check(!logs.Any(s => s.Contains("解析失败") || s.Contains("Server failed")), "standalone reports no parse errors for captured RPC or any of the eight types");
        }
        catch { Console.Error.WriteLine(string.Join(Environment.NewLine, logs.TakeLast(30))); throw; }
        finally { if (!process.HasExited) process.Kill(entireProcessTree: true); await process.WaitForExitAsync(); }
        Console.WriteLine(count + " targeted custom-type checks passed; no game or container was launched.");
    }
}
