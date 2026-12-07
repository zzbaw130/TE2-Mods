using System;
using System.Collections.Generic;
using HarmonyLib;
using TE2_ModMenu;
using UnityEngine.UI;
using UnityEngine;
using UnityEngine.EventSystems;
namespace TE2_Qol
{
    internal static class ItemTrackingInput
    {
        private static Gamer _pressedGamer;
        private static ItemData _pressedItem;
        private static Vector2 _pressPosition;
        private static bool _dragged;
        private static KeyCode _pressedKey;
        private static Rewired.ModifierKeyFlags _pressedModifiers;
        private static float _tolerance;
        private static readonly List<RaycastResult> Hits=new List<RaycastResult>();
        internal static Camera CameraFor(RectTransform rect)
        {
            var canvas=rect.GetComponentInParent<Canvas>();
            return canvas!=null&&canvas.renderMode!=RenderMode.ScreenSpaceOverlay?canvas.worldCamera:null;
        }
        private static bool CanUse(Gamer gamer)
        {
            if(!Plugin.Focused)return false;
            var events=gamer!=null&&T17EventSystemsManager.Instance!=null?T17EventSystemsManager.Instance.GetEventSystemForGamer(gamer):null;
            var selected=events!=null?events.currentSelectedGameObject:null;
            var field=selected!=null?selected.GetComponent<InputField>():null;if(field!=null&&field.isFocused)return false;
            return gamer!=null&&gamer.m_PlayerObject!=null&&!gamer.m_PlayerObject.IsBrowsingMainMap
                &&gamer.m_RewiredPlayer!=null
                &&(KeyboardApi.IsContext(gamer.m_RewiredPlayer,KeyboardPage.Game)||KeyboardApi.IsContext(gamer.m_RewiredPlayer,KeyboardPage.Self)||KeyboardApi.IsContext(gamer.m_RewiredPlayer,KeyboardPage.Interaction))
                &&gamer.m_RewiredPlayer.controllers!=null
                &&(InputApi.IsController(gamer.m_RewiredPlayer)||gamer.m_RewiredPlayer.controllers.Mouse!=null)&&!T17DialogBoxManager.HasDialogsForGamer(gamer);
        }
        internal static void Tick()
        {
            try
            {
                var gamers=Gamer.GetAllGamers();
                // Match GetLocalGamers order without allocating its filtered array.
                for(int i=gamers.Length-1;i>=0;i--){
                    var local=gamers[i];
                    if(local==null||!local.IsLocal()||!CanUse(local)||!InputApi.IsController(local.m_RewiredPlayer)||!InputApi.Read(local.m_RewiredPlayer,QolPeers.Id,"TrackItem").Down)continue;
                    ItemData focused;if(TooltipControllerBrowser.TrackedItem(local.m_PlayerObject,out focused)){DeskItemTracker.Add(local.m_PlayerObject,focused);continue;}
                    var target=InputApi.GetUiTarget(local.m_RewiredPlayer);var slot=target!=null?target.GetComponentInParent<InventoryItem>():null;
                    if(slot==null)continue;var owner=Traverse.Create(slot).Field("AttachedGamer").GetValue<Gamer>();if(owner!=null&&owner!=local)continue;
                    var item=ItemTargetData.Resolve(slot);if(item!=null)DeskItemTracker.Add(local.m_PlayerObject,item);
                }
                var binding=KeyboardApi.GetBinding(QolPeers.Id,"TrackItem");
                bool pressed=false;foreach(var candidate in gamers)if(candidate!=null&&candidate.IsLocal()&&candidate.m_RewiredPlayer!=null
                    &&!InputApi.IsController(candidate.m_RewiredPlayer)&&InputApi.Read(candidate.m_RewiredPlayer,QolPeers.Id,"TrackItem").Down){pressed=true;break;}
                if(pressed)
                {
                    _pressedGamer=null;_pressedItem=null;_dragged=false;
                    var systems=T17EventSystemsManager.Instance;if(systems==null)return;
                    for(int i=gamers.Length-1;i>=0;i--)
                    {
                        var gamer=gamers[i];
                        if(gamer==null||!gamer.IsLocal()||!CanUse(gamer)||InputApi.IsController(gamer.m_RewiredPlayer)||!InputApi.Read(gamer.m_RewiredPlayer,QolPeers.Id,"TrackItem").Down)continue;
                        var events=systems.GetEventSystemForGamer(gamer);if(events==null)continue;
                        Vector2 pointer=gamer.m_RewiredPlayer.controllers.Mouse.screenPosition;
                        ItemData item;
                        if(!TryResolve(gamer,events,pointer,out item)||item==null)continue;
                        _pressedGamer=gamer;_pressedItem=item;_pressPosition=pointer;
                        _pressedKey=binding.Key;_pressedModifiers=binding.Modifiers;
                        _tolerance=events.pixelDragThreshold;break;
                    }
                }
                if(_pressedItem==null)return;
                var routed=InputApi.Read(_pressedGamer.m_RewiredPlayer,QolPeers.Id,"TrackItem");
                if(!CanUse(_pressedGamer)||InputApi.IsController(_pressedGamer.m_RewiredPlayer)||binding.Key!=_pressedKey||binding.Modifiers!=_pressedModifiers||(!routed.Held&&!routed.Up)){_pressedItem=null;_pressedGamer=null;return;}
                Vector2 current=_pressedGamer.m_RewiredPlayer.controllers.Mouse.screenPosition;
                if((current-_pressPosition).sqrMagnitude>_tolerance*_tolerance)_dragged=true;
                if(routed.Up)
                {
                    var gamer=_pressedGamer;var item=_pressedItem;
                    _pressedItem=null;_pressedGamer=null;
                    if(!_dragged)DeskItemTracker.Add(gamer.m_PlayerObject,item);
                }
            }
            catch(Exception e){_pressedItem=null;_pressedGamer=null;Plugin.Log.LogError("[item tracking input] "+e);}
        }
        internal static bool BlocksPointer(PointerEventData data)
        {
            if(data==null)return false;
            if(data.button==PointerEventData.InputButton.Middle)return true;
            var binding=KeyboardApi.GetBinding(QolPeers.Id,"TrackItem");
            KeyCode key=data.button==PointerEventData.InputButton.Left?KeyCode.Mouse0:KeyCode.Mouse1;
            return Plugin.Focused&&binding.Key==key&&binding.ModifiersHeld();
        }
        private static bool TryResolve(Gamer gamer,T17EventSystem events,Vector2 pointer,out ItemData item)
        {
            item=null;
            Hits.Clear();events.RaycastAll(new PointerEventData(events){position=pointer},Hits);
            if(Hits.Count==0)return false;
            var hit=Hits[0].gameObject;if(hit==null)return false;
            // 优先读取最上层提示框中的材料/产物，不能穿过它追踪底下的配方材料。
            var card=hit.GetComponentInParent<ItemTooltipCard>();
            if(card!=null){var cardGamer=card.Craft!=null?card.Craft.TrackingGamer:card.Owner!=null?card.Owner.TrackingGamer:null;if(cardGamer!=gamer)return false;item=card.Item;return item!=null;}
            var detail=hit.GetComponentInParent<ItemTooltipDetails>();
            if(detail!=null){if(detail.TrackingGamer!=gamer)return false;item=detail.TrackingItem;return item!=null;}
            var craft=hit.GetComponentInParent<CraftIngredientNames>();
            if(craft!=null){if(craft.TrackingGamer!=gamer)return false;item=craft.TrackingItemAt(pointer);return item!=null;}
            var slot=hit.GetComponentInParent<InventoryItem>();
            if(slot==null||slot.m_ContentObject==null||slot.m_ContentObject.sprite==null||!slot.m_ContentObject.gameObject.activeInHierarchy)return false;
            var owner=Traverse.Create(slot).Field("AttachedGamer").GetValue<Gamer>();
            if(owner!=null&&owner!=gamer)return false;
            item=ItemTargetData.Resolve(slot);
            return item!=null;
        }
    }
    internal static class ItemTrackingPatches
    {
        [HarmonyPrefix,HarmonyPatch(typeof(T17Button),"OnPointerClick")]
        private static bool InventoryMiddleClick(T17Button __instance,PointerEventData eventData)
        {
            // 原生 T17Button 对中键也调用 OnPress；阻止移动、购买或自动填入制作材料。
            return !ItemTrackingInput.BlocksPointer(eventData)||__instance.GetComponentInParent<InventoryItem>()==null;
        }
    }
}
