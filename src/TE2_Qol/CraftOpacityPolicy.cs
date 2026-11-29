using System;

namespace TE2_Qol
{
    internal static class CraftOpacityPolicy
    {
        // 原版 InventoryItem.SetItemContentImage 的 faded / hidden 分支使用 0.25。
        internal const float Minimum=0.25f;
        internal const float Maximum=1f;
        internal const double Step=0.05;

        internal static float Clamp(float opacity)
        {
            return float.IsNaN(opacity)?Minimum:Math.Max(Minimum,Math.Min(Maximum,opacity));
        }
        internal static float Alpha(float opacity,bool hidden,bool hasMaterials)
        {
            return !hidden&&hasMaterials?Maximum:Clamp(opacity);
        }
        internal static bool HighlightEnabled(float opacity,bool configured)
        {
            return opacity==Maximum||configured;
        }
        internal static bool Highlight(float opacity,bool configured,bool craftable)
        {
            return HighlightEnabled(opacity,configured)&&craftable;
        }
    }
}
