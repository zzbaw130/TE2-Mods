using System;
using System.IO;

namespace TE2_AutoLoad
{
    internal static class SafePaths
    {
        internal static bool IsPayload(string path)
        {
            return path.StartsWith("BepInEx/", StringComparison.OrdinalIgnoreCase) ||
                path.StartsWith("TheEscapists2_Data/", StringComparison.OrdinalIgnoreCase);
        }

        internal static string Relative(string value)
        {
            if (string.IsNullOrEmpty(value) || Path.IsPathRooted(value) || value.IndexOf(':') >= 0)
                throw new InvalidDataException("Expected a relative package path: " + value);
            string normalized = value.Replace('\\', '/');
            foreach (string part in normalized.Split('/'))
                if (part == "" || part == "." || part == ".." || part.EndsWith(".") || part.EndsWith(" ") ||
                    part.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0)
                    throw new InvalidDataException("Unsafe package path: " + value);
            return normalized;
        }

        internal static string Resolve(string root, string relative)
        {
            root = Path.GetFullPath(root).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
            string target = Path.GetFullPath(Path.Combine(root, Relative(relative).Replace('/', Path.DirectorySeparatorChar)));
            if (!target.StartsWith(root + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase))
                throw new InvalidDataException("Path escaped its root: " + relative);
            CheckLinks(root);
            string current = target;
            while (current != null && current.Length > root.Length)
            { CheckLinks(current); current = Path.GetDirectoryName(current); }
            return target;
        }

        private static void CheckLinks(string path)
        {
            if ((Directory.Exists(path) || File.Exists(path)) && (File.GetAttributes(path) & FileAttributes.ReparsePoint) != 0)
                throw new InvalidDataException("Linked paths are not supported: " + path);
        }

        internal static string Destination(string gameRoot, string relative, string sourceRoot, string statePath)
        {
            string path = Relative(relative);
            string target = Resolve(gameRoot, path);
            if (path.Equals("winhttp.dll", StringComparison.OrdinalIgnoreCase) || path.Equals("doorstop_config.ini", StringComparison.OrdinalIgnoreCase) ||
                path.StartsWith("BepInEx/core/", StringComparison.OrdinalIgnoreCase) ||
                path.StartsWith("BepInEx/patchers/", StringComparison.OrdinalIgnoreCase) ||
                path.StartsWith("BepInEx/config/", StringComparison.OrdinalIgnoreCase) ||
                path.StartsWith("BepInEx/TE2_AutoLoad/", StringComparison.OrdinalIgnoreCase) ||
                target.Equals(statePath, StringComparison.OrdinalIgnoreCase) ||
                target.StartsWith(sourceRoot.TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase))
                throw new InvalidDataException("Package tries to overwrite the loader, environment, configuration or source: " + path);
            return target;
        }
    }
}
