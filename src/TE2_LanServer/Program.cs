using System.Runtime.InteropServices;
using TES2.LanMod;

namespace TE2_LanServer;

internal static class Program
{
    internal const string Version = "1.0.4";
    private static async Task<int> Main(string[] args)
    {
        using var stop = new CancellationTokenSource();
        ConsoleCancelEventHandler cancel = (_, e) => { e.Cancel = true; stop.Cancel(); };
        Console.CancelKeyPress += cancel;
        using var term = OperatingSystem.IsWindows() ? null :
            PosixSignalRegistration.Create(PosixSignal.SIGTERM, context => { context.Cancel = true; stop.Cancel(); });
        try { return await RunAsync(args, stop.Token); }
        finally { Console.CancelKeyPress -= cancel; }
    }

    internal static async Task<int> RunAsync(string[] args, CancellationToken stop, Func<string, string> environment = null)
    {
        if (args.Length == 1 && args[0] == "--help")
        {
            Console.WriteLine("TE2_LanServer " + Version + " (shared TE2_Lan Photon16/ENet core)");
            Console.WriteLine("--port 5055 --advertise-address PUBLIC_IPV4_OR_DOMAIN --advertise-port 0 --verbose false");
            Console.WriteLine("Environment: TE2_LISTEN_PORT, TE2_ADVERTISE_ADDRESS, TE2_ADVERTISE_PORT, TE2_VERBOSE");
            Console.WriteLine("--check-config validates configuration without starting a listener. Ctrl+C/SIGTERM stops the server.");
            return 0;
        }
        if (args.Length == 1 && args[0] == "--version") { Console.WriteLine(Version); return 0; }
        ServerOptions options;
        try { options = ServerOptions.Parse(args, environment ?? Environment.GetEnvironmentVariable); }
        catch (ArgumentException e) { Console.Error.WriteLine("Configuration error: " + e.Message); return 2; }
        if (args.Contains("--check-config")) { Console.WriteLine("Configuration OK."); return 0; }
        var log = new DelegateLog(s => Console.WriteLine(s), s => Console.Error.WriteLine(s),
            s => Console.Error.WriteLine(s), s => { if (options.Verbose) Console.WriteLine(s); });
        try
        {
            NativeCustomTypes.Register();
            if (!PhotonLiteServer.Start(options.Port, log, options.Verbose, options.AdvertiseAddress, options.AdvertisePort)) return 1;
            Console.WriteLine("TE2_LanServer " + Version + " READY udp/" + options.Port + " advertised=" +
                options.AdvertiseAddress + ":" + (options.AdvertisePort == 0 ? options.Port : options.AdvertisePort));
            try { await Task.Delay(Timeout.Infinite, stop); }
            catch (OperationCanceledException) when (stop.IsCancellationRequested) { }
            return 0;
        }
        catch (Exception e) { Console.Error.WriteLine("Server failed: " + e.Message); return 1; }
        finally { PhotonLiteServer.Stop(); }
    }
}
