using UnityEngine;

namespace TE2_Qol
{
    // 在射线选择目标之前排除提示框下面的物品格，避免先选中相邻按钮再尝试拦截提示。
    internal sealed class ItemTooltipUnderlayFilter:MonoBehaviour,ICanvasRaycastFilter
    {
        private InventoryItem _slot;
        private RectTransform _rect;
        internal void Initialize(InventoryItem slot){_slot=slot;_rect=slot.transform as RectTransform;}
        public bool IsRaycastLocationValid(Vector2 screenPoint,Camera eventCamera)
        {
            if(_slot==null)return true;
            // 原生 Content/Smoke 比格子大，且仍参与射线检测。裁剪输入到格子边框，
            // 否则图像伸出部分会盖住网格 spacing，甚至提前命中相邻物品。
            if(_rect!=null&&!RectTransformUtility.RectangleContainsScreenPoint(_rect,screenPoint,eventCamera))return false;
            return !ItemTooltipDetails.BlocksInventoryHit(_slot,screenPoint);
        }
    }
}
