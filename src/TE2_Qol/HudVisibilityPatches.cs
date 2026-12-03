using System.Collections.Generic;
using System.Reflection.Emit;
using HarmonyLib;
namespace TE2_Qol
{
    internal static class HudVisibilityPatches
    {
        private sealed class State{internal bool Always,Expanded,Active;}
        private static readonly Dictionary<PlayerInventoryHUD,State> States=new Dictionary<PlayerInventoryHUD,State>();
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
            if(!States.ContainsKey(hud))
            {var original=(UnityEngine.GameObject)Parent.GetValue(hud);States[hud]=new State{Always=(bool)Always.GetValue(hud),Expanded=(bool)Expanded.GetValue(hud),Active=original!=null&&original.activeSelf};}
            if(!(bool)Always.GetValue(hud))Always.SetValue(hud,true);
            var root=(UnityEngine.GameObject)Parent.GetValue(hud);
            if(root!=null&&!root.activeSelf)root.SetActive(true);
            if(!(bool)Expanded.GetValue(hud))Expanded.SetValue(hud,true);
        }
        internal static void Restore()
        {
            foreach(var pair in States)
            {
                if(pair.Key==null)continue;
                Always.SetValue(pair.Key,pair.Value.Always);Expanded.SetValue(pair.Key,pair.Value.Expanded);
                var root=(UnityEngine.GameObject)Parent.GetValue(pair.Key);if(root!=null)root.SetActive(pair.Value.Active);
            }
            States.Clear();
        }
        [HarmonyPostfix,HarmonyPatch(typeof(PlayerInventoryHUD),"OnDestroy")]
        private static void Destroyed(PlayerInventoryHUD __instance){BackpackHud.Destroyed(__instance);}
    }
}
