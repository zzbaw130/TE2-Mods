using System;
using HarmonyLib;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace TE2_ModMenu
{
    internal sealed class MenuFocusMemory
    {
        internal GameObject Last;
        internal static void Handoff(T17RewiredStandaloneInputModule module,T17EventSystem events,GameObject target)
        {
            if(target==null||!target.activeInHierarchy)return;
            // DisableMouse restores these native references after ClearSelection.
            // They must point at the new row before the first move/submit is read.
            AccessTools.Field(typeof(T17RewiredStandaloneInputModule),"m_LastMouseHoveredObject").SetValue(module,target);
            AccessTools.Field(typeof(T17RewiredStandaloneInputModule),"m_LastControllerSelected").SetValue(module,target);
            AccessTools.Method(typeof(T17RewiredStandaloneInputModule),"UpdateActiveConfig").Invoke(module,null);
            events.SetSelectedGameObject(target);
        }
    }
    internal sealed class MenuFocusTarget:MonoBehaviour,IPointerEnterHandler,IPointerExitHandler,ISelectHandler,IDeselectHandler,IMoveHandler
    {
        internal MenuFocusMemory Memory;
        internal Action<int> Adjust;
        internal Action<bool> Selected;
        private GameObject _highlight;private T17EventSystem _events;
        internal void Configure(MenuFocusMemory memory,RectTransform area,T17EventSystem events,bool highlight)
        {
            Memory=memory;_events=events;
            if(!highlight)return;
            _highlight=UiFactory.Node("TE2_Focus",area);var rect=(RectTransform)_highlight.transform;
            rect.anchorMin=Vector2.zero;rect.anchorMax=Vector2.one;rect.offsetMin=rect.offsetMax=Vector2.zero;
            UiFactory.Image(_highlight,null,new Color(1f,.85f,.15f,.32f),false);_highlight.SetActive(false);
        }
        private bool IsSelected {get{return _events!=null&&_events.currentSelectedGameObject==gameObject;}}
        internal void Pointer(bool entered)
        {var selectable=GetComponent<Selectable>();if(entered&&Memory!=null&&(selectable==null||selectable.interactable))Memory.Last=gameObject;if(_highlight!=null)_highlight.SetActive(entered||IsSelected);}
        public void OnPointerEnter(PointerEventData data)
        {var nested=data.pointerEnter!=null?data.pointerEnter.GetComponentInParent<T17Button>():null;if(nested==null||nested.gameObject==gameObject)Pointer(true);}
        public void OnPointerExit(PointerEventData data){Pointer(false);}
        public void OnSelect(BaseEventData data){if(Memory!=null)Memory.Last=gameObject;if(_highlight!=null)_highlight.SetActive(true);if(Selected!=null)Selected(true);}
        public void OnDeselect(BaseEventData data){if(_highlight!=null)_highlight.SetActive(false);if(Selected!=null)Selected(false);}
        public void OnMove(AxisEventData data)
        {if(Adjust!=null&&(data.moveDir==MoveDirection.Left||data.moveDir==MoveDirection.Right)){Adjust(data.moveDir==MoveDirection.Left?-1:1);data.Use();}}
        private void OnDisable(){if(_highlight!=null)_highlight.SetActive(false);}
    }
    internal sealed class MenuFocusPointer:MonoBehaviour,IPointerEnterHandler,IPointerExitHandler
    {
        internal MenuFocusTarget Target;
        public void OnPointerEnter(PointerEventData data){if(Target!=null)Target.Pointer(true);}
        public void OnPointerExit(PointerEventData data){if(Target!=null)Target.Pointer(false);}
    }
}
