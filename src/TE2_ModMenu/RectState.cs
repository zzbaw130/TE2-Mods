using UnityEngine;
using UnityEngine.UI;
namespace TE2_ModMenu
{
    internal sealed class RectState
    {
        internal readonly RectTransform Target;
        private readonly Transform _parent;
        private readonly int _sibling;
        private readonly Vector2 _min, _max, _pivot, _size;
        private readonly Vector3 _position;
        private readonly Vector3 _scale;
        private readonly Quaternion _rotation;
        private readonly bool _hadLayoutElement, _ignoredLayout;
        internal RectState(RectTransform target)
        {
            Target=target; _parent=target.parent; _sibling=target.GetSiblingIndex();
            _min=target.anchorMin; _max=target.anchorMax; _pivot=target.pivot;
            _size=target.sizeDelta; _position=target.anchoredPosition3D; _scale=target.localScale;_rotation=target.localRotation;
            var element=target.GetComponent<LayoutElement>();_hadLayoutElement=element!=null;
            if(element!=null)_ignoredLayout=element.ignoreLayout;
        }
        internal void Restore()
        {
            if(Target==null || _parent==null)return;
            Target.SetParent(_parent,false); Target.SetSiblingIndex(_sibling);
            CopyLayoutTo(Target);
        }
        internal void CopyLayoutTo(RectTransform target)
        {
            target.anchorMin=_min; target.anchorMax=_max; target.pivot=_pivot;
            target.sizeDelta=_size; target.anchoredPosition3D=_position; target.localScale=_scale;target.localRotation=_rotation;
            var element=target.GetComponent<LayoutElement>();
            if(element!=null){if(_hadLayoutElement)element.ignoreLayout=_ignoredLayout;else Object.DestroyImmediate(element);}
        }
    }
}
