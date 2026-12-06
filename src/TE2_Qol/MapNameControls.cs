using TE2_ModMenu;
using System;
using System.Collections.Generic;
using System.Reflection.Emit;
using HarmonyLib;
using UnityEngine;
using UnityEngine.UI;
namespace TE2_Qol
{
    internal sealed class MapNameControls:MonoBehaviour
    {
        private static readonly AccessTools.FieldRef<MainMap,Gamer> MapGamer=
            AccessTools.FieldRefAccess<MainMap,Gamer>("m_Gamer");
        private static readonly AccessTools.FieldRef<MainMap,MapToolTip> CentreTooltip=
            AccessTools.FieldRefAccess<MainMap,MapToolTip>("m_ToolTip"),
            MouseTooltip=AccessTools.FieldRefAccess<MainMap,MapToolTip>("m_MouseToolTip");

        private sealed class NameView
        {
            internal MapToolTip Tooltip;
            internal bool Used;
            internal int NpcTarget;
        }
        private sealed class NativeTipMask
        {
            internal MapToolTip Tip;
            internal CanvasGroup Group;
            internal float Alpha;
            internal void Bind(MapToolTip tip)
            {
                if(Tip==tip)return;
                Restore();Tip=tip;if(tip==null){Group=null;return;}
                Group=tip.GetComponent<CanvasGroup>();
                if(Group==null)Group=tip.gameObject.AddComponent<CanvasGroup>();
                Alpha=Group.alpha;
            }
            internal void Restore(){if(Group!=null)Group.alpha=Alpha;}
            internal void SuppressDuplicate(string name)
            {if(Tip!=null&&Group!=null&&Tip.m_Description!=null&&Tip.m_Description.text==name)Group.alpha=0f;}
        }
        private MainMap _map;
        private PinManager _pins;
        private Gamer _gamer;
        private MapToolTip _template,_mouseTip,_centreTip;
        private readonly NativeTipMask _mouseMask=new NativeTipMask(),_centreMask=new NativeTipMask();
        private readonly MapNameState _names=new MapNameState();
        private readonly Dictionary<int,NameView> _views=new Dictionary<int,NameView>();
        private readonly List<int> _unused=new List<int>();
        private readonly HashSet<int> _livePins=new HashSet<int>();
        private readonly Vector3[] _labelCorners=new Vector3[4];
        private bool _pressed,_dragged;
        private Vector2 _pressPosition;
        private int _pressTarget;
        private bool _placesVisible;
        internal int HoveredTagPin=-1;
        internal bool HitPinLabel(int pinId,Vector2 pointer)
        {
            NameView view;if(!_views.TryGetValue(pinId,out view)||!view.Used||view.Tooltip==null||!view.Tooltip.gameObject.activeInHierarchy)return false;
            var rect=view.Tooltip.transform as RectTransform;
            return rect!=null&&RectTransformUtility.RectangleContainsScreenPoint(rect,pointer,EventCamera);
        }
        internal static MapNameControls For(MainMap map)
        {
            var controls=map.GetComponent<MapNameControls>();
            if(controls==null){controls=map.gameObject.AddComponent<MapNameControls>();controls._map=map;}
            return controls;
        }
        private Camera EventCamera
        {
            get
            {
                var canvas=_map.GetComponentInParent<Canvas>();
                return canvas!=null&&canvas.renderMode!=RenderMode.ScreenSpaceOverlay?canvas.worldCamera:null;
            }
        }
        private float ClickTolerance
        {
            get
            {
                var systems=T17EventSystemsManager.Instance;
                var events=systems!=null&&_gamer!=null?systems.GetEventSystemForGamer(_gamer):null;
                var canvas=_map.GetComponentInParent<Canvas>();
                return (events!=null?events.pixelDragThreshold:UnityEngine.EventSystems.EventSystem.current!=null
                    ?UnityEngine.EventSystems.EventSystem.current.pixelDragThreshold:10)*(canvas!=null?canvas.scaleFactor:1f);
            }
        }
        private bool RefreshContext()
        {
            _gamer=MapGamer(_map);
            var pins=PinManager.GetInstance();
            if(pins!=_pins){ClearViews();_names.Reset();_placesVisible=false;_pins=pins;}
            _centreTip=CentreTooltip(_map);
            _mouseTip=MouseTooltip(_map);
            _mouseMask.Bind(_mouseTip);_centreMask.Bind(_centreTip);
            _template=_mouseTip!=null?_mouseTip:_centreTip;
            return _gamer!=null&&_gamer.m_PlayerObject!=null&&_map.m_ActiveRawImage!=null&&_pins!=null;
        }
        internal void BeforeUpdate()
        {
            if(!RefreshContext())return;

            if(!Plugin.Focused||_gamer.m_RewiredPlayer==null||_gamer.m_RewiredPlayer.controllers==null||T17DialogBoxManager.HasDialogsForGamer(_gamer))
            {_pressed=false;return;}
            if(InputApi.Read(_gamer.m_RewiredPlayer,Plugin.Id,"ToggleNpcNames").Down)_names.ToggleAll();
            if(InputApi.Read(_gamer.m_RewiredPlayer,Plugin.Id,"ToggleLandmarks").Down)_placesVisible=!_placesVisible;
            var selected=InputApi.Read(_gamer.m_RewiredPlayer,Plugin.Id,"ToggleFocusedNpcName");
            if(InputApi.IsController(_gamer.m_RewiredPlayer)){
                _pressed=false;if(selected.Down&&MapCursor.Available(_gamer))_names.Toggle(HitNpc(MapCursor.Position(_map,_gamer,EventCamera)));return;
            }
            if(!_gamer.m_RewiredPlayer.controllers.hasMouse||_gamer.m_RewiredPlayer.controllers.Mouse==null)return;
            Vector2 pointer=_gamer.m_RewiredPlayer.controllers.Mouse.screenPosition;
            bool inside=RectTransformUtility.RectangleContainsScreenPoint(_map.m_ActiveRawImage.rectTransform,pointer,EventCamera);
            if(selected.Down&&inside)
            {_pressed=true;_dragged=false;_pressPosition=pointer;_pressTarget=HitNpc(pointer);}
            if(_pressed&&(pointer-_pressPosition).sqrMagnitude>ClickTolerance*ClickTolerance)_dragged=true;
            if(selected.Up)
            {
                if(_pressed&&!_dragged&&inside)
                    _names.Toggle(_pressTarget);
                _pressed=false;
            }
            else if(_pressed&&!selected.Held)_pressed=false;
        }
        private bool NpcIcon(PinManager.Pin pin,out T17Image icon)
        {
            icon=null;
            if(pin==null||pin.m_bIsPlayer
                ||pin.m_TargetCharacter==null||pin.m_TargetCharacter is Player||string.IsNullOrEmpty(pin.m_ToolTipTag))return false;
            return VisibleIcon(pin,out icon);
        }
        private bool VisibleIcon(PinManager.Pin pin,out T17Image icon)
        {
            icon=null;if(pin==null||pin.m_bIsPlayer||string.IsNullOrEmpty(pin.m_ToolTipTag))return false;
            PinManager.Pin.PlayerIcons icons;
            if(!pin.m_PlayerIcons.TryGetValue(_gamer.m_NetViewID,out icons)||icons==null)return false;
            icon=icons.m_MainMapIcon;
            return icon!=null&&icon.gameObject.activeInHierarchy;
        }
        private int HitNpc(Vector2 pointer)
        {
            // 名称框优先于下方图标；重叠时按实际绘制顺序命中最上层的名称。
            int labelTarget=0,topSibling=-1;
            var camera=EventCamera;
            foreach(var pair in _views)
            {
                var view=pair.Value;var tip=view.Tooltip;
                if(!view.Used||view.NpcTarget==0||!_names.Visible(view.NpcTarget)||tip==null||!tip.gameObject.activeInHierarchy)continue;
                var rect=tip.transform as RectTransform;
                if(rect==null||!RectTransformUtility.RectangleContainsScreenPoint(rect,pointer,camera))continue;
                int sibling=rect.GetSiblingIndex();
                if(sibling>topSibling){topSibling=sibling;labelTarget=view.NpcTarget;}
            }
            if(labelTarget!=0)return labelTarget;
            int target=0;float closest=float.MaxValue;
            foreach(var pin in _pins.m_MainMapPins)
            {
                T17Image icon;if(!NpcIcon(pin,out icon))continue;
                if(!RectTransformUtility.RectangleContainsScreenPoint(icon.rectTransform,pointer,EventCamera))continue;
                float distance=((Vector2)RectTransformUtility.WorldToScreenPoint(EventCamera,icon.transform.position)-pointer).sqrMagnitude;
                if(distance<closest){closest=distance;target=pin.m_TargetCharacter.GetInstanceID();}
            }
            return target;
        }
        internal void AfterPins()
        {
            if(!RefreshContext()||_template==null||_template.m_Description==null)return;
            _mouseMask.Restore();_centreMask.Restore();
            foreach(var view in _views.Values)view.Used=false;
            _livePins.Clear();
            RectTransform boundsParent=null;
            Rect mapBounds=default(Rect);
            foreach(var pin in _pins.m_MainMapPins)
            {
                if(pin!=null)_livePins.Add(pin.m_PinID);
                T17Image icon;if(!VisibleIcon(pin,out icon))continue;
                bool npc=pin.m_TargetCharacter!=null&&!(pin.m_TargetCharacter is Player);
                if(pin.m_TargetCharacter is Player)continue;
                int npcTarget=npc?pin.m_TargetCharacter.GetInstanceID():0;
                if(npc?!_names.Visible(npcTarget):!_placesVisible&&pin.m_PinID!=HoveredTagPin)continue;
                int target=pin.m_PinID;
                NameView view;
                if(!_views.TryGetValue(target,out view))
                {
                    var clone=UnityEngine.Object.Instantiate(_template,_template.transform.parent);
                    clone.name="KeyboardTweak_MapName_"+target;
                    var group=clone.GetComponent<CanvasGroup>();
                    if(group!=null)group.alpha=_template==_mouseTip?_mouseMask.Alpha:_centreMask.Alpha;
                    foreach(var graphic in clone.GetComponentsInChildren<Graphic>(true))graphic.raycastTarget=false;
                    view=new NameView{Tooltip=clone};_views.Add(target,view);
                }
                view.Used=true;view.NpcTarget=npcTarget;var tooltip=view.Tooltip;var text=tooltip.m_Description;
                string previous=text.text;bool wasActive=tooltip.gameObject.activeSelf;
                tooltip.SetCameraBinding(_gamer.m_PlayerObject.m_PlayerCameraManagerBindingID);tooltip.SetLocalScaleSplit();
                text.m_bNeedsLocalization=pin.m_LocaliseToolTipTag;
                if(pin.m_LocaliseToolTipTag)text.SetLocalisedTextCatchAll(pin.m_ToolTipTag);
                else{text.m_LocalizationTag=null;text.text=pin.m_ToolTipTag;}
                tooltip.gameObject.SetActive(true);tooltip.transform.SetAsLastSibling();
                if(!wasActive||previous!=text.text)
                {
                    LayoutRebuilder.ForceRebuildLayoutImmediate(tooltip.transform as RectTransform);
                    boundsParent=null;
                }
                Position(tooltip,icon,ref boundsParent,ref mapBounds);
                // 已有常显名称时，不再叠加同一 NPC 的原生悬停/中心提示。
                _mouseMask.SuppressDuplicate(text.text);_centreMask.SuppressDuplicate(text.text);
            }
            // Retain one view per pin while this level is loaded, avoiding clone
            // churn when visibility or the native map filter changes.
            foreach(var pair in _views)if(!pair.Value.Used&&pair.Value.Tooltip!=null)pair.Value.Tooltip.gameObject.SetActive(false);
            _unused.Clear();foreach(var pair in _views)if(!_livePins.Contains(pair.Key))_unused.Add(pair.Key);
            foreach(int id in _unused){if(_views[id].Tooltip!=null)UnityEngine.Object.Destroy(_views[id].Tooltip.gameObject);_views.Remove(id);}
        }
        private void Position(MapToolTip tooltip,T17Image icon,ref RectTransform boundsParent,ref Rect mapBounds)
        {
            var parent=tooltip.transform.parent as RectTransform;var rect=tooltip.transform as RectTransform;
            if(parent==null||rect==null)return;
            // 所有定位均从当前图标、提示框和地图的实际边界计算，跟随缩放与分辨率。
            Rect iconBounds=MapNameLayout.BoundsIn(parent,icon.rectTransform,_labelCorners);
            Rect tipBounds=MapNameLayout.BoundsIn(parent,rect,_labelCorners);
            Vector2 move=new Vector2(iconBounds.center.x-tipBounds.center.x,iconBounds.yMax-tipBounds.yMin);
            if(boundsParent!=parent)
            {
                mapBounds=MapNameLayout.BoundsIn(parent,_map.m_ActiveRawImage.rectTransform,_labelCorners);
                boundsParent=parent;
            }
            var desired=new Rect(tipBounds.position+move,tipBounds.size);
            move+=MapNameLayout.ClampOffset(desired,mapBounds);
            if(move.x!=0f||move.y!=0f)tooltip.transform.localPosition+=(Vector3)move;
        }
        private void ClearViews()
        {
            foreach(var view in _views.Values)if(view.Tooltip!=null)UnityEngine.Object.Destroy(view.Tooltip.gameObject);
            _views.Clear();
        }
        private void OnDisable()
        {
            _pressed=false;HoveredTagPin=-1;
            _mouseMask.Restore();_centreMask.Restore();
            foreach(var view in _views.Values)if(view.Tooltip!=null)view.Tooltip.gameObject.SetActive(false);
        }
        private void OnDestroy(){ClearViews();}
    }
    internal static class MapNamePatches
    {
        [HarmonyPrefix,HarmonyPatch(typeof(MainMap),"Update")]
        private static void Before(MainMap __instance)
        {try{MapNameControls.For(__instance).BeforeUpdate();}catch(Exception e){Plugin.Log.LogError("[map name input] "+e);}}
        [HarmonyPostfix,HarmonyPatch(typeof(MainMap),"UpdatePins")]
        private static void After(MainMap __instance)
        {try{MapNameControls.For(__instance).AfterPins();}catch(Exception e){Plugin.Log.LogError("[map names] "+e);}}
    }
}
