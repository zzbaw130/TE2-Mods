using System;
using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;
using UnityEngine.UI;

namespace TE2_Qol
{
    /// <summary>
    /// 完全接管 PlayerInventoryMenu 的填充逻辑：
        /// 8 格一行，在制作页右侧独立布局，滚轮按行滚动。
    /// </summary>
    internal static class InventoryPaging
    {
        internal const int SlotsPerPage = 8;
        private const float Gap = 4f;

        private static readonly Dictionary<int, int> PageOf = new Dictionary<int, int>();
        private static readonly Dictionary<int, Controls> ControlOf = new Dictionary<int, Controls>();
        private static readonly HashSet<int> LoggedOnce = new HashSet<int>();
        private static readonly Dictionary<int, float> SpanOf = new Dictionary<int, float>();
        private static readonly Dictionary<int, float> BaseYOf = new Dictionary<int, float>();
        private static readonly HashSet<int> LaidOut = new HashSet<int>();

        private class Controls
        {
            public GameObject Root;
            public T17Text Label;
            public T17Image[] PrevIcons = new T17Image[0];
            public T17Image[] NextIcons = new T17Image[0];
        }

        // ── 平铺 + 滚动容器 ──────────────────────────────────────────
        private static readonly Dictionary<int, float> ScrollOf = new Dictionary<int, float>();
        private static readonly Dictionary<int, int> RowsOf = new Dictionary<int, int>();
        private static readonly Dictionary<int, int> RowsVisibleOf = new Dictionary<int, int>();
        private static readonly Dictionary<int, int> RowOffsetOf = new Dictionary<int, int>();
        private static readonly Dictionary<int, InventoryItem> HandOf = new Dictionary<int, InventoryItem>();
        private static readonly HashSet<int> HandDetached = new HashSet<int>();
        private static readonly HashSet<int> PendingLayout = new HashSet<int>();
        private static readonly Dictionary<int, float> ContentHOf = new Dictionary<int, float>();
        private static readonly Dictionary<int, float> ViewHOf = new Dictionary<int, float>();
        private static readonly Dictionary<int, RectTransform> ContentOf = new Dictionary<int, RectTransform>();
        private static readonly Dictionary<int, float> StepOf = new Dictionary<int, float>();

        private static readonly Dictionary<int, ScrollRect> ScrollRectOf = new Dictionary<int, ScrollRect>();
        private static readonly Dictionary<int, RectTransform> ViewRectOf = new Dictionary<int, RectTransform>();
        private static readonly HashSet<int> PanelBuilt = new HashSet<int>();
        private static readonly Dictionary<int, InventoryItem[]> ItemsOf = new Dictionary<int, InventoryItem[]>();


        /// <summary>把物品栏包进一个 ScrollRect：视口严格等于原物品栏区域。</summary>
        private static RectTransform EnsureScroll(int id, RectTransform itemList, float step, int rows)
        {
            Transform host = itemList.parent;
            if (host == null)
            {
                return null;
            }

            ScrollRect sr;
            if (ScrollRectOf.TryGetValue(id, out sr) && sr != null)
            {
                var c = sr.content;
                c.sizeDelta = new Vector2(c.sizeDelta.x, rows * step - Gap);
                return c;
            }

            // 视口：MenuPanel 下新建，几何完全复制原物品栏
            GameObject viewportGo = UiFactory.Node("QoL_Viewport", host);
            var vp = viewportGo.GetComponent<RectTransform>();
            vp.anchorMin = itemList.anchorMin;
            vp.anchorMax = itemList.anchorMax;
            vp.pivot = itemList.pivot;
            vp.sizeDelta = itemList.sizeDelta;
            vp.anchoredPosition = itemList.anchoredPosition;

            var img = viewportGo.AddComponent<T17Image>();
            img.color = new Color(0f, 0f, 0f, 0f);
            img.raycastTarget = true;
            viewportGo.AddComponent<RectMask2D>();

            // 内容
            GameObject contentGo = UiFactory.Node("QoL_Content", viewportGo.transform);
            var content = contentGo.GetComponent<RectTransform>();
            content.anchorMin = new Vector2(0f, 1f);
            content.anchorMax = new Vector2(1f, 1f);
            content.pivot = new Vector2(0.5f, 1f);
            content.anchoredPosition = Vector2.zero;
            content.sizeDelta = new Vector2(0f, rows * step - Gap);

            // 原物品栏挂进内容
            itemList.SetParent(content, false);
            itemList.anchorMin = new Vector2(0f, 0f);
            itemList.anchorMax = new Vector2(1f, 1f);
            itemList.pivot = new Vector2(0.5f, 1f);
            itemList.offsetMin = Vector2.zero;
            itemList.offsetMax = Vector2.zero;

            // 视口叠在原物品栏位置（同父级、同几何）
            viewportGo.transform.SetSiblingIndex(itemList.parent.parent != null ? host.childCount - 1 : host.childCount - 1);

            sr = viewportGo.AddComponent<ScrollRect>();
            sr.content = content;
            sr.viewport = vp;
            sr.horizontal = false;
            sr.vertical = true;
            sr.movementType = ScrollRect.MovementType.Clamped;
            sr.scrollSensitivity = 40f;
            ScrollRectOf[id] = sr;

            Plugin.Log.LogInfo("[paging] scroll detail: viewport " + UiFactory.Describe(vp) + " mask=" + (viewportGo.GetComponent<RectMask2D>() != null) + " contentH=" + (rows * step - Gap).ToString("F0") + " itemList=" + UiFactory.Describe(itemList));
            Log(string.Format("id={0} scroll built: viewport {1:F0}x{2:F0} at ({3:F0},{4:F0}), content {5:F0}",
                id, vp.sizeDelta.x, vp.sizeDelta.y, vp.anchoredPosition.x, vp.anchoredPosition.y, rows * step - Gap));
            return content;
        }

