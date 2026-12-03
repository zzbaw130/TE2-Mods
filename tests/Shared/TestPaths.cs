using System;
using System.IO;
using System.Runtime.CompilerServices;

// Tests can be launched from any cwd. One reusable sandbox per mod and suite.
internal static class TestPaths
{
    private static string Source([CallerFilePath] string file = "") { return file; }
    internal static readonly string RepoRoot = Path.GetFullPath(Path.Combine(Path.GetDirectoryName(Source()), "..", ".."));
    internal static readonly string GameRoot = Environment.GetEnvironmentVariable("TE2_GAME_DIR") ?? @"D:\SteamLibrary\steamapps\common\The Escapists 2";
    internal static string Work(string mod, string suite)
    {
        foreach (string part in new[] { mod, suite })
            if (string.IsNullOrEmpty(part) || part == "." || part == ".." || part.IndexOfAny(new[] { '/', '\\', ':' }) >= 0)
                throw new ArgumentException("Expected one directory name.");
        string path = Path.Combine(RepoRoot, "work", mod, suite);
        // Reject links before resetting this suite, including parent directories.
        for (string current = path; current != RepoRoot; current = Path.GetDirectoryName(current))
            if (Directory.Exists(current) && (File.GetAttributes(current) & FileAttributes.ReparsePoint) != 0)
                throw new IOException("Linked test workspace: " + current);
        if (Directory.Exists(path)) Directory.Delete(path, true);
        Directory.CreateDirectory(path);
        return path;
    }
}
