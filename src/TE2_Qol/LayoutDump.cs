using System;
using UnityEngine;

namespace TE2_Qol
{
    /// <summary>把 C 页相关节点的真实世界矩形打成一行日志，便于定位错位。</summary>
    internal static class LayoutDump
    {
        public static void Run(Component menu)
        {
            try
            {
                if (menu == null)
                {
                    return;
                }

                Plugin.Log.LogInfo("[dump] menu=" + Path(menu.transform) + " rect=" + Describe(menu.transform as RectTransform));

                Transform vp = Find(menu.transform, "QoL_Viewport");
                Transform hand = Find(menu.transform, "QoL_HandSlot");
                Transform list = Find(menu.transform, "QoL_Content");

                Plugin.Log.LogInfo("[dump] viewport=" + Describe(vp as RectTransform) + " path=" + Path(vp));
                Plugin.Log.LogInfo("[dump] handhost=" + Describe(hand as RectTransform) + " path=" + Path(hand));
                Plugin.Log.LogInfo("[dump] content=" + Describe(list as RectTransform) + " path=" + Path(list));

                Transform equipped = Find(menu.transform, "EQUIPED");
                if (equipped != null)
                {
                    Plugin.Log.LogInfo("[dump] equippedSlot=" + Describe(equipped as RectTransform) + " path=" + Path(equipped));
                }

                var slots = menu.GetComponentsInChildren<InventoryItem>(true);
                int shown = 0;
                for (int i = 0; i < slots.Length && shown < 3; i++)
                {
                    if (slots[i] == null || !slots[i].gameObject.activeInHierarchy)
                    {
                        continue;
                    }
                    Plugin.Log.LogInfo("[dump] slot[" + i + "]=" + Describe(slots[i].transform as RectTransform) + " path=" + Path(slots[i].transform));
                    shown++;
                }
            }
            catch (Exception e)
            {
                Plugin.Log.LogWarning("[dump] failed: " + e.Message);
            }
        }

        private static Transform Find(Transform root, string namePart)
        {
            if (root == null)
            {
                return null;
            }
            var all = root.GetComponentsInChildren<Transform>(true);
            for (int i = 0; i < all.Length; i++)
            {
                if (all[i] != null && all[i].name.IndexOf(namePart, StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    return all[i];
                }
            }
            return null;
        }

        private static string Describe(RectTransform rt)
        {
            if (rt == null)
            {
                return "<null>";
            }
            var c = new Vector3[4];
            rt.GetWorldCorners(c);
            return string.Format("active={0} self={1} pos=({2:F0},{3:F0}) size=({4:F0},{5:F0}) world=[{6:F0},{7:F0}]-[{8:F0},{9:F0}]",
                rt.gameObject.activeInHierarchy, rt.gameObject.activeSelf,
                rt.anchoredPosition.x, rt.anchoredPosition.y,
                rt.rect.width, rt.rect.height,
                c[0].x, c[0].y, c[2].x, c[2].y);
        }

        private static string Path(Transform t)
        {
            if (t == null)
            {
                return "<null>";
            }
            string p = t.name;
            Transform cur = t.parent;
            int guard = 0;
            while (cur != null && guard++ < 10)
            {
                p = cur.name + "/" + p;
                cur = cur.parent;
            }
            return p;
        }
    }
}