        // ── ≤2 行：原地平铺 ────────────────────────────────────────
        private static void PlainTile(int id, RectTransform itemList, InventoryItem[] items,
            ItemContainer container, float cell, float step, int rows)
        {
            var group = itemList.GetComponent<LayoutGroup>();
            if (group != null && group.enabled)
            {
                group.enabled = false;
            }

            float totalH = rows * step - Gap;
            float topY = totalH * 0.5f - cell * 0.5f;
            float totalW = SlotsPerPage * cell + (SlotsPerPage - 1) * Gap;
            float startX = -totalW * 0.5f + cell * 0.5f;
            var behaviour = Traverse.Create(items.Length > 0 ? items[0].gameObject : null);

            for (int i = 0; i < items.Length; i++)
            {
                var slot = items[i];
                if (slot == null)
                {
                    continue;
                }
                if (i >= rows * SlotsPerPage)
                {
                    slot.gameObject.SetActive(false);
                    continue;
                }
                slot.gameObject.SetActive(true);
                int row = i / SlotsPerPage;
                int col = i % SlotsPerPage;
                var rt = slot.transform as RectTransform;
                if (rt != null)
                {
                    rt.anchorMin = new Vector2(0.5f, 0.5f);
                    rt.anchorMax = new Vector2(0.5f, 0.5f);
                    rt.pivot = new Vector2(0.5f, 0.5f);
                    rt.sizeDelta = new Vector2(cell, cell);
                    rt.anchoredPosition = new Vector2(startX + col * step, topY - row * step);
                }
                FillSlot(slot, container, i);
            }

            Log(string.Format("id={0} plain tile: rows={1} cell={2:F0} totalH={3:F0}", id, rows, cell, totalH));
        }

        private static void FillSlot(InventoryItem slot, ItemContainer container, int index)
        {
            Item item = index < container.m_MaxSize ? container.GetItem(index) : null;
            if (item != null && item.m_ItemData != null)
            {
                slot.SetItemContentImage(item.m_ItemData.m_ItemUIImage, true, true, false, false, true);
                slot.SetItem(item);
            }
            else
            {
                slot.SetItemContentImage(null, true, true, false, false, true);
                slot.StopSmoke();
            }
        }

        // ── >2 行：搬到制作页右侧，用滚动容器 ──────────────────────
        /// <summary>
        /// 视口跟随菜单显示/隐藏，但不参与原版布局；所有边界转换到菜单本地坐标。
        /// 左贴制作页右沿，上贴警戒星级下沿，右下贴 SafeZone。
        /// </summary>
        private static RectTransform EnsureScrollRight(int id, PlayerInventoryMenu menu, RectTransform gridParent, float step, int rows)
        {
            RectTransform root = menu.transform as RectTransform;
            if (root == null)
            {
                Log("id=" + id + " no menu root");
                return null;
            }

            RectTransform content;
            if (ContentOf.TryGetValue(id, out content) && content != null)
            {
                content.sizeDelta = new Vector2(content.sizeDelta.x, rows * step - Gap);
                return content;
            }

            var safeZone = root.parent != null ? root.parent.parent as RectTransform : null;
            if (safeZone == null)
            {
                safeZone = root.parent as RectTransform;
            }
            if (safeZone == null)
            {
                Log("id=" + id + " no safezone");
                return null;
            }

            float space = Mathf.Max(0f, Plugin.PanelSpace.Value);

            // HUD 与菜单可能处于不同 Canvas，先转到菜单坐标再计算间距。
            float starBottomLocal = float.MinValue;
            string topSource = "<fallback>";
            var alertHud = UnityEngine.Object.FindObjectOfType<AlertnessStarHUD>();
            if (alertHud != null)
            {
                var starArr = Traverse.Create(alertHud).Field("m_StarArray").GetValue<T17Image[]>();
                if (starArr != null)
                {
                    for (int i = 0; i < starArr.Length; i++)
                    {
                        var simg = starArr[i];
                        if (simg == null)
                        {
                            continue;
                        }
                        var srt = simg.transform as RectTransform;
                        if (srt == null || srt.rect.height < 1f)
                        {
                            continue;
                        }
                        float y = root.InverseTransformPoint(srt.TransformPoint(new Vector3(0f, srt.rect.yMin, 0f))).y;
                        if (y > starBottomLocal)
                        {
                            starBottomLocal = y;
                            topSource = "AlertnessStarHUD/" + srt.name;
                        }
                    }
                }
            }

            var szCorners = new Vector3[4];
            safeZone.GetWorldCorners(szCorners);

            float left = root.rect.xMax + space;
            float right = root.InverseTransformPoint(szCorners[2]).x - space;
            float bottom = root.InverseTransformPoint(szCorners[0]).y + space;
            float top = starBottomLocal > float.MinValue
                ? starBottomLocal - space : root.rect.yMax + 2f * step;

            float w = right - left;
            float h = top - bottom;
            if (w < 120f || h < 80f)
            {
                Log(string.Format("id={0} scroll area too small {1:F0}x{2:F0}", id, w, h));
                return null;
            }

            float ax = left - root.rect.xMin;
            float ay = bottom - root.rect.yMin;

            GameObject vpGo = UiFactory.Node("QoL_Viewport", root);
            // HorizontalLayoutGroup 会在菜单激活时重建布局，不能让它驱动视口。
            vpGo.AddComponent<LayoutElement>().ignoreLayout = true;
            var vp = vpGo.GetComponent<RectTransform>();
            vp.anchorMin = new Vector2(0f, 0f);
            vp.anchorMax = new Vector2(0f, 0f);
            vp.pivot = new Vector2(0f, 0f);
            vp.sizeDelta = new Vector2(w, h);
            vp.anchoredPosition = new Vector2(ax, ay);

            var img = vpGo.AddComponent<T17Image>();
            img.color = new Color(0f, 0f, 0f, 0f);
            img.raycastTarget = true;

            GameObject contentGo = UiFactory.Node("QoL_Content", vpGo.transform);
            content = contentGo.GetComponent<RectTransform>();
            content.anchorMin = new Vector2(0f, 1f);
            content.anchorMax = new Vector2(1f, 1f);
            content.pivot = new Vector2(0.5f, 1f);
            content.anchoredPosition = Vector2.zero;
            content.sizeDelta = new Vector2(0f, rows * step - Gap);

            ViewRectOf[id] = vp;
            ContentOf[id] = content;
            ContentHOf[id] = rows * step - Gap;
            ViewHOf[id] = h;
            StepOf[id] = step;

            Plugin.Log.LogInfo(string.Format(
                "[paging] id={0} right panel (in '{1}'): vp at ({2:F0},{3:F0}) size={4:F0}x{5:F0} topSrc='{6}' content={7:F0}",
                id, root.name, ax, ay, w, h, topSource, rows * step - Gap));
            return content;
        }

        private static Sprite FindFrameSprite(Transform scope)
        {
            if (scope == null)
            {
                return null;
            }
            var imgs = scope.GetComponentsInChildren<T17Image>(true);
            for (int i = 0; i < imgs.Length; i++)
            {
                if (imgs[i] != null && imgs[i].sprite != null && imgs[i].type == UnityEngine.UI.Image.Type.Sliced)
                {
                    return imgs[i].sprite;
                }
            }
            for (int i = 0; i < imgs.Length; i++)
            {
                if (imgs[i] != null && imgs[i].sprite != null)
                {
                    return imgs[i].sprite;
                }
            }
            return null;
        }

