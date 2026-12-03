using System.Collections.Concurrent;
using System.Diagnostics;
using System.Net;
using System.Net.Sockets;
using ExitGames.Client.Photon;
using Hash = ExitGames.Client.Photon.Hashtable;

partial class Checks
{
    sealed record UnsupportedValue(byte[] Bytes);

    static NativeClient AuditEnter(string endpoint, string user, string version, string room, bool create)
    {
        string token;
        using (var master = new NativeClient(endpoint, user, appVersion: version))
        {
            var grant = master.Op(create ? (byte)227 : (byte)226, new() { { 255, room } });
            if (grant.ReturnCode != 0) throw new Exception("Audit grant failed: " + grant.ReturnCode);
            token = master.Token;
        }
        var game = new NativeClient(endpoint, user, token);
        var args = new Dictionary<byte, object> { { 255, room }, { 249, new Hash { { (byte)255, user } } } };
        if (create) { args[241] = true; args[239] = true; args[248] = new Hash { { (byte)255, (byte)4 } }; }
        var reply = game.Op(create ? (byte)227 : (byte)226, args);
        if (reply.ReturnCode != 0) throw new Exception("Audit game join failed: " + reply.ReturnCode);
        game.Actor = (int)reply[254];
        return game;
    }

    static async Task InitializationAudit()
    {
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
            var timer = Stopwatch.StartNew();
            while (!logs.Any(s => s.Contains(" READY ")) && !process.HasExited && timer.ElapsedMilliseconds < 7000) await Task.Delay(20);
            Check(logs.Any(s => s.Contains("1.0.4 READY")), "standalone process initializes without game bootstrap");
            string endpoint = "127.0.0.1:" + port;
            using var host = AuditEnter(endpoint, "audit-host", "version-A", "audit-room", true);
            Check(host.Actor == 1, "native default-cleanup room initializes creator actor1");
            using (var duplicate = new NativeClient(endpoint, "audit-host", appVersion: "version-A"))
                Check(duplicate.Op(226, new() { { 255, "audit-room" } }).ReturnCode == 32746,
                    "duplicate active UserId returns native JoinFailedFoundActiveJoiner, never successful actor0");

            using var browser = new NativeClient(endpoint, "audit-browser", appVersion: "version-B");
            var list = browser.Op(217, new());
            Check(!((Hash)list[222]).ContainsKey("audit-room"), "different AppVersion cannot browse another version's room");
            Check(browser.Op(226, new() { { 255, "audit-room" } }).ReturnCode == 32758,
                "different AppVersion cannot join another version's room");
            using var hostB = AuditEnter(endpoint, "audit-host-b", "version-B", "audit-room", true);
            Check(hostB.Actor == 1, "different versions can create independent rooms with the same native wire name");
            using (var appBrowser = new NativeClient(endpoint, "audit-other-app", appVersion: "version-A", appId: "other-app"))
            {
                Check(!((Hash)appBrowser.Op(217, new())[222]).ContainsKey("audit-room") &&
                    appBrowser.Op(226, new() { { 255, "audit-room" } }).ReturnCode == 32758, "different AppId is isolated for both room browse and join");
            }
            using var otherVersion = AuditEnter(endpoint, "audit-guest", "version-A", "audit-room", false);
            Check(otherVersion.Actor > 1, "ordinary join still gets a valid native actor after duplicate rejection");
            string firstToken, secondToken;
            using (var firstMaster = new NativeClient(endpoint, "audit-race", appVersion: "version-A"))
            using (var secondMaster = new NativeClient(endpoint, "audit-race", appVersion: "version-A"))
            {
                Check(firstMaster.Op(226, new() { { 255, "audit-room" } }).ReturnCode == 0 &&
                    secondMaster.Op(226, new() { { 255, "audit-room" } }).ReturnCode == 0,
                    "concurrent identity probe obtains two Master grants before either GameServer join");
                firstToken = firstMaster.Token; secondToken = secondMaster.Token;
            }
            using (var firstGame = new NativeClient(endpoint, "audit-race", firstToken))
            using (var secondGame = new NativeClient(endpoint, "audit-race", secondToken))
            {
                var firstJoin = firstGame.Op(226, new() { { 255, "audit-room" } });
                Check(firstJoin.ReturnCode == 0 && (int)firstJoin[254] > 0 &&
                    secondGame.Op(226, new() { { 255, "audit-room" } }).ReturnCode == 32746,
                    "GameServer also rejects racing duplicate identity instead of announcing actor0");
            }

            using var unauthenticated = new NativeClient(endpoint, "unused", authenticate: false);
            var unauthReply = unauthenticated.Op(227, new() { { 255, "unauth-room" } });
            Check(unauthReply.ReturnCode == -3 && unauthReply[230] == null, "CreateGame before Authenticate is rejected without granting a GameServer");
            Check(unauthenticated.Op(217, new()).ReturnCode == -3 && browser.Op(253, new() { { 244, (byte)1 } }).ReturnCode == -3,
                "unauthenticated browser and MasterServer gameplay operations are rejected with native -3");

            // Register only on the client side; the separate backend must not
            // silently ACK and discard an unrecognized custom payload forever.
            Check(PhotonPeer.RegisterType(typeof(UnsupportedValue), 99,
                new SerializeMethod(v => ((UnsupportedValue)v).Bytes), new DeserializeMethod(b => new UnsupportedValue(b))),
                "unknown-type probe registered only on independent client");
            foreach (bool array in new[] { false, true })
            {
                using var bad = AuditEnter(endpoint, "audit-bad-" + array, "version-A", "audit-room", false);
                object value = array ? new[] { new UnsupportedValue(new byte[] { 1, 2, 3 }) } : new UnsupportedValue(new byte[] { 1, 2, 3 });
                bad.Peer.OpCustom(253, new() { { 244, (byte)200 }, { 245, value } }, true, 0, false);
                NativeClient.Until(() => bad.Disconnected);
                Check(!otherVersion.Events.Any(e => e.Code == 200), "unknown custom " + (array ? "array" : "scalar") + " disconnects sender without rewriting or forwarding payload");
            }

            // Exercise actual load-state event range; these must not require a
            // scene, Steam initialization or server-side game-state objects.
            otherVersion.Peer.EstablishEncryption(); NativeClient.Until(() => otherVersion.Encrypted);
            for (byte code = 1; code <= 10; code++)
                otherVersion.Peer.OpCustom(253, new() { { 244, code }, { 245, otherVersion.Actor }, { 246, (byte)2 } }, true, 0, true);
            NativeClient.Until(() => host.Events.Where(e => e.Code >= 1 && e.Code <= 10).Select(e => e.Code).Distinct().Count() == 10);
            Check(host.Events.Where(e => e.Code >= 1 && e.Code <= 10).All(e => Equals(e[254], otherVersion.Actor) && Equals(e[245], otherVersion.Actor)),
                "all ten native encrypted load-state events reach initialized MasterClient with correct actor IDs");

            host.Op(252, new() { { 254, host.Actor }, { 250, true }, { 251, new Hash { { "TE2_ModMenu.network", "TE2_ModMenu.network.v1|" + new string('a', 32) } } } });
            using var late = AuditEnter(endpoint, "audit-late", "version-A", "audit-room", false);
            var snapshot = (Hash)late.Replies.Last(r => r.OperationCode == 226)[249];
            Check(Equals(((Hash)snapshot[host.Actor])["TE2_ModMenu.network"], "TE2_ModMenu.network.v1|" + new string('a', 32)),
                "late join receives the host's previously initialized ModMenu capability property");
            Check(otherVersion.Op(248, new() { { 238, new byte[] { 5 } } }).ReturnCode == 0,
                "native character interest-group5 can be initialized after join");
            host.Peer.EstablishEncryption(); NativeClient.Until(() => host.Encrypted);
            var characterData = Enumerable.Range(0, 800).Select(i => (byte)i).ToArray();
            host.Peer.OpCustom(253, new() { { 244, (byte)18 }, { 245, characterData }, { 240, (byte)5 } }, false, 7, true);
            NativeClient.Until(() => otherVersion.Events.Any(e => e.Code == 18));
            Check(((byte[])otherVersion.Events.Last(e => e.Code == 18)[245]).SequenceEqual(characterData),
                "encrypted unreliable native character serialization reaches subscribed peer on channel7/group5");
            Check(!hostB.Events.Any(e => (e.Code >= 1 && e.Code <= 10) || e.Code == 18), "identically named rooms in different versions do not receive each other's gameplay events");
            Check(!logs.Any(s => s.Contains(">>> Operation opCode=")), "Verbose=false suppresses per-operation payload logging");
        }
        catch { Console.Error.WriteLine(string.Join(Environment.NewLine, logs.TakeLast(20))); throw; }
        finally { if (!process.HasExited) process.Kill(entireProcessTree: true); await process.WaitForExitAsync(); }
        await CapacityAndLoggingChecks();
        Console.WriteLine(count + " backend repair checks passed; no game or container was launched.");
    }

    static async Task CapacityAndLoggingChecks()
    {
        int port; using (var reserve = new UdpClient(0)) port = ((IPEndPoint)reserve.Client.LocalEndPoint).Port;
        var logs = new ConcurrentQueue<string>();
        var start = new ProcessStartInfo("dotnet") { RedirectStandardOutput = true, RedirectStandardError = true, UseShellExecute = false };
        start.ArgumentList.Add(typeof(TE2_LanServer.Program).Assembly.Location);
        foreach (var arg in new[] { "--port", port.ToString(), "--advertise-address", "127.0.0.1", "--verbose", "true" }) start.ArgumentList.Add(arg);
        using var process = new Process { StartInfo = start };
        process.OutputDataReceived += (_, e) => { if (e.Data != null) logs.Enqueue(e.Data); };
        process.ErrorDataReceived += (_, e) => { if (e.Data != null) logs.Enqueue(e.Data); };
        process.Start(); process.BeginOutputReadLine(); process.BeginErrorReadLine();
        var clients = new List<NativeClient>();
        try
        {
            var timeout = Stopwatch.StartNew();
            while (!logs.Any(s => s.Contains(" READY ")) && !process.HasExited && timeout.ElapsedMilliseconds < 7000) await Task.Delay(20);
            Check(logs.Any(s => s.Contains(" READY ")), "capacity check uses fresh standalone listener");
            string endpoint = "127.0.0.1:" + port;
            clients.Add(AuditEnter(endpoint, "capacity-host", "version-A", "capacity-room", true));
            clients.Add(AuditEnter(endpoint, "capacity-guest", "version-A", "capacity-room", false));
            for (int i = 2; i < 64; i++) clients.Add(new NativeClient(endpoint, "capacity-" + i));
            bool rejected = false;
            try { using var excess = new NativeClient(endpoint, "capacity-excess"); }
            catch (InvalidOperationException e) when (e.Message == "Native connection rejected") { rejected = true; }
            Check(rejected, "65th ENet connection is promptly rejected with native disconnect");
            Check(clients.All(c => !c.Disconnected) && clients[0].Op(251, new()).ReturnCode == 0,
                "capacity rejection preserves all 64 admitted connections and the active game room");
            clients[63].Dispose(); clients.RemoveAt(63);
            clients[0].Op(251, new()); // Pump and server-side ordering barrier after the leave.
            using var replacement = new NativeClient(endpoint, "capacity-replacement");
            Check(replacement.Connected, "a released slot admits a new connection without restarting the backend");
            Check(logs.Any(s => s.Contains(">>> Operation opCode=")), "Verbose=true retains detailed operation diagnostics");
        }
        catch { Console.Error.WriteLine(string.Join(Environment.NewLine, logs.TakeLast(15))); throw; }
        finally
        {
            foreach (var client in clients) client.Dispose();
            if (!process.HasExited) process.Kill(entireProcessTree: true);
            await process.WaitForExitAsync();
        }
    }
}
