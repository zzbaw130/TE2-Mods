using System;
using System.Collections.Generic;
using HarmonyLib;
using Rewired;
using UnityEngine;
using UnityEngine.UI;
namespace TE2_ModMenu
{
    internal sealed class BindingEditor:MonoBehaviour
    {
        private sealed class Target {internal string Id,Context,Action,AnalogText;internal bool Analog;internal int Priority;internal KeyBinding Original,Default;}
        private sealed class Row {internal string Action,Name;internal Pole Pole;internal bool Analog;internal int Order;internal T17Text Text;internal readonly List<Target> Targets=new List<Target>();}
        private readonly List<Row> _rows=new List<Row>(),_conflicts=new List<Row>();
        private readonly Dictionary<string,Row> _index=new Dictionary<string,Row>();
        private readonly Dictionary<string,string> _pending=new Dictionary<string,string>();
        private OptionsControlsMenu _menu;private string _context="游戏";private int _page;
        private readonly Dictionary<ControllerMap,ControllerMap> _factoryMaps=new Dictionary<ControllerMap,ControllerMap>();
        private T17Button _recommended;
        private T17DialogBox _dialog;private Row _editing;private int _frame;
        internal static bool ApplicableUnbound(string context,string category,string action)
        {return BindingPolicy.OfferUnbound(context,category,action);}
        internal static BindingEditor Get(OptionsControlsMenu menu)
        {var view=menu.GetComponent<BindingEditor>();if(view==null)view=menu.gameObject.AddComponent<BindingEditor>();view._menu=menu;return view;}
        internal bool Dirty {get{return _pending.Count>0;}}
        internal void Discard(){_pending.Clear();}
        internal void Apply(){foreach(var value in _pending)BindingStore.Set(value.Key,value.Value);_pending.Clear();BindingStore.Save();BindingRuntime.Tick();}
        private string Raw(Target target){string raw;return _pending.TryGetValue(target.Id,out raw)?raw:BindingStore.Raw(target.Id);}
        private KeyBinding Read(Target target,string action)
        {return BindingGroups.Effective(target.Action??action,target.Original,Raw(target),_context);}
        private void Queue(Row row,string raw)
        {
            var assigned=new HashSet<string>();
            foreach(var target in row.Targets)
            {
                string value=BindingGroups.Assign(target.Action??row.Action,raw,assigned);
                if(value==BindingStore.Raw(target.Id))_pending.Remove(target.Id);else _pending[target.Id]=value;
            }
            Display(row);
        }
        private void Display(Row row)
        {
            if(row.Text==null)return;var labels=new List<string>();
            foreach(var target in row.Targets)
            {
                string raw=Raw(target),label;
                if(target.Analog&&(raw=="native"||raw=="inherit"))label=target.AnalogText;
                else{var key=Read(target,row.Action);if(key.Key==KeyCode.None)continue;label=key.ToString();}
                if(!labels.Contains(label))labels.Add(label);
            }
            row.Text.SetNonLocalizedText(labels.Count==0?"未绑定":string.Join(" / ",labels.ToArray()),false);
        }
        internal void Defaults()
        {
            _pending.Clear();foreach(var id in BindingStore.Ids())if(BindingStore.Raw(id)!="native")_pending[id]="native";
            string current=_context;var maps=BindingRuntime.Originals(_menu.CurrentGamer.m_RewiredPlayer);
            foreach(var context in BindingPolicy.Contexts)
            {
                _context=context;BuildRows(maps);
                foreach(var row in _conflicts)foreach(var target in row.Targets)
                    Pending(target.Id,target.Analog?"native":target.Default.Serialize());
            }
            _context=current;Populate();
        }
        internal void Recommended()
        {
            string current=_context;var maps=BindingRuntime.Originals(_menu.CurrentGamer.m_RewiredPlayer);
            foreach(var context in new[]{"地图",BindingPolicy.SelfContext,BindingPolicy.InteractionContext})
            {
                _context=context;BuildRows(maps);
                foreach(var row in _rows){KeyCode key;if(BindingRecommendations.TryGet(context,row.Action,out key))Queue(row,new KeyBinding(key).Serialize());}
            }
            _context=current;Populate();
        }
        private void Pending(string id,string raw)
        {if(raw==BindingStore.Raw(id))_pending.Remove(id);else _pending[id]=raw;}
        private KeyBinding FactoryKey(ControllerMap map,InputAction action,Pole pole,int slot)
        {
            ControllerMap factory;
            if(!_factoryMaps.TryGetValue(map,out factory))
            {
                var controller=ReInput.controllers.GetController(map.controllerType,map.controllerId);
                factory=controller!=null?ReInput.mapping.GetControllerMapInstance(controller,map.categoryId,map.layoutId):null;
                _factoryMaps[map]=factory;
            }
            if(factory!=null)foreach(var element in factory.GetElementMaps())
                if(element.actionId==action.id&&element.axisContribution==pole&&slot--==0)return BindingRuntime.From(element,factory.controllerType);
            return new KeyBinding(KeyCode.None);
        }
        internal void Populate()
        {
            if(_menu.m_DesktopPanelScrollView==null||!_menu.m_DesktopPanelScrollView.HasPerformedFirstTimeInitialise())return;
            _menu.m_DesktopPanelScrollView.ClearContents();
            var native=AccessTools.Field(typeof(OptionsControlsMenu),"m_CurrentAttachedControlMapEntries").GetValue(_menu) as List<ControlsRemapEntry>;if(native!=null)native.Clear();
            Add("当前界面",BindingPolicy.Label(_context)+" ▶",delegate{_page=(_page+1)%BindingPolicy.Contexts.Length;_context=BindingPolicy.Contexts[_page];Populate();});
            Add("上个界面","◀",delegate{_page=(_page+BindingPolicy.Contexts.Length-1)%BindingPolicy.Contexts.Length;_context=BindingPolicy.Contexts[_page];Populate();});
            Add("按键设置","点击改键，删除或退格键清空，Esc取消。通用按键在游戏界面设置。",null);
            EnsurePresetButtons();
            BuildRows(BindingRuntime.Originals(_menu.CurrentGamer.m_RewiredPlayer));
            // Populate the native scroll list in display order so its cached
            // selection indices and visual row order stay in agreement.
            foreach(var entry in _rows){var row=entry;row.Text=Add(row.Name,string.Empty,delegate{Edit(row);});Display(row);}
        }
        private void BuildRows(List<ControllerMap> maps)
        {
            _rows.Clear();_conflicts.Clear();_index.Clear();
            var existing=new HashSet<int>();foreach(var map in maps)if(map.controllerType==ControllerType.Keyboard||map.controllerType==ControllerType.Mouse)foreach(var element in map.GetElementMaps())existing.Add(element.actionId);
            foreach(var map in maps)
            {
                if(map.controllerType!=ControllerType.Keyboard&&map.controllerType!=ControllerType.Mouse)continue;
                var category=ReInput.mapping.GetMapCategory(map.categoryId);if(category==null)continue;
                var slots=new Dictionary<string,int>();
                foreach(var element in map.GetElementMaps())
                {
                    var action=ReInput.mapping.GetAction(element.actionId);if(action==null)continue;
                    string group=action.id+"/"+element.axisContribution;int index;slots.TryGetValue(group,out index);slots[group]=index+1;
                    bool visible=BindingPolicy.Include(_context,category.name,action.name)&&BindingCatalog.ShowElement(_context,action.name,element.elementType==ControllerElementType.Axis);
                    if(!visible&&!CommonActive(category.name,action.name))continue;
                    Make(map,action,element.axisContribution,index,BindingRuntime.From(element,map.controllerType),element.elementType==ControllerElementType.Axis,category.name,visible);
                }
                foreach(var action in ReInput.mapping.Actions)if(!map.ContainsAction(action.id)&&ApplicableUnbound(_context,category.name,action.name)&&!(BindingGroups.Collapsed(action.name)&&existing.Contains(action.id)))
                    foreach(var pole in action.type==InputActionType.Axis&&!BindingGroups.Collapsed(action.name)?new[]{Pole.Positive,Pole.Negative}:new[]{Pole.Positive})Make(map,action,pole,0,BindingGroups.MissingDefault(action.name),false,category.name,true);
            }
            if(_context=="地图")
            {
                foreach(var action in BindingCatalog.MissingMapButtons(maps))foreach(var source in BindingCatalog.MapSources(maps,action))
                    Make(source,action,Pole.Positive,BindingCatalog.Slot(source,action.id,Pole.Positive),new KeyBinding(KeyCode.None),false,"MainMap",true);
            }
            if(_context=="地图")_rows.Sort(delegate(Row a,Row b){int rank=MapBindingOrder.Rank(a.Action).CompareTo(MapBindingOrder.Rank(b.Action));return rank!=0?rank:a.Order.CompareTo(b.Order);});
            foreach(var action in ExternalBindings.All)
            {
                bool visible=action.Page==_context;if(!visible&&!action.Active(_context))continue;
                var row=NewRow("mod/"+action.Id,action.Id,Pole.Positive,false,action.Name,visible);
                row.Targets.Add(new Target{Id=action.StoreId,Context=action.Page,Action=action.Id,Original=action.Default,Default=action.Default});
            }
        }
        private void EnsurePresetButtons()
        {
            if(_recommended!=null){_recommended.SetGamerForEventSystem(_menu.CurrentGamer,_menu.CachedEventSystem);return;}
            T17Button defaults=null,apply=null;
            foreach(var button in _menu.GetComponentsInChildren<T17Button>(true))
            {
                string name=button.name.ToLowerInvariant();
                if(name=="defaultsbutton"||name=="defaultslbutton"||name=="defaultbutton")defaults=button;
                if(name=="applybutton")apply=button;
            }
            if(defaults==null||apply==null){Add("推荐","填入推荐按键，点击应用后生效",Recommended);return;}
            var root=(RectTransform)_menu.transform;
            Rect d=ModTab.BoundsIn(root,(RectTransform)defaults.transform),a=ModTab.BoundsIn(root,(RectTransform)apply.transform);
            Rect list=ModTab.BoundsIn(root,(RectTransform)_menu.m_DesktopPanelScrollView.transform);
            float gap=Mathf.Max(0,a.xMin-d.xMax),left=Mathf.Min(d.xMin,list.xMin);
            float width=Mathf.Min(Mathf.Min(d.width,a.width),(a.xMax-left-gap*2)/3f);
            var go=UnityEngine.Object.Instantiate(defaults.gameObject,_menu.transform);go.name="TE2_KeyboardRecommended";
            var helper=go.GetComponent<NavigationHelper>();if(helper!=null)UnityEngine.Object.DestroyImmediate(helper);
            _recommended=go.GetComponent<T17Button>();_recommended.onClick=new Button.ButtonClickedEvent();
            _recommended.OnButtonSelectEvent=new UnityEngine.Events.UnityEvent();_recommended.onClick.AddListener(Recommended);
            foreach(var label in go.GetComponentsInChildren<T17Text>(true)){label.m_bNeedsLocalization=false;label.SetNonLocalizedText("推荐",false);}
            PlaceButton((RectTransform)apply.transform,root,new Rect(a.xMax-width,a.yMin,width,a.height));
            PlaceButton((RectTransform)go.transform,root,new Rect(a.xMax-width*2-gap,a.yMin,width,a.height));
            PlaceButton((RectTransform)defaults.transform,root,new Rect(a.xMax-width*3-gap*2,a.yMin,width,a.height));
            var nav=defaults.navigation;nav.mode=Navigation.Mode.Explicit;nav.selectOnRight=_recommended;defaults.navigation=nav;
            nav=apply.navigation;nav.mode=Navigation.Mode.Explicit;nav.selectOnLeft=_recommended;apply.navigation=nav;
            nav=_recommended.navigation;nav.mode=Navigation.Mode.Explicit;nav.selectOnLeft=defaults;nav.selectOnRight=apply;nav.selectOnUp=apply.navigation.selectOnUp;_recommended.navigation=nav;
            _recommended.interactable=true;go.SetActive(true);_recommended.SetGamerForEventSystem(_menu.CurrentGamer,_menu.CachedEventSystem);
        }
        private static void PlaceButton(RectTransform rect,RectTransform root,Rect bounds)
        {
            var parent=(RectTransform)rect.parent;
            Vector3 top=parent.InverseTransformPoint(root.TransformPoint(new Vector3(bounds.xMin,bounds.yMax,0)));
            Vector3 bottom=parent.InverseTransformPoint(root.TransformPoint(new Vector3(bounds.xMax,bounds.yMin,0)));
            rect.anchorMin=rect.anchorMax=parent.pivot;rect.pivot=new Vector2(0,1);
            rect.anchoredPosition=new Vector2(top.x,top.y);rect.sizeDelta=new Vector2(bottom.x-top.x,top.y-bottom.y);
        }
        private bool CommonActive(string category,string action)
        {
            if(InputInheritance.Configured(_context,category,action))return true;
            if(_context=="游戏"||BindingPolicy.Scope(_context,category,action)!="游戏"||BindingPolicy.Navigation(action))return false;
            if(_context=="地图")return BindingPolicy.MapCommon(action);
            if(category=="UI")return action=="UI_Submit"||action=="UI_Close"||action=="UI_Cancel"||(BindingPolicy.Self(_context)||_context==BindingPolicy.InteractionContext)&&action=="UI_PutIntoHidden";
            if(category=="Default")return true;
            return false;
        }
        private Row NewRow(string id,string action,Pole pole,bool analog,string title,bool visible)
        {
            Row row;if(_index.TryGetValue(id,out row)){if(visible&&!_rows.Contains(row)){row.Order=_rows.Count;_rows.Add(row);}return row;}
            row=new Row{Action=action,Pole=pole,Analog=analog,Name=title};_index[id]=row;_conflicts.Add(row);
            if(visible){row.Order=_rows.Count;_rows.Add(row);}return row;
        }
        private void Make(ControllerMap map,InputAction action,Pole pole,int index,KeyBinding original,bool analog,string category,bool visible)
        {
            if(BindingGroups.Locked(action.name,original))return;
            string suffix=action.type==InputActionType.Axis&&!analog?(pole==Pole.Positive?action.positiveDescriptiveName:action.negativeDescriptiveName):string.Empty;
            string localized;Localization.Get(("Text.RewiredAction."+action.name+suffix).Replace(" ",string.Empty),out localized,Localization.GameSupportedLanguages.Unset);
            string title=BindingDescriptions.Caption(action.name,localized,pole==Pole.Positive,analog);if(string.IsNullOrEmpty(title))return;
            string inheritedSource;bool inherited=InputInheritance.ConfiguredSource(_context,category,action.name,out inheritedSource);
            string scope=BindingPolicy.Scope(inherited?inheritedSource:_context,category,action.name),id=BindingStore.Id(scope,map,action.id,pole,index);
            bool collapsed=BindingGroups.Collapsed(action.name);
            var row=NewRow(collapsed?"group/"+_context+"/"+BindingGroups.Canonical(action.name):scope+"/"+action.id+"/"+pole+"/"+analog,BindingGroups.Canonical(action.name),collapsed?Pole.Positive:pole,collapsed?false:analog,title,visible);
            foreach(var target in row.Targets)if(target.Id==id)return;
            var factory=FactoryKey(map,action,pole,index);
            if(factory.Key==KeyCode.None&&original.Key!=KeyCode.None&&BindingGroups.Hotkey(action.name))factory=BindingGroups.MissingDefault(action.name);
            factory=BindingGroups.Effective(action.name,factory,"native",scope);
            var element=FindElement(map,action.id,pole,index);
            row.Targets.Add(new Target{Id=id,Context=scope,Action=action.name,Analog=analog,Original=original,Default=factory,Priority=(original.Key==KeyCode.None?100:0)+(map.controllerType==ControllerType.Keyboard?0:20)+BindingGroups.SourceRank(category),AnalogText=element!=null?BindingInputLabels.Axis(map.controllerType,element.elementIdentifierName,element.elementIdentifierId,element.axisRange,original):string.Empty});
            row.Targets.Sort(delegate(Target a,Target b){int order=a.Priority.CompareTo(b.Priority);return order!=0?order:string.CompareOrdinal(a.Id,b.Id);});
            Display(row);
        }
        private static ActionElementMap FindElement(ControllerMap map,int action,Pole pole,int slot)
        {foreach(var element in map.GetElementMaps())if(element.actionId==action&&element.axisContribution==pole&&slot--==0)return element;return null;}
        private T17Text Add(string title,string value,UnityEngine.Events.UnityAction click)
        {
            var go=UnityEngine.Object.Instantiate(_menu.m_ControlsRemapEntryPrefab);go.name="KeyboardTweak_Binding";
            var entry=go.GetComponent<ControlsRemapEntry>();entry.enabled=false;go.AddComponent<KeyboardBindingRow>();
            var label=entry.ControlMapAction;var text=entry.ControlMapInput;
            foreach(var button in go.GetComponentsInChildren<Button>(true)){button.onClick=new Button.ButtonClickedEvent();if(click!=null)button.onClick.AddListener(click);}
            label.SetNonLocalizedText(title,false);text.SetNonLocalizedText(value,false);label.horizontalOverflow=text.horizontalOverflow=HorizontalWrapMode.Wrap;label.verticalOverflow=text.verticalOverflow=VerticalWrapMode.Overflow;label.resizeTextForBestFit=text.resizeTextForBestFit=false;
            _menu.m_DesktopPanelScrollView.AddNewObject(go);var rect=(RectTransform)go.transform;float line=Mathf.Max(label.fontSize*label.lineSpacing,text.fontSize*text.lineSpacing),padding=Mathf.Max(0,rect.rect.height-line),height=Mathf.Max(rect.rect.height,Mathf.Max(label.preferredHeight,text.preferredHeight)+padding);
            var layout=go.GetComponent<LayoutElement>();if(layout==null)layout=go.AddComponent<LayoutElement>();layout.preferredHeight=layout.minHeight=height;rect.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical,height);return text;
        }
        private void Edit(Row row)
        {
            if(_dialog!=null)return;_editing=row;_frame=Time.frameCount;
            _dialog=T17DialogBoxManager.GetDialog(false,null,false);
            _dialog.Initialize(false,false,true,"设置按键",row.Name+"：按下新按键，删除或退格键清空，Esc取消。",string.Empty,string.Empty,"取消",T17DialogBox.Symbols.Keybinding,false,false,ErrorDialogHandler.Type.None);
            _dialog.OnUpdate=Poll;_dialog.OnCancel=delegate(T17DialogBox dialog){Close();};_dialog.Show();
        }
        private void Close(){var dialog=_dialog;_dialog=null;_editing=null;if(dialog!=null){dialog.OnUpdate=null;dialog.OnCancel=null;dialog.Hide();}}
        private static bool SharedGesture(string a,string b)
        {
            if(a=="UI_Drop"&&b=="UI_PutIntoHidden"||b=="UI_Drop"&&a=="UI_PutIntoHidden")return true;
            if(a=="UI_Close"||b=="UI_Close"){
                string other=a=="UI_Close"?b:a;
                var custom=ExternalBindings.All.Find(delegate(ExternalBinding item){return item.Id==other;});
                if(custom!=null){if(!custom.Active(BindingPolicy.SelfContext)&&!custom.Active(BindingPolicy.InteractionContext))return true;}
                else if(!BindingGroups.Hotkey(other)&&!other.StartsWith("UI_")&&!BindingPolicy.Navigation(other)){
                    bool shared=false;foreach(string page in new[]{BindingPolicy.SelfContext,BindingPolicy.InteractionContext})foreach(string category in new[]{"Default","UI","InGame","InGameMouse"})if(InputInheritance.Configured(page,category,other))shared=true;
                    if(!shared)return true;
                }
            }
            foreach(string first in BindingGroups.Members(a))foreach(string second in BindingGroups.Members(b))if(ExternalBindings.Shared(first,second))return true;
            return false;
        }
        private void Poll(T17DialogBox dialog)
        {
            if(Time.frameCount<=_frame+1)return;if(Input.GetKeyDown(KeyCode.Escape)){Close();return;}
            if(Input.GetKeyDown(KeyCode.Delete)||Input.GetKeyDown(KeyCode.Backspace)){Queue(_editing,"0:0");Close();return;}
            if(!Input.anyKeyDown)return;KeyCode chosen=KeyCode.None;
            foreach(KeyCode key in Enum.GetValues(typeof(KeyCode)))if(key!=KeyCode.None&&Input.GetKeyDown(key)&&!Rewired.Keyboard.IsModifierKey(key)){chosen=key;break;}
            if(chosen==KeyCode.None)return;var binding=BindingStore.Capture(chosen);
            foreach(var other in _conflicts)
            {
                if(other==_editing||other.Action==_editing.Action&&other.Pole==_editing.Pole||SharedGesture(other.Action,_editing.Action))continue;
                foreach(var target in other.Targets)
                {
                    var existing=Read(target,other.Action);if(existing.Key==KeyCode.None||existing.Serialize()!=binding.Serialize())continue;
                    dialog.Initialize(false,false,true,"按键冲突","此界面已由“"+other.Name+"”使用该按键，请先修改该项。",string.Empty,string.Empty,"取消",T17DialogBox.Symbols.Warning,false,false,ErrorDialogHandler.Type.None);dialog.OnUpdate=Poll;dialog.OnCancel=delegate(T17DialogBox d){Close();};_frame=Time.frameCount;return;
                }
            }
            string extra=ExtraContextConflict(binding);if(extra!=null){dialog.Initialize(false,false,true,"按键冲突","此动作的活动界面已由“"+extra+"”使用该按键。",string.Empty,string.Empty,"取消",T17DialogBox.Symbols.Warning,false,false,ErrorDialogHandler.Type.None);dialog.OnUpdate=Poll;dialog.OnCancel=delegate(T17DialogBox d){Close();};_frame=Time.frameCount;return;}
            Queue(_editing,binding.Serialize());Close();
        }
        private string ExtraContextConflict(KeyBinding chosen)
        {
            var editing=ExternalBindings.All.Find(delegate(ExternalBinding action){return action.Id==_editing.Action;});
            if(editing==null)return null;
            foreach(var other in ExternalBindings.All)
            {
                if(other==editing||SharedGesture(editing.Id,other.Id))continue;bool overlap=false;foreach(var context in editing.Contexts)if(other.Active(context)){overlap=true;break;}
                if(overlap){var target=new Target{Id=other.StoreId,Context=other.Page,Original=other.Default};if(Read(target,other.Id).Serialize()==chosen.Serialize())return other.Name;}
            }
            var maps=BindingRuntime.Originals(_menu.CurrentGamer.m_RewiredPlayer);
            foreach(var context in editing.Contexts)
            {
                if(context==_context||!BindingPolicy.Play(context))continue;
                foreach(var map in maps)
                {
                    if(map.controllerType!=ControllerType.Keyboard&&map.controllerType!=ControllerType.Mouse)continue;
                    var category=ReInput.mapping.GetMapCategory(map.categoryId);if(category==null)continue;var slots=new Dictionary<string,int>();
                    foreach(var element in map.GetElementMaps())
                    {
                        var action=ReInput.mapping.GetAction(element.actionId);if(action==null)continue;
                        string group=action.id+"/"+element.axisContribution;int slot;slots.TryGetValue(group,out slot);slots[group]=slot+1;
                        if(!BindingPolicy.Include(context,category.name,action.name)||SharedGesture(editing.Id,action.name))continue;
                        string scope=BindingPolicy.Scope(context,category.name,action.name);var target=new Target{Id=BindingStore.Id(scope,map,action.id,element.axisContribution,slot),Context=scope,Original=BindingRuntime.From(element,map.controllerType)};
                        if(Read(target,action.name).Serialize()==chosen.Serialize())return BindingDescriptions.Caption(action.name,string.Empty,element.axisContribution==Pole.Positive,element.elementType==ControllerElementType.Axis);
                    }
                }

            }
            return null;
        }
        private void OnDisable(){Close();}
    }
    internal sealed class KeyboardBindingRow:MonoBehaviour{}
    internal static class KeyboardControlsPatches
    {
        [HarmonyPrefix,HarmonyPatch(typeof(OptionsControlsMenu),"CreateMappingsList")]
        private static bool List(OptionsControlsMenu __instance)
        {
            if(__instance.m_DesktopPanelScrollView==null||!__instance.m_DesktopPanelScrollView.HasPerformedFirstTimeInitialise())return true;
            AccessTools.Field(typeof(OptionsControlsMenu),"m_bDelayDesktopPanelScrollViewPopulation").SetValue(__instance,false);BindingEditor.Get(__instance).Populate();return false;
        }
        [HarmonyPrefix,HarmonyPatch(typeof(ControlsRemapEntry),"OnEntryPressed")]
        private static bool NativeRow(ControlsRemapEntry __instance){return __instance.GetComponent<KeyboardBindingRow>()==null;}
        [HarmonyPrefix,HarmonyPatch(typeof(ControlsRemapEntry),"OnDestroy")]
        private static bool DestroyNativeRow(ControlsRemapEntry __instance){return __instance.GetComponent<KeyboardBindingRow>()==null;}
        [HarmonyPostfix,HarmonyPatch(typeof(OptionsControlsMenu),"IsDirty")]
        private static void Dirty(OptionsControlsMenu __instance,ref bool __result){__result|=BindingEditor.Get(__instance).Dirty;}
        [HarmonyPostfix,HarmonyPatch(typeof(OptionsControlsMenu),"InternalApplyClicked")]
        private static void Applied(OptionsControlsMenu __instance,bool __result){if(__result)BindingEditor.Get(__instance).Apply();}
        [HarmonyPostfix,HarmonyPatch(typeof(OptionsControlsMenu),"ResetToInitialValues")]
        private static void Reset(OptionsControlsMenu __instance){var view=BindingEditor.Get(__instance);view.Discard();view.Populate();}
        [HarmonyPostfix,HarmonyPatch(typeof(OptionsControlsMenu),"Hide")]
        private static void Hide(OptionsControlsMenu __instance,bool __result){if(__result)BindingEditor.Get(__instance).Discard();}
        [HarmonyPrefix,HarmonyPatch(typeof(OptionsControlsMenu),"OnDefaultsClicked")]
        private static bool Defaults(OptionsControlsMenu __instance){BindingEditor.Get(__instance).Defaults();return false;}
    }
}
