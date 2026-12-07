using System.Collections.Generic;
using HarmonyLib;
using TE2_ModMenu;
using UnityEngine;

namespace TE2_Qol
{
    internal static class InventorySlotNavigation
    {
        private static readonly HashSet<InventoryItem> EnabledEmptySlots=new HashSet<InventoryItem>();

        internal static bool CanFocus(InventoryItem slot)
        {
            var button=slot!=null?slot.InteractableElement:null;
            return button!=null&&slot.gameObject.activeInHierarchy&&button.IsActive()&&button.IsInteractable();
        }

        private static bool IsInventorySlot(InventoryItem slot)
        {
            for(var parent=slot.transform;parent!=null;parent=parent.parent)
            {
                if(parent.GetComponent<BaseTooltip>()!=null)return false;
                var page=parent.GetComponent<BaseMenuBehaviour>();
                if(page is PlayerInventoryMenu||page is PlayerInventoryHUD)return true;
                if(page is GameMenuBehaviour)return page is DeskMenu||page is LootingMenu||page is ShopMenu;
            }
            return false;
        }

        private static bool IsEmpty(InventoryItem slot)
        {return slot.GetLinkedItem()==null&&slot.LinkedItemDataID<0;}

        internal static bool IsEmptyButton(T17Button button)
        {
            var slot=button!=null?button.GetComponentInParent<InventoryItem>():null;
            return slot!=null&&slot.InteractableElement==button&&IsEmpty(slot)&&IsInventorySlot(slot);
        }

        internal static bool EmptySelection(PlayerInventoryMenu menu,Rewired.Player input)
        {
            var events=menu.CachedEventSystem;
            if(events==null)return false;
            var target=InputApi.IsController(input)?events.currentSelectedGameObject:events.GetCurrentPointerOverGameobject();
            var slot=target!=null?target.GetComponentInParent<InventoryItem>():null;
            return slot!=null&&IsEmpty(slot)&&slot.GetComponentInParent<PlayerInventoryMenu>()==menu;
        }

        [HarmonyPrefix,HarmonyPatch(typeof(InventoryItem),"SetItemContentImage")]
        private static void KeepEmptyFocus(InventoryItem __instance,Sprite image,bool autoClearIfNull,ref bool autoDisableIfNull)
        {
            var button=__instance.InteractableElement;
            if(button==null)return;
            if(image!=null){EnabledEmptySlots.Remove(__instance);return;}
            if(!autoClearIfNull||(!autoDisableIfNull&&button.interactable))return;
            if(!EnabledEmptySlots.Contains(__instance)&&!IsInventorySlot(__instance))return;
            // Avoid disabling the selected button while native code clears its item.
            // Disabling it even briefly can discard the controller's focus.
            EnabledEmptySlots.Add(__instance);
            autoDisableIfNull=false;
            button.interactable=true;
        }

        [HarmonyPrefix,HarmonyPatch(typeof(T17Button),"OnPointerDown")]
        private static bool PointerDown(T17Button __instance){return !IsEmptyButton(__instance);}

        [HarmonyPrefix,HarmonyPatch(typeof(T17Button),"OnPointerClick")]
        private static bool Click(T17Button __instance){return !IsEmptyButton(__instance);}

        [HarmonyPrefix,HarmonyPatch(typeof(InventoryItem),"DisplayToolTip")]
        private static bool Tooltip(InventoryItem __instance){return !IsEmpty(__instance)||!IsInventorySlot(__instance);}

        [HarmonyPrefix,HarmonyPatch(typeof(InventoryItem),"OnDestroy")]
        private static void Destroyed(InventoryItem __instance)
        {EnabledEmptySlots.Remove(__instance);}

        internal static void Restore()
        {
            foreach(var slot in EnabledEmptySlots)
                if(slot!=null&&IsEmpty(slot)&&slot.InteractableElement!=null)slot.InteractableElement.interactable=false;
            EnabledEmptySlots.Clear();
        }
    }
}
