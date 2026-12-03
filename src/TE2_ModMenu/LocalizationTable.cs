using System;
using System.Collections.Generic;
using System.Globalization;
using Newtonsoft.Json.Linq;

namespace TE2_ModMenu
{
    // Per-manifest data only: never insert mod keys into the game's global table.
    internal sealed class LocalizationTable
    {
        internal static readonly LocalizationTable Empty=new LocalizationTable("en");
        internal readonly string DefaultLanguage;
        private readonly Dictionary<string,Dictionary<string,string>> _strings=new Dictionary<string,Dictionary<string,string>>(StringComparer.Ordinal);
        private LocalizationTable(string language){DefaultLanguage=language;}

        internal static string LanguageCode(string language)
        {
            switch((language??string.Empty).ToLowerInvariant())
            {
                case "en":case "english":return "en";
                case "de":case "german":return "de";
                case "fr":case "french":return "fr";
                case "es":case "spanish":return "es";
                case "ru":case "russian":return "ru";
                case "it":case "italian":return "it";
                case "zh":case "zh-cn":case "chinese":return "zh-CN";
                case "ja":case "japanese":return "ja";
                case "ko":case "korean":return "ko";
                default:throw new FormatException("Unsupported localization language: "+language);
            }
        }
        internal static LocalizationTable Parse(JToken token)
        {
            if(token==null)return Empty;
            var obj=token as JObject;if(obj==null)throw new FormatException("localization must be an object.");
            var language=obj["defaultLanguage"];
            if(language!=null&&language.Type!=JTokenType.String)throw new FormatException("localization.defaultLanguage must be a language string.");
            var table=new LocalizationTable(LanguageCode(language==null?"en":(string)language));
            var strings=obj["strings"] as JObject;if(strings==null)throw new FormatException("localization.strings must be an object.");
            foreach(var property in strings.Properties())
            {
                if(string.IsNullOrEmpty(property.Name)||property.Name.Trim()!=property.Name)throw new FormatException("Localization keys must be nonempty without surrounding whitespace.");
                var translations=property.Value as JObject;if(translations==null||!translations.HasValues)throw new FormatException("Translations must be a nonempty object: "+property.Name);
                var values=new Dictionary<string,string>(StringComparer.Ordinal);
                foreach(var translation in translations.Properties())
                {
                    string code=LanguageCode(translation.Name);
                    if(values.ContainsKey(code))throw new FormatException("Duplicate localization language: "+property.Name+"/"+code);
                    if(translation.Value.Type!=JTokenType.String)throw new FormatException("Translation must be a string: "+property.Name+"/"+code);
                    values.Add(code,(string)translation.Value);
                }
                table._strings.Add(property.Name,values);
            }
            return table;
        }
        internal string Reference(JToken token)
        {
            if(token==null)return null;
            if(token.Type!=JTokenType.String||!_strings.ContainsKey((string)token))throw new FormatException("Unknown localization text key: "+token);
            return (string)token;
        }
        internal string GetText(string key,string language,string fallback=null)
        {
            if(string.IsNullOrEmpty(key))throw new ArgumentException("Localization key required.","key");
            Dictionary<string,string> values;string text;
            if(_strings.TryGetValue(key,out values))
            {
                if(values.TryGetValue(language,out text)||values.TryGetValue(DefaultLanguage,out text)||values.TryGetValue("en",out text))return text;
            }
            return fallback??key;
        }
        internal string FormatText(string key,string language,params object[] args)
        {return string.Format(CultureInfo.GetCultureInfo(language),GetText(key,language),args);}
    }
}
