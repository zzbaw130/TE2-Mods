using System.Collections.Generic;
using System.Reflection.Emit;
using HarmonyLib;
namespace TE2_Qol
{
    internal static class HudVisibilityPatches
    {
        private static readonly System.Reflection.FieldInfo Always=AccessTools.Field(typeof(PlayerInventoryHUD),"m_bIsAlwaysVisible"),
            Expanded=AccessTools.Field(typeof(PlayerInventoryHUD),"m_bIsExpandVisible"),Parent=AccessTools.Field(typeof(PlayerInventoryHUD),"m_ExpandParent");
        [HarmonyPrefix,HarmonyPatch(typeof(PlayerInventoryHUD),"HideInventory")]
        private static bool KeepOpen(PlayerInventoryHUD __instance)
        {EnsureVisible(__instance);return false;}
        [HarmonyPrefix,HarmonyPatch(typeof(PlayerInventoryHUD),"Update")]
        private static void Updating(PlayerInventoryHUD __instance){EnsureVisible(__instance);}
        [HarmonyPostfix,HarmonyPatch(typeof(PlayerInventoryHUD),"PopulateWithItemContainer")]
        private static void Populated(PlayerInventoryHUD __instance){EnsureVisible(__instance);}
        private static void EnsureVisible(PlayerInventoryHUD hud)
        {
            if(!(bool)Always.GetValue(hud))Always.SetValue(hud,true);
            var root=(UnityEngine.GameObject)Parent.GetValue(hud);
            if(root!=null&&!root.activeSelf)root.SetActive(true);
            if(!(bool)Expanded.GetValue(hud))Expanded.SetValue(hud,true);
        }
        [HarmonyPostfix,HarmonyPatch(typeof(PlayerInventoryHUD),"OnDestroy")]
        private static void Destroyed(PlayerInventoryHUD __instance){BackpackHud.Destroyed(__instance);}
    }
}
