using System;
using HarmonyLib;
using UnityEngine;
using UnityEngine.EventSystems;
namespace TE2_Qol
{
    internal static class DeskClickPatches
    {
        [HarmonyPrefix,HarmonyPatch(typeof(T17Button),"OnPointerClick")]
        private static bool PointerClick(T17Button __instance,PointerEventData eventData)
        {
            if(eventData==null||eventData.button!=PointerEventData.InputButton.Left||!Plugin.MultiTabLeftClick.Value)return true;
            var slot=__instance.GetComponentInParent<InventoryItem>();if(slot==null)return true;
            var root=slot.GetComponentInParent<InGameRootMenu>();
            if(root==null||root.m_CurrentInGameMenuType!=InGameRootMenu.InGameMenuTypeToOpen.Desk)return true;
            var desk=root.GetCurrentOpenMenu() as DeskMenu;
            if(desk==null||!DeskClickRoute.Enabled(DeskLayout.Split(desk),Plugin.MultiTabLeftClick.Value,true))return true;
            if(!__instance.IsActive()||!__instance.IsInteractable()||!__instance.m_bCanInteractWithMouse
                ||!T17RewiredStandaloneInputModule.ShouldSelectableAcceptPointer(__instance))return true;
            var pack=slot.GetComponentInParent<PlayerInventoryMenu>();
            bool fromBackpack=pack!=null;
            if(!fromBackpack&&slot.GetComponentInParent<DeskMenu>()!=desk)return true;
            var item=slot.GetLinkedItem();if(item==null)return true;
            try
            {
                var info=DeskLayout.Information(desk);var player=info.m_Player;var container=info.m_MenuRepresentativeContainer;
                if(player==null||container==null||player.m_NetView==null||item.m_NetView==null)return true;
                if(item.IsInUse())return false;
                if(item.IsQuestItem()&&QuestManager.GetInstance()!=null
                    &&!QuestManager.GetInstance().DoesPlayerOwnQuestItem(item.m_NetView.viewID,player.m_NetView.viewID))
                {
                    SpeechManager.GetInstance().SaySomething(player,"Text.Dialog.NotOurQuestItem",SpeechTone.Negative,-1f,0,-1,false,false);
                    return false;
                }
                var route=DeskClickRoute.Calculate(fromBackpack,DeskTabs.HiddenSelected(desk));
                if(fromBackpack&&item==player.GetEquippedItem())
                {
                    player.m_NetView.RPC("RPC_MASTER_PutEquipedItemIntoContainer",NetTargets.MasterClient,
                        new object[]{player.m_NetView.viewID,container.GetObjectNetID(),route.IntoHidden});
                }
                else
                {
                    var source=fromBackpack?player.m_ItemContainer:container;
                    var destination=fromBackpack?container:player.m_ItemContainer;
                    if(source==null||destination==null)return true;
                    player.m_bPendingRequest=true;
                    player.m_NetView.RPC("RPC_MASTER_SelectInventoryItem",NetTargets.MasterClient,
                        new object[]{source.GetObjectNetID(),destination.GetObjectNetID(),item.m_NetView.viewID,route.FromHidden,route.IntoHidden});
                }
                if(desk.CachedEventSystem!=null&&desk.CachedEventSystem.currentSelectedGameObject==__instance.gameObject)
                    desk.CachedEventSystem.SetSelectedGameObject(null,eventData);
                return false;
            }
            catch(Exception e){Plugin.Log.LogError("[desk click] "+e);return false;}
        }
    }
}
