using System;
using HarmonyLib;
using UnityEngine;
using UnityEngine.UI;

namespace TE2_Qol
{
    /// <summary>
    /// 从零创建背包槽位（不使用 Instantiate 克隆原版对象），
    /// 结构与字段参照原版 InventoryItem（Content / DurabilityText / T17Button）。
    /// </summary>
    internal static class SlotFactory
    {
        public static int Ensure(Transform root, int desired, string tag)
        {
            if (root == null || desired <= 0)
            {
                return 0;
            }

            var existing = root.GetComponentsInChildren<InventoryItem>(true);
            if (existing.Length == 0 || existing.Length >= desired)
            {
                return existing.Length;
            }

            var template = existing[existing.Length - 1];
            if (template == null)
            {
                return existing.Length;
            }

            Transform parent = template.transform.parent;
            var templateRect = template.transform as RectTransform;
            Vector2 size = templateRect != null ? templateRect.sizeDelta : new Vector2(122f, 122f);

            int added = 0;
            for (int i = existing.Length; i < desired; i++)
            {
                try
                {
                    CreateOne(parent, template, size, i, tag);
                    added++;
                }
                catch (Exception e)
                {
                    Plugin.Log.LogError("[slots] create failed: " + e);
                    break;
                }
            }

            Plugin.Log.LogInfo(string.Format("[slots] {0}: {1} -> {2} (+{3}) [built, not cloned]",
                tag, existing.Length, existing.Length + added, added));
            return existing.Length + added;
        }

        private static void CreateOne(Transform parent, InventoryItem template, Vector2 size, int index, string tag)
        {
            GameObject go = UiFactory.Node("InventoryItem_qol" + index, parent);
            go.SetActive(false);

            UiFactory.Rect(go, size, Vector2.zero);
            var bg = UiFactory.Image(go, null, new Color(1f, 1f, 1f, 0.06f));
            var button = UiFactory.Button(go, bg, null);

            var item = go.AddComponent<InventoryItem>();

            GameObject contentGo = UiFactory.Node("Content", go.transform);
            var contentRect = UiFactory.Rect(contentGo, new Vector2(14f, 14f), Vector2.zero);
            contentRect.anchorMin = new Vector2(0.5f, 0.5f);
            contentRect.anchorMax = new Vector2(0.5f, 0.5f);
            var content = UiFactory.Image(contentGo, null, Color.white, false);
            content.enabled = false;

            GameObject durGo = UiFactory.Node("DurabilityText", go.transform);
            UiFactory.Rect(durGo, new Vector2(60f, 20f), new Vector2(0f, -44f));
            var dur = UiFactory.Text(durGo, null, string.Empty, 16, Color.white);
            dur.gameObject.SetActive(false);

            item.m_ContentObject = content;
            item.m_DurabilityText = dur;
            item.m_ButtonSpriteVariations = template.m_ButtonSpriteVariations;
            item.m_bNeedsTooltip = template.m_bNeedsTooltip;
            item.m_TooltipSetup = template.m_TooltipSetup;
            Traverse.Create(item).Field("m_InteractableElement").SetValue(button);

            go.SetActive(true);
        }
    }
}
