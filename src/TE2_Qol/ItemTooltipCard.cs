using UnityEngine;
using UnityEngine.EventSystems;

namespace TE2_Qol
{
    // 只有悬停信息，不挂 InventoryItem，避免误触转移、购买或长按制作。
    internal sealed class ItemTooltipCard:MonoBehaviour,IPointerEnterHandler,IPointerExitHandler
    {
        internal ItemTooltipDetails Owner;
        internal ItemData Item;
        public void OnPointerEnter(PointerEventData eventData)
        {ItemTooltipDetails.ObservePointer(eventData.position);if(Owner!=null&&Item!=null)Owner.OpenChild(this);}
        public void OnPointerExit(PointerEventData eventData)
        {if(Owner!=null)Owner.CloseChildIfOutside(this,eventData.position);}
    }
}
