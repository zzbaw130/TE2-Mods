using System;
using HarmonyLib;
using UnityEngine;
using UnityEngine.UI;

namespace TE2_Qol
{
    // 直接复用 Desk/Drawer、Hidden Compartment 下的 Backer、Title、ItemList。
    internal static class DeskLayout
    {
        private const int Columns = 6;
        private const float Margin = 16f;
        private const float HeaderHeight = 48f;
        private const float HeaderGap = 12f;
        private const float SectionGap = 20f;
        private const float CellGap = 6f;

        public static void Apply(DeskMenu desk, string reason)
        {
            if (desk == null) return;
            try
            {
                var drawerGo = Traverse.Create(desk).Field("m_DrawerParent").GetValue<GameObject>();
                var hiddenGo = Traverse.Create(desk).Field("m_HiddenCompartementParent").GetValue<GameObject>();
                var root = desk.transform as RectTransform;
                if (drawerGo == null || hiddenGo == null || root == null) return;
                var drawerGrid = drawerGo.GetComponentInChildren<T17GridLayoutGroup>(true);
                var hiddenGrid = hiddenGo.GetComponentInChildren<T17GridLayoutGroup>(true);
                if (drawerGrid == null || hiddenGrid == null) return;
                SlotExpander.Expand(hiddenGo.transform, Mathf.Max(1, Plugin.DeskHiddenSlots.Value), "DeskMenu.hidden");
                var drawerItems = drawerGo.GetComponentsInChildren<InventoryItem>(true);
                var allHiddenItems = hiddenGo.GetComponentsInChildren<InventoryItem>(true);
                int visibleCount = Mathf.Min(Mathf.Max(1, Plugin.DeskHiddenSlots.Value), allHiddenItems.Length);
                var hiddenItems = new InventoryItem[visibleCount];
                Array.Copy(allHiddenItems, hiddenItems, visibleCount);
                for (int i = 0; i < allHiddenItems.Length; i++)
                {
                    allHiddenItems[i].gameObject.SetActive(i < visibleCount);
                    if (i >= visibleCount) allHiddenItems[i].SetItemContentImage(null, true, true, false, false, true);
                }
                Traverse.Create(desk).Field("m_HiddenItems").SetValue(hiddenItems);
                Traverse.Create(desk).Field("m_HiddenPassThroughNavigations").SetValue(
                    hiddenGo.GetComponentsInChildren<T17_PassThroughNavigation>(true));

                // Desk 与 MenuBody 填满同一个 PanelBacker，不能遍历其他未激活页面找背景。
                Rect panel = root.rect;
                Rect drawerBounds = BoundsIn(root, drawerGo.transform as RectTransform);
                if (panel.height < 300f || drawerBounds.width < 100f) return;
                float left = Mathf.Max(drawerBounds.xMin, panel.xMin + Margin);
                float right = Mathf.Min(drawerBounds.xMax, panel.xMax - Margin);
                float top = panel.yMax - Margin;
                if (desk.m_MenuBody != null && desk.m_MenuBody.m_MenuTitle != null)
                {
                    Rect title = BoundsIn(root, desk.m_MenuBody.m_MenuTitle.transform as RectTransform);
                    top = Mathf.Min(top, title.yMin - Margin);
                }
                float bottom = panel.yMin + Margin;
                float width = right - left;
                int drawerRows = Mathf.Max(1, Mathf.CeilToInt(drawerItems.Length / (float)Columns));
                int hiddenRows = Mathf.Max(1, Mathf.CeilToInt(hiddenItems.Length / (float)Columns));
                int allRows = drawerRows + hiddenRows;
                float fixedHeight = 2f * (HeaderHeight + HeaderGap) + SectionGap + (allRows - 2) * CellGap;
                float cell = Mathf.Min(122f, (width - (Columns - 1) * CellGap) / Columns,
                    (top - bottom - fixedHeight) / allRows);
                if (cell < 16f) return;

                LayoutHeader(drawerGo.transform, root, new Rect(left, top - HeaderHeight, width, HeaderHeight));
                float drawerTop = top - HeaderHeight - HeaderGap;
                float drawerHeight = drawerRows * cell + (drawerRows - 1) * CellGap;
                LayoutGrid(drawerGrid, drawerItems, root,
                    new Rect(left, drawerTop - drawerHeight, width, drawerHeight), cell);
                float hiddenTop = drawerTop - drawerHeight - SectionGap;
                LayoutHeader(hiddenGo.transform, root, new Rect(left, hiddenTop - HeaderHeight, width, HeaderHeight));
                float hiddenGridTop = hiddenTop - HeaderHeight - HeaderGap;
                float hiddenHeight = hiddenRows * cell + (hiddenRows - 1) * CellGap;
                LayoutGrid(hiddenGrid, hiddenItems, root,
                    new Rect(left, hiddenGridTop - hiddenHeight, width, hiddenHeight), cell);
                Plugin.Log.LogInfo(string.Format(
                    "[desk] {0}: native panel={1} cell={2:F1} drawer={3}x6 hidden={4}x6 slots={5} bottom={6:F1} >= {7:F1}",
                    reason, panel, cell, drawerRows, hiddenRows, hiddenItems.Length,
                    hiddenGridTop - hiddenHeight, bottom));
            }
            catch (Exception e)
            {
                Plugin.Log.LogError("[desk] layout failed: " + e);
            }
        }

