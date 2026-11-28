using System.Text;
using BepInEx.Logging;
using UnityEngine;
using UnityEngine.UI;

namespace TE2_Qol
{
    internal static class HierarchyDump
    {
        private static int _budget;

        public static void Log(string title, Transform root, int maxNodes = 120)
        {
            if (root == null)
            {
                return;
            }

            var sb = new StringBuilder();
            sb.AppendLine("=== " + title + " :: " + root.name);
            _budget = maxNodes;
            Walk(root, 0, sb);
            Plugin.Log.LogInfo(sb.ToString());
        }

        private static void Walk(Transform t, int depth, StringBuilder sb)
        {
            if (_budget <= 0 || t == null)
            {
                return;
            }
            _budget--;

            sb.Append(' ', depth * 2).Append("- ").Append(t.name);

            var rt = t as RectTransform;
            if (rt != null)
            {
                sb.Append(" size=").Append(rt.sizeDelta.x.ToString("F0")).Append('x').Append(rt.sizeDelta.y.ToString("F0"));
                sb.Append(" pos=").Append(rt.anchoredPosition.x.ToString("F0")).Append(',').Append(rt.anchoredPosition.y.ToString("F0"));
            }

            var lg = t.GetComponent<LayoutGroup>();
            if (lg != null)
            {
                sb.Append(" [").Append(lg.GetType().Name).Append(']');
            }
            if (t.GetComponent<InventoryItem>() != null)
            {
                sb.Append(" <InventoryItem>");
            }
            if (t.GetComponent<T17Button>() != null)
            {
                sb.Append(" <T17Button>");
            }
            if (t.GetComponent<T17Text>() != null)
            {
                sb.Append(" <T17Text>");
            }
            if (!t.gameObject.activeSelf)
            {
                sb.Append(" (inactive)");
            }
            sb.AppendLine();

            for (int i = 0; i < t.childCount; i++)
            {
                Walk(t.GetChild(i), depth + 1, sb);
            }
        }
    }
}
