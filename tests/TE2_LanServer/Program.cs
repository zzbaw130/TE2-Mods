using System.Diagnostics;
using System.Net;
using System.Net.Sockets;
using ExitGames.Client.Photon;
using TES2.LanMod;
using Host = TE2_LanServer.Program;
using Hash = ExitGames.Client.Photon.Hashtable;

class NativeClient : IPhotonPeerListener, IDisposable
{
    static readonly List<NativeClient> Clients = new();
    public PhotonPeer Peer;
    public List<EventData> Events = new();
    public List<OperationResponse> Replies = new();
    public bool Connected, Encrypted, Disconnected;
    public string Token;
    public int Actor;
    public NativeClient(string address, string user, string token = null, string appVersion = "test-version", bool authenticate = true, string appId = "test-app")
    {
        Peer = new PhotonPeer(this, ConnectionProtocol.Udp) { ChannelCount = 19, DisconnectTimeout = 60000 };
        Clients.Add(this);
        if (!Peer.Connect(address, "TheEscapists2")) throw new Exception("Connect rejected");
        Until(() => Connected || Disconnected);
        if (!Connected) { Clients.Remove(this); throw new InvalidOperationException("Native connection rejected"); }
        if (!authenticate) return;
        var args = token == null ? new Dictionary<byte, object> { { 225, user }, { 224, appId }, { 220, appVersion } } : new() { { 221, token } };
        Token = (string)Op(230, args)[221];
    }
    public OperationResponse Op(byte code, Dictionary<byte, object> args)
    {
        int start = Replies.Count;
        Peer.OpCustom(code, args, true, 0, false);
        Until(() => Replies.Skip(start).Any(r => r.OperationCode == code));
        return Replies.Skip(start).First(r => r.OperationCode == code);
    }
    public static void Until(Func<bool> ready)
    {
        var time = Stopwatch.StartNew();
        while (!ready() && time.ElapsedMilliseconds < 7000)
        { foreach (var client in Clients.ToArray()) client.Peer.Service(); Thread.Sleep(2); }
        if (!ready()) throw new Exception("Native Photon response timed out");
    }
    public void OnEvent(EventData e) => Events.Add(e);
    public void OnOperationResponse(OperationResponse r) => Replies.Add(r);
    public void OnStatusChanged(StatusCode s) { if (s == StatusCode.Connect) Connected = true; if (s == StatusCode.EncryptionEstablished) Encrypted = true;
        if (s == StatusCode.Disconnect || s == StatusCode.DisconnectByServer || s == StatusCode.DisconnectByServerLogic || s == StatusCode.DisconnectByServerUserLimit) Disconnected = true; }
    public void DebugReturn(DebugLevel level, string message) { if (level == DebugLevel.ERROR) Console.Error.WriteLine(message); }
    public void Dispose() { Peer.Disconnect(); Peer.SendOutgoingCommands(); Clients.Remove(this); }
}

