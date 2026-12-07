using TE2_ModMenu;
using System;
using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;
using UnityEngine.EventSystems;

namespace TE2_Qol
{
    internal sealed class InventoryDiscardInput:MonoBehaviour
    {
        private static readonly Dictionary<PlayerInventoryMenu,InventoryDiscardInput> States=new Dictionary<PlayerInventoryMenu,InventoryDiscardInput>();
        private static readonly System.Reflection.FieldInfo NativeHeldTime=AccessTools.Field(typeof(Player),"m_TimeDropButtonHeld");
        private static readonly System.Reflection.FieldInfo NativeProcessed=AccessTools.Field(typeof(Player),"m_bDropitemProcessed");
        private readonly BackpackGesture _gesture=new BackpackGesture();
        private readonly List<RaycastResult> _hits=new List<RaycastResult>();
        private PlayerInventoryMenu _menu;
        private Player _player;
        private InventoryItem _slot;
        private Item _item;
        private PointerEventData _pointer;
        private T17EventSystem _events;
        private bool _suppress,_shortRelease,_hideOnShortRelease,_progressShown,_focused=true;

        internal static void BeforeUpdate(PlayerInventoryMenu menu)
        {
            if(menu!=null&&InputApi.IsArea(menu.CurrentGamePlayer,InputArea.ItemTooltip))return;
            InventoryDiscardInput state;
            if(!States.TryGetValue(menu,out state)||state==null)
            {
                if(!DropDown(menu))return;
                state=menu.gameObject.AddComponent<InventoryDiscardInput>();state._menu=menu;States[menu]=state;
            }
            try{state.Advance();}
            catch(Exception e){state.OnDisable();Plugin.Log.LogError("[discard input] "+e);}
        }
        internal static bool HiddenButtonDown(Rewired.Player input,string action,PlayerInventoryMenu menu)
        {
            if(InputApi.IsArea(input,InputArea.ItemTooltip))return false;
            InventoryDiscardInput state;
            if(action=="UI_PutIntoHidden"&&StorageUiAccess.BlockBackpackSecondary(menu))return false;
            if(action=="UI_PutIntoHidden"&&States.TryGetValue(menu,out state)&&state!=null&&state._suppress)
            {
                if(InputApi.ButtonDown(input,action,InputArea.InventoryPanel))state._hideOnShortRelease=true;
                return state._shortRelease&&state._hideOnShortRelease&&!InventorySlotNavigation.EmptySelection(menu,input);
            }
            return InputApi.ButtonDown(input,action,InputArea.InventoryPanel)&&(action!="UI_PutIntoHidden"||!InventorySlotNavigation.EmptySelection(menu,input));
        }
        internal static void CancelHudHold(Player player)
        {
            if(player==null)return;
            bool held=player.m_Gamer!=null&&player.m_Gamer.m_RewiredPlayer!=null&&(InputApi.Read(player.m_Gamer.m_RewiredPlayer,Plugin.Id,"UseBackpackConsumable").Held||player.m_Gamer.m_RewiredPlayer.GetButton("UI_Drop"));
            NativeHeldTime.SetValue(player,0f);NativeProcessed.SetValue(player,held);
            var ui=player.GetMyTrackedUIElements();if(ui!=null)ui.HidePressAndHold();
        }
        private static bool DropDown(PlayerInventoryMenu menu){return !StorageUiAccess.BlockBackpackSecondary(menu)&&menu.CurrentGamer!=null&&menu.CurrentGamer.m_RewiredPlayer!=null&&menu.CurrentGamer.m_RewiredPlayer.GetButtonDown("UI_Drop");}
        private bool CanUse(Player player)
        {
            return _focused&&_menu!=null&&_menu.gameObject.activeInHierarchy
                &&player!=null&&player.m_Gamer!=null&&player.m_Gamer.IsLocal()
                &&!player.m_Gamer.m_bIsInPlayerSelectMenu&&player.m_Gamer.m_eCharacterSelectionStage==Gamer.CharacterSelectionStage.EnabledInGame
                &&player.m_Gamer.m_RewiredPlayer!=null&&player.m_Gamer.m_RewiredPlayer.controllers!=null&&player.m_Gamer.m_RewiredPlayer.controllers.Mouse!=null
                &&!player.IsBrowsingPauseMenu&&!player.IsBrowsingMainMap&&!player.GetIsKnockedOut()
                // NPC trading marks the player busy to stop movement, but the owned
                // inventory remains interactive. Keep incapacitation checks separate.
                &&!player.m_bIsBound&&!player.m_bPendingRequest
                &&!T17DialogBoxManager.HasDialogsForGamer(player.m_Gamer);
        }
        private bool Resolve(Player player,out InventoryItem slot,out Item item)
        {
            slot=null;item=null;
            var events=_menu.CachedEventSystem;if(events==null)return false;
            if(_pointer==null||_events!=events){_events=events;_pointer=new PointerEventData(events);}
            _pointer.position=player.m_Gamer.m_RewiredPlayer.controllers.Mouse.screenPosition;
            _hits.Clear();events.RaycastAll(_pointer,_hits);
            if(_hits.Count==0||_hits[0].gameObject==null)return false;
            if(PointerTools.Tooltip(_hits[0].gameObject))return false;
            slot=_hits[0].gameObject.GetComponentInParent<InventoryItem>();
            if(slot==null||slot.GetComponentInParent<PlayerInventoryMenu>()!=_menu)return false;
            var button=slot.InteractableElement;
            if(button==null||!button.IsActive()||!button.IsInteractable()||!button.m_bCanInteractWithMouse
                ||!T17RewiredStandaloneInputModule.ShouldSelectableAcceptPointer(button))return false;
            var rect=slot.transform as RectTransform;
            if(rect==null||!RectTransformUtility.RectangleContainsScreenPoint(rect,_pointer.position,PointerTools.CameraFor(rect)))return false;
            item=slot.GetLinkedItem();
            return item!=null&&!item.IsInUse()&&item.m_NetView!=null
                &&(player.GetEquippedItem()==item||(player.m_ItemContainer!=null&&player.m_ItemContainer.HasSpecificItem(item.m_NetView.viewID)));
        }
        private void Advance()
        {
            _suppress=_gesture.Pressed;_shortRelease=false;
            bool dropDown=DropDown(_menu);
            if(!_gesture.Pressed&&!dropDown)return;
            var player=_menu.CurrentGamePlayer;InventoryItem slot=null;Item item=null;
            bool valid=CanUse(player)&&Resolve(player,out slot,out item);
            if(!_gesture.Pressed){
                if(!valid)return;
                _player=player;_slot=slot;_item=item;_gesture.Begin(dropDown,false);_suppress=true;_hideOnShortRelease=false;
                CancelHudHold(player);if(_gesture.ShowProgress)ShowProgress();return;
            }
            bool same=valid&&player==_player&&slot==_slot&&item==_item;
            var input=_menu.CurrentGamer.m_RewiredPlayer;bool allowDrop=!StorageUiAccess.BlockBackpackSecondary(_menu);
            var result=_gesture.Step(dropDown,allowDrop&&InputApi.Button(input,"UI_Drop",InputArea.InventoryPanel),allowDrop&&InputApi.ButtonUp(input,"UI_Drop",InputArea.InventoryPanel),false,false,false,
                same,Time.unscaledDeltaTime,_player!=null?_player.m_DropItemHoldTime:0.5f);
            _shortRelease=result.ShortRelease;
            if(result.Drop){
                StopProgress();
                if(_player.GetEquippedItem()==_item)_player.DropEquipedItem(_player.transform.position);
                else _player.DropInventoryItem(_item);
                _menu.RefreshAllSlotsWithCurrentContainer();
            }
            if(_gesture.ShowProgress)ShowProgress();else StopProgress();
            if(!_gesture.Pressed){_slot=null;_item=null;_player=null;}
        }
        private void ShowProgress()
        {
            var ui=_player!=null?_player.GetMyTrackedUIElements():null;
            if(ui!=null){ui.SetPressAndHoldPercentage(Mathf.Clamp01(_gesture.Elapsed/Mathf.Max(0.001f,_player.m_DropItemHoldTime)),_player.transform.position);_progressShown=true;}
        }
        private void StopProgress()
        {
            if(!_progressShown)return;_progressShown=false;
            var ui=_player!=null?_player.GetMyTrackedUIElements():null;if(ui!=null)ui.HidePressAndHold();
        }
        private void OnDisable()
        {
            StopProgress();_gesture.Reset();_suppress=false;_shortRelease=false;_hideOnShortRelease=false;_slot=null;_item=null;_player=null;
        }
        private void OnDestroy()
        {OnDisable();if(!object.ReferenceEquals(_menu,null))States.Remove(_menu);}
        private void OnApplicationFocus(bool focused)
        {_focused=focused;if(!focused)OnDisable();}
    }
}
