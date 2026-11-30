using TE2_ModMenu;
using System;
using System.Reflection;
using HarmonyLib;
namespace TE2_BetterKBM
{
    [HarmonyPatch]
    internal static class MapTextPatches
    {
        [HarmonyTargetMethod]
        private static MethodBase Target()
        {return typeof(Localization).GetMethod("Get",new[]{typeof(string),typeof(string).MakeByRefType(),typeof(int),typeof(Localization.GameSupportedLanguages)});}
        [HarmonyPostfix]
        private static void Text(string tag,ref string localized,Localization.GameSupportedLanguages localOverride,ref bool __result)
        {
            if(!MapTextPolicy.Relevant(tag))return;
            var language=localOverride!=Localization.GameSupportedLanguages.Unset?localOverride:Localization.LanguageOverride;
            if(language==Localization.GameSupportedLanguages.Unset)language=Localization.GetLanguageIndex();
            if(!__result&&language!=Localization.GameSupportedLanguages.Chinese)return;
            localized=MapTextPolicy.Rewrite(tag,localized,language==Localization.GameSupportedLanguages.Chinese);
            if(localized!=null)__result=true;
        }
    }
}
