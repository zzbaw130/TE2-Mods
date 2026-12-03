using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;

// Test dictionary only; native API signatures and production call sites are
// checked separately against the shipped ModMenu DLL via Mono.Cecil.
internal static class TestLocalization
{
    internal static string Language = "zh-CN";
    internal static readonly Dictionary<string, Dictionary<string, string>> Strings = new Dictionary<string, Dictionary<string, string>>();
    internal static void Load(string manifestPath)
    {
        using var document = JsonDocument.Parse(File.ReadAllText(manifestPath));
        var root = document.RootElement;
        if (root.GetProperty("localization").GetProperty("defaultLanguage").GetString() != "en") throw new Exception("English fallback required");
        foreach (var entry in root.GetProperty("localization").GetProperty("strings").EnumerateObject())
            Strings.Add(entry.Name, entry.Value.EnumerateObject().ToDictionary(p => p.Name, p => p.Value.GetString()));
        var enabled = root.GetProperty("settings")[0];
        if (enabled.GetProperty("section").GetString() != "General" || enabled.GetProperty("key").GetString() != "Enabled" ||
            enabled.GetProperty("labelKey").GetString() != "Settings.Enabled" || enabled.GetProperty("descriptionKey").GetString() != "Settings.EnabledDescription")
            throw new Exception("Setting identity or localization references changed");
    }
    internal static string Get(string key)
    {
        if (!Strings.TryGetValue(key, out var translations)) throw new Exception("Missing localization key: " + key);
        return translations.TryGetValue(Language, out var text) ? text : translations["en"];
    }
}