partial class Checks
{
    static int count;
    static void Check(bool ok, string name) { if (!ok) throw new Exception(name); count++; Console.WriteLine("PASS " + name); }
    static NativeClient Enter(string endpoint, string user, bool create)
    {
        string token;
        using (var master = new NativeClient(endpoint, user))
        {
            var grant = master.Op(create ? (byte)227 : (byte)226, new() { { 255, "server-check" } });
            Check(grant.ReturnCode == 0 && Equals(grant[230], endpoint), "standalone Master advertises the configured reachable GameServer endpoint");
            token = master.Token;
        }
        var game = new NativeClient(endpoint, user, token);
        var args = new Dictionary<byte, object> { { 255, "server-check" }, { 249, new Hash { { (byte)255, user }, { "TE2_ModMenu.network", "TE2_ModMenu.network.v1|" + (create ? new string('a', 32) : new string('b', 32)) } } } };
        if (create) { args[239] = true; args[241] = false; args[248] = new Hash { { (byte)255, (byte)4 } }; }
        var joined = game.Op(create ? (byte)227 : (byte)226, args);
        if (joined.ReturnCode != 0) throw new Exception("Join failed: " + joined.ReturnCode);
        game.Actor = (int)joined[254];
        return game;
    }
    static async Task Main(string[] args)
    {
        if (args.SequenceEqual(new[] { "--custom-types" })) { await CustomTypeChecks(); return; }
        if (args.SequenceEqual(new[] { "--initialization-audit" })) { await InitializationAudit(); return; }
        Func<string, string> noEnv = _ => null;
        Check(await Host.RunAsync(new[] { "--check-config", "--advertise-address", "game.example.com" }, default, noEnv) == 0 && !PhotonLiteServer.Running,
            "configuration-only command succeeds without opening a listener");
        Check(await Host.RunAsync(Array.Empty<string>(), default, noEnv) == 2, "missing public address fails before listening");
        Check(await Host.RunAsync(new[] { "--port", "0", "--advertise-address", "127.0.0.1" }, default, noEnv) == 2, "invalid port gives a nonzero configuration exit code");
        using (var occupied = new UdpClient(0))
        {
            int busy = ((IPEndPoint)occupied.Client.LocalEndPoint).Port;
            Check(await Host.RunAsync(new[] { "--port", busy.ToString(), "--advertise-address", "127.0.0.1" }, default, noEnv) == 1, "occupied UDP port fails startup with a nonzero exit code");
        }
        var env = new Dictionary<string, string> { ["TE2_LISTEN_PORT"] = "5055", ["TE2_ADVERTISE_ADDRESS"] = "game.example.com", ["TE2_ADVERTISE_PORT"] = "25055" };
        var settings = TE2_LanServer.ServerOptions.Parse(new[] { "--port", "5056" }, key => env.GetValueOrDefault(key));
        Check(settings.Port == 5056 && settings.AdvertisePort == 25055 && settings.AdvertiseAddress == "game.example.com", "CLI overrides environment while preserving a distinct mapped public port");
        int port; using (var reserve = new UdpClient(0)) port = ((IPEndPoint)reserve.Client.LocalEndPoint).Port;
        using var stop = new CancellationTokenSource();
        var running = Host.RunAsync(new[] { "--port", port.ToString(), "--advertise-address", "127.0.0.1" }, stop.Token, noEnv);
        try
        {
            string endpoint = "127.0.0.1:" + port;
            using var host = Enter(endpoint, "standalone-host", true);
            using var guest = Enter(endpoint, "standalone-guest", false);
            var response = guest.Replies.Last(r => r.OperationCode == 226);
            var props = (Hash)((Hash)response[249])[host.Actor];
            Check(props["TE2_ModMenu.network"] is string && Equals(props[(byte)253], "standalone-host") && Equals(((Hash)response[248])[(byte)249], false),
                "standalone join preserves native identity, ModMenu capability property and cache option");
            guest.Peer.EstablishEncryption(); NativeClient.Until(() => guest.Encrypted);
            object[] hello = { "TE2_ModMenu.network.v1", 0, new string('b', 32), new string('a', 32), null, null, 0, "[]" };
            guest.Peer.OpCustom(253, new() { { 244, (byte)177 }, { 245, hello }, { 252, new[] { host.Actor } } }, true, 0, true);
            NativeClient.Until(() => host.Events.Any(e => e.Code == 177));
            var received = (object[])host.Events.Last(e => e.Code == 177)[245];
            Check(received.SequenceEqual(hello), "original native DH encryption and directed ModMenu event177 envelope pass unchanged");
            object[] ack = { "TE2_ModMenu.network.v1", 1, new string('a', 32), new string('b', 32), null, null, 0, "[]" };
            host.Peer.OpCustom(253, new() { { 244, (byte)177 }, { 245, ack }, { 252, new[] { guest.Actor } } }, true, 0, false);
            NativeClient.Until(() => guest.Events.Any(e => e.Code == 177));
            Check(((object[])guest.Events.Last(e => e.Code == 177)[245]).SequenceEqual(ack), "existing Hello/Ack reply routing preserves the original eight-field handshake in both directions");
            var large = Enumerable.Range(0, 210000).Select(i => (byte)i).ToArray();
            object[] business = { "TE2_ModMenu.network.v1", 2, new string('a', 32), new string('b', 32), "com.trisoil.esc2tweaks", "qol-gameplay-v3", 1, large };
            host.Peer.OpCustom(253, new() { { 244, (byte)177 }, { 245, business }, { 252, new[] { guest.Actor } } }, true, 1, false);
            NativeClient.Until(() => guest.Events.Any(e => e.Code == 177 && e[245] is object[] frame && Equals(frame[1], 2)));
            var forwarded = (object[])guest.Events.Last(e => e.Code == 177)[245];
            Check(forwarded.Take(7).SequenceEqual(business.Take(7)) && ((byte[])forwarded[7]).SequenceEqual(large), "shared standalone transport reassembles a large opaque business envelope on channel1 without rewriting it");
            using var browser = new NativeClient(endpoint, "standalone-browser");
            var friends = browser.Op(222, new() { { 1, new[] { "standalone-host" } } });
            Check(((bool[])friends[1])[0] && ((string[])friends[2])[0] == "server-check", "native friend lookup finds rooms on the standalone backend");
        }
        finally { stop.Cancel(); }
        Check(await running.WaitAsync(TimeSpan.FromSeconds(5)) == 0 && !PhotonLiteServer.Running, "graceful cancellation stops the standalone listener");
        using var rebound = new UdpClient(port);
        Check(((IPEndPoint)rebound.Client.LocalEndPoint).Port == port, "standalone shutdown releases the UDP port");
        Console.WriteLine(count + " standalone server checks passed; no game or container was launched.");
    }
}
