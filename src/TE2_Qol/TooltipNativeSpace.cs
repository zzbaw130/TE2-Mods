using UnityEngine;
namespace TE2_Qol
{
    internal static class TooltipNativeSpace
    {
        internal static Vector3 Place(BaseTooltip tooltip,Transform nativeParent,Transform overlay,Player player)
        {
            var root=tooltip.transform;
            // Match InventoryItem.DisplayToolTip: native split scale is LOCAL to
            // the item's menu, whose own IGM scale must also remain in effect.
            root.SetParent(nativeParent,false);
            if(player!=null)tooltip.SetCameraBinding(player.m_PlayerCameraManagerBindingID);
            tooltip.SetLocalScaleSplit();
            // Only lift the result out of the menu; never reset its local scale
            // in the overlay or inherit the previous pooled tooltip's fitted size.
            if(overlay!=null&&root.parent!=overlay)root.SetParent(overlay,true);
            return root.localScale;
        }
    }
}
