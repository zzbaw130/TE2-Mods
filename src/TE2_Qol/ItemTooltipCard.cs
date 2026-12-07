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
        private UnityEngine.UI.Image _image;
        private Sprite _normal,_highlight;
        private Color _normalColor,_highlightColor;
        private bool _selected;
        private GameObject _controllerFocus;
        internal GameObject ControllerFocus
        {
            get {
                // Craft ingredient cards also carry native InventoryItem/buttons.
                // Focus a child without native selection/submit handlers.
                if(_controllerFocus==null){_controllerFocus=new GameObject("TE2_TooltipFocus");_controllerFocus.transform.SetParent(transform,false);}
                return _controllerFocus;
            }
        }
        internal void ConfigureSelection(UnityEngine.UI.Image image,Sprite highlight,Color color)
        {
            SelectController(false);_image=image;if(image==null)return;
            _normal=image.overrideSprite;_normalColor=image.color;_highlight=highlight;_highlightColor=color;
        }
        internal void SelectController(bool selected)
        {
            if(_image==null&&selected){
                var slot=GetComponent<InventoryItem>();var image=GetComponent<UnityEngine.UI.Image>();
                if(image!=null){var button=slot!=null?slot.InteractableElement:null;var sprite=button!=null?button.spriteState.highlightedSprite:null;
                    var color=button!=null&&button.transition==UnityEngine.UI.Selectable.Transition.ColorTint?button.colors.highlightedColor*button.colors.colorMultiplier:Color.white;
                    ConfigureSelection(image,sprite,sprite==null&&color==Color.white?Color.yellow:color);}
            }
            if(_image==null||!selected&&!_selected)return;
            _image.overrideSprite=selected?(_highlight!=null?_highlight:_normal):_normal;_image.color=selected?_highlightColor:_normalColor;_selected=selected;
        }
        public void OnPointerEnter(PointerEventData eventData)
        {ItemTooltipDetails.ObservePointer(eventData.position);if(Owner!=null&&Item!=null&&!Owner.ControllerPinned&&(Owner.TrackingGamer==null||!T17RewiredStandaloneInputModule.IsControllerDrivingInput(Owner.TrackingGamer)))Owner.OpenChild(this);}
        public void OnPointerExit(PointerEventData eventData)
        {if(Owner!=null)Owner.CloseChildIfOutside(this,eventData.position);}
    }
}
