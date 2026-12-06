using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;
namespace TE2_Qol
{
    internal static class HudVisibilityPatches
    {
        private sealed class State{internal bool Always,Expanded,Active;}
        private static readonly Dictionary<PlayerInventoryHUD,State> States=new Dictionary<PlayerInventoryHUD,State>();
        private static readonly AccessTools.FieldRef<PlayerInventoryHUD,bool> Always=
            AccessTools.FieldRefAccess<PlayerInventoryHUD,bool>("m_bIsAlwaysVisible"),
            Expanded=AccessTools.FieldRefAccess<PlayerInventoryHUD,bool>("m_bIsExpandVisible");
        private static readonly AccessTools.FieldRef<PlayerInventoryHUD,GameObject> Parent=
            AccessTools.FieldRefAccess<PlayerInventoryHUD,GameObject>("m_ExpandParent");
        [HarmonyPrefix,HarmonyPatch(typeof(PlayerInventoryHUD),"HideInventory")]
        private static bool KeepOpen(PlayerInventoryHUD __instance)
        {
            EnsureVisible(__instance);
            return false;
        }
        [HarmonyPrefix,HarmonyPatch(typeof(PlayerInventoryHUD),"Update")]
        private static void Updating(PlayerInventoryHUD __instance){EnsureVisible(__instance);}
        [HarmonyPostfix,HarmonyPatch(typeof(PlayerInventoryHUD),"PopulateWithItemContainer")]
        private static void Populated(PlayerInventoryHUD __instance){EnsureVisible(__instance);}

        private static void EnsureVisible(PlayerInventoryHUD hud)
        {
            ref bool always=ref Always(hud);
            ref bool expanded=ref Expanded(hud);
            GameObject root=Parent(hud);
            if(!States.ContainsKey(hud))
                States.Add(hud,new State{Always=always,Expanded=expanded,Active=root!=null&&root.activeSelf});
            always=true;
            if(root!=null&&!root.activeSelf)root.SetActive(true);
            expanded=true;
        }
        internal static void Restore()
        {
            foreach(var pair in States)
            {
                if(pair.Key==null)continue;
                Always(pair.Key)=pair.Value.Always;
                Expanded(pair.Key)=pair.Value.Expanded;
                var root=Parent(pair.Key);if(root!=null)root.SetActive(pair.Value.Active);
            }
            States.Clear();
        }
        [HarmonyPostfix,HarmonyPatch(typeof(PlayerInventoryHUD),"OnDestroy")]
        private static void Destroyed(PlayerInventoryHUD __instance)
        {
            States.Remove(__instance);
            NativeInventoryState.Forget(__instance);
            BackpackHud.Destroyed(__instance);
        }
    }
}