        /// <summary>热键重建：销毁已建 UI 并清空状态，让下一次刷新重新布局。</summary>
        internal static void ResetAll(PlayerInventoryMenu menu)
        {
            if (menu == null)
            {
                return;
            }
            int id = menu.GetInstanceID();

            // 槽位是原菜单的数据引用，销毁自定义容器前必须保留它们。
            var slots = menu.GetComponentsInChildren<InventoryItem>(true);
            for (int i = 0; i < slots.Length; i++)
            {
                if (slots[i] != null)
                {
                    slots[i].transform.SetParent(menu.transform, false);
                }
            }

            GameObject host;
            if (HandHostOf.TryGetValue(id, out host) && host != null)
            {
                UnityEngine.Object.DestroyImmediate(host);
            }
            HandHostOf.Remove(id);

            RectTransform vp;
            if (ViewRectOf.TryGetValue(id, out vp) && vp != null)
            {
                UnityEngine.Object.DestroyImmediate(vp.gameObject);
            }

            PanelBuilt.Remove(id);
            PendingLayout.Remove(id);
            ViewRectOf.Remove(id);
            ContentOf.Remove(id);
            ContentHOf.Remove(id);
            ViewHOf.Remove(id);
            StepOf.Remove(id);
            RowsOf.Remove(id);
            ScrollOf.Remove(id);
            ScrollRectOf.Remove(id);
            RowsVisibleOf.Remove(id);
            RowOffsetOf.Remove(id);
            ItemsOf.Remove(id);
            GridItemsOf.Remove(id);
            HandOf.Remove(id);
            LaidOut.Remove(id);
            LaidOut.Remove(id + 100000);
            LaidOut.Remove(id + 500000);
            LaidOut.Remove(id + 900000);
            LoggedOnce.Remove(id);
            BaseYOf.Remove(id);
            SpanOf.Remove(id);

            Plugin.Log.LogInfo("[paging] state reset for id=" + id);
        }
        private static bool IsHandSlot(InventoryItem item)
        {
            return item != null && item.name.IndexOf("equiped", StringComparison.OrdinalIgnoreCase) >= 0;
        }
        private static readonly Dictionary<int, InventoryItem[]> GridItemsOf = new Dictionary<int, InventoryItem[]>();
        private static readonly Dictionary<int, GameObject> HandHostOf = new Dictionary<int, GameObject>();

