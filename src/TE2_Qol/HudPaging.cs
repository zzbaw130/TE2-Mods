using System;
using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;
using UnityEngine.UI;

namespace TE2_Qol
{
    /// <summary>
    /// HUD 快捷栏后处理：原版 PopulateWithItemContainer 照常执行（容器登记、事件订阅、
    /// 手持位刷新都由它负责），跑完之后我们只重排坐标、按页重填内容、挂自己的点击。
    /// </summary>
    internal static class HudPaging
    {
        internal const int SlotsPerPage = CapacityPolicy.Columns;

        private static readonly Dictionary<int, int> PageOf = new Dictionary<int, int>();
        private static readonly Dictionary<int, GameObject> ArrowRoots = new Dictionary<int, GameObject>();
        private static readonly HashSet<int> Logged = new HashSet<int>();

        private static void Log(string msg)
        {
            if (Plugin.Verbose.Value)
            {
                Plugin.Log.LogInfo("[hud] " + msg);
            }
        }

        internal static void Adjust(PlayerInventoryHUD hud)
        {
            if (hud == null)
            {
                return;
            }

            if (Plugin.BackpackCapacity() == 6)
            {
                GameObject arrows;
                if (ArrowRoots.TryGetValue(hud.GetInstanceID(), out arrows) && arrows != null) arrows.SetActive(false);
                return;
            }
            var expand = Traverse.Create(hud).Field("m_ExpandParent").GetValue<GameObject>();
            if (expand != null)
            {
                SlotExpander.Expand(expand.transform, SlotsPerPage, "HUD.live");
                Traverse.Create(hud).Field("m_ExpandItemList").SetValue(expand.GetComponentsInChildren<InventoryItem>(true));
            }
            var items = Traverse.Create(hud).Field("m_ExpandItemList").GetValue<InventoryItem[]>();
            if (items == null || items.Length == 0)
            {
                return;
            }

            var player = hud.CurrentGamePlayer;
            var container = player != null ? player.m_ItemContainer : null;
            if (container == null)
            {
                container = Traverse.Create(hud).Field("m_CurrentContainer").GetValue<ItemContainer>();
            }
            if (container == null)
            {
                return;
            }

            int id = hud.GetInstanceID();
            int pages = Mathf.Max(1, Mathf.CeilToInt(container.m_MaxSize / (float)SlotsPerPage));
            int page;
            PageOf.TryGetValue(id, out page);
            page = Mathf.Clamp(page, 0, pages - 1);
            PageOf[id] = page;

            if (Logged.Add(id))
            {
                var rt = hud.transform as RectTransform;
                Log(string.Format("id={0} '{1}' slots={2} capacity={3} rect={4}",
                    id, Path(hud.transform), items.Length, container.m_MaxSize,
                    rt != null ? rt.rect.width.ToString("F0") + "x" + rt.rect.height.ToString("F0") : "?"));
                LogParents(items[0].transform);
            }

            float cell = Layout(id, items, pages);
            Refill(hud, items, container, page, pages);
            UiFactory.WireNavigation(items, SlotsPerPage);
            UpdateArrows(hud, items, cell, page, pages);
        }

        private static float Layout(int id, InventoryItem[] items, int pages)
        {
            var parent = items[0].transform.parent;
            var group = parent.GetComponent<LayoutGroup>();
            if (group != null) group.enabled = false;
            var first = items[0].transform as RectTransform;
            var second = items.Length > 1 ? items[1].transform as RectTransform : null;
            float cell = first.rect.width;
            float step = second != null ? second.anchoredPosition.x - first.anchoredPosition.x : cell;
            if (step <= 0f) step = cell;
            Vector2 origin = first.anchoredPosition;
            for (int i = 0; i < items.Length; i++)
            {
                items[i].gameObject.SetActive(i < SlotsPerPage);
                if (i < SlotsPerPage) (items[i].transform as RectTransform).anchoredPosition = origin + new Vector2(i*step,0f);
            }
            return cell;
        }

