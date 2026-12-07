using System;
using HarmonyLib;
using UnityEngine;
using UnityEngine.EventSystems;
namespace TE2_Qol
{
    internal static class DeskLeftClick
    {
        public static bool PointerClick(T17Button __instance,PointerEventData eventData,bool enabled)
        {
            if(eventData==null||eventData.button!=PointerEventData.InputButton.Left||!enabled)return true;
            if(__instance==null||!__instance.m_bCanInteractWithMouse)return true;
            return Activate(__instance,enabled,eventData);
        }
        internal static bool Activate(T17Button __instance,bool enabled,PointerEventData eventData)
        {
            if(!enabled||__instance==null||!__instance.IsActive()||!__instance.IsInteractable())return true;
            var slot=__instance.GetComponentInParent<InventoryItem>();if(slot==null)return true;
            var root=slot.GetComponentInParent<InGameRootMenu>();
            if(root==null||root.m_CurrentInGameMenuType!=InGameRootMenu.InGameMenuTypeToOpen.Desk)return true;
            var desk=root.GetCurrentOpenMenu() as DeskMenu;
            if(desk==null||!DeskClickRoute.Enabled(DeskLayout.CanViewHidden(desk),enabled,true))return true;
            var pack=slot.GetComponentInParent<PlayerInventoryMenu>();
            bool fromBackpack=pack!=null;
            if(!fromBackpack&&slot.GetComponentInParent<DeskMenu>()!=desk)return true;
            var item=slot.GetLinkedItem();if(item==null||item.m_ItemData==null)return true;
            try
            {
                var info=Traverse.Create(desk).Field("m_GameMenuInformation").GetValue<GameMenuBehaviour.GameMenuInformation>();var player=info.m_Player;var container=info.m_MenuRepresentativeContainer;
                if(player==null||container==null||player.m_NetView==null||item.m_NetView==null)return true;
                if(player.m_bPendingRequest||item.IsInUse())return false;
                if(fromBackpack&&!HudItemUse.Owned(player,item))return false;
                if(item.IsQuestItem()&&QuestManager.GetInstance()!=null
                    &&!QuestManager.GetInstance().DoesPlayerOwnQuestItem(item.m_NetView.viewID,player.m_NetView.viewID))
                {
                    SpeechManager.GetInstance().SaySomething(player,"Text.Dialog.NotOurQuestItem",SpeechTone.Negative,-1f,0,-1,false,false);
                    return false;
                }
                // The combined page may contain both compartments. Use actual
                // membership, never the selected tab, to identify the source.
                bool fromHidden=!fromBackpack&&container.GetHiddenItemByViewID(item.m_NetView.viewID)!=null;
                if(!fromBackpack&&!fromHidden&&!container.HasSpecificItem(item.m_NetView.viewID))return false;
                var route=DeskClickRoute.Calculate(fromBackpack,fromHidden,item.m_ItemData.IsContraband(),
                    container.IsVisibleFull(),container.IsHiddenFull());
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
                if(eventData!=null&&desk.CachedEventSystem!=null&&desk.CachedEventSystem.currentSelectedGameObject==__instance.gameObject)
                    desk.CachedEventSystem.SetSelectedGameObject(null,eventData);
                return false;
            }
            catch(Exception e){Plugin.Log.LogError("[desk click] "+e);return false;}
        }
    }
    internal static class StorageSubmitPatches
    {
        [HarmonyPrefix,HarmonyPatch(typeof(T17Button),"OnSubmit")]
        private static bool Submit(T17Button __instance)
        {
            if(InventorySlotNavigation.IsEmptyButton(__instance))return false;
            if(__instance==null||!Plugin.Focused||!T17RewiredStandaloneInputModule.ShouldSelectableAcceptSubmit(__instance))return true;
            if(InventoryPaging.HandleHandSubmit(__instance))return false;
            StorageTransferFocus.Arm(__instance);
            return DeskLeftClick.Activate(__instance,Plugin.SmartStorage.Value,null);
        }
    }
}