        private static void TileScroll(int id, PlayerInventoryMenu menu, InventoryItem[] items, ItemContainer container, Player player)
        {
            // 原版约定表示索引 0 是手持位，普通背包从表示索引 1 开始。
            InventoryItem handSlot = null;
            for (int i = 0; i < items.Length; i++)
            {
                if (IsHandSlot(items[i]))
                {
                    handSlot = items[i];
                    break;
                }
            }
            if (handSlot == null && items.Length > 0)
            {
                handSlot = items[0];
            }
            HandOf[id] = handSlot;

            var grid = new System.Collections.Generic.List<InventoryItem>();
            for (int i = 0; i < items.Length; i++)
            {
                if (items[i] != null && items[i] != handSlot)
                {
                    grid.Add(items[i]);
                }
            }
            var gridItems = grid.ToArray();
            GridItemsOf[id] = gridItems;

            if (gridItems.Length == 0)
            {
                Log("id=" + id + " tile: no slots");
                return;
            }

            RectTransform parent = menu.transform as RectTransform;
            if (parent == null)
            {
                Log("id=" + id + " tile: no parent");
                return;
            }

            var originalLayout = parent.GetComponent<LayoutGroup>();
            if (originalLayout != null)
            {
                originalLayout.enabled = false;
            }

            int capacity = Mathf.Max(SlotsPerPage, container.m_MaxSize);
            if (gridItems.Length < capacity)
            {
                int before = gridItems.Length;
                SlotExpander.Expand(menu.transform, capacity + (handSlot != null ? 1 : 0), "tile", gridItems[gridItems.Length - 1]);
                var grown = menu.GetComponentsInChildren<InventoryItem>(true);
                var rebuilt = new System.Collections.Generic.List<InventoryItem>();
                for (int i = 0; i < grown.Length; i++)
                {
                    if (grown[i] != null && grown[i] != handSlot)
                    {
                        rebuilt.Add(grown[i]);
                    }
                }
                gridItems = rebuilt.ToArray();
                GridItemsOf[id] = gridItems;
                Log(string.Format("id={0} tile: slots {1} -> {2} (capacity {3})", id, before, gridItems.Length, capacity));
            }

            // 保持游戏用于选中、隐藏夹层快捷键与清空操作的原版索引约定。
            var representations = new List<InventoryItem>();
            if (handSlot != null)
            {
                representations.Add(handSlot);
            }
            representations.AddRange(gridItems);
            Traverse.Create(menu).Field("m_InventoryItems").SetValue(representations.ToArray());

            float avail = parent.rect.width > 100f ? parent.rect.width : 828f;
            float cell = Mathf.Clamp((avail - (SlotsPerPage - 1) * Gap) / SlotsPerPage, 30f, Plugin.CellMax.Value);
            float step = cell + Gap;
            int rows = Mathf.CeilToInt(capacity / (float)SlotsPerPage);

            if (!PanelBuilt.Contains(id))
            {
                if (parent.rect.width < 100f || parent.rect.height < 100f)
                {
                    PendingLayout.Add(id);
                    Log(string.Format("id={0} pending: root rect {1:F0}x{2:F0}", id, parent.rect.width, parent.rect.height));
                    return;
                }
                if (EnsureScrollRight(id, menu, parent, step, rows) == null)
                {
                    PendingLayout.Add(id);
                    Log(string.Format("id={0} pending: geometry invalid", id));
                    return;
                }
                PanelBuilt.Add(id);
                PendingLayout.Remove(id);
            }

            RectTransform contentRect;
            if (ContentOf.TryGetValue(id, out contentRect) && contentRect != null)
            {
                int moved = 0;
                for (int gi = 0; gi < gridItems.Length; gi++)
                {
                    var git = gridItems[gi];
                    if (git != null && git.transform.parent != contentRect)
                    {
                        git.transform.SetParent(contentRect, false);
                        moved++;
                    }
                }
                if (moved > 0 && LaidOut.Add(id + 500000))
                {
                    Log(string.Format("id={0} moved {1} slots into QoL_Content", id, moved));
                }
            }


            float viewH;
            ViewHOf.TryGetValue(id, out viewH);
            if (viewH <= 0f)
            {
                viewH = 300f;
            }
            // 槽位以右侧视口为准，既不越过右边缘，也不让最后一行掉出底部。
            int requestedRows = Mathf.Clamp(Plugin.CraftRows.Value, 1, rows);
            if (contentRect != null)
            {
                float widthCell = (contentRect.rect.width - (SlotsPerPage - 1) * Gap) / SlotsPerPage;
                float heightCell = (viewH - (requestedRows - 1) * Gap) / requestedRows;
                cell = Mathf.Max(1f, Mathf.Min(widthCell, heightCell, Mathf.Max(1, Plugin.CellMax.Value)));
                step = cell + Gap;
                contentRect.sizeDelta = new Vector2(0f, rows * step - Gap);
                ContentHOf[id] = rows * step - Gap;
            }
            StepOf[id] = step;
            RowsOf[id] = rows;

            int visibleRows;
            if (!RowsVisibleOf.TryGetValue(id, out visibleRows))
            {
                visibleRows = Mathf.Clamp(Plugin.CraftRows.Value, 1, rows);
                RowsVisibleOf[id] = visibleRows;
                Plugin.Log.LogInfo(string.Format(
                    "[paging] id={0} rows: visible={1} viewH={2:F0} step={3:F0} totalRows={4}",
                    id, visibleRows, viewH, step, rows));
            }

            int offset;
            RowOffsetOf.TryGetValue(id, out offset);
            offset = Mathf.Clamp(offset, 0, Mathf.Max(0, rows - visibleRows));
            RowOffsetOf[id] = offset;

            RectTransform content;
            if (ContentOf.TryGetValue(id, out content) && content != null)
            {
                content.anchoredPosition = new Vector2(content.anchoredPosition.x, offset * step);
            }

            float startX = -(SlotsPerPage * cell + (SlotsPerPage - 1) * Gap) * 0.5f + cell * 0.5f;
            var behaviour = Traverse.Create(menu).Field("m_InventoryBehaviour").GetValue<BaseInventoryBehaviour>();

            if (handSlot != null)
            {
                PositionHand(id, handSlot, cell, player);
                BindSlot(menu, handSlot, 0, -1, behaviour);
            }

            for (int g = 0; g < gridItems.Length; g++)
            {
                var slot = gridItems[g];
                if (g >= capacity)
                {
                    slot.gameObject.SetActive(false);
                    continue;
                }
                slot.gameObject.SetActive(true);
                int row = g / SlotsPerPage;
                int col = g % SlotsPerPage;
                var rt = slot.transform as RectTransform;
                if (rt != null)
                {
                    rt.anchorMin = new Vector2(0.5f, 1f);
                    rt.anchorMax = new Vector2(0.5f, 1f);
                    rt.pivot = new Vector2(0.5f, 0.5f);
                    rt.sizeDelta = new Vector2(cell, cell);
                    rt.anchoredPosition = new Vector2(startX + col * step, -(cell * 0.5f + row * step));
                }
                FillSlot(slot, container, g);
                BindSlot(menu, slot, g + (handSlot != null ? 1 : 0), g, behaviour);
            }

            // 缩容后旧槽位仍可复用，但不能被滚动逻辑重新显示。
            var displayed = new InventoryItem[Mathf.Min(capacity, gridItems.Length)];
            Array.Copy(gridItems, displayed, displayed.Length);
            ItemsOf[id] = displayed;
            Cull(id, 0f);
            if (LaidOut.Add(id + 900000)) { LayoutDump.Run(menu); }
            if (LaidOut.Add(id))
            {
                Log(string.Format("id={0} tile+scroll: capacity={1} rows={2} cell={3:F0}", id, capacity, rows, cell));
            }
        }

        /// <summary>恢复原版的表示索引、选中事件及手持/背包两种点击入口。</summary>
        private static void BindSlot(PlayerInventoryMenu menu, InventoryItem slot, int representationIndex,
            int itemIndex, BaseInventoryBehaviour behaviour)
        {
            slot.SetIndexOfRepresentation(representationIndex);
            slot.OnItemSelected = delegate(int index)
            {
                Traverse.Create(menu).Method("InventoryItemWasSelected", index).GetValue();
            };
            slot.OnItemDeselected = delegate(int index)
            {
                Traverse.Create(menu).Method("InventoryItemWasDeselected", index).GetValue();
            };
            if (slot.InteractableElement == null)
            {
                return;
            }
            slot.InteractableElement.onClick.RemoveAllListeners();
            if (behaviour == null)
            {
                return;
            }
            slot.InteractableElement.onClick.AddListener(delegate
            {
                if (slot.GetLinkedItem() == null)
                {
                    return;
                }
                if (itemIndex == -1)
                {
                    // 制作时会把 -1 传给原版回调；转存时会走手持物品 RPC。
                    behaviour.OnEquipedItemClicked();
                }
                else if (!behaviour.OnItemClicked(itemIndex))
                {
                    Traverse.Create(menu).Method("InventoryItemClicked", itemIndex).GetValue();
                }
            });
        }

