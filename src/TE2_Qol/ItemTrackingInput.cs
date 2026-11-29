using System;
using System.Collections.Generic;
using HarmonyLib;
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
        private static float _tolerance;
        private static readonly List<RaycastResult> Hits=new List<RaycastResult>();
        internal static Camera CameraFor(RectTransform rect)
        {
            var canvas=rect.GetComponentInParent<Canvas>();
            return canvas!=null&&canvas.renderMode!=RenderMode.ScreenSpaceOverlay?canvas.worldCamera:null;
        }
        private static bool CanUse(Gamer gamer)
        {
            return gamer!=null&&gamer.m_PlayerObject!=null&&!gamer.m_PlayerObject.IsBrowsingMainMap
                &&gamer.m_RewiredPlayer!=null&&gamer.m_RewiredPlayer.controllers!=null
                &&gamer.m_RewiredPlayer.controllers.Mouse!=null&&!T17DialogBoxManager.HasDialogsForGamer(gamer);
        }
        internal static void Tick()
        {
            try
            {
                if(Input.GetMouseButtonDown(2))
                {
                    _pressedGamer=null;_pressedItem=null;_dragged=false;
                    var systems=T17EventSystemsManager.Instance;if(systems==null)return;
                    foreach(var gamer in Gamer.GetLocalGamers())
                    {
                        if(!CanUse(gamer))continue;
                        var events=systems.GetEventSystemForGamer(gamer);if(events==null)continue;
                        Vector2 pointer=gamer.m_RewiredPlayer.controllers.Mouse.screenPosition;
                        ItemData item;
                        if(!TryResolve(gamer,events,pointer,out item)||item==null)continue;
                        _pressedGamer=gamer;_pressedItem=item;_pressPosition=pointer;
                        _tolerance=events.pixelDragThreshold;break;
                    }
                }
                if(_pressedItem==null)return;
                if(!CanUse(_pressedGamer)){_pressedItem=null;_pressedGamer=null;return;}
                Vector2 current=_pressedGamer.m_RewiredPlayer.controllers.Mouse.screenPosition;
                if((current-_pressPosition).sqrMagnitude>_tolerance*_tolerance)_dragged=true;
                if(Input.GetMouseButtonUp(2))
                {
                    var gamer=_pressedGamer;var item=_pressedItem;
                    _pressedItem=null;_pressedGamer=null;
                    if(!_dragged)DeskItemTracker.Add(gamer.m_PlayerObject,item);
                }
            }
            catch(Exception e){_pressedItem=null;_pressedGamer=null;Plugin.Log.LogError("[item tracking input] "+e);}
        }
        private static bool TryResolve(Gamer gamer,T17EventSystem events,Vector2 pointer,out ItemData item)
        {
            item=null;
            // 提示框的三个材料没有绑定真实 Item；从当前已发现的配方直接读取 ItemData。
            foreach(var tooltip in UnityEngine.Object.FindObjectsOfType<CraftIngredientNames>())
            {
                if(tooltip.TrackingGamer!=gamer||!tooltip.ContainsPointer(pointer))continue;
                item=tooltip.TrackingItemAt(pointer);return true;
            }
            Hits.Clear();events.RaycastAll(new PointerEventData(events){position=pointer},Hits);
            if(Hits.Count==0)return false;
            var hit=Hits[0].gameObject;if(hit==null)return false;
            var slot=hit.GetComponentInParent<InventoryItem>();
            if(slot==null||slot.m_ContentObject==null||slot.m_ContentObject.sprite==null||!slot.m_ContentObject.gameObject.activeInHierarchy)return false;
            var owner=Traverse.Create(slot).Field("AttachedGamer").GetValue<Gamer>();
            if(owner!=null&&owner!=gamer)return false;
            item=slot.GetItemDataForItem();
            if(item==null&&slot.LinkedItemDataID>=0&&ItemManager.GetInstance()!=null)
                item=ItemManager.GetInstance().GetItemDataWithID(slot.LinkedItemDataID);
            return item!=null;
        }
    }
    internal static class ItemTrackingPatches
    {
        [HarmonyPrefix,HarmonyPatch(typeof(T17Button),"OnPointerClick")]
        private static bool InventoryMiddleClick(T17Button __instance,PointerEventData eventData)
        {
            // 原生 T17Button 对中键也调用 OnPress；阻止移动、购买或自动填入制作材料。
            return eventData==null||eventData.button!=PointerEventData.InputButton.Middle
                ||__instance.GetComponentInParent<InventoryItem>()==null;
        }
    }
}
