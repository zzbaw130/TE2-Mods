using UnityEngine;
namespace TE2_ModMenu
{
    internal static class MenuGeometry
    {
        internal static Rect BoundsIn(RectTransform root,RectTransform item){return ModTab.BoundsIn(root,item);}
        internal static bool Same(Rect a,Rect b){return (a.position-b.position).sqrMagnitude<.01f&&(a.size-b.size).sqrMagnitude<.01f;}
        internal static void Place(RectTransform target,RectTransform space,Rect area)
        {
            target.anchorMin=space.pivot;target.anchorMax=space.pivot;target.pivot=new Vector2(0,1);
            target.sizeDelta=area.size;target.anchoredPosition=new Vector2(area.xMin,area.yMax);
        }
    }
}
