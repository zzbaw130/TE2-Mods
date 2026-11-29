using System;
using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;
using UnityEngine.EventSystems;

namespace TE2_KeyboardTweak
{
    internal sealed class HudItemActions:MonoBehaviour
    {
        private static readonly Dictionary<Player,HudItemActions> States=new Dictionary<Player,HudItemActions>();
        private static readonly System.Reflection.FieldInfo Hud=AccessTools.Field(typeof(Player),"m_PlayerInventoryHUD");
        private readonly DiscardGesture _gesture=new DiscardGesture();
        private readonly List<RaycastResult> _hits=new List<RaycastResult>();
        private PlayerInventoryHUD _hud;private Player _player;private InventoryItem _slot;private Item _item;
        private PointerEventData _pointer;private T17EventSystem _events;
        private float _pressedAt;
        private int _frame=-1,_consumed=-1;private bool _focused=true,_invalidated,_progress;
        internal static void Advance(Player player)
        {
            if(player==null||player.m_Gamer==null||!player.m_Gamer.IsLocal())return;
            HudItemActions state;
            if(!States.TryGetValue(player,out state)||state==null)
            {
                if(!BindingStore.Synthetic("游戏","HudUseDrop",KeyCode.Mouse1).Down)return;
                var hud=(PlayerInventoryHUD)Hud.GetValue(player);if(hud==null)return;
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
            HudItemActions state;
            return States.TryGetValue(player,out state)&&state!=null&&(state._gesture.Pressed||state._consumed==Time.frameCount);
        }
        private bool CanAct()
        {
            var p=_player;
            return _focused&&_hud!=null&&_hud.gameObject.activeInHierarchy&&p!=null&&p.m_Gamer!=null&&p.m_Gamer.IsLocal()
                &&p.m_Gamer.m_eCharacterSelectionStage==Gamer.CharacterSelectionStage.EnabledInGame&&!p.m_Gamer.m_bIsInPlayerSelectMenu
                &&p.m_Gamer.m_RewiredPlayer!=null&&p.m_Gamer.m_RewiredPlayer.controllers.Mouse!=null
                &&!p.IsBrowsingPauseMenu&&!p.IsBrowsingMainMap&&!p.GetIsImmobilised()&&!p.IsInteracting()&&!p.m_bPendingRequest
                &&InGameMenuFlow.Instance!=null&&!InGameMenuFlow.Instance.AnyMenusOpen(p.m_PlayerCameraManagerBindingID)
                &&!T17DialogBoxManager.HasDialogsForGamer(p.m_Gamer);
        }
        private bool Resolve(out InventoryItem slot,out Item item)
        {
            slot=null;item=null;var events=_hud.CachedEventSystem;if(events==null)return false;
            if(_pointer==null||_events!=events){_events=events;_pointer=new PointerEventData(events);}
            _pointer.position=_player.m_Gamer.m_RewiredPlayer.controllers.Mouse.screenPosition;
            _hits.Clear();events.RaycastAll(_pointer,_hits);
            if(_hits.Count==0||_hits[0].gameObject==null)return false;
            var hit=_hits[0].gameObject;
            if(PointerTools.Tooltip(hit))return false;
            slot=hit.GetComponentInParent<InventoryItem>();
            if(slot==null||slot.GetComponentInParent<PlayerInventoryHUD>()!=_hud)return false;
            var button=slot.InteractableElement;
            if(button==null||!button.IsActive()||!button.IsInteractable()||!button.m_bCanInteractWithMouse
                ||!T17RewiredStandaloneInputModule.ShouldSelectableAcceptPointer(button))return false;
            var rect=slot.transform as RectTransform;
            if(rect==null||!RectTransformUtility.RectangleContainsScreenPoint(rect,_pointer.position,PointerTools.CameraFor(rect)))return false;
            item=slot.GetLinkedItem();return HudItemUse.Owned(_player,item)&&!item.IsInUse();
        }
        private void Tick()
        {
            if(!_gesture.Pressed&&!BindingStore.Synthetic("游戏","HudUseDrop",KeyCode.Mouse1).Down)return;
            InventoryItem slot=null;Item item=null;bool valid=CanAct()&&Resolve(out slot,out item);
            if(!_gesture.Pressed)
            {
                if(!valid)return;
                _slot=slot;_item=item;_invalidated=false;_pressedAt=Time.unscaledTime;_gesture.Begin();InventoryDiscardInput.CancelHudHold(_player);ShowProgress();return;
            }
            var result=_gesture.Step(BindingStore.Synthetic("游戏","HudUseDrop",KeyCode.Mouse1).Held,BindingStore.Synthetic("游戏","HudUseDrop",KeyCode.Mouse1).Up,
                !_invalidated&&valid&&slot==_slot&&item==_item,Time.unscaledDeltaTime,_player.m_DropItemHoldTime);
            _consumed=Time.frameCount;
            if(result==DiscardGestureResult.ShortClick){StopProgress();if(HudClickPolicy.IsClick(Time.unscaledTime-_pressedAt))HudItemUse.TryUse(_player,_item);}
            else if(result==DiscardGestureResult.Drop)
            {
                StopProgress();
                if(_player.CheckInputEnabled(Player.PlayerInputs.DropItemHUD))
                {
                    if(_player.GetEquippedItem()==_item)_player.DropEquipedItem(_player.transform.position);
                    else _player.DropInventoryItem(_item);
                }
            }
            else if(_gesture.Pressed&&!_gesture.Completed&&!_gesture.Cancelled)ShowProgress();
            else StopProgress();
            if(!_gesture.Pressed){_slot=null;_item=null;}
        }
        private void ShowProgress()
        {
            var ui=_player.GetMyTrackedUIElements();
            if(ui!=null){ui.SetPressAndHoldPercentage(Mathf.Clamp01(_gesture.Elapsed/Mathf.Max(0.001f,_player.m_DropItemHoldTime)),_player.transform.position);_progress=true;}
        }
        private void StopProgress()
        {if(!_progress)return;_progress=false;var ui=_player!=null?_player.GetMyTrackedUIElements():null;if(ui!=null)ui.HidePressAndHold();}
        private void OnDisable(){_invalidated=true;StopProgress();}
        private void OnApplicationFocus(bool focused){_focused=focused;if(!focused)OnDisable();}
        private void OnDestroy(){OnDisable();if(!object.ReferenceEquals(_player,null))States.Remove(_player);}
    }
    internal static class HudActionPatches
    {
        private static readonly System.Reflection.MethodInfo Consume=AccessTools.Method(typeof(Player),"ReturnFalseAndCheckInteractionInputProcessed");
        [HarmonyPrefix,HarmonyPatch(typeof(Player),"ProcessInput")]
        private static void InputStart(Player __instance){HudItemActions.Advance(__instance);}
        [HarmonyPrefix,HarmonyPatch(typeof(Player),"ProcessUseItem")]
        private static bool Use(Player __instance,ref bool __result)
        {if(!HudItemActions.ConsumesMouse(__instance))return true;__result=false;return false;}
        [HarmonyPrefix,HarmonyPatch(typeof(Player),"ProcessDropItemHUD")]
        private static bool Drop(Player __instance,ref bool __result)
        {if(!HudItemActions.ConsumesMouse(__instance))return true;__result=false;return false;}
        [HarmonyPrefix,HarmonyPatch(typeof(Player),"ProcessBlock")]
        private static bool Block(Player __instance,ref bool __result)
        {if(!HudItemActions.ConsumesMouse(__instance))return true;__instance.CombatBlock(false);__result=false;return false;}
        [HarmonyPrefix,HarmonyPatch(typeof(Player),"ProcessInteractions")]
        private static bool Interaction(Player __instance,ref bool __result)
        {if(!HudItemActions.ConsumesMouse(__instance))return true;__result=(bool)Consume.Invoke(__instance,null);return false;}
    }
}
