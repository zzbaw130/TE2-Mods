using System;
using System.Collections.Generic;
using System.Reflection;
using AUTOGEN_T17Wwise_Enums;
using HarmonyLib;
using TE2_ModMenu;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
namespace TE2_BetterKBM
{
    internal sealed class MapTagControls:MonoBehaviour
    {
        private static readonly FieldInfo GamerField=AccessTools.Field(typeof(MainMap),"m_Gamer"),
            FloorField=AccessTools.Field(typeof(MainMap),"m_Floor"),
            TagsField=AccessTools.Field(typeof(TagManager),"m_PlayerTags"),
            ReadyField=AccessTools.Field(typeof(TagManager),"m_bDictionarysInitialized");
        private MainMap _map;
        private bool _reportedInput;
        private readonly ButtonReleaseGate _tagRelease=new ButtonReleaseGate();
        private PointerEventData _pointer;
        private T17EventSystem _events;
        private readonly List<RaycastResult> _hits=new List<RaycastResult>();
        internal static MapTagControls For(MainMap map)
        {
            var view=map.GetComponent<MapTagControls>();
            if(view==null){view=map.gameObject.AddComponent<MapTagControls>();view._map=map;}
            return view;
        }
        private Camera Camera
        {
            get{var canvas=_map.GetComponentInParent<Canvas>();return canvas!=null&&canvas.renderMode!=RenderMode.ScreenSpaceOverlay?canvas.worldCamera:null;}
        }
        private bool Context(out Gamer gamer,out FloorManager.Floor floor)
        {
            gamer=(Gamer)GamerField.GetValue(_map);floor=(FloorManager.Floor)FloorField.GetValue(_map);
            if(!Plugin.Focused||!_map.gameObject.activeInHierarchy||_map.m_ActiveRawImage==null||floor==null
                ||gamer==null||!gamer.IsLocal()||gamer.m_PlayerObject==null||gamer.m_RewiredPlayer==null
                ||gamer.m_RewiredPlayer.controllers.Mouse==null||!gamer.m_RewiredPlayer.controllers.hasMouse
                ||!KeyboardApi.IsContext(gamer.m_RewiredPlayer,KeyboardPage.Map)||T17DialogBoxManager.HasDialogsForGamer(gamer))return false;
            var manager=T17EventSystemsManager.Instance;var events=manager!=null?manager.GetEventSystemForGamer(gamer):null;
            var selected=events!=null?events.currentSelectedGameObject:null;var field=selected!=null?selected.GetComponent<InputField>():null;
            return field==null||!field.isFocused;
        }
        private PinManager.Pin HitOwnTag(Gamer gamer,FloorManager.Floor floor,Vector2 pointer)
        {
            var pins=PinManager.GetInstance();if(pins==null)return null;
            var player=gamer.m_PlayerObject;if(player.m_NetView==null)return null;
            var labels=MapNameControls.For(_map);
            foreach(var pin in pins.m_MainMapPins)
            {
                if(pin==null||pin.m_FilterType!=PinManager.Pin.PinFilterType.Tags||pin.m_Target==null||pin.m_Floor!=floor)continue;
                var tag=pin.m_Target.GetComponent<Tag>();
                if(tag==null||!tag.gameObject.activeInHierarchy||tag.playerID!=player.m_NetView.viewID)continue;
                PinManager.Pin.PlayerIcons icons;
                if(!pin.m_PlayerIcons.TryGetValue(gamer.m_NetViewID,out icons)||icons==null||icons.m_MainMapIcon==null||!icons.m_MainMapIcon.gameObject.activeInHierarchy)continue;
                // Names use the same native MapToolTip template as map labels.
                // Labels win over any map content drawn underneath them.
                if(labels.HitPinLabel(pin.m_PinID,pointer)||RectTransformUtility.RectangleContainsScreenPoint(icons.m_MainMapIcon.rectTransform,pointer,Camera))return pin;
            }
            return null;
        }
        internal void BeforeUpdate()
        {
            var labels=MapNameControls.For(_map);labels.HoveredTagPin=-1;
            Gamer gamer;FloorManager.Floor floor;if(!Context(out gamer,out floor)){_tagRelease.Reset();return;}
            if(!_reportedInput)
            {
                _reportedInput=true;var bindings=new List<string>();var action=Rewired.ReInput.mapping.GetAction("Tag");
                if(action!=null)foreach(var map in gamer.m_RewiredPlayer.controllers.maps.GetAllMaps())if(map.enabled)foreach(var element in map.GetElementMaps())if(element.actionId==action.id)bindings.Add(map.controllerType+":"+element.keyCode+"/"+element.elementIdentifierName);
                Plugin.Log.LogInfo("[map tag] active bindings="+(bindings.Count==0?"none":string.Join(",",bindings.ToArray()))+" state="+T17EventSystem.GetStateForRewiredPlayer(gamer.m_RewiredPlayer));
            }
            var pin=HitOwnTag(gamer,floor,gamer.m_RewiredPlayer.controllers.Mouse.screenPosition);
            if(pin!=null)labels.HoveredTagPin=pin.m_PinID;
        }
        private bool OverControl(Gamer gamer,Vector2 position)
        {
            var manager=T17EventSystemsManager.Instance;var events=manager!=null?manager.GetEventSystemForGamer(gamer):null;
            if(events==null)return true;
            if(_pointer==null||_events!=events){_events=events;_pointer=new PointerEventData(events);}
            _pointer.position=position;_hits.Clear();events.RaycastAll(_pointer,_hits);
            if(_hits.Count==0||_hits[0].gameObject==null)return false;
            var hit=_hits[0].gameObject.transform;var surface=_map.m_ActiveRawImage.transform;
            if(hit==surface||hit.IsChildOf(surface))return false;
            var control=hit.GetComponentInParent<Selectable>();
            return control!=null&&!surface.IsChildOf(control.transform);
        }
        private bool TileAtPointer(FloorManager.Floor floor,Vector2 position,out int row,out int column)
        {
            row=column=-1;var pins=PinManager.GetInstance();var floors=FloorManager.GetInstance();if(pins==null||floors==null)return false;
            Vector2 local;var image=_map.m_ActiveRawImage;
            if(!RectTransformUtility.ScreenPointToLocalPointInRectangle(image.rectTransform,position,Camera,out local))return false;
            Vector2 origin=Vector2.zero,stepX=Vector2.zero,stepY=Vector2.zero,world;
            pins.CalculateMapPos(ref origin,Vector3.zero,Vector2.zero);
            pins.CalculateMapPos(ref stepX,Vector3.right,Vector2.zero);
            pins.CalculateMapPos(ref stepY,Vector3.up,Vector2.zero);
            if(!MapTagGeometry.TryWorldPosition(image.rectTransform.rect,image.uvRect,local,origin,stepX,stepY,out world))return false;
            Vector3 corner;
            if(!floors.GetTileCentrePosition(floor.m_FloorIndex,FloorManager.TileSystem_Type.TileSystem_Ground,0,0,out corner)
                ||!floors.GetTileGridPoint(floor.m_FloorIndex,FloorManager.TileSystem_Type.TileSystem_Ground,new Vector3(world.x,world.y,corner.z),out row,out column))return false;
            int rows,columns;floors.GetTileSystemBounds(floor,FloorManager.TileSystem_Type.TileSystem_Ground,out rows,out columns);
            return row>0&&row<rows&&column>0&&column<columns;
        }
        internal void HandleInput()
        {
            var inputGamer=(Gamer)GamerField.GetValue(_map);
            if(inputGamer==null||!_tagRelease.Read(inputGamer.m_RewiredPlayer,"Tag"))return;
            Gamer gamer;FloorManager.Floor floor;if(!Context(out gamer,out floor)){Plugin.Log.LogInfo("[map tag] rejected: inactive map/input context");return;}
            var player=gamer.m_PlayerObject;var manager=TagManager.GetInstance();
            if(manager==null||player.m_NetView==null||!(bool)ReadyField.GetValue(manager)||manager.GetComponent<T17NetView>()==null){Plugin.Log.LogInfo("[map tag] rejected: native tag manager not ready");return;}
            var tags=TagsField.GetValue(manager) as Dictionary<int,Tag[]>;Tag[] own;
            if(tags==null||!tags.TryGetValue(player.m_NetView.viewID,out own)||own==null||own.Length==0||own[0]==null){Plugin.Log.LogInfo("[map tag] rejected: native player tag slot missing");return;}
            Vector2 pointer=gamer.m_RewiredPlayer.controllers.Mouse.screenPosition;
            var selected=HitOwnTag(gamer,floor,pointer);
            int row,column;
            if(selected!=null)
            {
                var tag=selected.m_Target.GetComponent<Tag>();
                bool cancelled=manager.RemoveTag(player,tag.tileRow,tag.tileColumn,tag.tileFloor);
                Plugin.Log.LogInfo("[map tag] cancel requested="+cancelled+" active="+tag.gameObject.activeSelf+" row="+tag.tileRow+" column="+tag.tileColumn+" floor="+tag.tileFloor);
                if(cancelled)AudioController.SendEvent(AudioController.SOUND_AREA.SA_INGAME,Events.Play_UI_Tag_Reject,player.gameObject);
                return;
            }
            if(OverControl(gamer,pointer)){Plugin.Log.LogInfo("[map tag] rejected: pointer over UI control");return;}
            if(!TileAtPointer(floor,pointer,out row,out column)){Plugin.Log.LogInfo("[map tag] rejected: pointer outside valid map tile; pointer="+pointer+" floor="+floor.m_FloorIndex);return;}
            Plugin.Log.LogInfo("[map tag] request row="+row+" column="+column+" floor="+floor.m_FloorIndex);
            bool removed=manager.RemoveTag(player,row,column,floor.m_FloorIndex);
            bool submitted=removed||manager.PlaceTagForPlayer(player,row,column,floor.m_FloorIndex);
            var tagState=own[0];
            Plugin.Log.LogInfo("[map tag] "+(removed?"remove":"place")+" requested="+submitted+" nativeActive="+tagState.gameObject.activeSelf+" nativeTile="+tagState.tileRow+","+tagState.tileColumn+","+tagState.tileFloor+" master="+T17NetManager.IsMasterClient);
            if(submitted)AudioController.SendEvent(AudioController.SOUND_AREA.SA_INGAME,removed?Events.Play_UI_Tag_Reject:Events.Play_UI_Tag_Select,player.gameObject);
        }
        private void OnDisable(){_tagRelease.Reset();_reportedInput=false;var labels=_map!=null?_map.GetComponent<MapNameControls>():null;if(labels!=null)labels.HoveredTagPin=-1;}
    }
    internal static class MapTagPatches
    {
        [HarmonyPrefix,HarmonyPatch(typeof(MainMap),"Update")]
        private static void Before(MainMap __instance)
        {try{MapTagControls.For(__instance).BeforeUpdate();}catch(Exception e){Plugin.Log.LogError("[map tag hover] "+e);}}
        [HarmonyPostfix,HarmonyPatch(typeof(MainMap),"Update")]
        private static void After(MainMap __instance)
        {try{MapTagControls.For(__instance).HandleInput();}catch(Exception e){Plugin.Log.LogError("[map tag] "+e);}}
        [HarmonyPrefix,HarmonyPatch(typeof(Player),"ProcessTagTile")]
        private static bool WorldTag(Player __instance,ref bool __result)
        {if(!__instance.IsBrowsingMainMap)return true;__result=false;return false;}
    }
}
