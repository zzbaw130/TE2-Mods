using System;
using System.Collections.Generic;
using HarmonyLib;
using Rewired;
using UnityEngine;
using UnityEngine.UI;
namespace TE2_KeyboardTweak
{
    internal sealed class BindingEditor:MonoBehaviour
    {
        private sealed class Target {internal string Id,Context,AnalogText;internal int Priority;internal KeyBinding Original;}
        private sealed class Row {internal string Action,Name;internal Pole Pole;internal bool Analog;internal int Order;internal T17Text Text;internal readonly List<Target> Targets=new List<Target>();}
        private readonly List<Row> _rows=new List<Row>(),_conflicts=new List<Row>();
        private readonly Dictionary<string,Row> _index=new Dictionary<string,Row>();
        private readonly Dictionary<string,string> _pending=new Dictionary<string,string>();
        private OptionsControlsMenu _menu;private string _context="游戏";private int _page;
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
        {string raw=Raw(target);return raw=="native"?target.Original:raw=="inherit"?(BindingPolicy.DefaultUnbound(target.Context,action)?new KeyBinding(KeyCode.None):target.Original):KeyBinding.Parse(raw);}
        private void Queue(Row row,string raw)
        {
            bool assigned=false;
            foreach(var target in row.Targets)
            {
                string value=raw=="native"||raw=="inherit"?raw:assigned?"0:0":raw;
                if(value==BindingStore.Raw(target.Id))_pending.Remove(target.Id);else _pending[target.Id]=value;
                assigned=true;
            }
            Display(row);
        }
        private void Display(Row row)
        {
            if(row.Text==null)return;var labels=new List<string>();
            foreach(var target in row.Targets)
            {
                string raw=Raw(target),label;
                if(row.Analog&&(raw=="native"||raw=="inherit"))label=target.AnalogText;
                else{var key=Read(target,row.Action);if(key.Key==KeyCode.None)continue;label=key.ToString();}
                if(!labels.Contains(label))labels.Add(label);
            }
            row.Text.SetNonLocalizedText(labels.Count==0?"未绑定":string.Join(" / ",labels.ToArray()),false);
        }
        internal void Defaults(){_pending.Clear();foreach(var id in BindingStore.Ids())if(BindingStore.Raw(id)!="inherit")_pending[id]="inherit";foreach(var row in _rows)Display(row);}
        internal void Populate()
        {
            if(_menu.m_DesktopPanelScrollView==null||!_menu.m_DesktopPanelScrollView.HasPerformedFirstTimeInitialise())return;
            _menu.m_DesktopPanelScrollView.ClearContents();
            var native=AccessTools.Field(typeof(OptionsControlsMenu),"m_CurrentAttachedControlMapEntries").GetValue(_menu) as List<ControlsRemapEntry>;if(native!=null)native.Clear();
            _rows.Clear();_conflicts.Clear();_index.Clear();
            Add("当前界面",BindingPolicy.Label(_context)+" ▶",delegate{_page=(_page+1)%BindingPolicy.Contexts.Length;_context=BindingPolicy.Contexts[_page];Populate();});
            Add("上个界面","◀",delegate{_page=(_page+BindingPolicy.Contexts.Length-1)%BindingPolicy.Contexts.Length;_context=BindingPolicy.Contexts[_page];Populate();});
            Add("按键设置","点击改键，删除或退格键清空，Esc取消。通用按键在游戏界面设置。",null);
            Add("恢复本页","恢复原有按键",delegate{foreach(var row in _rows)Queue(row,"native");});
            var maps=BindingRuntime.Originals(_menu.CurrentGamer.m_RewiredPlayer);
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
                foreach(var action in ReInput.mapping.Actions)if(!map.ContainsAction(action.id)&&ApplicableUnbound(_context,category.name,action.name))
                    foreach(var pole in action.type==InputActionType.Axis?new[]{Pole.Positive,Pole.Negative}:new[]{Pole.Positive})Make(map,action,pole,0,new KeyBinding(KeyCode.None),false,category.name,true);
            }
            if(_context=="地图")
            {
                foreach(var action in BindingCatalog.MissingMapButtons(maps))foreach(var source in BindingCatalog.MapSources(maps,action))
                    Make(source,action,Pole.Positive,BindingCatalog.Slot(source,action.id,Pole.Positive),new KeyBinding(KeyCode.None),false,"MainMap",true);
            }
            bool game=_context=="游戏",items=BindingPolicy.Self(_context)||_context==BindingPolicy.InteractionContext;
            if(game)Synthetic("物品使用／丢弃","HudUseDrop",KeyCode.Mouse1,true);
            if(game||items){Synthetic("物品操作","ItemPrimary",KeyCode.Mouse0,game);Synthetic("背包丢弃","MenuDrop",KeyCode.Mouse1,game);}
            if(_context=="地图")
            {
                Synthetic("NPC名称显隐","MapNpcNames",KeyCode.R,true);Synthetic("地图名称显隐","MapPlaceNames",KeyCode.G,true);
                _rows.Sort(delegate(Row a,Row b){int rank=MapBindingOrder.Rank(a.Action).CompareTo(MapBindingOrder.Rank(b.Action));return rank!=0?rank:a.Order.CompareTo(b.Order);});
            }
            // Populate the native scroll list in display order so its cached
            // selection indices and visual row order stay in agreement.
            foreach(var entry in _rows){var row=entry;row.Text=Add(row.Name,string.Empty,delegate{Edit(row);});Display(row);}
        }
        private bool CommonActive(string category,string action)
        {
            if(_context=="游戏"||BindingPolicy.Scope(_context,category,action)!="游戏"||BindingPolicy.Navigation(action))return false;
            if(_context=="地图")return BindingPolicy.MapCommon(action);
            if(category=="UI")return action=="UI_Submit"||action=="UI_Close"||action=="UI_Cancel"||(BindingPolicy.Self(_context)||_context==BindingPolicy.InteractionContext)&&action=="UI_PutIntoHidden";
            if(category=="Default")return true;
            return BindingPolicy.Self(_context)&&Plugin.Walking.Value&&category=="InGame"&&MenuControlPolicy.MovementAction(action);
        }
        private void Synthetic(string title,string action,KeyCode key,bool visible)
        {var row=NewRow(action,action,Pole.Positive,false,title,visible);row.Targets.Add(new Target{Id=BindingStore.SyntheticId(action),Context=BindingStore.SyntheticScope(action),Original=new KeyBinding(key)});Display(row);}
        private Row NewRow(string id,string action,Pole pole,bool analog,string title,bool visible)
        {
            Row row;if(_index.TryGetValue(id,out row)){if(visible&&!_rows.Contains(row)){row.Order=_rows.Count;_rows.Add(row);}return row;}
            row=new Row{Action=action,Pole=pole,Analog=analog,Name=title};_index[id]=row;_conflicts.Add(row);
            if(visible){row.Order=_rows.Count;_rows.Add(row);}return row;
        }
        private void Make(ControllerMap map,InputAction action,Pole pole,int index,KeyBinding original,bool analog,string category,bool visible)
        {
            string suffix=action.type==InputActionType.Axis&&!analog?(pole==Pole.Positive?action.positiveDescriptiveName:action.negativeDescriptiveName):string.Empty;
            string localized;Localization.Get(("Text.RewiredAction."+action.name+suffix).Replace(" ",string.Empty),out localized,Localization.GameSupportedLanguages.Unset);
            string title=BindingDescriptions.Caption(action.name,localized,pole==Pole.Positive,analog);if(string.IsNullOrEmpty(title))return;
            string scope=BindingPolicy.Scope(_context,category,action.name),id=BindingStore.Id(scope,map,action.id,pole,index);
            var row=NewRow(scope+"/"+action.id+"/"+pole+"/"+analog,action.name,pole,analog,title,visible);
            foreach(var target in row.Targets)if(target.Id==id)return;
            row.Targets.Add(new Target{Id=id,Context=scope,Original=original,Priority=(original.Key==KeyCode.None&&!analog?100:0)+(map.controllerType==ControllerType.Keyboard?0:10),AnalogText=action.name=="Zoom"?"鼠标滚轮":action.name.IndexOf("Horizontal",StringComparison.Ordinal)>=0?"鼠标左右":action.name.IndexOf("Vertical",StringComparison.Ordinal)>=0?"鼠标上下":"原版输入"});
            row.Targets.Sort(delegate(Target a,Target b){int order=a.Priority.CompareTo(b.Priority);return order!=0?order:string.CompareOrdinal(a.Id,b.Id);});
            Display(row);
        }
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
        {return (a=="MenuDrop"||a=="HudUseDrop"||a=="UI_Drop"||a=="UI_PutIntoHidden")&&(b=="MenuDrop"||b=="HudUseDrop"||b=="UI_Drop"||b=="UI_PutIntoHidden")||a=="ItemPrimary"&&b=="UI_Submit"||a=="UI_Submit"&&b=="ItemPrimary";}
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
            Queue(_editing,binding.Serialize());Close();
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
