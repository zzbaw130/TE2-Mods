using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using Rewired.Integration.UnityUI;
using TE2_ModMenu;
using UnityEngine;

namespace TE2_Qol
{
    // Controller browsing is deliberately separate from native HUD.Update:
    // selection and a two-second timeout must never imply equipment confirmation.
    internal sealed class HudControllerBrowser:MonoBehaviour
    {
        private static readonly FieldInfo Hud=AccessTools.Field(typeof(Player),"m_PlayerInventoryHUD"),Items=AccessTools.Field(typeof(PlayerInventoryHUD),"m_ExpandItemList"),
            Interacted=AccessTools.Field(typeof(PlayerInventoryHUD),"m_bHasPlayerInteractedWithExpand"),Index=AccessTools.Field(typeof(PlayerInventoryHUD),"m_CurrentSelectedObjectIndex"),
            Elapsed=AccessTools.Field(typeof(PlayerInventoryHUD),"m_ElapsedHideTime"),Used=AccessTools.Field(typeof(PlayerInventoryHUD),"m_bUsedButtonsToClose"),
            Targetting=AccessTools.Field(typeof(Player),"m_bCharacterTargettingEnabled");
        private static readonly Dictionary<Player,HudControllerBrowser> States=new Dictionary<Player,HudControllerBrowser>();
        private readonly HudStickRepeat _stick=new HudStickRepeat(),_cycle=new HudStickRepeat();
        private readonly HudCancelGesture _cancel=new HudCancelGesture();
        private PlayerInventoryHUD _hud;private Player _player;private InventoryItem[] _items;private InventoryItem _hand;
        private static readonly FieldInfo Hand=AccessTools.Field(typeof(PlayerInventoryHUD),"m_CurrentEquippedItem");
        private int _index=-1,_frame=-1,_consumed=-1;private bool _active,_returnGesture,_progress,_releaseCancel,_releaseSubmit;
        private Item _cancelItem;
        internal static void Advance(Player player)
        {
            if(TooltipControllerBrowser.Blocks(player))return;
            if(player==null||player.m_Gamer==null||!player.m_Gamer.IsLocal())return;
            var hud=Hud.GetValue(player) as PlayerInventoryHUD;if(hud==null||!hud.HasPerformedFirstTimeInitialise())return;
            var view=hud.GetComponent<HudControllerBrowser>();if(view==null)view=hud.gameObject.AddComponent<HudControllerBrowser>();
            if(view._player!=player){if(view._player!=null)States.Remove(view._player);view.Exit();view._player=player;view._hud=hud;States[player]=view;}
            if(view._frame==Time.frameCount)return;view._frame=Time.frameCount;
            try{view.Tick();}catch(Exception e){view.Exit();Plugin.Log.LogError("[HUD controller] "+e);}
        }
        internal static bool Browsing(Player player)
        {HudControllerBrowser view;return player!=null&&States.TryGetValue(player,out view)&&view!=null&&view._active&&view.Available();}
        internal static bool BlocksWorld(Player player)
        {if(TooltipControllerBrowser.Blocks(player))return true;HudControllerBrowser view;return player!=null&&States.TryGetValue(player,out view)&&view!=null&&(view._consumed==Time.frameCount||view.Available()&&(view._active||view._releaseCancel||view._releaseSubmit));}
        internal static bool BlocksNavigation(Player player)
        {
            if(TooltipControllerBrowser.Blocks(player))return true;
            HudControllerBrowser view;if(player==null||!States.TryGetValue(player,out view)||view==null||!view.Available())return false;
            var selected=InputApi.GetUiTarget(player.m_Gamer.m_RewiredPlayer);
            return view._active||selected!=null&&selected.GetComponentInParent<PlayerInventoryHUD>()==view._hud;
        }
        internal static bool Cancelling(Player player)
        {HudControllerBrowser view;return player!=null&&States.TryGetValue(player,out view)&&view!=null&&view._cancel.Held;}
        private bool Available()
        {
            return Plugin.Focused&&_hud!=null&&_hud.gameObject.activeInHierarchy&&_player!=null&&_player.m_Gamer!=null
                &&_player.m_Gamer.m_eCharacterSelectionStage==Gamer.CharacterSelectionStage.EnabledInGame&&!_player.m_Gamer.m_bIsInPlayerSelectMenu
                &&InputApi.IsController(_player.m_Gamer.m_RewiredPlayer)&&InputApi.IsContext(_player.m_Gamer.m_RewiredPlayer,InputPage.Game)
                &&!_player.IsBrowsingMainMap&&!_player.IsBrowsingPauseMenu&&!_player.GetIsImmobilised()&&!_player.IsInteracting()&&!_player.m_bPendingRequest
                &&InGameMenuFlow.Instance!=null&&!InGameMenuFlow.Instance.AnyMenusOpen(_player.m_PlayerCameraManagerBindingID)
                &&!T17DialogBoxManager.HasDialogsForGamer(_player.m_Gamer);
        }
        private bool Valid(int index)
        {return InventorySlotNavigation.CanFocus(Slot(index));}
        private InventoryItem Slot(int index){return index==HudBrowseMath.Hand?_hand:_items!=null&&index>=0&&index<_items.Length?_items[index]:null;}
        private void Tick()
        {
            var ownerInput=_player.m_Gamer.m_RewiredPlayer;
            if(ownerInput==null){Exit();return;}
            if(_releaseCancel&&!ownerInput.GetButton("UI_Cancel")&&!ownerInput.GetButtonUp("UI_Cancel")&&!ownerInput.GetButton("UI_Drop")&&!ownerInput.GetButtonUp("UI_Drop"))_releaseCancel=false;
            if(_releaseSubmit&&!ownerInput.GetButton("UI_Submit")&&!ownerInput.GetButtonUp("UI_Submit"))_releaseSubmit=false;
            if(!Available()){
                Exit();bool wait=_player==null||_player.m_Gamer==null||!Plugin.Focused||!InputApi.IsContext(_player.m_Gamer.m_RewiredPlayer,InputPage.Game)
                    ||T17DialogBoxManager.HasDialogsForGamer(_player.m_Gamer)||InGameMenuFlow.Instance!=null&&InGameMenuFlow.Instance.AnyMenusOpen(_player.m_PlayerCameraManagerBindingID);
                _stick.Reset(wait);_cycle.Reset(wait);return;
            }
            if(!_active&&(_releaseSubmit||_releaseCancel))return;
            var input=_player.m_Gamer.m_RewiredPlayer;_items=Items.GetValue(_hud) as InventoryItem[];_hand=Hand.GetValue(_hud) as InventoryItem;if(_items==null){Exit();return;}
            bool locked=(bool)Targetting.GetValue(_player)||input.GetButtonDown("CombatTargetting");BrowseDirection direction;
            if(locked){_stick.Reset(true);direction=BrowseDirection.None;}
            else{var stick=InputApi.ReadRightStick(input);direction=_stick.Step(stick.x,stick.y,Time.unscaledTime);}
            bool left=input.GetButton("HUD_CycleLeft"),right=input.GetButton("HUD_CycleRight");
            var cycle=_cycle.Step(left==right?0:left?-1:1,0,Time.unscaledTime);
            int columns=HudDisplayPolicy.Columns(_items.Length);
            if(direction!=BrowseDirection.None){int next=HudBrowseMath.WithHand(_items.Length,columns,_active?_index:HudBrowseMath.Outside,direction,false,Valid(HudBrowseMath.Hand),Valid);Select(next);}
            else if(cycle!=BrowseDirection.None){int next=_active?HudBrowseMath.Cycle(_items.Length,_index,cycle==BrowseDirection.Left,Valid):HudBrowseMath.Entry(_items.Length,columns,cycle,Valid);Select(next);}
            if(!_active){var selected=InputApi.GetUiTarget(input);if(selected!=null&&selected.GetComponentInParent<PlayerInventoryHUD>()==_hud)InputApi.FocusUi(input,null);return;}
            if(!Valid(_index)){int next=HudBrowseMath.WithHand(_items.Length,columns,HudBrowseMath.Outside,BrowseDirection.Right,false,Valid(HudBrowseMath.Hand),Valid);if(!Valid(next)){Exit();return;}Select(next);}
            Interacted.SetValue(_hud,true);Elapsed.SetValue(_hud,_hud.m_AutoHideTime);
            if(input.GetButtonDown("UI_Submit")){
                _consumed=Time.frameCount;
                var item=Slot(_index).GetLinkedItem();
                bool hand=_index==HudBrowseMath.Hand;
                if(hand)
                {
                    if(!HeldItemStow.TryStow(_player,item))return;
                }
                else if(!HudItemUse.Owned(_player,item))return;
                _releaseSubmit=true;
                if(!hand)Traverse.Create(_hud).Method("OnItemClicked",_index,true).GetValue();
                Exit();return;
            }
            if(_releaseCancel)return;
            bool cancelDown=input.GetButtonDown("UI_Cancel"),dropDown=input.GetButtonDown("UI_Drop")&&HudItemUse.Owned(_player,Slot(_index).GetLinkedItem());
            bool began=!_cancel.Pressed&&(cancelDown||dropDown);
            if(began){_returnGesture=cancelDown;_cancelItem=Slot(_index).GetLinkedItem();}
            string action=_returnGesture?"UI_Cancel":"UI_Drop";
            var result=_cancel.Step(began,input.GetButton(action),input.GetButtonUp(action),Time.unscaledDeltaTime,_player.m_DropItemHoldTime);
            if(_cancel.Held&&_cancelItem!=null&&_cancelItem==Slot(_index).GetLinkedItem()){
                var ui=_player.GetMyTrackedUIElements();if(ui!=null){ui.SetPressAndHoldPercentage(Mathf.Clamp01(_cancel.Elapsed/Mathf.Max(.001f,_player.m_DropItemHoldTime)),_player.transform.position);_progress=true;}
            }else HideProgress();
            if(result==BrowseCancel.Exit&&_returnGesture){_consumed=Time.frameCount;Exit();}
            else if(result==BrowseCancel.Drop){
                _consumed=Time.frameCount;var item=Slot(_index).GetLinkedItem();
                if(item!=null&&item==_cancelItem&&HudItemUse.Owned(_player,item)&&_player.CheckInputEnabled(Player.PlayerInputs.DropItemHUD)){
                    if(_player.GetEquippedItem()==item)_player.DropEquipedItem(_player.transform.position);else _player.DropInventoryItem(item);
                }
                Exit();
            }
        }
        private void Select(int index)
        {
            if(!Valid(index))return;bool entering=!_active;_active=true;_index=index;
            if(entering||!_hud.IsExpandedHudVisible())_hud.ShowInventory(false);Interacted.SetValue(_hud,true);Index.SetValue(_hud,index);
            InputApi.FocusUi(_player.m_Gamer.m_RewiredPlayer,Slot(index).gameObject);
        }
        private void HideProgress()
        {if(!_progress)return;_progress=false;var ui=_player!=null?_player.GetMyTrackedUIElements():null;if(ui!=null)ui.HidePressAndHold();}
        private void Exit()
        {
            _stick.Reset(true);_cycle.Reset(true);
            HideProgress();_releaseCancel|=_cancel.Pressed;_cancel.Reset();_cancelItem=null;
            if(!_active)return;_active=false;_index=-1;
            if(_hud!=null){Interacted.SetValue(_hud,false);Index.SetValue(_hud,-1);Elapsed.SetValue(_hud,_hud.m_AutoHideTime);Used.SetValue(_hud,false);}
            if(_player!=null&&_player.m_Gamer!=null){var events=_hud!=null?_hud.CachedEventSystem:null;var selected=events!=null?events.currentSelectedGameObject:null;
                if(selected==null||selected.GetComponentInParent<PlayerInventoryHUD>()==_hud)InputApi.FocusUi(_player.m_Gamer.m_RewiredPlayer,null);}
        }
        internal static Player Owner(RewiredStandaloneInputModule module)
        {if(module==null)return null;var events=module.GetComponent<T17EventSystem>();return events!=null&&events.AssignedGamer!=null?events.AssignedGamer.m_PlayerObject:null;}
        private void OnDisable(){Exit();_stick.Reset(true);_cycle.Reset(true);}
        private void OnDestroy(){Exit();if(!object.ReferenceEquals(_player,null))States.Remove(_player);}
    }
    internal static class HudControllerPatches
    {
        [HarmonyPrefix,HarmonyPatch(typeof(PlayerInventoryHUD),"Update")]
        private static bool Update(PlayerInventoryHUD __instance)
        {if(__instance==null)return true;var player=__instance.CurrentGamePlayer;HudControllerBrowser.Advance(player);HudItemActions.Advance(player);return !HudItemActions.ConsumesMouse(player)&&(player==null||player.m_Gamer==null||!InputApi.IsController(player.m_Gamer.m_RewiredPlayer));}
        [HarmonyPrefix,HarmonyPatch(typeof(T17RewiredStandaloneInputModule),"Process")]
        private static void Prepare(T17RewiredStandaloneInputModule __instance)
        {var player=HudControllerBrowser.Owner(__instance);TooltipControllerBrowser.Advance(player);StorageNavigation.Advance(player);HudControllerBrowser.Advance(player);HudItemActions.Advance(player);}
        [HarmonyPrefix,HarmonyPatch(typeof(RewiredStandaloneInputModule),"GetRawMoveVector")]
        private static bool Move(RewiredStandaloneInputModule __instance,ref Vector2 __result)
        {if(!HudControllerBrowser.BlocksNavigation(HudControllerBrowser.Owner(__instance)))return true;__result=Vector2.zero;return false;}
        [HarmonyPrefix,HarmonyPatch(typeof(RewiredStandaloneInputModule),"SendSubmitEventToSelectedObject")]
        private static bool Buttons(RewiredStandaloneInputModule __instance,ref bool __result)
        {if(!HudControllerBrowser.BlocksWorld(HudControllerBrowser.Owner(__instance)))return true;__result=false;return false;}
    }
}
