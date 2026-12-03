using System;
using TE2_ModMenu;

namespace TE2_Qol
{
    internal static class QolText
    {
        internal const string PluginId="com.trisoil.esc2tweaks";
        internal static string Language {get{return LocalizationApi.CurrentLanguage;}}
        internal static string T(string key){return LocalizationApi.GetText(PluginId,key);}
        internal static string F(string key,params object[] args){return LocalizationApi.FormatText(PluginId,key,args);}
        internal static string N(string tag)
        {
            string text;
            if(Localization.Get(tag,out text,Localization.GameSupportedLanguages.Unset)&&!string.IsNullOrEmpty(text))return text.Trim();
            if(Localization.Get(tag,out text,Localization.GameSupportedLanguages.English)&&!string.IsNullOrEmpty(text))return text.Trim();
            return T("General.Unknown");
        }
        internal static string Parts(params string[] parts){return string.Join(" · ",parts);}
        internal static string List(string[] values){return string.Join(T("List.Separator"),values);}
        internal static string Colon {get{return Language=="zh-CN"?"：":": ";}}
        internal static string Owned(string nativeTag,string name){return Parts(N(nativeTag),name);}
        internal static string DeskName(string name){return N("Text.Interact.DeskName").Replace("$CharacterName",name);}
        internal static string Collect(string item){return N("Text.Quest.Collect").Replace("$Ingr",item);}
        internal static string SettingLabel(string key)
        {
            switch(key)
            {
                case "背包格数":return T("Settings.BackpackCapacity.Label");
                case "工作台格数":return T("Settings.DeskCapacity.Label");
                case "工作台隐藏格数":return T("Settings.HiddenCapacity.Label");
                default:return key;
            }
        }
    }
}
