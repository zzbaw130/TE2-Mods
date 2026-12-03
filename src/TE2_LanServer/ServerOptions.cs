using System.Globalization;

namespace TE2_LanServer;

internal sealed class ServerOptions
{
    public int Port = 5055, AdvertisePort;
    public string AdvertiseAddress = "";
    public bool Verbose;

    internal static ServerOptions Parse(string[] args, Func<string, string> environment)
    {
        var values = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["--port"] = environment("TE2_LISTEN_PORT") ?? "5055",
            ["--advertise-address"] = environment("TE2_ADVERTISE_ADDRESS") ?? "",
            ["--advertise-port"] = environment("TE2_ADVERTISE_PORT") ?? "0",
            ["--verbose"] = environment("TE2_VERBOSE") ?? "false"
        };
        for (int i = 0; i < args.Length; i++)
        {
            if (args[i] == "--check-config") continue;
            if (!values.ContainsKey(args[i]) || i + 1 >= args.Length)
                throw new ArgumentException("Unknown option or missing value: " + args[i]);
            values[args[i]] = args[++i];
        }
        var options = new ServerOptions();
        if (!int.TryParse(values["--port"], NumberStyles.None, CultureInfo.InvariantCulture, out options.Port) || options.Port < 1 || options.Port > 65535)
            throw new ArgumentException("Listen port must be 1-65535.");
        if (!int.TryParse(values["--advertise-port"], NumberStyles.None, CultureInfo.InvariantCulture, out options.AdvertisePort) || options.AdvertisePort < 0 || options.AdvertisePort > 65535)
            throw new ArgumentException("Advertised port must be 0-65535 (0 uses the listening port).");
        options.AdvertiseAddress = values["--advertise-address"].Trim();
        var kind = Uri.CheckHostName(options.AdvertiseAddress);
        if (options.AdvertiseAddress.Length == 0 || options.AdvertiseAddress.Length > 253 ||
            (kind != UriHostNameType.IPv4 && kind != UriHostNameType.Dns))
            throw new ArgumentException("Set TE2_ADVERTISE_ADDRESS or --advertise-address to the public IPv4/domain reachable by players, without scheme, path or port.");
        if (!bool.TryParse(values["--verbose"], out options.Verbose))
            throw new ArgumentException("Verbose must be true or false.");
        return options;
    }
}
