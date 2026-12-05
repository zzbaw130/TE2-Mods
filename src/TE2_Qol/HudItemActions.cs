using TE2_ModMenu;
using System;
using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;
using UnityEngine.EventSystems;

namespace TE2_Qol
{
    internal sealed class HudItemActions:MonoBehaviour
    {
        private static readonly Dictionary<Player,HudItemActions> States=new Dictionary<Player,HudItemActions>();
        private static readonly System.Reflection.FieldInfo Hud=AccessTools.Field(typeof(Player),"m_PlayerInventoryHUD");
        private readonly BackpackGesture _gesture=new BackpackGesture();
        private readonly List<RaycastResult> _hits=new List<RaycastResult>();
        private PlayerInventoryHUD _hud;private Player _player;private InventoryItem _slot;private Item _item;
        private PointerEventData _pointer;private T17EventSystem _events;
        private int _frame=-1,_consumed=-1;private bool _focused=true,_invalidated,_progress,_releaseUse;
        internal static void Advance(Player player)
        {
            HudUseTrace.Poll(player);
            if(TooltipControllerBrowser.Blocks(player))return;
            if(player==null||player.m_Gamer==null||!player.m_Gamer.IsLocal())return;
            HudItemActions state;
            if(!States.TryGetValue(player,out state)||state==null)
            {
                if(!InputApi.Read(player.m_Gamer.m_RewiredPlayer,Plugin.Id,"UseBackpackConsumable").Down&&!player.m_Gamer.m_RewiredPlayer.GetButtonDown("UI_Drop"))return;
                var hud=(PlayerInventoryHUD)Hud.GetValue(player);if(hud==null){HudUseTrace.Write(player,"reject HUD reference is null");return;}
                state=hud.GetComponent<HudItemActions>();
                if(state==null)state=hud.gameObject.AddComponent<HudItemActions>();
                else if(!object.ReferenceEquals(state._player,player))
                {
                    state.StopProgress();state._gesture.Reset();
                    if(!object.ReferenceEquals(state._player,null))States.Remove(state._player);
                }
                state._hud=hud;state._player=player;States[player]=state;
            }
            if(state._frame==Time.frameCount)return;state._frame=Time.frameCount;
            try{state.Tick();}catch(Exception e){state._invalidated=true;state.StopProgress();Plugin.Log.LogError("[HUD use] "+e);}
        }
        internal static bool ConsumesMouse(Player player)
        {
            if(player==null)return false;
            HudItemActions state;
            return States.TryGetValue(player,out state)&&state!=null&&(state._gesture.Pressed||state._releaseUse||state._consumed==Time.frameCount);
        }
        private bool CanAct()
        {
            var p=_player;
            return _focused&&_hud!=null&&_hud.gameObject.activeInHierarchy&&p!=null&&p.m_Gamer!=null&&p.m_Gamer.IsLocal()
                &&p.m_Gamer.m_eCharacterSelectionStage==Gamer.CharacterSelectionStage.EnabledInGame&&!p.m_Gamer.m_bIsInPlayerSelectMenu
                &&p.m_Gamer.m_RewiredPlayer!=null&&(InputApi.IsController(p.m_Gamer.m_RewiredPlayer)||p.m_Gamer.m_RewiredPlayer.controllers.Mouse!=null)
                &&!p.IsBrowsingPauseMenu&&!p.IsBrowsingMainMap&&!p.GetIsImmobilised()&&!p.IsInteracting()&&!p.m_bPendingRequest
                &&InGameMenuFlow.Instance!=null&&!InGameMenuFlow.Instance.AnyMenusOpen(p.m_PlayerCameraManagerBindingID)
                &&!T17DialogBoxManager.HasDialogsForGamer(p.m_Gamer);
        }
        private bool Resolve(out InventoryItem slot,out Item item,out string reason)
        {
            reason="HUD event system missing";
            slot=null;item=null;var events=_hud.CachedEventSystem;if(events==null)return false;
            if(InputApi.IsController(_player.m_Gamer.m_RewiredPlayer)){
                var selected=InputApi.GetUiTarget(_player.m_Gamer.m_RewiredPlayer);slot=selected!=null?selected.GetComponentInParent<InventoryItem>():null;
                reason="controller selection outside this HUD";if(slot==null||slot.GetComponentInParent<PlayerInventoryHUD>()!=_hud)return false;
                item=slot.GetLinkedItem();reason="item missing, not owned, or in use";return HudItemUse.Owned(_player,item)&&!item.IsInUse();
            }
            if(_pointer==null||_events!=events){_events=events;_pointer=new PointerEventData(events);}
            _pointer.position=_player.m_Gamer.m_RewiredPlayer.controllers.Mouse.screenPosition;
            _hits.Clear();events.RaycastAll(_pointer,_hits);
            reason="mouse has no UI hit";if(_hits.Count==0||_hits[0].gameObject==null)return false;
            var hit=_hits[0].gameObject;
            reason="mouse hits tooltip surface";if(PointerTools.Tooltip(hit))return false;
            slot=hit.GetComponentInParent<InventoryItem>();
            reason="mouse target outside this HUD: "+HudUseTrace.Target(hit);if(slot==null||slot.GetComponentInParent<PlayerInventoryHUD>()!=_hud)return false;
            var button=slot.InteractableElement;
            reason="HUD button inactive, not interactable, or pointer rejected";if(button==null||!button.IsActive()||!button.IsInteractable()||!button.m_bCanInteractWithMouse
                ||!T17RewiredStandaloneInputModule.ShouldSelectableAcceptPointer(button))return false;
            var rect=slot.transform as RectTransform;
            reason="mouse outside slot rectangle";if(rect==null||!RectTransformUtility.RectangleContainsScreenPoint(rect,_pointer.position,PointerTools.CameraFor(rect)))return false;
            item=slot.GetLinkedItem();reason="item missing, not owned, or in use";return HudItemUse.Owned(_player,item)&&!item.IsInUse();
        }
        private void Tick()
        {
            var input=_player.m_Gamer.m_RewiredPlayer;var use=InputApi.Read(input,Plugin.Id,"UseBackpackConsumable");
            if(_releaseUse){_consumed=Time.frameCount;if(!use.Held)_releaseUse=false;return;}
            bool dropDown=!HudControllerBrowser.Browsing(_player)&&input.GetButtonDown("UI_Drop");
            if(!_gesture.Pressed&&!use.Down&&!dropDown)return;
            InventoryItem slot=null;Item item=null;string reason="player/HUD state or cancel gesture disallows action";
            bool valid=CanAct()&&!HudControllerBrowser.Cancelling(_player)&&Resolve(out slot,out item,out reason);
            if(use.Down||use.Up)HudUseTrace.Write(_player,"decision valid="+valid+" slot="+HudUseTrace.Target(slot!=null?slot.gameObject:null)+" item="+(item!=null?item.ItemDataID.ToString():"none")
                +" focused="+_focused+" hudActive="+(_hud!=null&&_hud.gameObject.activeInHierarchy)+" pending="+_player.m_bPendingRequest
                +" immobilised="+_player.GetIsImmobilised()+" interacting="+_player.IsInteracting()+" menus="+(InGameMenuFlow.Instance==null||InGameMenuFlow.Instance.AnyMenusOpen(_player.m_PlayerCameraManagerBindingID))
                +" drop="+dropDown+"/"+input.GetButton("UI_Drop")+" gesture="+_gesture.Pressed+" reason="+(valid?"ready":reason));
            if(!_gesture.Pressed){
                if(!valid)return;
                // A dedicated use button has no competing hold action. Do not
                // discard an ordinary controller press using the mouse click timeout.
                if(use.Down&&!input.GetButtonDown("UI_Drop")&&!input.GetButton("UI_Drop")){
                    _consumed=Time.frameCount;_releaseUse=true;HudUseTrace.Write(_player,"dedicated use result="+HudItemUse.TryUse(_player,item));return;
                }
                _slot=slot;_item=item;_invalidated=false;_gesture.Begin(dropDown,use.Down);InventoryDiscardInput.CancelHudHold(_player);
                if(_gesture.ShowProgress)ShowProgress();return;
            }
            var result=_gesture.Step(dropDown,input.GetButton("UI_Drop"),input.GetButtonUp("UI_Drop"),use.Down,use.Held,use.Up,
                !_invalidated&&valid&&slot==_slot&&item==_item,Time.unscaledDeltaTime,_player.m_DropItemHoldTime);
            _consumed=Time.frameCount;
            if(use.Up||result.Use||result.Drop)HudUseTrace.Write(_player,"gesture same="+(!_invalidated&&valid&&slot==_slot&&item==_item)+" release="+use.Up+" use="+result.Use+" drop="+result.Drop);
            if(result.Use)HudUseTrace.Write(_player,"shared use result="+HudItemUse.TryUse(_player,_item));
            if(result.Drop&&_player.CheckInputEnabled(Player.PlayerInputs.DropItemHUD)){
                if(_player.GetEquippedItem()==_item)_player.DropEquipedItem(_player.transform.position);
                else _player.DropInventoryItem(_item);
            }
            if(_gesture.ShowProgress)ShowProgress();else StopProgress();
            if(!_gesture.Pressed){_slot=null;_item=null;}
        }
        private void ShowProgress()
        {
            var ui=_player.GetMyTrackedUIElements();
            if(ui!=null){ui.SetPressAndHoldPercentage(Mathf.Clamp01(_gesture.Elapsed/Mathf.Max(0.001f,_player.m_DropItemHoldTime)),_player.transform.position);_progress=true;}
        }
        private void StopProgress()
        {if(!_progress)return;_progress=false;var ui=_player!=null?_player.GetMyTrackedUIElements():null;if(ui!=null)ui.HidePressAndHold();}
        private void OnDisable(){_invalidated=true;StopProgress();_gesture.Reset();_slot=null;_item=null;_releaseUse=false;}
        private void OnApplicationFocus(bool focused){_focused=focused;if(!focused)OnDisable();}
        private void OnDestroy(){OnDisable();if(!object.ReferenceEquals(_player,null))States.Remove(_player);}
    }
    internal static class HudActionPatches
    {
        private static readonly System.Reflection.MethodInfo Consume=AccessTools.Method(typeof(Player),"ReturnFalseAndCheckInteractionInputProcessed");
        [HarmonyPrefix,HarmonyPatch(typeof(Player),"ProcessInput")]
        private static void InputStart(Player __instance){TooltipControllerBrowser.Advance(__instance);HudControllerBrowser.Advance(__instance);HudItemActions.Advance(__instance);}
        [HarmonyPrefix,HarmonyPatch(typeof(Player),"ProcessUseItem")]
        private static bool Use(Player __instance,ref bool __result)
        {if(!HudControllerBrowser.BlocksWorld(__instance)&&!HudItemActions.ConsumesMouse(__instance)&&!ControllerMenuInput.Reserved(__instance))return true;__result=false;return false;}
        [HarmonyPrefix,HarmonyPatch(typeof(Player),"ProcessDropItemHUD")]
        private static bool Drop(Player __instance,ref bool __result)
        {if(!HudControllerBrowser.BlocksWorld(__instance)&&!HudItemActions.ConsumesMouse(__instance)&&!ControllerMenuInput.Reserved(__instance))return true;__result=false;return false;}
        [HarmonyPrefix,HarmonyPatch(typeof(Player),"ProcessBlock")]
        private static bool Block(Player __instance,ref bool __result)
        {if(!HudControllerBrowser.BlocksWorld(__instance)&&!HudItemActions.ConsumesMouse(__instance)&&!ControllerMenuInput.Reserved(__instance))return true;__instance.CombatBlock(false);__result=false;return false;}
        [HarmonyPrefix,HarmonyPatch(typeof(Player),"ProcessInteractions")]
        private static bool Interaction(Player __instance,ref bool __result)
        {if(!HudControllerBrowser.BlocksWorld(__instance)&&!HudItemActions.ConsumesMouse(__instance)&&!ControllerMenuInput.Reserved(__instance))return true;__result=(bool)Consume.Invoke(__instance,null);return false;}
    }
}