        private static void Refill(PlayerInventoryHUD hud, InventoryItem[] items, ItemContainer container, int page, int pages)
        {
            for (int i = 0; i < items.Length && i < SlotsPerPage; i++)
            {
                var slot = items[i];
                if (slot == null)
                {
                    continue;
                }

                int itemIndex = page * SlotsPerPage + i;
                Item item = itemIndex < container.m_MaxSize ? container.GetItem(itemIndex) : null;

                if (item != null && item.m_ItemData != null)
                {
                    slot.ResetBackgroundColor();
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
                        try
                        {
                            Traverse.Create(hud).Method("OnItemClicked", captured, true).GetValue();
                        }
                        catch (Exception e)
                        {
                            Plugin.Log.LogError("[hud] click failed: " + e);
                        }
                    });
                }
                slot.SetIndexOfRepresentation(i);
            }
        }

        internal static void Tick(PlayerInventoryHUD hud)
        {
            if (hud == null || !hud.gameObject.activeInHierarchy || Plugin.BackpackCapacity() == 6)
            {
                return;
            }

            var player = hud.CurrentGamePlayer;
            var container = player != null ? player.m_ItemContainer : null;
            if (container == null)
            {
                return;
            }

            int pages = Mathf.Max(1, Mathf.CeilToInt(container.m_MaxSize / (float)SlotsPerPage));
            if (pages <= 1)
            {
                return;
            }

            float scroll = Input.mouseScrollDelta.y;
            if (Mathf.Abs(scroll) < 0.01f)
            {
                return;
            }

            int id = hud.GetInstanceID();
            int page;
            PageOf.TryGetValue(id, out page);
            int next = Mathf.Clamp(page + (scroll > 0f ? -1 : 1), 0, pages - 1);
            if (next == page)
            {
                return;
            }
            PageOf[id] = next;
            Log("id=" + id + " wheel -> page " + (next + 1));
            hud.RefreshAllSlotsWithCurrentContainer();
        }

        private static void UpdateArrows(PlayerInventoryHUD hud, InventoryItem[] items, float cell, int page, int pages)
        {
            int id = hud.GetInstanceID();
            GameObject root;
            if (!ArrowRoots.TryGetValue(id, out root) || root == null)
            {
                root = BuildArrows(hud, items, cell);
                if (root == null)
                {
                    return;
                }
                ArrowRoots[id] = root;
            }

            var expandParent = Traverse.Create(hud).Field("m_ExpandParent").GetValue<GameObject>();
            bool visible = pages > 1;
            root.SetActive(true);
            Log("label update: " + (page + 1) + " / " + pages + " active=" + root.activeInHierarchy + " " + UiFactory.Describe(root.GetComponent<RectTransform>()));
            var label = root.GetComponentInChildren<T17Text>(true);
            if (label == null)
            {
                var plain = root.GetComponentInChildren<UnityEngine.UI.Text>(true);
                if (plain != null)
                {
                    plain.text = (page + 1) + " / " + pages;
                }
            }
            if (label != null)
            {
                label.text = (page + 1) + " / " + pages;
            }
        }

        private static GameObject BuildArrows(PlayerInventoryHUD hud, InventoryItem[] items, float cell)
        {
            // 页码挂在“手持位格子”的右上角，随该格子移动，不受扩展栏位影响
            var equipped = Traverse.Create(hud).Field("m_CurrentEquippedItem").GetValue<InventoryItem>();
            Transform host = equipped != null ? equipped.transform : null;
            if (host == null)
            {
                var first = items[0].transform as RectTransform;
                host = first != null ? first.parent : hud.transform;
            }

            var font = UiFactory.GetFont(hud.transform);
            GameObject root = UiFactory.Node("QoL_HudPageLabel", host);
            var rr = root.GetComponent<RectTransform>();
            rr.anchorMin = new Vector2(0.5f, 0f);
            rr.anchorMax = new Vector2(0.5f, 0f);
            rr.pivot = new Vector2(0.5f, 1f);
            var hostRect = host as RectTransform;
            var nativeText = items[0].GetComponentInChildren<UnityEngine.UI.Text>(true);
            int fontSize = nativeText != null ? nativeText.fontSize : font.fontSize;
            rr.sizeDelta = new Vector2(hostRect.rect.width, fontSize);
            rr.anchoredPosition = Vector2.zero;

            GameObject labelGo = UiFactory.Node("PageLabel", root.transform);
            var lr = labelGo.GetComponent<RectTransform>();
            lr.anchorMin = Vector2.zero;
            lr.anchorMax = Vector2.one;
            lr.offsetMin = Vector2.zero;
            lr.offsetMax = Vector2.zero;

            // 用原生 Text 渲染，避免自建 T17Text 不触发网格生成
            var txt = labelGo.AddComponent<UnityEngine.UI.Text>();
            txt.font = font;
            txt.fontSize = fontSize;
            txt.alignment = TextAnchor.MiddleRight;
            txt.color = Color.white;
            txt.raycastTarget = false;
            txt.horizontalOverflow = HorizontalWrapMode.Overflow;
            txt.verticalOverflow = VerticalWrapMode.Overflow;
            txt.text = "1 / 1";

            Plugin.Log.LogInfo("[hud] label host=" + ModTab.GetPath(host) + " equipped=" + (equipped != null ? equipped.name : "<null>") + " root=" + UiFactory.Describe(rr) + " text=" + UiFactory.Describe(lr));
            Log("page label built"
                + " font=" + (font != null ? font.name : "<null>"));
            return root;
        }

        private static void Step(PlayerInventoryHUD hud, int delta)
        {
            var player = hud.CurrentGamePlayer;
            var container = player != null ? player.m_ItemContainer : null;
            if (container == null)
            {
                return;
            }
            int pages = Mathf.Max(1, Mathf.CeilToInt(container.m_MaxSize / (float)SlotsPerPage));
            int id = hud.GetInstanceID();
            int page;
            PageOf.TryGetValue(id, out page);
            int next = Mathf.Clamp(page + delta, 0, pages - 1);
            if (next != page)
            {
                PageOf[id] = next;
                Log("id=" + id + " arrow -> page " + (next + 1));
                hud.RefreshAllSlotsWithCurrentContainer();
            }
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

        private static void LogParents(Transform t)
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
            Plugin.Log.LogInfo("[hud] " + sb);
        }
    }
}
