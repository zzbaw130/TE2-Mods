using System;
using System.Collections.Generic;
using System.Reflection.Emit;
using HarmonyLib;
using UnityEngine;
using UnityEngine.UI;
namespace TE2_Qol
{
    internal sealed class MapControls:MonoBehaviour
    {
        private sealed class NameView
        {
            internal MapToolTip Tooltip;
            internal bool Used;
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
        private bool _pressed,_dragged;
        private Vector2 _pressPosition;
        private int _pressTarget,_wheelFrame=-1;
        internal static MapControls For(MainMap map)
        {
            var controls=map.GetComponent<MapControls>();
            if(controls==null){controls=map.gameObject.AddComponent<MapControls>();controls._map=map;}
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
            _gamer=Traverse.Create(_map).Field("m_Gamer").GetValue<Gamer>();
            var pins=PinManager.GetInstance();
            if(pins!=_pins){ClearViews();_names.Reset();_pins=pins;}
            _centreTip=Traverse.Create(_map).Field("m_ToolTip").GetValue<MapToolTip>();
            _mouseTip=Traverse.Create(_map).Field("m_MouseToolTip").GetValue<MapToolTip>();
            _mouseMask.Bind(_mouseTip);_centreMask.Bind(_centreTip);
            _template=_mouseTip!=null?_mouseTip:_centreTip;
            return _gamer!=null&&_gamer.m_PlayerObject!=null&&_map.m_ActiveRawImage!=null&&_pins!=null;
        }
        internal void BeforeUpdate()
        {
            if(!RefreshContext())return;
            _names.Tick(Time.unscaledTime);
            if(_gamer.m_RewiredPlayer==null||_gamer.m_RewiredPlayer.controllers==null
                ||_gamer.m_RewiredPlayer.controllers.Mouse==null||T17DialogBoxManager.HasDialogsForGamer(_gamer))
            {_pressed=false;_names.CancelPending();return;}
            Vector2 pointer=_gamer.m_RewiredPlayer.controllers.Mouse.screenPosition;
            bool inside=RectTransformUtility.RectangleContainsScreenPoint(_map.m_ActiveRawImage.rectTransform,pointer,EventCamera);
            float wheel=Input.mouseScrollDelta.y;
            if(inside&&wheel!=0f)
            {
                _map.m_MapZoom=MapZoomMath.Apply(_map.m_MapZoom,_map.m_MinMapZoom,_map.m_MaxMapZoom,wheel,Plugin.MapZoomStep.Value);
                _wheelFrame=Time.frameCount;
            }
            if(Input.GetMouseButtonDown(2)&&inside)
            {_pressed=true;_dragged=false;_pressPosition=pointer;_pressTarget=HitNpc(pointer);}
            if(_pressed&&(pointer-_pressPosition).sqrMagnitude>ClickTolerance*ClickTolerance)_dragged=true;
            if(Input.GetMouseButtonUp(2))
            {
                if(_pressed&&!_dragged&&inside)
                    _names.Click(Time.unscaledTime,_pressTarget,pointer.x,pointer.y,ClickTolerance);
                _pressed=false;
            }
        }
        // 只在已处理滚轮的这一帧取消原生按住缩放增量，避免叠加两次。
        internal static float NativeZoomSpeed(MainMap map)
        {
            var controls=map.GetComponent<MapControls>();
            return controls!=null&&controls._wheelFrame==Time.frameCount?0f:map.m_mapZoomSpeed;
        }
        private bool NpcIcon(PinManager.Pin pin,out T17Image icon)
        {
            icon=null;
            if(pin==null||pin.m_bIsPlayer
                ||pin.m_TargetCharacter==null||pin.m_TargetCharacter is Player||string.IsNullOrEmpty(pin.m_ToolTipTag))return false;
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
                if(!view.Used||!_names.Visible(pair.Key)||tip==null||!tip.gameObject.activeInHierarchy)continue;
                var rect=tip.transform as RectTransform;
                if(rect==null||!RectTransformUtility.RectangleContainsScreenPoint(rect,pointer,camera))continue;
                int sibling=rect.GetSiblingIndex();
                if(sibling>topSibling){topSibling=sibling;labelTarget=pair.Key;}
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
            foreach(var pin in _pins.m_MainMapPins)
            {
                T17Image icon;if(!NpcIcon(pin,out icon))continue;
                int target=pin.m_TargetCharacter.GetInstanceID();if(!_names.Visible(target))continue;
                NameView view;
                if(!_views.TryGetValue(target,out view))
                {
                    var clone=UnityEngine.Object.Instantiate(_template,_template.transform.parent);
                    clone.name="TE2_NpcName_"+target;
                    var group=clone.GetComponent<CanvasGroup>();
                    if(group!=null)group.alpha=_template==_mouseTip?_mouseMask.Alpha:_centreMask.Alpha;
                    foreach(var graphic in clone.GetComponentsInChildren<Graphic>(true))graphic.raycastTarget=false;
                    view=new NameView{Tooltip=clone};_views.Add(target,view);
                }
                view.Used=true;var tooltip=view.Tooltip;var text=tooltip.m_Description;
                string previous=text.text;bool wasActive=tooltip.gameObject.activeSelf;
                tooltip.SetCameraBinding(_gamer.m_PlayerObject.m_PlayerCameraManagerBindingID);tooltip.SetLocalScaleSplit();
                text.m_bNeedsLocalization=pin.m_LocaliseToolTipTag;
                if(pin.m_LocaliseToolTipTag)text.SetLocalisedTextCatchAll(pin.m_ToolTipTag);
                else{text.m_LocalizationTag=null;text.text=pin.m_ToolTipTag;}
                tooltip.gameObject.SetActive(true);tooltip.transform.SetAsLastSibling();
                if(!wasActive||previous!=text.text)LayoutRebuilder.ForceRebuildLayoutImmediate(tooltip.transform as RectTransform);
                Position(tooltip,icon);
                // 已有常显名称时，不再叠加同一 NPC 的原生悬停/中心提示。
                _mouseMask.SuppressDuplicate(text.text);_centreMask.SuppressDuplicate(text.text);
            }
            _unused.Clear();
            foreach(var pair in _views)if(!pair.Value.Used)_unused.Add(pair.Key);
            foreach(int target in _unused){UnityEngine.Object.Destroy(_views[target].Tooltip.gameObject);_views.Remove(target);}
        }
        private void Position(MapToolTip tooltip,T17Image icon)
        {
            var parent=tooltip.transform.parent as RectTransform;var rect=tooltip.transform as RectTransform;
            if(parent==null||rect==null)return;
            // 所有定位均从当前图标、提示框和地图的实际边界计算，跟随缩放与分辨率。
            Rect iconBounds=NativeInventoryPanels.BoundsIn(parent,icon.rectTransform);
            Rect tipBounds=NativeInventoryPanels.BoundsIn(parent,rect);
            Vector2 move=new Vector2(iconBounds.center.x-tipBounds.center.x,iconBounds.yMax-tipBounds.yMin);
            Rect mapBounds=NativeInventoryPanels.BoundsIn(parent,_map.m_ActiveRawImage.rectTransform);
            var desired=new Rect(tipBounds.position+move,tipBounds.size);
            move+=CraftTooltipLayout.ClampOffset(desired,mapBounds);
            tooltip.transform.localPosition+=(Vector3)move;
        }
        private void ClearViews()
        {
            foreach(var view in _views.Values)if(view.Tooltip!=null)UnityEngine.Object.Destroy(view.Tooltip.gameObject);
            _views.Clear();
        }
        private void OnDisable()
        {
            _pressed=false;_names.CancelPending();_wheelFrame=-1;
            _mouseMask.Restore();_centreMask.Restore();
            foreach(var view in _views.Values)if(view.Tooltip!=null)view.Tooltip.gameObject.SetActive(false);
        }
        private void OnDestroy(){ClearViews();}
    }
    internal static class MapControlPatches
    {
        [HarmonyPrefix,HarmonyPatch(typeof(MainMap),"Update")]
        private static void BeforeUpdate(MainMap __instance)
        {try{MapControls.For(__instance).BeforeUpdate();}catch(Exception e){Plugin.Log.LogError("[map input] "+e);}}
        [HarmonyPostfix,HarmonyPatch(typeof(MainMap),"UpdatePins")]
        private static void AfterPins(MainMap __instance)
        {try{MapControls.For(__instance).AfterPins();}catch(Exception e){Plugin.Log.LogError("[map names] "+e);}}
        [HarmonyTranspiler,HarmonyPatch(typeof(MainMap),"Update")]
        private static IEnumerable<CodeInstruction> WheelDelta(IEnumerable<CodeInstruction> instructions)
        {
            var field=AccessTools.Field(typeof(MainMap),"m_mapZoomSpeed");
            var replacement=AccessTools.Method(typeof(MapControls),"NativeZoomSpeed");
            var result=new List<CodeInstruction>();int replaced=0;
            foreach(var instruction in instructions)
            {
                if(instruction.opcode==OpCodes.Ldfld&&Equals(instruction.operand,field))
                {instruction.opcode=OpCodes.Call;instruction.operand=replacement;replaced++;}
                result.Add(instruction);
            }
            if(replaced!=2)throw new InvalidOperationException("Unexpected native map zoom code: "+replaced+" speed reads.");
            return result;
        }
    }
}
