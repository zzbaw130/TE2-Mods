using UnityEngine;
using UnityEngine.UI;
namespace TE2_Qol
{
    // 只复制皮肤引用；原版左侧矩形、页签与所有页面始终不变。
    internal sealed class NativeInventoryPanels
    {
        internal RectTransform MenuPanel, MainPanel, SafeZone;
        internal T17Image Background;
        internal T17Text Caption;
        internal T17GridLayoutGroup NativeGrid;
        internal RectTransform DrawerHeader, DrawerList, HiddenList, Splitter;
        internal float HorizontalInset, CaptionHeight, CaptionTopInset, NativeGap, NativeCell;
        internal float SkinBorderPixels, SkinHeaderPixels;
        internal static NativeInventoryPanels Find(Transform scope)
        {
            RectTransform menu = null, main = null;
            for (Transform t = scope; t != null; t = t.parent)
                if (t.name == "MenuPanel" && t.Find("MainPanel") != null)
                { menu = t as RectTransform; main = t.Find("MainPanel") as RectTransform; break; }
            if (menu == null) return null;
            var b = main.Find("BackingGraphic");
            var body = main.Find("PanelBacker/MenuBody");
            if (b == null || body == null) return null;
            var result = new NativeInventoryPanels { MenuPanel = menu, MainPanel = main, SafeZone = menu.parent as RectTransform,
                Background = b.GetComponent<T17Image>(), Caption = body.Find("PanelTitle").GetComponent<T17Text>(),
                DrawerHeader = body.Find("Desk/Drawer/Backer") as RectTransform,
                DrawerList = body.Find("Desk/Drawer/ItemList") as RectTransform,
                HiddenList = body.Find("Desk/Hidden Compartment/ItemList") as RectTransform,
                Splitter = body.Find("Desk/TabSplitter") as RectTransform };
            result.NativeGrid = result.DrawerList.GetComponent<T17GridLayoutGroup>();
            result.NativeCell = result.NativeGrid.cellSize.x;
            result.NativeGap = result.NativeGrid.spacing.x;
            Rect frame = BoundsIn(main, b as RectTransform), title = BoundsIn(main, result.Caption.transform as RectTransform);
            result.HorizontalInset = BoundsIn(main, result.DrawerHeader).xMin - frame.xMin;
            result.CaptionHeight = title.height; result.CaptionTopInset = frame.yMax - title.yMax;
            var sprite = result.Background.sprite;
            float scale = frame.width / sprite.rect.width;
            result.SkinBorderPixels = BoundsIn(main, result.Splitter).height / scale;
            float trim = sprite.rect.height - sprite.textureRect.height - sprite.textureRectOffset.y;
            result.SkinHeaderPixels = (frame.yMax - title.yMin) / scale - trim;
            return result;
        }
        internal Rect BackpackArea(RectTransform root)
        {
            Rect left = BoundsIn(root, Background.transform as RectTransform), safe = BoundsIn(root, SafeZone);
            float inset = HorizontalInset * left.width / (Background.transform as RectTransform).rect.width;
            float space = inset - NativeGap;
            float top = safe.yMax;
            bool found = false;
            foreach (var hud in Object.FindObjectsOfType<AlertnessStarHUD>())
            {
                var stars = HarmonyLib.Traverse.Create(hud).Field("m_StarArray").GetValue<T17Image[]>();
                if (stars == null) continue;
                foreach (var star in stars)
                {
                    if (star == null) continue;
                    Rect bounds = BoundsIn(root, star.transform as RectTransform);
                    if (bounds.height <= 0 || !safe.Contains(bounds.center)) continue;
                    top = Mathf.Min(top, bounds.yMin); found = true;
                }
            }
            if (!found) top = left.center.y;
            return Rect.MinMaxRect(left.xMax + space, safe.yMin + space, safe.xMax - space, top - space);
        }
        internal GameObject CloneBackground(Transform parent)
        {
            var go = UiFactory.Node("TE2_BackpackBackground", parent);
            var surface = go.AddComponent<NativePanelGraphic>();
            surface.color = Background.color; surface.material = Background.material;
            surface.Configure(Background.sprite, SkinBorderPixels, SkinHeaderPixels);
            return go;
        }
        internal T17Text CloneCaption(Transform parent)
        {
            var go = Object.Instantiate(Caption.gameObject, parent);
            go.name = "TE2_BackpackTitle";
            var title = go.GetComponent<T17Text>();
            title.raycastTarget = false; title.m_bNeedsLocalization = false;
            return title;
        }
        internal static Rect BoundsIn(RectTransform root, RectTransform target)
        {
            var c = new Vector3[4]; target.GetWorldCorners(c);
            Vector3 min = root.InverseTransformPoint(c[0]), max = root.InverseTransformPoint(c[2]);
            return Rect.MinMaxRect(min.x, min.y, max.x, max.y);
        }
        internal static void Place(RectTransform target, RectTransform space, Rect area)
        {
            var parent = target.parent as RectTransform;
            Vector3 tl = parent.InverseTransformPoint(space.TransformPoint(new Vector3(area.xMin, area.yMax)));
            Vector3 br = parent.InverseTransformPoint(space.TransformPoint(new Vector3(area.xMax, area.yMin)));
            var element = target.GetComponent<LayoutElement>();
            if (element == null) element = target.gameObject.AddComponent<LayoutElement>();
            element.ignoreLayout = true;
            target.anchorMin = parent.pivot; target.anchorMax = parent.pivot; target.pivot = Vector2.up;
            target.localScale = Vector3.one;
            target.sizeDelta = new Vector2(br.x - tl.x, tl.y - br.y); target.anchoredPosition = tl;
        }
        internal static bool Same(Rect a, Rect b) { return (a.position-b.position).sqrMagnitude < 0.01f && (a.size-b.size).sqrMagnitude < 0.01f; }
    }
}
