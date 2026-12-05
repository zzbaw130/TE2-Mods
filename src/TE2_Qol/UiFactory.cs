using UnityEngine;
using UnityEngine.UI;

namespace TE2_Qol
{
    /// <summary>
    /// 从零创建 UI 元素（不克隆原版对象），只借用字体/精灵等资源引用。
    /// </summary>
    internal static class UiFactory
    {
        public static Font GetFont(Transform any)
        {
            if (any != null)
            {
                var t = any.GetComponentInChildren<T17Text>(true);
                if (t != null && t.font != null)
                {
                    return t.font;
                }
            }
            var global = UnityEngine.Object.FindObjectOfType<T17Text>();
            return global != null ? global.font : null;
        }

        public static string Describe(RectTransform rt)
        {
            if (rt == null)
            {
                return "<null>";
            }
            var corners = new Vector3[4];
            rt.GetWorldCorners(corners);
            var canvas = rt.GetComponentInParent<Canvas>();
            float scale = canvas != null ? canvas.scaleFactor : -1f;
            return string.Format("pos=({0:F1},{1:F1}) size=({2:F1},{3:F1}) scale={4:F2} world=[{5:F0},{6:F0}]-[{7:F0},{8:F0}] active={9}",
                rt.anchoredPosition.x, rt.anchoredPosition.y, rt.sizeDelta.x, rt.sizeDelta.y, scale,
                corners[0].x, corners[0].y, corners[2].x, corners[2].y, rt.gameObject.activeInHierarchy);
        }
        /// <summary>给一排/一区域的格子接上显式导航，让方向键能走到新增格子。</summary>
        public static void WireNavigation(InventoryItem[] items, int columns)
        {
            if (items == null)
            {
                return;
            }
            for (int i = 0; i < items.Length; i++)
            {
                var item = items[i];
                if (item == null || item.InteractableElement == null)
                {
                    continue;
                }
                var btn = item.InteractableElement;
                var nav = btn.navigation;
                nav.mode = UnityEngine.UI.Navigation.Mode.Explicit;
                nav.selectOnLeft = i % columns > 0 ? items[i - 1].InteractableElement : null;
                nav.selectOnRight = i % columns + 1 < columns && i + 1 < items.Length ? items[i + 1].InteractableElement : null;
                nav.selectOnUp = i - columns >= 0 ? items[i - columns].InteractableElement : null;
                nav.selectOnDown = i + columns < items.Length ? items[i + columns].InteractableElement : null;
                btn.navigation = nav;
            }
        }
        public static GameObject Node(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            go.layer = parent != null ? parent.gameObject.layer : 5;
            return go;
        }

        public static RectTransform Rect(GameObject go, Vector2 size, Vector2 pos,
            Vector2? anchorMin = null, Vector2? anchorMax = null, Vector2? pivot = null)
        {
            var rt = go.GetComponent<RectTransform>();
            if (rt == null)
            {
                rt = go.AddComponent<RectTransform>();
            }
            rt.anchorMin = anchorMin ?? new Vector2(0.5f, 0.5f);
            rt.anchorMax = anchorMax ?? new Vector2(0.5f, 0.5f);
            rt.pivot = pivot ?? new Vector2(0.5f, 0.5f);
            rt.sizeDelta = size;
            rt.anchoredPosition = pos;
            return rt;
        }

        public static T17Image Image(GameObject go, Sprite sprite, Color color, bool raycast = true)
        {
            var img = go.GetComponent<T17Image>();
            if (img == null)
            {
                img = go.AddComponent<T17Image>();
            }
            img.sprite = sprite;
            img.color = color;
            img.raycastTarget = raycast;
            return img;
        }

        public static T17Text Text(GameObject go, Font font, string content, int size, Color color,
            TextAnchor align = TextAnchor.MiddleCenter)
        {
            var txt = go.GetComponent<T17Text>();
            if (txt == null)
            {
                txt = go.AddComponent<T17Text>();
            }
            txt.font = font;
            txt.fontSize = size;
            txt.alignment = align;
            txt.color = color;
            txt.raycastTarget = false;
            txt.m_bNeedsLocalization = false;
            txt.supportRichText = true;
            txt.horizontalOverflow = HorizontalWrapMode.Overflow;
            txt.verticalOverflow = VerticalWrapMode.Overflow;
            txt.text = content;
            return txt;
        }

        public static T17Button Button(GameObject go, T17Image target, Sprite pressed)
        {
            var btn = go.GetComponent<T17Button>();
            if (btn == null)
            {
                btn = go.AddComponent<T17Button>();
            }
            btn.targetGraphic = target;
            btn.transition = Selectable.Transition.ColorTint;
            var colors = btn.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(1f, 0.95f, 0.6f, 1f);
            colors.pressedColor = new Color(0.8f, 0.8f, 0.8f, 1f);
            btn.colors = colors;
            return btn;
        }
    }
}