        /// <summary>手持位常驻在右侧背包的左上方，独立于背包容量和滚动。</summary>
        private static void PositionHand(int id, InventoryItem handSlot, float cell, Player player)
        {
            RectTransform vp;
            if (!ViewRectOf.TryGetValue(id, out vp) || vp == null)
            {
                return;
            }

            GameObject host;
            if (!HandHostOf.TryGetValue(id, out host) || host == null)
            {
                host = UiFactory.Node("QoL_HandSlot", vp.parent);
                host.AddComponent<LayoutElement>().ignoreLayout = true;
                HandHostOf[id] = host;
            }

            handSlot.transform.SetParent(host.transform, false);
            var srt = handSlot.transform as RectTransform;
            if (srt != null)
            {
                srt.anchorMin = Vector2.zero;
                srt.anchorMax = Vector2.one;
                srt.pivot = new Vector2(0.5f, 0.5f);
                srt.offsetMin = Vector2.zero;
                srt.offsetMax = Vector2.zero;
            }

            host.SetActive(true);
            var hr = host.GetComponent<RectTransform>();
            hr.anchorMin = new Vector2(0f, 0f);
            hr.anchorMax = new Vector2(0f, 0f);
            hr.pivot = new Vector2(0f, 0f);
            hr.sizeDelta = new Vector2(cell, cell);
            float gridWidth = SlotsPerPage * cell + (SlotsPerPage - 1) * Gap;
            float firstColumnInset = (vp.rect.width - gridWidth) * 0.5f;
            hr.anchoredPosition = new Vector2(vp.anchoredPosition.x + firstColumnInset,
                vp.anchoredPosition.y + vp.rect.height + Gap);
            host.transform.SetAsLastSibling();

            handSlot.gameObject.SetActive(true);
            Item equipped = null;
            if (player != null)
            {
                equipped = player.GetEquippedItem();
            }
            if (equipped != null && equipped.m_ItemData != null)
            {
                handSlot.SetItemContentImage(equipped.m_ItemData.m_ItemUIImage, true, true, false, false, true);
                handSlot.SetItem(equipped);
            }
            else
            {
                handSlot.SetItemContentImage(null, true, true, false, false, true);
                handSlot.StopSmoke();
            }

            if (LaidOut.Add(id + 100000))
            {
                Plugin.Log.LogInfo(string.Format(
                    "[paging] hand host: vp=({0:F0},{1:F0}) {2:F0}x{3:F0} -> hand=({4:F0},{5:F0}) {6}",
                    vp.anchoredPosition.x, vp.anchoredPosition.y, vp.sizeDelta.x, vp.sizeDelta.y,
                    hr.anchoredPosition.x, hr.anchoredPosition.y, UiFactory.Describe(hr)));
            }
        }

        private static void Cull(int id, float scroll)
        {
            InventoryItem[] items;
            int offset, visible;
            if (!ItemsOf.TryGetValue(id, out items) || items == null)
            {
                return;
            }
            RowOffsetOf.TryGetValue(id, out offset);
            if (!RowsVisibleOf.TryGetValue(id, out visible) || visible < 1)
            {
                visible = 1;
            }

            for (int i = 0; i < items.Length; i++)
            {
                var slot = items[i];
                if (slot == null)
                {
                    continue;
                }
                InventoryItem hand;
                if (HandOf.TryGetValue(id, out hand) && hand == slot)
                {
                    continue; // 手持位常驻
                }
                int row = i / SlotsPerPage;
                bool show = row >= offset && row < offset + visible;
                if (slot.gameObject.activeSelf != show)
                {
                    slot.gameObject.SetActive(show);
                }
            }
            WirePanelNavigation(id);
        }

        private static void WirePanelNavigation(int id)
        {
            InventoryItem[] items;
            if (!ItemsOf.TryGetValue(id, out items) || items == null)
            {
                return;
            }
            var visible = new List<InventoryItem>();
            for (int i = 0; i < items.Length; i++)
            {
                if (items[i] != null && items[i].gameObject.activeSelf)
                {
                    visible.Add(items[i]);
                }
            }
            UiFactory.WireNavigation(visible.ToArray(), SlotsPerPage);
            InventoryItem hand;
            if (!HandOf.TryGetValue(id, out hand) || hand == null || hand.InteractableElement == null)
            {
                return;
            }
            var handNav = hand.InteractableElement.navigation;
            handNav.mode = Navigation.Mode.Explicit;
            handNav.selectOnLeft = null;
            handNav.selectOnRight = null;
            handNav.selectOnUp = null;
            handNav.selectOnDown = visible.Count > 0 ? visible[0].InteractableElement : null;
            hand.InteractableElement.navigation = handNav;
            for (int i = 0; i < visible.Count && i < SlotsPerPage; i++)
            {
                var button = visible[i].InteractableElement;
                if (button != null)
                {
                    var nav = button.navigation;
                    nav.selectOnUp = hand.InteractableElement;
                    button.navigation = nav;
                }
            }
        }

        private static void SetRowOffset(int id, int rows)
        {
            int visible;
            if (!RowsVisibleOf.TryGetValue(id, out visible) || visible < 1)
            {
                visible = 1;
            }
            int maxOffset = Mathf.Max(0, rows - visible);
            int offset;
            RowOffsetOf.TryGetValue(id, out offset);
            if (offset > maxOffset)
            {
                offset = maxOffset;
            }
            RowOffsetOf[id] = offset;

            RectTransform content;
            float step;
            if (ContentOf.TryGetValue(id, out content) && content != null && StepOf.TryGetValue(id, out step))
            {
                content.anchoredPosition = new Vector2(content.anchoredPosition.x, offset * step);
            }
            Cull(id, 0f);
        }

        private static float SnapMax(int id, float viewH, float contentH)
        {
            int rows;
            float stepV;
            if (RowsOf.TryGetValue(id, out rows) && StepOf.TryGetValue(id, out stepV) && rows > 0 && stepV > 0f)
            {
                int visible = Mathf.Max(1, Mathf.FloorToInt((viewH + 0.5f) / stepV));
                return Mathf.Max(0f, (rows - visible) * stepV);
            }
            return Mathf.Max(0f, contentH - viewH);
        }
        private static void ScrollBy(int id, float delta)
        {
            int rows, visible, offset;
            if (!RowsOf.TryGetValue(id, out rows))
            {
                return;
            }
            if (!RowsVisibleOf.TryGetValue(id, out visible) || visible < 1)
            {
                visible = 1;
            }
            RowOffsetOf.TryGetValue(id, out offset);

            int next = offset + (delta > 0f ? -1 : 1);
            next = Mathf.Clamp(next, 0, Mathf.Max(0, rows - visible));
            if (next == offset)
            {
                return;
            }

            RowOffsetOf[id] = next;
            RectTransform content;
            float step;
            if (ContentOf.TryGetValue(id, out content) && content != null && StepOf.TryGetValue(id, out step))
            {
                content.anchoredPosition = new Vector2(content.anchoredPosition.x, next * step);
            }
            Cull(id, 0f);
            Log(string.Format("id={0} scroll row {1}/{2} (visible {3})", id, next, Mathf.Max(0, rows - visible), visible));
        }

        private static string DescribeSiblings(RectTransform rt)
        {
            if (rt == null || rt.parent == null)
            {
                return "-";
            }
            var sb = new System.Text.StringBuilder();
            var p = rt.parent;
            for (int i = 0; i < p.childCount && i < 8; i++)
            {
                if (i > 0)
                {
                    sb.Append(',');
                }
                sb.Append(p.GetChild(i).name);
            }
            return sb.ToString();
        }
        private static void Log(string msg)
        {
            if (Plugin.Verbose.Value)
            {
                Plugin.Log.LogInfo("[paging] " + msg);
            }
        }

