using TE2_ModMenu;
using UnityEngine;
namespace TE2_BetterKBM
{
    internal static class PointerTools
    {
        internal static Camera CameraFor(RectTransform rect)
        {var canvas=rect.GetComponentInParent<Canvas>();return canvas!=null&&canvas.renderMode!=RenderMode.ScreenSpaceOverlay?canvas.worldCamera:null;}
        internal static bool Tooltip(GameObject hit)
        {
            for(var current=hit!=null?hit.transform:null;current!=null;current=current.parent)
                foreach(var component in current.GetComponents<MonoBehaviour>())if(component!=null&&(component.GetType().Name=="ItemTooltipCard"||component.GetType().Name=="CraftIngredientNames"))return true;
            return false;
        }
    }
}
