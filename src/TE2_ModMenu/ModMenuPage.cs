using System;
using System.Collections.Generic;
using BepInEx;
using BepInEx.Bootstrap;
using BepInEx.Configuration;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace TE2_ModMenu
{
    public sealed class SettingInputLifetime : MonoBehaviour
    {
        internal T17InputField Input;
        private static readonly System.Reflection.FieldInfo State=HarmonyLib.AccessTools.Field(typeof(T17InputField),"m_State");
        private static readonly object Idle=Enum.Parse(State.FieldType,"Idle");
        private static readonly System.Reflection.MethodInfo RestoreMaps=HarmonyLib.AccessTools.Method(typeof(T17InputField),"SetGameplayMapsForInputActive");
        private void OnDisable()
        {
            if(Input==null||object.Equals(State.GetValue(Input),Idle))return;
            // Native Update normally restores its snapshot after deselection. A hidden
            // row cannot run that Update, so finish it before another input session.
            var events=Input.GetDomain();var gamer=events!=null?events.AssignedGamer:null;
            try
            {
                if(gamer!=null&&gamer.m_RewiredPlayer!=null&&T17EventSystem.GetStateForRewiredPlayer(gamer.m_RewiredPlayer)==T17EventSystem.InputCateogryStates.InputField)
                    RestoreMaps.Invoke(Input,new object[]{false});
            }
            finally
            {
                Input.StopAllCoroutines();Input.m_bSelectOnEventSystemReady=false;State.SetValue(Input,Idle);
            }
        }
    }

    public sealed class SettingHintTarget : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
    {
        internal ModMenuPage Page;
        internal ModSetting Setting;
        public void OnPointerEnter(PointerEventData eventData) { if(Page!=null)Page.HoverSetting(Setting,true); }
        public void OnPointerExit(PointerEventData eventData) { if(Page!=null)Page.HoverSetting(Setting,false); }
        private void OnDisable() { if(Page!=null)Page.HoverSetting(Setting,false); }
    }

    public class ModMenuPage : BaseMenuBehaviour
    {
        private GameObject _rowTemplate;
        private T17Button _apply, _defaults, _recommended;
        private T17Text _status;
        private RectTransform _content, _viewport;
        private ScrollRect _scroll;
        private OptionsSettingsMenu _source;
        private T17StatsSlider _sourceSlider;
        private T17Button _sourceApply,_sourceDefaults;
        private bool _layouting;
        internal ModMenuLayoutWatcher LayoutWatcher;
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
        private readonly MenuFocusMemory _focusMemory=new MenuFocusMemory();
        private Rewired.Joystick _controller;
        private bool _controllerReady;
        private static readonly HashSet<string> ExpandedGroups = new HashSet<string>();
        private sealed class EditorGroup
        {
            internal string Id;internal RectTransform Rect;internal T17Button Button,Toggle;internal T17Text Arrow,ToggleText;internal Registration Owner;
            internal RectTransform Empty;internal readonly List<EditorRow> Rows=new List<EditorRow>();
        }
        internal string Heading { get; private set; }

        internal static bool TryCreate(OptionsSettingsMenu source, out ModMenuPage page)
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
            page = go.AddComponent<ModMenuPage>();
            page._source=source;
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
            Canvas.ForceUpdateCanvases();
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
            _sourceSlider=sourceSlider;_sourceApply=apply;_sourceDefaults=defaults;
            var root = transform as RectTransform;
            var sourceRow = sourceSlider.transform.parent as RectTransform;
            Rect rowBounds = SourceRowBounds(root, sourceRow);
            // A native row may be wider than the region that clips it. Keep our content
            // inside that visible region rather than copying the row's unclipped extent.
            var nativeScroll=sourceSlider.GetComponentInParent<T17ScrollView>();
            var unityScroll=sourceSlider.GetComponentInParent<ScrollRect>();
            var nativeViewport=nativeScroll!=null&&nativeScroll.m_ViewPort!=null?nativeScroll.m_ViewPort:
                unityScroll!=null?(unityScroll.viewport!=null?unityScroll.viewport:unityScroll.transform as RectTransform):
                sourceRow.parent as RectTransform;
            Rect nativeBounds=nativeViewport!=null?ModTab.BoundsIn(root,nativeViewport):root.rect;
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
            var view = UiFactory.Node("TE2_ConfigViewport", transform);
            _viewport = view.transform as RectTransform;
            var contentLayout=MenuContentLayout.Calculate(root.rect,nativeBounds,rowBounds,applyBounds,_rowHeight);
            AnchorContent(_viewport,root,contentLayout.Viewport);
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
            AnchorContent(statusGo.transform as RectTransform,root,contentLayout.Status);
            _status = UiFactory.Text(statusGo, _font, string.Empty, label.fontSize, _textColor, TextAnchor.MiddleLeft);
            _statusFont=label.fontSize;
            _status.horizontalOverflow = HorizontalWrapMode.Wrap;
            _status.raycastTarget = false;
            PositionContent(root,rowBounds,nativeBounds,applyBounds,defaultsBounds);
        }

        private static Rect SourceRowBounds(RectTransform root, RectTransform row)
        {
            // T17NavigableGrid.AddNewObject centers the row on the content origin
            // until Unity lays out the original tab. A hidden tab cannot finish that pass.
            if (Mathf.Abs(row.localPosition.x) < .01f && row.GetSiblingIndex() == 0)
            {
                var content = row.parent as RectTransform;
                var layout = content != null ? content.GetComponent<VerticalLayoutGroup>() : null;
                if (layout != null && layout.enabled && layout.childAlignment == TextAnchor.UpperLeft
                    && layout.childControlWidth && layout.childForceExpandWidth && !layout.childControlHeight)
                {
                    var padding = layout.padding;
                    Rect area = MenuContentLayout.FirstVerticalRow(content.rect, row.rect.height,
                        padding.left, padding.right, padding.top);
                    Vector3 min = root.InverseTransformPoint(content.TransformPoint(area.min));
                    Vector3 max = root.InverseTransformPoint(content.TransformPoint(area.max));
                    return Rect.MinMaxRect(min.x, min.y, max.x, max.y);
                }
            }
            return ModTab.BoundsIn(root, row);
        }

        private void PositionContent(RectTransform root,Rect row,Rect native,Rect apply,Rect defaults)
        {
            var layout=MenuContentLayout.Calculate(root.rect,native,row,apply,_rowHeight);
            AnchorContent(_viewport,root,layout.Viewport);AnchorContent(_status.rectTransform,root,layout.Status);
            Rect original,recommended,commit;
            MenuContentLayout.Buttons(root.rect,layout.Viewport.xMin,apply,defaults,out original,out recommended,out commit);
            AnchorContent(_defaults.transform as RectTransform,root,original);
            AnchorContent(_recommended.transform as RectTransform,root,recommended);
            AnchorContent(_apply.transform as RectTransform,root,commit);
        }

        private void OnRectTransformDimensionsChange(){if(!_layouting&&LayoutWatcher!=null)LayoutWatcher.Request();}
        internal void RefreshLayout(bool rebuildRows)
        {
            if(_source==null||_sourceSlider==null||_viewport==null||_layouting)return;
            _layouting=true;
            try
            {
                float scroll=_scroll.verticalNormalizedPosition;
                var root=transform as RectTransform;var source=_source.transform as RectTransform;
                root.anchorMin=source.anchorMin;root.anchorMax=source.anchorMax;root.pivot=source.pivot;
                root.sizeDelta=source.sizeDelta;root.anchoredPosition=source.anchoredPosition;
                root.localScale=source.localScale;root.localRotation=source.localRotation;
                Canvas.ForceUpdateCanvases();
                var row=_sourceSlider.transform.parent as RectTransform;
                Rect rowBounds=SourceRowBounds(root,row);
                var nativeScroll=_sourceSlider.GetComponentInParent<T17ScrollView>();
                var unityScroll=_sourceSlider.GetComponentInParent<ScrollRect>();
                var viewport=nativeScroll!=null&&nativeScroll.m_ViewPort!=null?nativeScroll.m_ViewPort:
                    unityScroll!=null?(unityScroll.viewport!=null?unityScroll.viewport:unityScroll.transform as RectTransform):row.parent as RectTransform;
                Rect native=viewport!=null?ModTab.BoundsIn(root,viewport):root.rect;
                _rowHeight=rowBounds.height>20f?rowBounds.height:64f;
                UnityEngine.Object.DestroyImmediate(_rowTemplate);
                _rowTemplate=UnityEngine.Object.Instantiate(row.gameObject,transform);_rowTemplate.name="TE2_RowTemplate";_rowTemplate.SetActive(false);
                PositionContent(root,rowBounds,native,ModTab.BoundsIn(root,_sourceApply.transform as RectTransform),ModTab.BoundsIn(root,_sourceDefaults.transform as RectTransform));
                _scroll.scrollSensitivity=_rowHeight+8f;
                if(rebuildRows&&gameObject.activeInHierarchy&&_groups.Count>0)
                {
                    ConfigEntryBase selectedEntry=null;
                    var selected=CachedEventSystem!=null?CachedEventSystem.currentSelectedGameObject:null;
                    if(selected!=null)foreach(var editor in _rows)
                        if(selected.transform.IsChildOf(editor.RowRect)){selectedEntry=editor.Setting.Entry;break;}
                    if(selectedEntry!=null)CachedEventSystem.SetSelectedGameObject(null);
                    BuildRows(true);BindGamer(CurrentGamer);Canvas.ForceUpdateCanvases();
                    if(selectedEntry!=null)foreach(var editor in _rows)
                        if(editor.Setting.Entry==selectedEntry&&editor.RowRect.gameObject.activeInHierarchy)
                        {CachedEventSystem.SetSelectedGameObject(editor.First.gameObject);break;}
                    _scroll.verticalNormalizedPosition=scroll;_scroll.velocity=Vector2.zero;
                }
                RefreshStatus();
            }
            finally{_layouting=false;}
        }

        private static void AnchorContent(RectTransform target,RectTransform parent,Rect area)
        {
            target.anchorMin=MenuContentLayout.Anchor(parent.rect,area.min);
            target.anchorMax=MenuContentLayout.Anchor(parent.rect,area.max);
            target.pivot=new Vector2(.5f,1f);
            target.offsetMin=Vector2.zero;target.offsetMax=Vector2.zero;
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
            if (!base.Show(gamer, parent, invoker, hideInvoker)) return false;
            _confirmingShrink=false;
            _confirmingLeave=false; _hovered=null;
            try
            {
                RefreshLayout(false);
                BuildRows();
                SetStatus("修改后点击“应用”立即生效。");
                BindGamer(gamer);
                _controller=ControllerDevices.Current(gamer.m_RewiredPlayer);
                _controllerReady=false;
                if(_controller!=null&&m_TopSelectable!=null)CachedEventSystem.SetSelectedGameObject(m_TopSelectable.gameObject);
            }
            catch (Exception e)
            {
                Plugin.Log.LogError("[modmenu] build failed: " + e);
                if (_status != null) SetStatus("配置页面创建失败，请查看日志。");
            }
            return true;
        }

        private void BindGamer(Gamer gamer)
        {
                var buttons = GetComponentsInChildren<T17Button>(true);
                for (int i = 0; i < buttons.Length; i++) buttons[i].SetGamerForEventSystem(gamer, CachedEventSystem);
                var sliders = GetComponentsInChildren<T17Slider>(true);
                for (int i = 0; i < sliders.Length; i++) sliders[i].SetGamerForEventSystem(gamer, CachedEventSystem);
                var inputs = GetComponentsInChildren<T17InputField>(true);
                for (int i = 0; i < inputs.Length; i++) inputs[i].SetGamerForEventSystem(gamer, CachedEventSystem);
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

        private static readonly List<ModMenuPage> Pages=new List<ModMenuPage>();
        internal static void PrepareController(T17RewiredStandaloneInputModule module,T17EventSystem events)
        {
            if(events==null||events.AssignedGamer==null||T17DialogBoxManager.HasDialogsForGamer(events.AssignedGamer))return;
            foreach(var page in Pages){
                if(page==null||!page.gameObject.activeInHierarchy||page.CurrentGamer!=events.AssignedGamer)continue;
                var next=ControllerDevices.Current(events.AssignedGamer.m_RewiredPlayer);bool changed=next!=page._controller;page._controller=next;if(next==null)continue;
                var selected=events.currentSelectedGameObject;var input=selected!=null?selected.GetComponent<InputField>():null;if(input!=null&&input.isFocused)continue;
                if(changed||!page._controllerReady||selected==null){var target=page._focusMemory.Last;
                    if(target==null||!target.activeInHierarchy)target=page.m_TopSelectable!=null?page.m_TopSelectable.gameObject:null;
                    MenuFocusMemory.Handoff(module,events,target);
                    page._controllerReady=true;
                }
            }
        }
        protected override void Awake(){base.Awake();Pages.Add(this);}
        protected override void OnDestroy(){Pages.Remove(this);base.OnDestroy();}
        internal static void RefreshProvider(string id)
        {
            foreach(var page in Pages)
            {
                if(page==null||!page.gameObject.activeInHierarchy)continue;
                foreach(var row in page._rows)if(id==null||row.Setting.Owner.Id==id){if(row.Setting.HostControlled||row.Setting.Locked)row.Setting.Reload();row.Refresh();}
                foreach(var group in page._groups)if(id==null||group.Id==id)RefreshToggle(group);
                page.WireNavigation();
                var owner=id!=null?Catalog.Find(id):null;
                if(owner!=null&&owner.Lifecycle!=null&&!string.IsNullOrEmpty(owner.Lifecycle.Reason))page.SetStatus(owner.Lifecycle.Reason);
                else page.Edited();
            }
        }

        private void BuildRows(bool preserveDrafts=false)
        {
            var previous=new List<ModSetting>();
            if(preserveDrafts)foreach(var row in _rows)previous.Add(row.Setting);
            _hovered=null;
            _focusMemory.Last=null;
            _rows.Clear();_groups.Clear();
            while (_content.childCount > 0) UnityEngine.Object.DestroyImmediate(_content.GetChild(0).gameObject);
            var groups = ModSettingsCatalog.Read();
            if(preserveDrafts)ModSettingsCatalog.PreserveDrafts(groups,previous);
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
            var group=new EditorGroup{Id=string.IsNullOrEmpty(settings.Id)?settings.Name:settings.Id,Owner=settings.Owner};
            var go=UiFactory.Node("Mod_"+index,_content);group.Rect=go.transform as RectTransform;
            float height=_rowHeight*.75f,gap=_rowHeight/8f;
            SetRowRect(group.Rect,0f,height);
            var image=UiFactory.Image(go,null,new Color(_textColor.r,_textColor.g,_textColor.b,.08f),true);
            group.Button=UiFactory.Button(go,image,null);
            go.AddComponent<MenuFocusTarget>().Configure(_focusMemory,group.Rect,CachedEventSystem,true);
            var title=UiFactory.Node("Title",go.transform);
            string name=settings.Name;
            PluginInfo loaded;
            if(Chainloader.PluginInfos.TryGetValue(group.Id,out loaded)&&loaded.Instance!=null)
                name+=" v"+loaded.Metadata.Version;
            var text=UiFactory.Text(title,_font,name,28,_textColor,TextAnchor.MiddleLeft);
            var rect=title.transform as RectTransform;rect.anchorMin=Vector2.zero;rect.anchorMax=Vector2.one;rect.offsetMin=new Vector2(gap,0);rect.offsetMax=new Vector2(-height*4,0);
            text.horizontalOverflow=HorizontalWrapMode.Wrap;text.resizeTextForBestFit=true;text.resizeTextMinSize=text.fontSize/2;text.resizeTextMaxSize=text.fontSize;
            var arrow=UiFactory.Node("Expand",go.transform);group.Arrow=UiFactory.Text(arrow,_font,string.Empty,text.fontSize,_textColor);
            rect=arrow.transform as RectTransform;rect.anchorMin=new Vector2(1,0);rect.anchorMax=Vector2.one;rect.pivot=new Vector2(1,.5f);rect.sizeDelta=new Vector2(height,0);rect.anchoredPosition=Vector2.zero;
            var toggle=UiFactory.Node("EnableMod",go.transform);
            rect=toggle.transform as RectTransform;rect.anchorMin=new Vector2(1,0);rect.anchorMax=Vector2.one;rect.pivot=new Vector2(1,.5f);rect.sizeDelta=new Vector2(height*3,0);rect.anchoredPosition=new Vector2(-height,0);
            var background=UiFactory.Image(toggle,null,new Color(_textColor.r,_textColor.g,_textColor.b,.12f),true);
            group.Toggle=UiFactory.Button(toggle,background,null);
            toggle.AddComponent<MenuFocusTarget>().Configure(_focusMemory,rect,CachedEventSystem,true);
            group.ToggleText=UiFactory.Text(UiFactory.Node("Label",toggle.transform),_font,string.Empty,text.fontSize,_textColor);
            group.ToggleText.resizeTextForBestFit=true;group.ToggleText.resizeTextMinSize=text.fontSize/2;group.ToggleText.resizeTextMaxSize=text.fontSize;
            group.Toggle.onClick.AddListener(delegate{ToggleMod(group);});
            RefreshToggle(group);
            group.Button.onClick.AddListener(delegate{if(!ExpandedGroups.Add(group.Id))ExpandedGroups.Remove(group.Id);LayoutGroups(group);});
            group.Button.OnButtonSelect+=delegate(T17Button button){Reveal(group.Rect);};
            return group;
        }

        private static void RefreshToggle(EditorGroup group)
        {
            var state=group.Owner!=null?group.Owner.Lifecycle:null;
            bool chinese=LocalizationApi.CurrentLanguage=="zh-CN";
            group.Toggle.interactable=state!=null&&!state.Busy;
            group.ToggleText.text=group.Owner!=null&&group.Owner.Id==MenuApi.PluginId?(chinese?"核心组件":"Core"):
                state==null?(chinese?"不支持启停":"Unmanaged"):
                state.Faulted?(chinese?"重试停用":"Retry stop"):
                state.Running?(chinese?"已启用 · 停用":"Enabled · Disable"):(chinese?"已停用 · 启用":"Disabled · Enable");
        }
        private void ToggleMod(EditorGroup group)
        {
            var state=group.Owner.Lifecycle;if(state==null)return;
            foreach(var row in group.Rows)if(row.Setting.IsDirty)
            {SetStatus(LocalizationApi.CurrentLanguage=="zh-CN"?"请先应用或放弃该模组的配置修改。":"Apply or discard this mod's pending settings first.");return;}
            var result=LifecycleControl.Change(group.Owner,!state.Running&&!state.Faulted);
            RefreshToggle(group);foreach(var row in group.Rows){if(result.Success)row.Setting.Reload();row.Refresh();}WireNavigation();
            SetStatus(string.IsNullOrEmpty(result.Reason)?(result.Success?(LocalizationApi.CurrentLanguage=="zh-CN"?"模组状态已更新。":"Mod state updated."):"Failed"):result.Reason);
        }

        private void LayoutGroups(EditorGroup anchor)
        {
            float current=_content.anchoredPosition.y,anchorY=anchor!=null?-anchor.Rect.anchoredPosition.y-current:0f;
            float offset=0f,gap=_rowHeight/8f,headerHeight=_rowHeight*.75f;
            foreach(var group in _groups)
            {
                bool expanded=ExpandedGroups.Contains(group.Id);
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
            foreach(var group in _groups){
                var header=group.Button.navigation;header.selectOnRight=group.Toggle.interactable?group.Toggle:null;group.Button.navigation=header;
                var toggle=header;toggle.selectOnLeft=group.Button;toggle.selectOnRight=null;group.Toggle.navigation=toggle;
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

        private void Original(){FillExpanded(false);}
        private void Recommended(){FillExpanded(true);}
        private void FillExpanded(bool recommended)
        {
            bool any=false;
            foreach(var group in _groups){
                if(!ExpandedGroups.Contains(group.Id))continue;
                foreach(var row in group.Rows){if(recommended)row.Setting.Recommended();else row.Setting.Defaults();row.Refresh();any=true;}
            }
            SetStatus(any?(recommended?"已为展开的模组填入推荐预设，点击“应用”生效。":"已为展开的模组填入原版预设，点击“应用”生效。"):"请先展开需要修改的模组。");
        }

        private void Apply()
        {
            Apply(null);
        }
        private void Apply(Action<bool> finished)
        {
            if(_confirmingShrink){if(finished!=null)finished(false);return;}
            try
            {
                var settings=new List<ModSetting>();foreach(var row in _rows)settings.Add(row.Setting);
                var transaction=new MenuTransaction(settings);var request=transaction.Confirmation();
                if(request==null){bool applied=Commit(transaction);if(finished!=null)finished(applied);return;}
                var dialog=T17DialogBoxManager.GetDialog(CurrentGamePlayer!=null,CurrentGamePlayer,true);
                if(dialog==null)throw new InvalidOperationException("未能打开确认窗口，请稍后重试。");
                dialog.Initialize(true,true,false,request.Title,request.Message,"Text.Dialog.Prompt.Yes","Text.Dialog.Prompt.No",string.Empty,T17DialogBox.Symbols.Warning,false,false);
                var reference=_rowTemplate.transform.Find("SettingTitle").GetComponent<T17Text>();
                ShrinkDialogText.Configure(dialog,reference.fontSize);
                dialog.OnUpdate=delegate(T17DialogBox box){ShrinkDialogText.Refresh(box);};
                _confirmingShrink=true;
                dialog.OnConfirm=delegate(T17DialogBox box){_confirmingShrink=false;bool applied=Commit(transaction);if(finished!=null)finished(applied);};
                dialog.OnDecline=delegate(T17DialogBox box){_confirmingShrink=false;SetStatus("已取消，配置未修改。");if(finished!=null)finished(false);};
                dialog.OnCancel=delegate(T17DialogBox box){_confirmingShrink=false;if(finished!=null)finished(false);};
                dialog.Show();
            }
            catch(Exception e){SetStatus("未能应用配置："+e.Message);Plugin.Log.LogError(e);if(finished!=null)finished(false);}
        }
        private bool Commit(MenuTransaction transaction)
        {
            try
            {
                transaction.Commit();foreach(var row in _rows){row.Setting.Reload();row.Refresh();}
                SetStatus("已应用");return true;
            }
            catch(Exception e){SetStatus("未能应用配置："+e.Message);Plugin.Log.LogError(e);return false;}
        }

        private sealed class EditorRow
        {
            internal readonly ModSetting Setting;
            internal RectTransform RowRect {get{return _rect;}}
            private readonly ModMenuPage _page;
            private readonly RectTransform _rect;
            private readonly T17StatsSlider _stats;
            private readonly T17Button _minus, _plus;
            private T17InputField _input;
            private T17Button _focus;
            private bool _refreshing;
            internal Selectable First { get { return _focus; } }

            internal EditorRow(ModMenuPage page, GameObject go, ModSetting setting)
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
                    var valueText=_stats.m_ValueText;
                    Rect area=ModTab.BoundsIn(_rect,_stats.transform as RectTransform);
                    float gap=valueText.fontSize*.3f;
                    if(setting.Numeric)
                    {
                        float width=Mathf.Min(area.width*.6f,valueText.fontSize*5f);
                        var sliderRect=_stats.m_VisibleSlider.transform as RectTransform;
                        Rect track=ModTab.BoundsIn(sliderRect.parent as RectTransform,sliderRect);
                        track.width=Mathf.Max(0,track.width-width-gap);Place(sliderRect,track);
                        area.xMin=area.xMax-width;
                    }
                    else
                    {
                        area.xMin=Mathf.Min(area.xMin,ModTab.BoundsIn(_rect,_minus.transform as RectTransform).xMin);
                        area.xMax=Mathf.Max(area.xMax,ModTab.BoundsIn(_rect,_plus.transform as RectTransform).xMax);
                        _minus.gameObject.SetActive(false); _plus.gameObject.SetActive(false);
                        _stats.m_VisibleSlider.gameObject.SetActive(false);
                        if (_stats.m_FillImage != null) _stats.m_FillImage.enabled = false;
                    }
                    valueText.gameObject.SetActive(false);
                    var inputGo=UiFactory.Node("TE2_SettingInput",go.transform);
                    Place(inputGo.transform as RectTransform,area);
                    var background=UiFactory.Image(inputGo,null,new Color(page._textColor.r,page._textColor.g,page._textColor.b,.12f),true);
                    var textGo=UiFactory.Node("Text",inputGo.transform);
                    var textRect=textGo.transform as RectTransform;
                    textRect.anchorMin=Vector2.zero;textRect.anchorMax=Vector2.one;
                    textRect.offsetMin=new Vector2(gap,0);textRect.offsetMax=new Vector2(-gap,0);
                    var text=UiFactory.Text(textGo,valueText.font,string.Empty,valueText.fontSize,page._textColor,TextAnchor.MiddleLeft);
                    text.supportRichText=false;text.horizontalOverflow=HorizontalWrapMode.Wrap;
                    _input = inputGo.AddComponent<T17InputField>();
                    _input.targetGraphic=background;
                    _input.textComponent = text;
                    _input.lineType = InputField.LineType.SingleLine;
                    _input.m_bClearOnSubmit=false;
                    inputGo.AddComponent<SettingInputLifetime>().Input=_input;
                    _input.onValueChanged.AddListener(delegate(string value)
                    {
                        if (_refreshing || setting.Locked) return;
                        setting.SetDraft(value);
                        _refreshing=true;
                        try{_stats.SetValue(Mathf.RoundToInt(setting.Fraction*100f));}
                        finally{_refreshing=false;}
                        page.Edited();
                    });
                    _input.OnInputFieldSelect+=delegate{page.Reveal(_rect);};
                }
                // 独立的透明命中区覆盖标签与行内留白，右侧数值控件不在其中。
                Rect rowBounds=_rect.rect;
                float controlLeft=Mathf.Min(ModTab.BoundsIn(_rect,_minus.transform as RectTransform).xMin,
                    ModTab.BoundsIn(_rect,_stats.transform as RectTransform).xMin);
                var hintGo=UiFactory.Node("TE2_SettingHint",go.transform);
                Place(hintGo.transform as RectTransform,Rect.MinMaxRect(rowBounds.xMin,rowBounds.yMin,controlLeft,rowBounds.yMax));
                UiFactory.Image(hintGo,null,Color.clear,true);
                var hint=hintGo.AddComponent<SettingHintTarget>();hint.Page=page;hint.Setting=setting;
                _focus=UiFactory.Button(hintGo,hintGo.GetComponent<T17Image>(),null);
                var focus=hintGo.AddComponent<MenuFocusTarget>();focus.Configure(page._focusMemory,_rect,page.CachedEventSystem,true);
                focus.Selected=delegate(bool selected){page.HoverSetting(setting,selected);if(selected)page.Reveal(_rect);};
                focus.Adjust=delegate(int direction){if(setting.Numeric||setting.Choices!=null){setting.AdjustWithController(direction);Refresh();page.Edited();}};
                _focus.onClick.AddListener(delegate{
                    if(setting.Locked)return;
                    if(_input!=null){page.CachedEventSystem.SetSelectedGameObject(_input.gameObject);_input.ActivateInputField();}
                    else{setting.Move(1);Refresh();page.Edited();}
                });
                go.AddComponent<MenuFocusPointer>().Target=focus;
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
                    if(_focus!=null)_focus.interactable=!Setting.Locked;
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
                var rowNav=_focus.navigation;rowNav.mode=Navigation.Mode.Explicit;rowNav.selectOnUp=above;rowNav.selectOnDown=below;
                rowNav.selectOnLeft=rowNav.selectOnRight=null;_focus.navigation=rowNav;
                if (_input != null)
                {
                    var inputNav = _input.navigation; inputNav.mode = Navigation.Mode.Explicit;
                    inputNav.selectOnUp = above; inputNav.selectOnDown = below; _input.navigation = inputNav;
                    if(Setting.Numeric)
                    {
                        inputNav.selectOnLeft=_minus;inputNav.selectOnRight=_plus;_input.navigation=inputNav;
                        var minusNav=inputNav;minusNav.selectOnLeft=null;minusNav.selectOnRight=_input;_minus.navigation=minusNav;
                        var plusNav=inputNav;plusNav.selectOnLeft=_input;plusNav.selectOnRight=null;_plus.navigation=plusNav;
                    }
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