        /// <summary>这个实例是否采用“平铺全部”渲染（制作/档案/日志页）。</summary>

        // ── 入口：替代原版 PopulateWithItemContainer ──────────────────
        internal static void Apply(PlayerInventoryMenu menu, ItemContainer container, Player player)
        {
            if (menu == null)
            {
                return;
            }

            var items = Traverse.Create(menu).Field("m_InventoryItems").GetValue<InventoryItem[]>();
            if (items == null || items.Length == 0)
            {
                Log("no slots on " + Path(menu.transform));
                return;
            }
            if (container == null)
            {
                Log("no container on " + Path(menu.transform));
                return;
            }

            int id = menu.GetInstanceID();
            if (LoggedOnce.Add(id))
            {
                var menuRect = menu.transform as RectTransform;
                Log(string.Format("menu id={0} '{1}' slots={2} capacity={3} rect={4}",
                    id, Path(menu.transform), items.Length, container.m_MaxSize,
                    menuRect != null ? menuRect.rect.width.ToString("F0") + "x" + menuRect.rect.height.ToString("F0") : "?"));
                LogParentChain(items[0].transform);
            }

            int pages = Mathf.Max(1, Mathf.CeilToInt(container.m_MaxSize / (float)SlotsPerPage));
            int page = Mathf.Clamp(Page(menu), 0, pages - 1);
            PageOf[id] = page;

            // 手持位变化 → 重画（原版在填充里挂，接管后必须自己挂）
            if (player != null)
            {
                player.OnEquipedItemChanged = (Character.CharacterEvent)Delegate.Remove(
                    player.OnEquipedItemChanged, new Character.CharacterEvent(menu.RefreshAllSlotsWithCurrentContainer));
                player.OnEquipedItemChanged = (Character.CharacterEvent)Delegate.Combine(
                    player.OnEquipedItemChanged, new Character.CharacterEvent(menu.RefreshAllSlotsWithCurrentContainer));
            }

            if (!BaseYOf.ContainsKey(id))
            {
                var probe0 = items[0].transform as RectTransform;
                BaseYOf[id] = probe0 != null ? probe0.anchoredPosition.y : 0f;
                Log(string.Format("id={0} baseline y={1:F0}", id, BaseYOf[id]));
            }

            // 平铺 + 滚动容器
            TileScroll(id, menu, items, container, player);
            return;

            // 原版在填充时会挂“手持物品变化 → 重画”，接管后必须自己挂，否则第 1 格变化不刷新
            if (player != null)
            {
                player.OnEquipedItemChanged = (Character.CharacterEvent)Delegate.Remove(
                    player.OnEquipedItemChanged, new Character.CharacterEvent(menu.RefreshAllSlotsWithCurrentContainer));
                player.OnEquipedItemChanged = (Character.CharacterEvent)Delegate.Combine(
                    player.OnEquipedItemChanged, new Character.CharacterEvent(menu.RefreshAllSlotsWithCurrentContainer));
            }

            var behaviour = Traverse.Create(menu).Field("m_InventoryBehaviour").GetValue<BaseInventoryBehaviour>();
            for (int i = 0; i < items.Length; i++)
            {
                var slot = items[i];
                if (slot == null)
                {
                    continue;
                }
                if (i >= SlotsPerPage)
                {
                    slot.gameObject.SetActive(false);
                    continue;
                }

                slot.gameObject.SetActive(true);
                int itemIndex = ItemIndex(page, i);
                Item item = itemIndex < container.m_MaxSize ? container.GetItem(itemIndex) : null;

                if (item != null && item.m_ItemData != null)
                {
                    slot.SetItemContentImage(item.m_ItemData.m_ItemUIImage, true, true, false, false, true);
                    slot.SetItem(item);
                }
                else
                {
                    slot.SetItemContentImage(null, true, true, false, false, true);
                    slot.StopSmoke();
                }

                if (slot.InteractableElement != null)
                {
                    slot.InteractableElement.onClick.RemoveAllListeners();
                    int captured = itemIndex;
                    slot.InteractableElement.onClick.AddListener(delegate
                    {
                        if (behaviour != null && captured >= 0)
                        {
                            behaviour.OnItemClicked(captured);
                        }
                    });
                }
            }

            UpdateControls(menu, container, page, pages);
        }

