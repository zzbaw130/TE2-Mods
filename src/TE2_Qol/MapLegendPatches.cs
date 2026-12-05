using System.Reflection;
using HarmonyLib;

namespace TE2_Qol
{
    [HarmonyPatch]
    internal static class MapLegendPatches
    {
        [HarmonyTargetMethod]private static MethodBase Target(){return AccessTools.Method(typeof(T17Text),"CheckMarkup",new[]{typeof(string)});}
        [HarmonyPrefix]private static void Before(T17Text __instance)
        {
            // Native CheckMarkup accepts a destroyed Unity component and returns.
            // Its prefix runs BEFORE that guard; use Unity's overloaded null check.
            if(__instance==null)return;
            if(MapLegendLayout.Relevant(__instance.m_LocalizationTag))MapLegendFit.Get(__instance).BeforeParse();
            else{var fit=__instance.GetComponent<MapLegendFit>();if(fit!=null)fit.Restore();}
        }
        [HarmonyPostfix]private static void After(T17Text __instance)
        {
            // A native early return still runs Harmony postfixes.
            if(__instance==null)return;
            if(MapLegendLayout.Relevant(__instance.m_LocalizationTag))MapLegendFit.Get(__instance).Parsed();
        }
    }
}
