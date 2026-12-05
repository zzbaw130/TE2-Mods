using System;
using System.Collections.Generic;
using System.Reflection.Emit;
using HarmonyLib;

namespace TE2_Qol
{
    internal static class InventoryDiscardPatches
    {
        [HarmonyPostfix,HarmonyPatch(typeof(PlayerInventoryHUD),"get_CurrentSelectedObjectIndex")]
        private static void Selected(PlayerInventoryHUD __instance,ref int __result)
        {__result=BackpackHud.AbsoluteIndex(__instance,__result);}
        [HarmonyPrefix,HarmonyPatch(typeof(PlayerInventoryHUD),"HasItemInCurrentSlot")]
        private static bool HasItem(PlayerInventoryHUD __instance,ref bool __result)
        {
            if(Plugin.BackpackCapacity()==CapacityPolicy.Columns)return true;
            var player=__instance.CurrentGamePlayer;int index=__instance.CurrentSelectedObjectIndex;
            __result=player!=null&&(index==InventoryDiscardPolicy.Hand?player.GetEquippedItem()!=null
                :index>=0&&player.m_ItemContainer!=null&&player.m_ItemContainer.GetItem(index)!=null);
            return false;
        }
        [HarmonyPrefix,HarmonyPatch(typeof(PlayerInventoryHUD),"OnItemClicked")]
        private static bool HudClick(PlayerInventoryHUD __instance,ref int index)
        {if(HudItemActions.ConsumesMouse(__instance.CurrentGamePlayer))return false;index=BackpackHud.AbsoluteIndex(__instance,index);return index!=InventoryDiscardPolicy.Invalid;}
    }
}