        // ── 自己摆格子 ────────────────────────────────────────────────
        // ── 平铺模式：全部物品 10 个一行，行数按容量增长 ─────────────
        private static void RowsMode(int id, PlayerInventoryMenu menu, InventoryItem[] items,
            ItemContainer container, Player player)
        {
            int capacity = Mathf.Max(SlotsPerPage, container.m_MaxSize);

            if (items.Length < capacity)
            {
                int before = items.Length;
                SlotExpander.Expand(menu.transform, capacity + 1, "tile");
                var grown = menu.GetComponentsInChildren<InventoryItem>(true);
                Traverse.Create(menu).Field("m_InventoryItems").SetValue(grown);
                items = grown;
                Log(string.Format("id={0} tile: slots {1} -> {2} (capacity {3})", id, before, items.Length, capacity));
            }

            if (!SpanOf.ContainsKey(id))
            {
                SpanOf[id] = 828f;
            }
            float avail = SpanOf[id];

            var parent = items[0].transform.parent;
            var group = parent.GetComponent<LayoutGroup>();
            if (group != null && group.enabled)
            {
                group.enabled = false;
                Log("id=" + id + " tile: disabled " + group.GetType().Name);
            }

            float cell = Mathf.Clamp((avail - (SlotsPerPage - 1) * Gap) / SlotsPerPage, 40f, 122f);
            float step = cell + Gap;
            float startX = -(SlotsPerPage * cell + (SlotsPerPage - 1) * Gap) * 0.5f + cell * 0.5f;
            int rows = Mathf.CeilToInt(capacity / (float)SlotsPerPage);

            // 行向上堆叠，并限制总高度，避免第二行掉出页面底部
            float maxHeight = 300f;
            if (rows > 1)
            {
                float fit = (maxHeight - (rows - 1) * Gap) / rows;
                if (fit < cell)
                {
                    cell = Mathf.Max(30f, fit);
                    step = cell + Gap;
                    startX = -(SlotsPerPage * cell + (SlotsPerPage - 1) * Gap) * 0.5f + cell * 0.5f;
                }
            }

            var behaviour = Traverse.Create(menu).Field("m_InventoryBehaviour").GetValue<BaseInventoryBehaviour>();
            float firstY = 0f;
            if (items[0] != null && items[0].transform is RectTransform)
            {
                float probe = BaseYOf.ContainsKey(id) ? BaseYOf[id] : (items[0].transform as RectTransform).anchoredPosition.y;
                if (!float.IsNaN(probe))
                {
                    firstY = probe;
                }
            }

            // 从上往下增长：第 0 行在最上，整块底部对齐原位置
            float topY = firstY + (rows - 1) * step;

            for (int i = 0; i < items.Length; i++)
            {
                var slot = items[i];
                if (slot == null)
                {
                    continue;
                }
                if (i >= capacity)
                {
                    slot.gameObject.SetActive(false);
                    continue;
                }

                slot.gameObject.SetActive(true);
                int row = i / SlotsPerPage;
                int col = i % SlotsPerPage;

                var rt = slot.transform as RectTransform;
                if (rt != null)
                {
                    rt.anchorMin = new Vector2(0.5f, 0.5f);
                    rt.anchorMax = new Vector2(0.5f, 0.5f);
                    rt.pivot = new Vector2(0.5f, 0.5f);
                    rt.sizeDelta = new Vector2(cell, cell);
                    rt.anchoredPosition = new Vector2(startX + col * step, topY - row * step);
                }

                Item item = container.GetItem(i);
                if (item != null && item.m_ItemData != null)
                {
                    slot.SetItemContentImage(item.m_ItemData.m_ItemUIImage, true, true, false, false, true);
                    slot.SetItem(item);
                }
                else
                {
                    slot.SetItemContentImage(null, true, true, false, false, true);
                    slot.StopSmoke();
                }

                if (slot.InteractableElement != null && behaviour != null)
                {
                    slot.InteractableElement.onClick.RemoveAllListeners();
                    int captured = i;
                    slot.InteractableElement.onClick.AddListener(delegate { behaviour.OnItemClicked(captured); });
                }
            }

            Cull(id, 0f);
            // 行向上堆叠，父容器尺寸保持原样，避免整块被顶出页面
            var parentRect = parent as RectTransform;            if (parentRect != null && LoggedOnce.Contains(id))
            {
                Log(string.Format("id={0} tile parent '{1}' rect={2:F0}x{3:F0}",
                    id, parentRect.name, parentRect.rect.width, parentRect.rect.height));
            }

            if (LaidOut.Add(id))
            {
                Log(string.Format("id={0} tiled: capacity={1} rows={2} cell={3:F0} avail={4:F0}",
                    id, capacity, rows, cell, avail));
            }
        }

        // ── 分页模式：10 格一行 ───────────────────────────────────────
        private static void Layout(int id, InventoryItem[] items)
        {
            Transform parent = items[0].transform.parent;
            var parentRect = parent as RectTransform;

            // 先量“原版布局下这些格子的实际跨度”，作为可用宽度（父容器 rect 可能是被拉伸的超大值）
            if (!SpanOf.ContainsKey(id))
            {
                float minX = float.MaxValue, maxX = float.MinValue;
                for (int i = 0; i < items.Length; i++)
                {
                    var rt = items[i] != null ? items[i].transform as RectTransform : null;
                    if (rt == null)
                    {
                        continue;
                    }
                    minX = Mathf.Min(minX, rt.anchoredPosition.x - rt.sizeDelta.x * 0.5f);
                    maxX = Mathf.Max(maxX, rt.anchoredPosition.x + rt.sizeDelta.x * 0.5f);
                }
                float span = (maxX > minX) ? maxX - minX : 0f;
                SpanOf[id] = Mathf.Clamp(span, 300f, 1200f);
                Log(string.Format("id={0} original span={1:F0} (slots={2})", id, SpanOf[id], items.Length));
            }
            float avail = SpanOf[id];

            var group = parent.GetComponent<LayoutGroup>();
            if (group != null && group.enabled)
            {
                group.enabled = false;
                Log("id=" + id + " disabled " + group.GetType().Name + " on '" + parent.name + "'");
            }

            float cell = Mathf.Clamp((avail - (SlotsPerPage - 1) * Gap) / SlotsPerPage, 40f, 122f);
            float totalW = SlotsPerPage * cell + (SlotsPerPage - 1) * Gap;
            float startX = -totalW * 0.5f + cell * 0.5f;

            for (int i = 0; i < items.Length && i < SlotsPerPage; i++)
            {
                var rt = items[i] != null ? items[i].transform as RectTransform : null;
                if (rt == null)
                {
                    continue;
                }
                rt.anchorMin = new Vector2(0.5f, 0.5f);
                rt.anchorMax = new Vector2(0.5f, 0.5f);
                rt.pivot = new Vector2(0.5f, 0.5f);
                rt.sizeDelta = new Vector2(cell, cell);
                rt.anchoredPosition = new Vector2(startX + i * (cell + Gap), 0f);
            }

            if (LaidOut.Add(id))
            {
                Log(string.Format("id={0} laid out 10 slots, avail={1:F0} cell={2:F0} total={3:F0}",
                    id, avail, cell, totalW));
            }
        }

        private static Item Resolve(ItemContainer container, Player player, int page, int slot)
        {
            if (page == 0 && slot == 0)
            {
                return player != null ? player.GetEquippedItem() : null;
            }
            int index = ItemIndex(page, slot);
            return index >= 0 ? container.GetItem(index) : null;
        }

        private static int ItemIndex(int page, int slot)
        {
            return page * SlotsPerPage + slot;
        }

        // ── 滚轮 ──────────────────────────────────────────────────────
        internal static void Tick(PlayerInventoryMenu menu)
        {
            if (menu == null || !menu.gameObject.activeInHierarchy)
            {
                return;
            }
            if (PendingLayout.Remove(menu.GetInstanceID()))
            {
                menu.RefreshAllSlotsWithCurrentContainer();
            }
            float scroll = Input.mouseScrollDelta.y;
            if (Mathf.Abs(scroll) < 0.01f)
            {
                return;
            }

            var container = Traverse.Create(menu).Field("m_CurrentContainer").GetValue<ItemContainer>();
            if (container == null)
            {
                return;
            }
            int pages = Mathf.Max(1, Mathf.CeilToInt(container.m_MaxSize / (float)SlotsPerPage));
            if (pages <= 1)
            {
                return;
            }
            ScrollRect srWheel;
            if (!ScrollRectOf.TryGetValue(menu.GetInstanceID(), out srWheel) || srWheel == null)
            {
                ScrollBy(menu.GetInstanceID(), scroll);
            }
        }

