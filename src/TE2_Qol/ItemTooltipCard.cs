using UnityEngine;
using UnityEngine.EventSystems;

namespace TE2_Qol
{
    // 只有悬停信息，不挂 InventoryItem，避免误触转移、购买或长按制作。
    internal sealed class ItemTooltipCard:MonoBehaviour,IPointerEnterHandler,IPointerExitHandler
    {
        internal ItemTooltipDetails Owner;
        internal ItemData Item;
        internal CraftIngredientNames Craft;
        private UnityEngine.UI.Outline _selection;
        internal void SelectController(bool selected)
        {
            if(_selection==null&&selected){_selection=gameObject.AddComponent<UnityEngine.UI.Outline>();_selection.effectColor=Color.yellow;_selection.effectDistance=new Vector2(3,-3);}
            if(_selection!=null)_selection.enabled=selected;
        }
        public void OnPointerEnter(PointerEventData eventData)
        {ItemTooltipDetails.ObservePointer(eventData.position);if(Owner!=null&&Item!=null&&!Owner.ControllerPinned&&(Owner.TrackingGamer==null||!T17RewiredStandaloneInputModule.IsControllerDrivingInput(Owner.TrackingGamer)))Owner.OpenChild(this);}
        public void OnPointerExit(PointerEventData eventData)
        {if(Owner!=null)Owner.CloseChildIfOutside(this,eventData.position);}
    }
}
