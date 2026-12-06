using UnityEngine;
namespace TE2_Qol
{
    internal static class MapNameLayout
    {
        internal static Rect BoundsIn(RectTransform root,RectTransform item,Vector3[] corners)
        {
            item.GetWorldCorners(corners);
            var min=root.InverseTransformPoint(corners[0]);var max=root.InverseTransformPoint(corners[2]);
            return Rect.MinMaxRect(min.x,min.y,max.x,max.y);
        }
        internal static Vector2 ClampOffset(Rect item,Rect safe)
        {return new Vector2(item.xMin<safe.xMin?safe.xMin-item.xMin:item.xMax>safe.xMax?safe.xMax-item.xMax:0,item.yMin<safe.yMin?safe.yMin-item.yMin:item.yMax>safe.yMax?safe.yMax-item.yMax:0);}
    }
}