        // ── 上下两端控件 ──────────────────────────────────────────────
        private static void UpdateControls(PlayerInventoryMenu menu, ItemContainer container, int page, int pages)
        {
            int id = menu.GetInstanceID();
            Controls c;
            if (!ControlOf.TryGetValue(id, out c) || c.Root == null)
            {
                c = BuildControls(menu);
                if (c == null)
                {
                    return;
                }
                ControlOf[id] = c;
            }

            c.Root.SetActive(pages > 1);
            if (c.Label != null)
            {
                c.Label.text = (page + 1) + " / " + pages;
            }
            FillPreview(c.PrevIcons, container, page - 1, pages);
            FillPreview(c.NextIcons, container, page + 1, pages);
        }

        private static void FillPreview(T17Image[] icons, ItemContainer container, int page, int pages)
        {
            if (icons == null)
            {
                return;
            }
            bool valid = page >= 0 && page < pages;
            for (int i = 0; i < icons.Length; i++)
            {
                if (icons[i] == null)
                {
                    continue;
                }
                Item item = null;
                if (valid)
                {
                    int idx = ItemIndex(page, i);
                    if (!(page == 0 && i == 0) && idx >= 0)
                    {
                        item = container.GetItem(idx);
                    }
                }
                icons[i].sprite = item != null && item.m_ItemData != null ? item.m_ItemData.m_ItemUIImage : null;
                icons[i].enabled = icons[i].sprite != null;
            }
        }

        private static Controls BuildControls(PlayerInventoryMenu menu)
        {
            var items = Traverse.Create(menu).Field("m_InventoryItems").GetValue<InventoryItem[]>();
            if (items == null || items.Length == 0 || items[0] == null)
            {
                return null;
            }

            var font = UiFactory.GetFont(menu.transform);
            float size = 122f;
            var src = items[0].transform as RectTransform;
            if (src != null && src.rect.height > 1f)
            {
                size = src.rect.height;
            }

            var c = new Controls();
            c.Root = UiFactory.Node("QoL_Paging", menu.transform);
            UiFactory.Rect(c.Root, new Vector2(10f, 10f), Vector2.zero);
            c.Root.transform.SetAsLastSibling();

            c.PrevIcons = BuildStrip(c.Root.transform, "PrevPage", size * 0.75f, font, -1);
            c.NextIcons = BuildStrip(c.Root.transform, "NextPage", -size * 0.75f, font, 1);

            GameObject labelGo = UiFactory.Node("PageLabel", c.Root.transform);
            UiFactory.Rect(labelGo, new Vector2(120f, 28f), new Vector2(size * 3f, size * 0.75f));
            c.Label = UiFactory.Text(labelGo, font, "1 / 1", 20, Color.white);

            Log("controls built for '" + Path(menu.transform) + "'");
            return c;
        }

        private static T17Image[] BuildStrip(Transform parent, string name, float y, Font font, int delta)
        {
            GameObject strip = UiFactory.Node(name, parent);
            UiFactory.Rect(strip, new Vector2(SlotsPerPage * 26f, 26f), new Vector2(0f, y));

            GameObject btnGo = UiFactory.Node("Arrow", strip.transform);
            UiFactory.Rect(btnGo, new Vector2(28f, 28f), new Vector2(-(SlotsPerPage * 26f) * 0.5f - 20f, 0f));
            var btnImg = UiFactory.Image(btnGo, null, new Color(1f, 1f, 1f, 0.15f));
            var btn = UiFactory.Button(btnGo, btnImg, null);

            GameObject arrowGo = UiFactory.Node("Label", btnGo.transform);
            var ar = UiFactory.Rect(arrowGo, new Vector2(28f, 28f), Vector2.zero);
            ar.offsetMin = Vector2.zero;
            ar.offsetMax = Vector2.zero;
            UiFactory.Text(arrowGo, font, delta < 0 ? "▲" : "▼", 18, Color.white);

            var menu = parent.GetComponentInParent<PlayerInventoryMenu>();
            if (menu != null)
            {
                btn.onClick.AddListener(delegate
                {
                    var container = Traverse.Create(menu).Field("m_CurrentContainer").GetValue<ItemContainer>();
                    if (container == null)
                    {
                        return;
                    }
                    int pages = Mathf.Max(1, Mathf.CeilToInt(container.m_MaxSize / (float)SlotsPerPage));
                    int next = Mathf.Clamp(Page(menu) + delta, 0, pages - 1);
                    if (next != Page(menu))
                    {
                        PageOf[menu.GetInstanceID()] = next;
                        Log("arrow -> page " + (next + 1));
                        menu.RefreshAllSlotsWithCurrentContainer();
                    }
                });
            }

            var icons = new T17Image[SlotsPerPage];
            for (int i = 0; i < SlotsPerPage; i++)
            {
                GameObject iconGo = UiFactory.Node("Icon" + i, strip.transform);
                UiFactory.Rect(iconGo, new Vector2(22f, 22f),
                    new Vector2((i - (SlotsPerPage - 1) * 0.5f) * 26f, 0f));
                icons[i] = UiFactory.Image(iconGo, null, Color.white, false);
                icons[i].enabled = false;
            }
            return icons;
        }

        internal static int Page(PlayerInventoryMenu menu)
        {
            int page;
            return PageOf.TryGetValue(menu.GetInstanceID(), out page) ? page : 0;
        }

        private static string Path(Transform t)
        {
            if (t == null)
            {
                return "<null>";
            }
            string p = t.name;
            int guard = 0;
            Transform cur = t.parent;
            while (cur != null && guard++ < 6)
            {
                p = cur.name + "/" + p;
                cur = cur.parent;
            }
            return p;
        }

        private static void LogParentChain(Transform t)
        {
            if (!Plugin.Verbose.Value)
            {
                return;
            }
            var sb = new System.Text.StringBuilder("slot parents:");
            Transform cur = t;
            int guard = 0;
            while (cur != null && guard++ < 6)
            {
                var rt = cur as RectTransform;
                var lg = cur.GetComponent<LayoutGroup>();
                sb.Append(" → ").Append(cur.name);
                if (rt != null)
                {
                    sb.Append("(").Append(rt.rect.width.ToString("F0")).Append("x").Append(rt.rect.height.ToString("F0")).Append(")");
                }
                if (lg != null)
                {
                    sb.Append("[").Append(lg.GetType().Name).Append(lg.enabled ? "" : ",off").Append("]");
                }
                cur = cur.parent;
            }
            Plugin.Log.LogInfo("[paging] " + sb);
        }
    }
}
























































