using UnityEngine;
using UnityEngine.UI;

namespace TE2_Qol
{
    /// <summary>
    /// 在 UI 初始化「之前」克隆 InventoryItem 槽位，
    /// 这样原版 GetComponentsInChildren 会把新槽位一起抓进数组。
    /// </summary>
    internal static class SlotExpander
    {
        public static int Expand(Transform root, int desired, string tag, InventoryItem template = null,
            string slotNumberLabel = null)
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

            // 独立手持位可能是层级中的最后一个对象，扩充背包时应指定普通格模板。
            if (template == null)
            {
                template = existing[existing.Length - 1];
            }
            if (template == null)
            {
                return existing.Length;
            }

            Transform parent = template.transform.parent;
            bool hasLayout = parent.GetComponent<LayoutGroup>() != null;

            Vector2 step = Vector2.zero;
            var lastRect = template.transform as RectTransform;
            if (!hasLayout && existing.Length >= 2)
            {
                var prevRect = existing[existing.Length - 2].transform as RectTransform;
                if (lastRect != null && prevRect != null)
                {
                    step = lastRect.anchoredPosition - prevRect.anchoredPosition;
                }
            }

            Vector2 lastPos = lastRect != null ? lastRect.anchoredPosition : Vector2.zero;
            int added = 0;

            for (int i = existing.Length; i < desired; i++)
            {
                GameObject clone = Object.Instantiate(template.gameObject);
                clone.name = template.gameObject.name + "_mod" + i;
                clone.transform.SetParent(parent, false);
                clone.transform.localScale = template.transform.localScale;

                if (slotNumberLabel != null)
                {
                    var numberLabel = clone.GetComponent<InventoryItem>().m_SlotNumberLabel;
                    if (numberLabel != null)
                    {
                        numberLabel.SetNonLocalizedText(slotNumberLabel);
                    }
                }

                var rect = clone.transform as RectTransform;
                if (rect != null)
                {
                    if (!hasLayout)
                    {
                        rect.anchoredPosition = lastPos + step * (i - existing.Length + 1);
                    }
                }

                clone.SetActive(true);
                added++;
            }

            Plugin.Log.LogInfo(string.Format("[slots] {0}: {1} -> {2} (+{3}){4}",
                tag, existing.Length, desired, added, hasLayout ? " [layout group]" : " [manual offset]"));
            return desired;
        }
    }
}