        private static Rect BoundsIn(RectTransform root, RectTransform target)
        {
            var corners = new Vector3[4];
            target.GetWorldCorners(corners);
            Vector3 min = root.InverseTransformPoint(corners[0]);
            Vector3 max = root.InverseTransformPoint(corners[2]);
            return Rect.MinMaxRect(min.x, min.y, max.x, max.y);
        }

        private static void LayoutHeader(Transform section, RectTransform root, Rect area)
        {
            // 两者是兄弟节点；Title 的原生矩形很窄，不能用其中心点猜测 Backer。
            var backer = section.Find("Backer") as RectTransform;
            var title = section.Find("Title") as RectTransform;
            if (backer != null) Place(backer, root, area);
            if (title != null)
            {
                Place(title, root, new Rect(area.xMin + 12f, area.yMin + 2f,
                    area.width - 24f, area.height - 4f));
            }
        }

        private static void LayoutGrid(T17GridLayoutGroup grid, InventoryItem[] items,
            RectTransform root, Rect area, float cell)
        {
            var rect = grid.transform as RectTransform;
            Place(rect, root, area);
            grid.constraint = T17GridLayoutGroup.Constraint.FixedColumnCount;
            grid.constraintCount = Columns;
            grid.startAxis = T17GridLayoutGroup.Axis.Horizontal;
            grid.startCorner = T17GridLayoutGroup.Corner.UpperLeft;
            grid.childAlignment = TextAnchor.UpperCenter;
            grid.cellSize = new Vector2(cell, cell);
            grid.spacing = new Vector2(CellGap, CellGap);
            grid.scalingFactor = Vector2.one;
            grid.scaleAspect = true;
            grid.ourPadding = new RectOffset(0, 0, 0, 0);
            grid.padding = new RectOffset(0, 0, 0, 0);
            grid.resizeToFitChildren = false;
            grid.enabled = true;
            // 槽位继续交给原生布局组件驱动，保留原版精灵、字体和交互组件。
            grid.ForceRefresh();
            LayoutRebuilder.ForceRebuildLayoutImmediate(rect);
            UiFactory.WireNavigation(items, Columns);
        }

        private static void Place(RectTransform target, RectTransform root, Rect area)
        {
            // 只定位本节的标题和网格容器，不修改原版槽位层级或全局菜单布局。
            var element = target.GetComponent<LayoutElement>();
            if (element == null) element = target.gameObject.AddComponent<LayoutElement>();
            element.ignoreLayout = true;
            var parent = target.parent as RectTransform;
            Vector3 topLeft = parent.InverseTransformPoint(root.TransformPoint(new Vector3(area.xMin, area.yMax, 0f)));
            Vector3 bottomRight = parent.InverseTransformPoint(root.TransformPoint(new Vector3(area.xMax, area.yMin, 0f)));
            target.anchorMin = parent.pivot;
            target.anchorMax = parent.pivot;
            target.pivot = new Vector2(0f, 1f);
            target.localScale = Vector3.one;
            target.sizeDelta = new Vector2(bottomRight.x - topLeft.x, topLeft.y - bottomRight.y);
            target.anchoredPosition = new Vector2(topLeft.x, topLeft.y);
        }
    }
}
