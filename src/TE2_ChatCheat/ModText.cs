namespace TE2_ChatCheat
{
    // Resolve when displayed so language changes do not leave cached translations.
    internal static class ModText
    {
        internal static string Get(string key) { return TE2_ModMenu.LocalizationApi.GetText(Plugin.Id, key); }
        internal static string Format(string key, params object[] args)
        { return TE2_ModMenu.LocalizationApi.FormatText(Plugin.Id, key, args); }
    }
}
