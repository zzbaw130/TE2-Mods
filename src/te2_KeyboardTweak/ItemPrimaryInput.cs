using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using UnityEngine;
using UnityEngine.EventSystems;
namespace TE2_KeyboardTweak
{
    internal static class ItemPrimaryInput
    {
        private static readonly List<RaycastResult> Hits=new List<RaycastResult>();
        private static PointerEventData _pointer;private static T17EventSystem _events;
        internal static bool Desk(T17Button button,PointerEventData data)
        {
            return StorageLayoutBridge.Primary(button,data);
        }
        internal static void Tick()
        {
            if(!Plugin.Focused||!Rewired.ReInput.isReady)return;
            foreach(var gamer in Gamer.GetLocalGamers())
            {
                if(gamer==null||gamer.m_RewiredPlayer==null||T17DialogBoxManager.HasDialogsForGamer(gamer))continue;
                var context=BindingRuntime.Context(gamer.m_RewiredPlayer);var key=BindingStore.Synthetic(context,"ItemPrimary",KeyCode.Mouse0);
                if(key.Key==KeyCode.Mouse0&&key.Modifiers==Rewired.ModifierKeyFlags.None||!key.Down)continue;
                var manager=T17EventSystemsManager.Instance;if(manager==null)continue;var events=manager.GetEventSystemForGamer(gamer);if(events==null)continue;
                if(_pointer==null||_events!=events){_events=events;_pointer=new PointerEventData(events);}
                var mouse=gamer.m_RewiredPlayer.controllers.Mouse;if(mouse==null)continue;
                _pointer.position=mouse.screenPosition;Hits.Clear();events.RaycastAll(_pointer,Hits);if(Hits.Count==0||Hits[0].gameObject==null||PointerTools.Tooltip(Hits[0].gameObject))continue;
                var slot=Hits[0].gameObject.GetComponentInParent<InventoryItem>();if(slot==null)continue;var button=slot.InteractableElement;
                if(button==null||!button.IsActive()||!button.IsInteractable()||!button.m_bCanInteractWithMouse)continue;
                var rect=slot.transform as RectTransform;if(rect==null||!RectTransformUtility.RectangleContainsScreenPoint(rect,_pointer.position,PointerTools.CameraFor(rect)))continue;
                _pointer.button=PointerEventData.InputButton.Left;
                if(Desk(button,_pointer))button.onClick.Invoke();
            }
        }
    }
    internal static class ItemPrimaryPatches
    {
        [HarmonyPrefix,HarmonyPatch(typeof(T17Button),"OnPointerClick")]
        [HarmonyPriority(Priority.First)]
        private static bool Click(T17Button __instance,PointerEventData eventData)
        {
            if(eventData==null||__instance.GetComponentInParent<InventoryItem>()==null)return true;
            if(eventData.button!=PointerEventData.InputButton.Left)return false;
            if(!__instance.IsActive()||!__instance.IsInteractable()||!__instance.m_bCanInteractWithMouse||!T17RewiredStandaloneInputModule.ShouldSelectableAcceptPointer(__instance))return false;
            var events=__instance.GetDomain();var gamer=events!=null?events.AssignedGamer:null;
            if(gamer==null||gamer.m_RewiredPlayer==null)return true;
            var binding=BindingStore.Synthetic(BindingRuntime.Context(gamer.m_RewiredPlayer),"ItemPrimary",KeyCode.Mouse0);
            if(binding.Key!=KeyCode.Mouse0||!binding.ModifiersHeld())return false;
            return ItemPrimaryInput.Desk(__instance,eventData);
        }
    }
}
