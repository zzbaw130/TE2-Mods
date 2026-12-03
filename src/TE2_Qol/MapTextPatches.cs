using TE2_ModMenu;
using System.Reflection;
using HarmonyLib;
namespace TE2_Qol
{
    [HarmonyPatch]
    internal static class MapTextPatches
    {
        [HarmonyTargetMethod]
        private static MethodBase Target()
        {return typeof(Localization).GetMethod("Get",new[]{typeof(string),typeof(string).MakeByRefType(),typeof(int),typeof(Localization.GameSupportedLanguages)});}
        [HarmonyPostfix]
        private static void Text(string tag,ref string localized,ref bool __result)
        {
            if(!MapTextPolicy.Relevant(tag))return;
            localized=MapTextPolicy.Rewrite(tag,localized,Translate);
            if(localized!=null)__result=true;
        }
        private static string Translate(string key)
        {return MapTextPolicy.Resolve(key,Custom,Native,LocalizationApi.CurrentLanguage=="zh-CN");}
        private static string Custom(string key){return LocalizationApi.GetText(Plugin.Id,key);}
        private static string Native(string tag)
        {
            string text;
            return Localization.Get(tag,out text,Localization.GameSupportedLanguages.Unset)?text:tag;
        }
    }
}
