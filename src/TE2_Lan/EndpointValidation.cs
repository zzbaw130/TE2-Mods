using System;
namespace TE2_Lan
{
    internal static class EndpointValidation
    {
        internal static bool ValidAdvertiseAddress(string value)
        { return string.IsNullOrEmpty(value) || value.Trim().Length == 0 || ValidAddress(value); }
        internal static bool ValidAddress(string value)
        {
            if (string.IsNullOrEmpty(value)) return false;
            string host = value.Trim();
            if (host.Length == 0 || host.Length > 253) return false;
            // Bare IPv4 or DNS hostname only. Scheme, path and port belong nowhere in this field.
            var kind = Uri.CheckHostName(host);
            return kind == UriHostNameType.IPv4 || kind == UriHostNameType.Dns;
        }
    }
}
