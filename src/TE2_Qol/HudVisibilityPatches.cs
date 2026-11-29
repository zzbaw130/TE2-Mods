using System.Collections.Generic;
using System.Reflection.Emit;
using HarmonyLib;
namespace TE2_Qol
{
    internal static class HudVisibilityPatches
    {
        private static readonly Dictionary<PlayerInventoryHUD,bool> Originals=new Dictionary<PlayerInventoryHUD,bool>();
        private static readonly System.Reflection.FieldInfo Always=AccessTools.Field(typeof(PlayerInventoryHUD),"m_bIsAlwaysVisible"),
            Expanded=AccessTools.Field(typeof(PlayerInventoryHUD),"m_bIsExpandVisible"),Parent=AccessTools.Field(typeof(PlayerInventoryHUD),"m_ExpandParent");
        [HarmonyPrefix,HarmonyPatch(typeof(PlayerInventoryHUD),"HideInventory")]
        private static bool KeepOpen(PlayerInventoryHUD __instance)
        {if(!Plugin.AlwaysHud.Value)return true;EnsureVisible(__instance);return false;}
        [HarmonyPrefix,HarmonyPatch(typeof(PlayerInventoryHUD),"Update")]
        private static void Updating(PlayerInventoryHUD __instance){EnsureVisible(__instance);}
        [HarmonyPostfix,HarmonyPatch(typeof(PlayerInventoryHUD),"PopulateWithItemContainer")]
        private static void Populated(PlayerInventoryHUD __instance){EnsureVisible(__instance);}
        private static void EnsureVisible(PlayerInventoryHUD hud)
        {
            bool original;
            if(!Plugin.AlwaysHud.Value){if(Originals.TryGetValue(hud,out original)){Always.SetValue(hud,original);Originals.Remove(hud);}return;}
            if(!Originals.ContainsKey(hud))Originals.Add(hud,(bool)Always.GetValue(hud));
            if(!(bool)Always.GetValue(hud))Always.SetValue(hud,true);
            var root=(UnityEngine.GameObject)Parent.GetValue(hud);
            if(root!=null&&!root.activeSelf)root.SetActive(true);
            if(!(bool)Expanded.GetValue(hud))Expanded.SetValue(hud,true);
        }
        [HarmonyPostfix,HarmonyPatch(typeof(PlayerInventoryHUD),"OnDestroy")]
        private static void Destroyed(PlayerInventoryHUD __instance){Originals.Remove(__instance);}
    }
}
