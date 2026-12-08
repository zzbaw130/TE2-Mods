using HarmonyLib;
using UnityEngine;
using UnityEngine.UI;

namespace TE2_Qol
{
    // HUD browsing computes its own destination. Native direction links would
    // create a second selection path for the same visible slots.
    internal static class HudSlotNavigation
    {
        internal static void Clear(PlayerInventoryHUD hud)
        {
            var root=Traverse.Create(hud).Field("m_ExpandParent").GetValue<GameObject>();
            if(root==null)return;
            NativeInventoryState.Capture(hud,root.transform);
            foreach(var slot in root.GetComponentsInChildren<InventoryItem>(true))Clear(hud,slot);
            Clear(hud,Traverse.Create(hud).Field("m_CurrentEquippedItem").GetValue<InventoryItem>());
        }
        private static void Clear(PlayerInventoryHUD hud,InventoryItem slot)
        {
            var button=slot!=null?slot.InteractableElement:null;if(button==null)return;
            NativeInventoryState.CaptureNavigation(hud,button);
            // None also changes native pointer handling; Automatic can find
            // neighbours again. Keep normal pointer/focus events, with no links.
            button.navigation=new Navigation{mode=Navigation.Mode.Explicit};
        }
    }
}
