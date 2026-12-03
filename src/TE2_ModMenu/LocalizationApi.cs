using System;

namespace TE2_ModMenu
{
    /// <summary>Text keys are local to each plugin's manifest. Results are display text, not native localization tags.</summary>
    public static class LocalizationApi
    {
        /// <summary>The game's effective language as en/de/fr/es/ru/it/zh-CN/ja/ko.</summary>
        public static string CurrentLanguage
        {
            get
            {
                var language=Localization.LanguageOverride;
                if(language==Localization.GameSupportedLanguages.Unset)language=Localization.GetLanguageIndex();
                return LocalizationTable.LanguageCode(language.ToString());
            }
        }
        public static string GetText(string pluginId,string key)
        {
            if(string.IsNullOrEmpty(pluginId))throw new ArgumentException("Plugin id required.","pluginId");
            if(string.IsNullOrEmpty(key))throw new ArgumentException("Localization key required.","key");
            var owner=Catalog.Find(pluginId);
            return owner==null?key:owner.Localization.GetText(key,CurrentLanguage);
        }
        public static string FormatText(string pluginId,string key,params object[] args)
        {
            if(string.IsNullOrEmpty(pluginId))throw new ArgumentException("Plugin id required.","pluginId");
            if(string.IsNullOrEmpty(key))throw new ArgumentException("Localization key required.","key");
            var owner=Catalog.Find(pluginId);string language=CurrentLanguage;
            return owner==null?key:owner.Localization.FormatText(key,language,args);
        }
    }
}
