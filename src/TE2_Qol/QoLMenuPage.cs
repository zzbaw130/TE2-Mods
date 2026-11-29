using System;
using System.Collections.Generic;
using BepInEx.Configuration;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace TE2_Qol
{
    public sealed class SettingHintTarget : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
    {
        internal QoLMenuPage Page;
        internal ModSetting Setting;
        public void OnPointerEnter(PointerEventData eventData) { if(Page!=null)Page.HoverSetting(Setting,true); }
        public void OnPointerExit(PointerEventData eventData) { if(Page!=null)Page.HoverSetting(Setting,false); }
        private void OnDisable() { if(Page!=null)Page.HoverSetting(Setting,false); }
    }

    public class QoLMenuPage : BaseMenuBehaviour
    {
        private GameObject _rowTemplate;
        private T17Button _apply, _defaults, _recommended;
        private T17Text _status;
        private RectTransform _content, _viewport;
        private ScrollRect _scroll;
        private float _rowHeight;
        private int _statusFont;
        private Font _font;
        private Color _textColor;
        private bool _confirmingShrink;
        private bool _confirmingLeave;
        private string _statusMessage;
        private ModSetting _hovered;
        private readonly List<EditorRow> _rows = new List<EditorRow>();
        private readonly List<EditorGroup> _groups = new List<EditorGroup>();
        private static readonly HashSet<string> CollapsedGroups = new HashSet<string>();
        private sealed class EditorGroup
        {
            internal string Id;internal RectTransform Rect;internal T17Button Button;internal T17Text Arrow;
            internal RectTransform Empty;internal readonly List<EditorRow> Rows=new List<EditorRow>();
        }
        internal string Heading { get; private set; }

        internal static bool TryCreate(OptionsSettingsMenu source, out QoLMenuPage page)
        {
            page = null;
            var sourceSlider = source.m_MusicSlider_Desktop != null ? source.m_MusicSlider_Desktop : source.m_MusicSlider_Console;
            if (sourceSlider == null)
            {
                var desktop = source.transform.Find("Desktop");
                sourceSlider = desktop != null ? desktop.GetComponentInChildren<T17StatsSlider>(true)
                    : source.GetComponentInChildren<T17StatsSlider>(true);
            }
            // 游戏内资源的四个按钮字段为空，但原生 ApplyButton / DefaultslButton 节点存在。
            var apply = source.m_ApplyButton != null ? source.m_ApplyButton : FindButton(source, "ApplyButton");
            var defaults = source.m_DefaultButton != null ? source.m_DefaultButton : FindButton(source, "DefaultslButton");
            if (defaults == null) defaults = FindButton(source, "DefaultsButton");
            if (defaults == null) defaults = FindButton(source, "DefaultButton");
            if (sourceSlider == null || apply == null || defaults == null) return false;
            var go = UiFactory.Node("TE2_ModSettings", source.transform.parent);
            go.SetActive(false);
            var rect = go.transform as RectTransform;
            var original = source.transform as RectTransform;
            rect.anchorMin = original.anchorMin; rect.anchorMax = original.anchorMax;
            rect.pivot = original.pivot; rect.sizeDelta = original.sizeDelta;
            rect.anchoredPosition = original.anchoredPosition; rect.localScale = original.localScale;
            page = go.AddComponent<QoLMenuPage>();
            page.m_TabIcon = source.m_TabIcon; page.m_TabIconDisabled = source.m_TabIconDisabled;
            page.m_LegendIconData = new List<BaseMenuBehaviour.LegendIconData>();
            // 原版 SettingsFrontendMenu 会把返回请求分派给当前页的 UICancel。
            // 当前页必须注册自己的返回处理器，同时避免父级重复处理同一次 Esc。
            var cancel = go.AddComponent<NavigateOnUICancel>();
            var pageForCancel = page;
            cancel.m_DoThisOnUICancel = new UnityEvent();
            cancel.m_DoThisOnUICancel.AddListener(delegate {
                pageForCancel.ConfirmChangeFocus(delegate(bool allowed) { if (allowed) ReturnToPreviousMenu(source); });
            });
            page.m_bShouldBlockParentCancelHandler = true;
            page.Heading = "TE2_QoL";
            page.Configure(sourceSlider, apply, defaults);
            return true;
        }

        private static T17Button FindButton(OptionsSettingsMenu source, string name)
        {
            var buttons = source.GetComponentsInChildren<T17Button>(true);
            for (int i = 0; i < buttons.Length; i++)
                if (string.Equals(buttons[i].name, name, StringComparison.OrdinalIgnoreCase)) return buttons[i];
            return null;
        }

        private static void ReturnToPreviousMenu(OptionsSettingsMenu source)
        {
            if (source == null) return;
            var cancel = source.GetComponent<NavigateOnUICancel>();
            if (cancel == null)
            {
                // 游戏内由 HelpAndOptionsMenu 的原生 OnSettingsClose 返回暂停菜单。
                var owner = source.GetComponentInParent<SettingsFrontendMenu>();
                if (owner != null) cancel = owner.GetComponent<NavigateOnUICancel>();
            }
            if (cancel != null && cancel.m_DoThisOnUICancel != null)
                cancel.m_DoThisOnUICancel.Invoke();
            else Plugin.Log.LogWarning("[modmenu] native cancel route was not found: " + ModTab.GetPath(source.transform));
        }

        private static T17Button CloneButton(T17Button source, Transform parent)
        {
            var go = UnityEngine.Object.Instantiate(source.gameObject, parent);
            var helper = go.GetComponent<NavigationHelper>();
            if (helper != null) UnityEngine.Object.DestroyImmediate(helper);
            var button = go.GetComponent<T17Button>();
            button.onClick = new Button.ButtonClickedEvent();
            button.OnButtonSelectEvent = new UnityEvent();
            button.interactable = true;
            go.SetActive(true);
            return button;
        }

        private void Configure(T17StatsSlider sourceSlider, T17Button apply, T17Button defaults)
        {
            var root = transform as RectTransform;
            var sourceRow = sourceSlider.transform.parent as RectTransform;
            Rect rowBounds = ModTab.BoundsIn(root, sourceRow);
            Rect applyBounds = ModTab.BoundsIn(root, apply.transform as RectTransform);
            Rect defaultsBounds = ModTab.BoundsIn(root, defaults.transform as RectTransform);
            _rowHeight = rowBounds.height > 20f ? rowBounds.height : 64f;
            _rowTemplate = UnityEngine.Object.Instantiate(sourceRow.gameObject, transform);
            _rowTemplate.name = "TE2_RowTemplate";
            _rowTemplate.SetActive(false);
            var label = _rowTemplate.transform.Find("SettingTitle").GetComponent<T17Text>();
            _font = label.font; _textColor = label.color;
            _apply = CloneButton(apply, transform);
            _defaults = CloneButton(defaults, transform);
            _recommended = CloneButton(defaults, transform);_recommended.name="TE2_RecommendedButton";
            _apply.onClick.AddListener(Apply);
            _defaults.onClick.AddListener(Original);
            _recommended.onClick.AddListener(Recommended);
            ButtonLabel(_defaults,"原版");ButtonLabel(_recommended,"推荐");
            float buttonGap=Mathf.Max(0f,applyBounds.xMin-defaultsBounds.xMax);
            float buttonWidth=Mathf.Min(Mathf.Min(defaultsBounds.width,applyBounds.width),Mathf.Max(0f,(applyBounds.xMax-rowBounds.xMin-buttonGap*2f)/3f));
            // 使用原生按钮间距和配置行边界计算三按钮的位置，右侧与原版“应用”对齐。
            Place(_apply.transform as RectTransform,new Rect(applyBounds.xMax-buttonWidth,applyBounds.yMin,buttonWidth,applyBounds.height));
            Place(_recommended.transform as RectTransform,new Rect(applyBounds.xMax-buttonWidth*2f-buttonGap,applyBounds.yMin,buttonWidth,applyBounds.height));
            Place(_defaults.transform as RectTransform,new Rect(applyBounds.xMax-buttonWidth*3f-buttonGap*2f,applyBounds.yMin,buttonWidth,applyBounds.height));

            var view = UiFactory.Node("TE2_ConfigViewport", transform);
            _viewport = view.transform as RectTransform;
            float statusGap = Mathf.Max(0f, rowBounds.height - applyBounds.height);
            float bottom = applyBounds.yMax + _rowHeight + statusGap * 2f;
            Place(_viewport, new Rect(rowBounds.xMin, bottom, rowBounds.width, Mathf.Max(_rowHeight, rowBounds.yMax - bottom)));
            UiFactory.Image(view, null, Color.clear, true);
            view.AddComponent<RectMask2D>();
            _content = UiFactory.Node("TE2_ConfigContent", view.transform).transform as RectTransform;
            _content.anchorMin = new Vector2(0f, 1f); _content.anchorMax = new Vector2(1f, 1f);
            _content.pivot = new Vector2(0.5f, 1f); _content.anchoredPosition = Vector2.zero;
            _content.sizeDelta = Vector2.zero;
            _scroll = view.AddComponent<ScrollRect>();
            _scroll.viewport = _viewport; _scroll.content = _content;
            _scroll.horizontal = false; _scroll.vertical = true; _scroll.inertia = false;
            _scroll.movementType = ScrollRect.MovementType.Clamped; _scroll.scrollSensitivity = _rowHeight + 8f;
            var statusGo = UiFactory.Node("TE2_ConfigStatus", transform);
            Place(statusGo.transform as RectTransform, new Rect(rowBounds.xMin, applyBounds.yMax + statusGap, rowBounds.width, _rowHeight));
            _status = UiFactory.Text(statusGo, _font, string.Empty, label.fontSize, _textColor, TextAnchor.MiddleLeft);
            _statusFont=label.fontSize;
            _status.horizontalOverflow = HorizontalWrapMode.Wrap;
            _status.raycastTarget = false;
        }

        private static void Place(RectTransform rect, Rect area)
        {
            var parent = rect.parent as RectTransform;
            rect.anchorMin = parent.pivot; rect.anchorMax = parent.pivot; rect.pivot = new Vector2(0f, 1f);
            rect.sizeDelta = area.size; rect.anchoredPosition = new Vector2(area.xMin, area.yMax);
        }
        private static void ButtonLabel(T17Button button,string value)
        {
            var label=button.GetComponentInChildren<T17Text>(true);if(label==null)return;
            label.m_bNeedsLocalization=false;label.SetNonLocalizedText(value);
        }

        public override bool Show(Gamer gamer, BaseMenuBehaviour parent, GameObject invoker, bool hideInvoker = true)
        {
            MultiplayerSession.Ensure();
            if (!base.Show(gamer, parent, invoker, hideInvoker)) return false;
            _confirmingShrink=false;
            _confirmingLeave=false; _hovered=null;
            try
            {
                BuildRows();
                SetStatus(MultiplayerSession.IsGuest?MultiplayerSession.Status:"修改后点击“应用”立即生效。");
                var buttons = GetComponentsInChildren<T17Button>(true);
                for (int i = 0; i < buttons.Length; i++) buttons[i].SetGamerForEventSystem(gamer, CachedEventSystem);
                var sliders = GetComponentsInChildren<T17Slider>(true);
                for (int i = 0; i < sliders.Length; i++) sliders[i].SetGamerForEventSystem(gamer, CachedEventSystem);
            }
            catch (Exception e)
            {
                Plugin.Log.LogError("[modmenu] build failed: " + e);
                if (_status != null) SetStatus("配置页面创建失败，请查看日志。");
            }
            return true;
        }

        public override bool Hide(bool restoreInvokerState = true, bool isTabSwitch = false)
        {
            bool hidden = base.Hide(restoreInvokerState, isTabSwitch);
            if (hidden) ModTab.RestoreHeading(this);
            return hidden;
        }

        private bool HasPendingChanges()
        {
            for (int i=0;i<_rows.Count;i++) if (_rows[i].Setting.IsDirty) return true;
            return false;
        }

        public override void ConfirmChangeFocus(ConfirmFocusCallback confirmCallback)
        {
            if (_confirmingLeave || _confirmingShrink) { confirmCallback(false); return; }
            if (!HasPendingChanges()) { confirmCallback(true); return; }
            var dialog=T17DialogBoxManager.GetDialog(CurrentGamePlayer!=null,CurrentGamePlayer,true);
            if (dialog==null) { SetStatus("未能打开确认窗口，请稍后重试。"); confirmCallback(false); return; }
            dialog.Initialize(true,true,false,"未应用的修改","你有未应用的修改，是否应用？",
                "Text.Dialog.Prompt.Yes","Text.Dialog.Prompt.No",string.Empty,T17DialogBox.Symbols.Warning,false,false);
            var reference=_rowTemplate.transform.Find("SettingTitle").GetComponent<T17Text>();
            ShrinkDialogText.Configure(dialog,reference.fontSize);
            dialog.OnUpdate=delegate(T17DialogBox box) { ShrinkDialogText.Refresh(box); };
            _confirmingLeave=true;
            dialog.OnConfirm=delegate(T17DialogBox box) {
                _confirmingLeave=false;
                Apply(delegate(bool applied) { confirmCallback(applied); });
            };
            dialog.OnDecline=delegate(T17DialogBox box) {
                _confirmingLeave=false;
                for (int i=0;i<_rows.Count;i++) { _rows[i].Setting.Reload(); _rows[i].Refresh(); }
                confirmCallback(true);
            };
            dialog.OnCancel=delegate(T17DialogBox box) { _confirmingLeave=false; confirmCallback(false); };
            dialog.Show();
        }

        private void SetStatus(string message)
        {
            _statusMessage=message;
            RefreshStatus();
        }
        internal void HoverSetting(ModSetting setting, bool entered)
        {
            if (entered) _hovered=setting;
            else if (_hovered==setting) _hovered=null;
            RefreshStatus();
        }
        private void RefreshStatus()
        {
            if (_status==null)return;
            _status.text=_hovered!=null && !string.IsNullOrEmpty(_hovered.Hint) ? _hovered.Hint : _statusMessage;
            NativeTypography.Fit(_status,_statusFont,true);
        }
        private void Edited() { SetStatus(HasPendingChanges()?"有未应用的修改。":"修改后点击“应用”立即生效。"); }

        internal static void RefreshNetworkState()
        {
            foreach(var page in LiveCapacity.SceneObjects<QoLMenuPage>())
            {
                foreach(var row in page._rows)
                {if(row.Setting.HostControlled)row.Setting.Reload();row.Refresh();}
                page.WireNavigation();
                if(page._status!=null)page.SetStatus(page.HasPendingChanges()?"有未应用的修改。":MultiplayerSession.IsGuest?MultiplayerSession.Status:"修改后点击“应用”立即生效。");
            }
        }

        private void BuildRows()
        {
            _hovered=null;
            _rows.Clear();_groups.Clear();
            while (_content.childCount > 0) UnityEngine.Object.DestroyImmediate(_content.GetChild(0).gameObject);
            var groups = ModSettingsCatalog.Read();
            Heading = "模组配置";
            for (int g = 0; g < groups.Count; g++)
            {
                var group=CreateGroup(groups[g],g);_groups.Add(group);
                if (groups[g].Settings.Count == 0)
                {
                    var empty = UiFactory.Node("NoSettings", _content);
                    group.Empty=empty.transform as RectTransform;
                    UiFactory.Text(empty, _font, "此模组没有可配置项目。", 22, _textColor, TextAnchor.MiddleLeft);
                }
                for (int i = 0; i < groups[g].Settings.Count; i++)
                {
                    var go = UnityEngine.Object.Instantiate(_rowTemplate, _content);
                    go.name = "Setting_" + g + "_" + i;
                    SetRowRect(go.transform as RectTransform, 0f, _rowHeight);
                    var row = new EditorRow(this, go, groups[g].Settings[i]);
                    _rows.Add(row);group.Rows.Add(row);go.SetActive(true);
                }
            }
            _content.anchoredPosition = Vector2.zero;
            LayoutGroups(null);
        }

        private EditorGroup CreateGroup(ModSettingsGroup settings,int index)
        {
            var group=new EditorGroup{Id=string.IsNullOrEmpty(settings.Id)?settings.Name:settings.Id};
            var go=UiFactory.Node("Mod_"+index,_content);group.Rect=go.transform as RectTransform;
            float height=_rowHeight*.75f,gap=_rowHeight/8f;
            SetRowRect(group.Rect,0f,height);
            var image=UiFactory.Image(go,null,new Color(_textColor.r,_textColor.g,_textColor.b,.08f),true);
            group.Button=UiFactory.Button(go,image,null);
            var title=UiFactory.Node("Title",go.transform);
            var text=UiFactory.Text(title,_font,settings.Name,28,_textColor,TextAnchor.MiddleLeft);
            var rect=title.transform as RectTransform;rect.anchorMin=Vector2.zero;rect.anchorMax=Vector2.one;rect.offsetMin=new Vector2(gap,0);rect.offsetMax=new Vector2(-height,0);
            text.horizontalOverflow=HorizontalWrapMode.Wrap;text.resizeTextForBestFit=true;text.resizeTextMinSize=text.fontSize/2;text.resizeTextMaxSize=text.fontSize;
            var arrow=UiFactory.Node("Expand",go.transform);group.Arrow=UiFactory.Text(arrow,_font,string.Empty,text.fontSize,_textColor);
            rect=arrow.transform as RectTransform;rect.anchorMin=new Vector2(1,0);rect.anchorMax=Vector2.one;rect.pivot=new Vector2(1,.5f);rect.sizeDelta=new Vector2(height,0);rect.anchoredPosition=Vector2.zero;
            group.Button.onClick.AddListener(delegate{if(!CollapsedGroups.Add(group.Id))CollapsedGroups.Remove(group.Id);LayoutGroups(group);});
            group.Button.OnButtonSelect+=delegate(T17Button button){Reveal(group.Rect);};
            return group;
        }

        private void LayoutGroups(EditorGroup anchor)
        {
            float current=_content.anchoredPosition.y,anchorY=anchor!=null?-anchor.Rect.anchoredPosition.y-current:0f;
            float offset=0f,gap=_rowHeight/8f,headerHeight=_rowHeight*.75f;
            foreach(var group in _groups)
            {
                bool expanded=!CollapsedGroups.Contains(group.Id);
                SetRowRect(group.Rect,offset,headerHeight);offset+=headerHeight+gap;
                group.Arrow.text=expanded?"▼":"▶";
                if(group.Empty!=null){group.Empty.gameObject.SetActive(expanded);if(expanded){SetRowRect(group.Empty,offset,headerHeight);offset+=headerHeight+gap;}}
                foreach(var row in group.Rows){row.RowRect.gameObject.SetActive(expanded);if(expanded){SetRowRect(row.RowRect,offset,_rowHeight);offset+=_rowHeight+gap;}}
            }
            _content.sizeDelta=new Vector2(0f,Mathf.Max(0f,offset-gap));
            float desired=anchor!=null?-anchor.Rect.anchoredPosition.y-anchorY:current;
            _scroll.velocity=Vector2.zero;
            _content.anchoredPosition=new Vector2(0f,Mathf.Clamp(desired,0f,Mathf.Max(0f,_content.rect.height-_viewport.rect.height)));
            WireNavigation();RefreshStatus();
        }

        private static void SetRowRect(RectTransform rect, float offset, float height)
        {
            rect.anchorMin = new Vector2(0f, 1f); rect.anchorMax = new Vector2(1f, 1f);
            rect.pivot = new Vector2(0.5f, 1f); rect.sizeDelta = new Vector2(0f, height);
            rect.anchoredPosition = new Vector2(0f, -offset); rect.localScale = Vector3.one;
        }

        private void WireNavigation()
        {
            var available=new List<Selectable>();var editors=new Dictionary<Selectable,EditorRow>();
            foreach(var group in _groups)
            {available.Add(group.Button);foreach(var row in group.Rows)if(row.RowRect.gameObject.activeSelf&&!row.Setting.Locked){available.Add(row.First);editors[row.First]=row;}}
            for (int i = 0; i < available.Count; i++)
            {
                var selectable=available[i];EditorRow row;
                Selectable above = i > 0 ? available[i - 1] : null;
                Selectable below = i + 1 < available.Count ? available[i + 1] : _apply;
                if(editors.TryGetValue(selectable,out row))row.Wire(above,below);
                else{var headerNav=selectable.navigation;headerNav.mode=Navigation.Mode.Explicit;headerNav.selectOnUp=above;headerNav.selectOnDown=below;headerNav.selectOnLeft=null;headerNav.selectOnRight=null;selectable.navigation=headerNav;}
            }
            m_TopSelectable = available.Count > 0 ? available[0] : _apply;
            m_BottomSelectable = _apply; m_LeftSelectable = m_TopSelectable; m_RightSelectable = _apply;
            var nav = _apply.navigation; nav.mode = Navigation.Mode.Explicit;
            nav.selectOnLeft = _recommended; nav.selectOnRight = null;
            nav.selectOnUp = available.Count > 0 ? available[available.Count - 1] : null;
            nav.selectOnDown = null; _apply.navigation = nav;
            nav = _defaults.navigation; nav.mode = Navigation.Mode.Explicit;
            nav.selectOnRight = _recommended; nav.selectOnLeft = null;
            nav.selectOnUp = _apply.navigation.selectOnUp; nav.selectOnDown = null; _defaults.navigation = nav;
            nav=_recommended.navigation;nav.mode=Navigation.Mode.Explicit;
            nav.selectOnLeft=_defaults;nav.selectOnRight=_apply;
            nav.selectOnUp=_apply.navigation.selectOnUp;nav.selectOnDown=null;_recommended.navigation=nav;
        }

        private void Reveal(RectTransform row)
        {
            float current = _content.anchoredPosition.y;
            float top = -row.anchoredPosition.y, bottom = top + row.rect.height;
            float desired = top < current ? top : bottom > current + _viewport.rect.height ? bottom - _viewport.rect.height : current;
            _content.anchoredPosition = new Vector2(0f, Mathf.Clamp(desired, 0f, Mathf.Max(0f, _content.rect.height - _viewport.rect.height)));
        }

        private void Original()
        {
            for (int i=0;i<_rows.Count;i++)
            {
                if(!QoLSettingsPresets.Stage(_rows[i].Setting,false))_rows[i].Setting.Defaults();
                _rows[i].Refresh();
            }
            SetStatus("原版预设已填入，点击“应用”生效。");
        }
        private void Recommended()
        {
            for(int i=0;i<_rows.Count;i++)if(QoLSettingsPresets.Stage(_rows[i].Setting,true))_rows[i].Refresh();
            SetStatus("推荐预设已填入，点击“应用”生效。");
        }

        private void Apply()
        {
            Apply(null);
        }
        private void Apply(Action<bool> finished)
        {
            if(_confirmingShrink) { if(finished!=null)finished(false); return; }
            try
            {
                var values = new Dictionary<ModSetting, object>();
                MultiplayerSession.Ensure();
                int backpack = Plugin.BackpackCapacity(), drawer = Plugin.DrawerCapacity(), hidden = Plugin.HiddenCapacity();
                for (int i = 0; i < _rows.Count; i++)
                {
                    var setting = _rows[i].Setting;
                    object value = setting.ValueToApply(); values.Add(setting, value);
                    if (setting.CapacityKind == 0) backpack = (int)value;
                    if (setting.CapacityKind == 1) hidden = (int)value;
                    if (setting.CapacityKind == 2) drawer = (int)value;
                }
                if(CapacityPolicy.RequiresShrinkConfirmation(Plugin.BackpackCapacity(),Plugin.DrawerCapacity(),Plugin.HiddenCapacity(),backpack,drawer,hidden))
                {
                    ConfirmShrink(values,backpack,drawer,hidden,finished);
                    return;
                }
                bool applied=Commit(values,backpack,drawer,hidden);
                if(finished!=null)finished(applied);
            }
            catch (Exception e)
            {
                SetStatus("未能应用配置：" + e.Message);
                Plugin.Log.LogError("[modmenu] apply failed: " + e);
                if(finished!=null)finished(false);
            }
        }

        private void ConfirmShrink(Dictionary<ModSetting,object> values,int backpack,int drawer,int hidden,Action<bool> finished)
        {
            var dialog=T17DialogBoxManager.GetDialog(CurrentGamePlayer!=null,CurrentGamePlayer,true);
            if(dialog==null){SetStatus("未能打开确认窗口，请稍后重试。");if(finished!=null)finished(false);return;}
            string changes=string.Empty;
            if(backpack<Plugin.BackpackCapacity())changes+="背包 "+Plugin.BackpackCapacity()+"→"+backpack+"  ";
            if(drawer<Plugin.DrawerCapacity())changes+="工作台 "+Plugin.DrawerCapacity()+"→"+drawer+"  ";
            if(hidden<Plugin.HiddenCapacity())changes+="隐藏隔间 "+Plugin.HiddenCapacity()+"→"+hidden+"  ";
            dialog.Initialize(true,true,false,"确认缩小容量",changes.TrimEnd()+"\n超出容量的物品可能丢失。\n请先整理物品，是否继续？",
                "Text.Dialog.Prompt.Yes","Text.Dialog.Prompt.No",string.Empty,T17DialogBox.Symbols.Warning,false,false);
            var reference=_rowTemplate.transform.Find("SettingTitle").GetComponent<T17Text>();
            ShrinkDialogText.Configure(dialog,reference.fontSize);
            dialog.OnUpdate=delegate(T17DialogBox box){ShrinkDialogText.Refresh(box);};
            _confirmingShrink=true;
            dialog.OnConfirm=delegate(T17DialogBox box){_confirmingShrink=false;bool applied=Commit(values,backpack,drawer,hidden);if(finished!=null)finished(applied);};
            dialog.OnDecline=delegate(T17DialogBox box){_confirmingShrink=false;SetStatus("已取消缩容，配置未修改。");if(finished!=null)finished(false);};
            dialog.OnCancel=delegate(T17DialogBox box){_confirmingShrink=false;SetStatus("已取消缩容，配置未修改。");if(finished!=null)finished(false);};
            dialog.Show();
        }

        private bool Commit(Dictionary<ModSetting,object> values,int backpack,int drawer,int hidden)
        {
            try
            {
                string message;
                var files = new HashSet<ConfigFile>();
                foreach (var pair in values)
                {
                    if (pair.Key.Locked || pair.Key.CapacityKind >= 0 || object.Equals(pair.Key.Entry.BoxedValue, pair.Value)) continue;
                    pair.Key.Entry.BoxedValue = pair.Value; files.Add(pair.Key.Entry.ConfigFile);
                }
                if(!LiveCapacity.TryApply(backpack,drawer,hidden,out message)){SetStatus(message);return false;}
                foreach (var file in files) file.Save();
                MultiplayerSession.HostCommitted();
                for (int i = 0; i < _rows.Count; i++) { _rows[i].Setting.Reload(); _rows[i].Refresh(); }
                SetStatus("已应用");
                return true;
            }
            catch (Exception e)
            {
                SetStatus("未能应用配置：" + e.Message);
                Plugin.Log.LogError("[modmenu] apply failed: " + e);
                return false;
            }
        }

        private sealed class EditorRow
        {
            internal readonly ModSetting Setting;
            internal RectTransform RowRect {get{return _rect;}}
            private readonly QoLMenuPage _page;
            private readonly RectTransform _rect;
            private readonly T17StatsSlider _stats;
            private readonly T17Button _minus, _plus;
            private InputField _input;
            private bool _refreshing;
            internal Selectable First { get { return _input != null ? (Selectable)_input : _minus; } }

            internal EditorRow(QoLMenuPage page, GameObject go, ModSetting setting)
            {
                _page = page; Setting = setting; _rect = go.transform as RectTransform;
                _stats = go.GetComponentInChildren<T17StatsSlider>(true);
                var label = go.transform.Find("SettingTitle").GetComponent<T17Text>();
                label.m_bNeedsLocalization = false; label.text = setting.Label;
                label.resizeTextForBestFit = true; label.resizeTextMinSize = 16; label.resizeTextMaxSize = label.fontSize;
                var labelRect = label.transform as RectTransform;
                labelRect.anchorMax = new Vector2(0.46f, labelRect.anchorMax.y);
                _minus = go.transform.Find("Minus").GetComponent<T17Button>();
                _plus = go.transform.Find("Plus").GetComponent<T17Button>();
                Rebind(_minus, -1); Rebind(_plus, 1);
                _stats.m_MinValue = 0; _stats.m_MaxValue = 100;
                _stats.m_ValueText.m_bNeedsLocalization = false;
                _stats.m_VisibleSlider.onValueChanged = new Slider.SliderEvent();
                _stats.m_VisibleSlider.interactable = setting.Numeric;
                _stats.m_VisibleSlider.onValueChanged.AddListener(delegate(float value)
                {
                    if (_refreshing || !setting.Numeric || setting.Locked) return;
                    double raw = setting.Min + value * (setting.Max - setting.Min);
                    setting.SetNumber(Math.Round((raw - setting.Min) / setting.Step) * setting.Step + setting.Min);
                    Refresh(); page.Edited();
                });
                if (setting.TextEditor)
                {
                    _minus.gameObject.SetActive(false); _plus.gameObject.SetActive(false);
                    if (_stats.m_FillImage != null) _stats.m_FillImage.enabled = false;
                    _input = _stats.gameObject.AddComponent<InputField>();
                    _input.textComponent = _stats.m_ValueText;
                    _input.lineType = InputField.LineType.SingleLine;
                    _input.onValueChanged.AddListener(delegate(string value)
                    {
                        if (_refreshing || setting.Locked) return;
                        setting.Text = value; page.Edited();
                    });
                }
                // 独立的透明命中区覆盖标签与行内留白，右侧数值控件不在其中。
                Rect rowBounds=_rect.rect;
                float controlLeft=Mathf.Min(ModTab.BoundsIn(_rect,_minus.transform as RectTransform).xMin,
                    ModTab.BoundsIn(_rect,_stats.transform as RectTransform).xMin);
                var hintGo=UiFactory.Node("TE2_SettingHint",go.transform);
                Place(hintGo.transform as RectTransform,Rect.MinMaxRect(rowBounds.xMin,rowBounds.yMin,controlLeft,rowBounds.yMax));
                UiFactory.Image(hintGo,null,Color.clear,true);
                var hint=hintGo.AddComponent<SettingHintTarget>();hint.Page=page;hint.Setting=setting;
                Refresh();
            }

            private void Rebind(T17Button button, int direction)
            {
                button.onClick = new Button.ButtonClickedEvent();
                button.OnButtonSelectEvent = new UnityEvent();
                button.onClick.AddListener(delegate { Setting.Move(direction); Refresh(); _page.Edited(); });
                button.OnButtonSelect += delegate(T17Button sender) { _page.Reveal(_rect); };
            }

            internal void Refresh()
            {
                _refreshing = true;
                try
                {
                    _minus.interactable=!Setting.Locked;_plus.interactable=!Setting.Locked;
                    _stats.m_VisibleSlider.interactable=Setting.Numeric&&!Setting.Locked;
                    if(_input!=null)_input.interactable=!Setting.Locked;
                    _stats.SetValue(Mathf.RoundToInt(Setting.Fraction * 100f));
                    if (_input != null) _input.text = Setting.Text;
                    else _stats.m_ValueText.text = Setting.Display;
                }
                finally { _refreshing = false; }
            }

            internal void Wire(Selectable above, Selectable below)
            {
                if (_input != null)
                {
                    var inputNav = _input.navigation; inputNav.mode = Navigation.Mode.Explicit;
                    inputNav.selectOnUp = above; inputNav.selectOnDown = below; _input.navigation = inputNav;
                    return;
                }
                var nav = _minus.navigation; nav.mode = Navigation.Mode.Explicit;
                nav.selectOnUp = above; nav.selectOnDown = below;
                nav.selectOnLeft = null; nav.selectOnRight = _plus; _minus.navigation = nav;
                nav = _plus.navigation; nav.mode = Navigation.Mode.Explicit;
                nav.selectOnUp = above; nav.selectOnDown = below;
                nav.selectOnLeft = _minus; nav.selectOnRight = null; _plus.navigation = nav;
            }
        }
    }
}
