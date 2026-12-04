using System;
using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace TE2_ModMenu
{
    // 原版 T17TabPanel 负责切换和 Show/Hide；本类只注册一个新的页面与按钮。
    internal static class ModTab
    {
        private sealed class Registration
        {
            internal ModMenuPage Page;
            internal T17Button Button;
            internal int Index;
            internal GameObject Splitter;
            internal HeadingStyle Heading;
        }

        private sealed class HeadingStyle
        {
            private readonly T17Text _text;
            private readonly Vector2 _min, _max, _pivot, _size, _position;
            private readonly bool _fit, _raycast, _localized;
            private readonly int _font, _minFont, _maxFont;
            private readonly HorizontalWrapMode _horizontal;
            private readonly VerticalWrapMode _vertical;
            private readonly TextAnchor _alignment;

            internal HeadingStyle(T17Text text)
            {
                _text = text;
                if (text == null) return;
                var rect = text.transform as RectTransform;
                _min = rect.anchorMin; _max = rect.anchorMax; _pivot = rect.pivot;
                _size = rect.sizeDelta; _position = rect.anchoredPosition;
                _fit = text.resizeTextForBestFit; _raycast = text.raycastTarget; _localized = text.m_bNeedsLocalization;
                _font = text.fontSize; _minFont = text.resizeTextMinSize; _maxFont = text.resizeTextMaxSize;
                _horizontal = text.horizontalOverflow; _vertical = text.verticalOverflow; _alignment = text.alignment;
            }

            internal void Restore()
            {
                if (_text == null) return;
                var rect = _text.transform as RectTransform;
                rect.anchorMin = _min; rect.anchorMax = _max; rect.pivot = _pivot;
                rect.sizeDelta = _size; rect.anchoredPosition = _position;
                _text.resizeTextForBestFit = _fit; _text.raycastTarget = _raycast;
                _text.fontSize = _font; _text.resizeTextMinSize = _minFont; _text.resizeTextMaxSize = _maxFont;
                _text.horizontalOverflow = _horizontal; _text.verticalOverflow = _vertical;
                _text.alignment = _alignment; _text.m_bNeedsLocalization = _localized;
            }

            internal void Apply(string heading)
            {
                if (_text == null) return;
                Restore();
                var rect = _text.transform as RectTransform;
                var parent = rect.parent as RectTransform;
                Rect area = BoundsIn(parent, rect);
                float width = Mathf.Min(320f, area.width);
                var version = parent.Find("VersionNumber") as RectTransform;
                if (version != null)
                {
                    var versionText = version.GetComponent<Text>();
                    if (versionText != null)
                    {
                        Rect versionArea = BoundsIn(parent, version);
                        float scale = Mathf.Abs(parent.InverseTransformVector(version.TransformVector(Vector3.right)).x);
                        float versionLeft = versionArea.xMax - Mathf.Min(versionArea.width, versionText.preferredWidth * scale);
                        width = Mathf.Min(width, versionLeft - 16f - area.xMin);
                    }
                }
                rect.anchorMin = parent.pivot; rect.anchorMax = parent.pivot;
                rect.pivot = new Vector2(0f, 1f);
                rect.sizeDelta = new Vector2(Mathf.Max(16f, width), area.height);
                rect.anchoredPosition = new Vector2(area.xMin, area.yMax);
                _text.raycastTarget = false;
                _text.alignment = TextAnchor.MiddleLeft;
                _text.horizontalOverflow = HorizontalWrapMode.Wrap;
                _text.verticalOverflow = VerticalWrapMode.Truncate;
                _text.resizeTextMinSize = Mathf.Min(16, _font); _text.resizeTextMaxSize = _font;
                _text.resizeTextForBestFit = true;
                _text.SetNonLocalizedText(heading);
            }
        }
        private static readonly Dictionary<T17TabPanel, Registration> Pages = new Dictionary<T17TabPanel, Registration>();

        internal static void Ensure(T17TabPanel panel)
        {
            if (panel == null || panel.m_MenuBodies == null || panel.m_Buttons == null) return;
            int optionsIndex = -1;
            for (int i = 0; i < panel.m_MenuBodies.Length && i < panel.m_Buttons.Length; i++)
                if (panel.m_MenuBodies[i] is OptionsSettingsMenu) { optionsIndex = i; break; }
            if (optionsIndex < 0) return;
            try
            {
                Registration registered;
                if (Pages.TryGetValue(panel, out registered) && registered.Page != null && registered.Button != null)
                {
                    if (panel.m_MenuBodies.Length <= registered.Index)
                        Array.Resize(ref panel.m_MenuBodies, registered.Index + 1);
                    panel.m_MenuBodies[registered.Index] = registered.Page;
                    registered.Button.gameObject.SetActive(true);
                    registered.Button.interactable = true;
                    Traverse.Create(panel).Field("m_MaxTabIndex").SetValue(panel.m_MenuBodies.Length - 1);
                    return;
                }
                var source = panel.m_MenuBodies[optionsIndex] as OptionsSettingsMenu;
                ModMenuPage page;
                if (!ModMenuPage.TryCreate(source, out page))
                {
                    Plugin.Log.LogDebug("[modtab] waiting for native controls: " + GetPath(source.transform));
                    return;
                }
                var button = CloneTab(panel, panel.m_Buttons[optionsIndex], optionsIndex);
                int index = panel.m_Buttons.Length;
                Array.Resize(ref panel.m_Buttons, index + 1);
                panel.m_Buttons[index] = button;
                Array.Resize(ref panel.m_MenuBodies, index + 1);
                panel.m_MenuBodies[index] = page;
                if (panel.m_MenuDelegates != null) Array.Resize(ref panel.m_MenuDelegates, index + 1);
                if (panel.m_TabSplitterSprites != null && optionsIndex < panel.m_TabSplitterSprites.Length)
                {
                    var sprite = panel.m_TabSplitterSprites[optionsIndex];
                    Array.Resize(ref panel.m_TabSplitterSprites, index + 1);
                    panel.m_TabSplitterSprites[index] = sprite;
                }
                if (panel.m_TabTitleTags != null && optionsIndex < panel.m_TabTitleTags.Length)
                {
                    string title = panel.m_TabTitleTags[optionsIndex];
                    Array.Resize(ref panel.m_TabTitleTags, index + 1);
                    panel.m_TabTitleTags[index] = title;
                }
                var icons = Traverse.Create(panel).Field("m_ButtonChildImages").GetValue<T17Image[]>();
                if (icons == null) icons = new T17Image[index + 1];
                else Array.Resize(ref icons, index + 1);
                icons[index] = button.transform.childCount > 0 ? button.transform.GetChild(0).GetComponent<T17Image>() : null;
                Traverse.Create(panel).Field("m_ButtonChildImages").SetValue(icons);
                Traverse.Create(panel).Field("m_MaxTabIndex").SetValue(index);
                Pages[panel] = new Registration { Page = page, Button = button, Index = index,
                    Splitter = CreateSplitter(panel, panel.m_Buttons[optionsIndex], button, optionsIndex),
                    Heading = new HeadingStyle(panel.m_TabTitle) };
                var watcher=panel.GetComponent<ModMenuLayoutWatcher>();
                if(watcher==null)watcher=panel.gameObject.AddComponent<ModMenuLayoutWatcher>();
                watcher.Panel=panel;page.LayoutWatcher=watcher;watcher.Request();
                Plugin.Log.LogInfo("[modtab] registered native gear tab at index " + index + " in " + GetPath(panel.transform));
            }
            catch (Exception e) { Plugin.Log.LogError("[modtab] registration failed: " + e); }
        }

        internal static void EnsureForOptions(OptionsSettingsMenu options)
        {
            if (options == null) return;
            for (Transform scope = options.transform.parent; scope != null; scope = scope.parent)
            {
                var panels = scope.GetComponentsInChildren<T17TabPanel>(true);
                for (int i = 0; i < panels.Length; i++)
                {
                    if (panels[i].m_MenuBodies == null) continue;
                    for (int b = 0; b < panels[i].m_MenuBodies.Length; b++)
                        if (panels[i].m_MenuBodies[b] == options) { Ensure(panels[i]); return; }
                }
            }
        }

        internal static void RestoreHeading(ModMenuPage page)
        {
            foreach (var pair in Pages)
                if (pair.Value.Page == page) { pair.Value.Heading.Restore(); return; }
        }

        internal static T17Button CloneTab(T17TabPanel panel, T17Button source, int optionsIndex)
        {
            var parent = source.transform.parent as RectTransform;
            Rect sourceBounds = BoundsIn(parent, source.transform as RectTransform);
            float gap = 0f;
            if (optionsIndex > 0)
            {
                Rect previous = BoundsIn(parent, panel.m_Buttons[optionsIndex - 1].transform as RectTransform);
                gap = Mathf.Max(0f, sourceBounds.xMin - previous.xMax);
            }
            var staging = UiFactory.Node("TE2_TabStaging", parent);
            staging.SetActive(false);
            var go = UnityEngine.Object.Instantiate(source.gameObject, staging.transform);
            go.name = "TE2_ModTab";
            go.SetActive(false);
            var button = go.GetComponent<T17Button>();
            button.onClick = new Button.ButtonClickedEvent();
            button.onClick.AddListener(delegate { panel.OnTabButtonClicked(button, null); });
            button.OnButtonSelectEvent = new UnityEvent();
            var rect = go.transform as RectTransform;
            rect.SetParent(parent, false);
            PositionTab(button,source,sourceBounds,gap);
            var element = go.GetComponent<LayoutElement>();
            if (element == null) element = go.AddComponent<LayoutElement>();
            element.ignoreLayout = true;
            button.interactable = true;
            go.SetActive(true);
            UnityEngine.Object.DestroyImmediate(staging);
            return button;
        }

        private static void PositionTab(T17Button button,T17Button source,Rect sourceBounds,float gap)
        {
            var parent=source.transform.parent as RectTransform;
            var rect=button.transform as RectTransform;
            rect.anchorMin = new Vector2(0f, 1f);
            rect.anchorMax = new Vector2(0f, 1f);
            rect.pivot = new Vector2(0f, 1f);
            rect.sizeDelta = sourceBounds.size;
            rect.anchoredPosition = new Vector2(sourceBounds.xMax + gap - parent.rect.xMin,
                sourceBounds.yMax - parent.rect.yMax);
        }

        internal static void RefreshLayout(T17TabPanel panel)
        {
            Registration registered;
            if(!Pages.TryGetValue(panel,out registered)||registered.Page==null||registered.Button==null)return;
            int optionsIndex=-1;
            for(int i=0;i<panel.m_MenuBodies.Length;i++)if(panel.m_MenuBodies[i] is OptionsSettingsMenu){optionsIndex=i;break;}
            if(optionsIndex<0)return;
            var source=panel.m_Buttons[optionsIndex];var parent=source.transform.parent as RectTransform;
            Rect bounds=BoundsIn(parent,source.transform as RectTransform);
            float gap=optionsIndex>0?Mathf.Max(0f,bounds.xMin-BoundsIn(parent,panel.m_Buttons[optionsIndex-1].transform as RectTransform).xMax):0f;
            PositionTab(registered.Button,source,bounds,gap);
            if(registered.Splitter!=null)UnityEngine.Object.DestroyImmediate(registered.Splitter);
            registered.Splitter=CreateSplitter(panel,source,registered.Button,optionsIndex);
            registered.Page.RefreshLayout(true);
            AfterSwitch(panel);
        }

        internal static Rect BoundsIn(RectTransform root, RectTransform item)
        {
            var corners = new Vector3[4]; item.GetWorldCorners(corners);
            Vector3 min = root.InverseTransformPoint(corners[0]);
            Vector3 max = root.InverseTransformPoint(corners[2]);
            return Rect.MinMaxRect(min.x, min.y, max.x, max.y);
        }

        private static GameObject CreateSplitter(T17TabPanel panel, T17Button options, T17Button mod, int optionsIndex)
        {
            // 原生分隔条的缺口位于第三个页签下，复用同一精灵把缺口平移到第四个。
            if (panel.m_TabSplitter == null || panel.m_TabSplitterSprites == null
                || optionsIndex >= panel.m_TabSplitterSprites.Length) return null;
            var original = panel.m_TabSplitter.transform as RectTransform;
            float shift = BoundsIn(original, mod.transform as RectTransform).xMin
                - BoundsIn(original, options.transform as RectTransform).xMin;
            float width = original.rect.width;
            if (shift <= 0f || width <= shift + 16f) return null;
            var go = UiFactory.Node("TE2_ModTabSplitter", original.parent);
            go.SetActive(false);
            var rect = go.transform as RectTransform;
            rect.anchorMin = original.anchorMin; rect.anchorMax = original.anchorMax;
            rect.pivot = original.pivot; rect.sizeDelta = original.sizeDelta;
            rect.anchoredPosition = original.anchoredPosition; rect.localScale = original.localScale;
            var sprite = panel.m_TabSplitterSprites[optionsIndex];
            SplitterPart(panel.m_TabSplitter, sprite, rect, 0f, shift, width, 0f);
            SplitterPart(panel.m_TabSplitter, sprite, rect, shift, width - shift - 16f, width, 0f);
            SplitterPart(panel.m_TabSplitter, sprite, rect, width - 16f, 16f, width, -(width - 16f));
            return go;
        }

        private static void SplitterPart(T17Image source, Sprite sprite, RectTransform host,
            float offset, float visibleWidth, float imageWidth, float imageOffset)
        {
            var part = UiFactory.Node("Part", host);
            var mask = part.transform as RectTransform;
            mask.anchorMin = Vector2.zero; mask.anchorMax = new Vector2(0f, 1f);
            mask.pivot = Vector2.zero; mask.sizeDelta = new Vector2(visibleWidth, 0f);
            mask.anchoredPosition = new Vector2(offset, 0f);
            part.AddComponent<RectMask2D>();
            var imageGo = UnityEngine.Object.Instantiate(source.gameObject, part.transform);
            var imageRect = imageGo.transform as RectTransform;
            imageRect.anchorMin = Vector2.zero; imageRect.anchorMax = new Vector2(0f, 1f);
            imageRect.pivot = Vector2.zero; imageRect.sizeDelta = new Vector2(imageWidth, 0f);
            imageRect.anchoredPosition = new Vector2(imageOffset, 0f);
            var nativeImage = imageGo.GetComponent<T17Image>();
            nativeImage.sprite = sprite; nativeImage.enabled = true; nativeImage.raycastTarget = false;
        }

        internal static string GetPath(Transform item)
        {
            if (item == null) return "<null>";
            string path = item.name;
            for (Transform parent = item.parent; parent != null; parent = parent.parent)
                path = parent.name + "/" + path;
            return path;
        }

        internal static void AfterSwitch(T17TabPanel panel)
        {
            Registration registered;
            if (!Pages.TryGetValue(panel, out registered) || registered.Page == null) return;
            if (registered.Splitter != null)
            {
                bool selected = panel.CurrentTabIndex == registered.Index;
                registered.Splitter.SetActive(selected);
                panel.m_TabSplitter.enabled = !selected;
            }
            if (panel.CurrentGamer != null)
                registered.Button.SetGamerForEventSystem(panel.CurrentGamer, panel.CachedEventSystem);
            if (panel.m_TabTitle == null) return;
            if (panel.CurrentTabIndex == registered.Index)
            {
                registered.Heading.Apply(registered.Page.Heading);
            }
            else
            {
                registered.Heading.Restore();
                panel.m_TabTitle.m_bNeedsLocalization = true;
                if (panel.m_TabTitleTags != null && panel.CurrentTabIndex < panel.m_TabTitleTags.Length)
                    panel.m_TabTitle.SetNewLocalizationTag(panel.m_TabTitleTags[panel.CurrentTabIndex]);
            }
        }
    }
}
