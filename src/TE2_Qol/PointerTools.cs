using TE2_ModMenu;
using UnityEngine;
namespace TE2_Qol
{
    internal static class PointerTools
    {
        internal static Camera CameraFor(RectTransform rect)
        {var canvas=rect.GetComponentInParent<Canvas>();return canvas!=null&&canvas.renderMode!=RenderMode.ScreenSpaceOverlay?canvas.worldCamera:null;}
        internal static bool Tooltip(GameObject hit)
        {
            return hit!=null&&(hit.GetComponentInParent<ItemTooltipCard>()!=null||hit.GetComponentInParent<CraftIngredientNames>()!=null);
        }
    }
}
