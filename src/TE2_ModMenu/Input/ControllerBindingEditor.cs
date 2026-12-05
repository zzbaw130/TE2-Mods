using System;
using System.Collections.Generic;
using Rewired;
using UnityEngine;
using UnityEngine.UI;

namespace TE2_ModMenu
{
    internal sealed class ControllerBindingEditor
    {
        private sealed class Target {internal string Id,Scope;internal ActionElementMap Original,Factory;}
        private sealed class Row
        {
            internal int Action;internal string Name;internal Pole Pole;internal bool FullAxis;
            internal T17Text Text;internal Image Icon;
            internal readonly List<Target> Targets=new List<Target>();
        }
        private readonly Dictionary<string,string> _pending=new Dictionary<string,string>();
        private readonly List<Row> _rows=new List<Row>(),_conflicts=new List<Row>();
        private OptionsControlsMenu _menu;private Rewired.Player _player;private Joystick _joystick;private string _context;
        private Row _editing;private ControllerInputCapture _capture;private T17DialogBox _dialog;private float _deadline;private int _frame;
        internal bool Open {get{return _dialog!=null;}}
        internal bool Dirty {get{return _pending.Count>0;}}
        internal void Discard(){Close();_pending.Clear();}
        internal void Apply(){foreach(var entry in _pending)ControllerBindingStore.Set(entry.Key,entry.Value);_pending.Clear();}
        private string Raw(Target target){string raw;return _pending.TryGetValue(target.Id,out raw)?raw:ControllerBindingStore.Raw(target.Id);}
        private ControllerBinding Read(Target target){return ControllerBindingStore.Read(Raw(target),target.Original,target.Factory);}
        private void Queue(Row row,string raw)
        {foreach(var target in row.Targets){if(raw==ControllerBindingStore.Raw(target.Id))_pending.Remove(target.Id);else _pending[target.Id]=raw;}Display(row);}

        internal void Build(OptionsControlsMenu menu,Joystick joystick,string context)
        {
            _menu=menu;var player=menu.CurrentGamer.m_RewiredPlayer;_player=player;_joystick=joystick;_context=context;_rows.Clear();_conflicts.Clear();var index=new Dictionary<string,Row>();
            foreach(var map in BindingRuntime.Originals(player)){
                if(map.controllerType!=ControllerType.Joystick||map.controllerId!=joystick.id)continue;
                var category=ReInput.mapping.GetMapCategory(map.categoryId);if(category==null||!BindingPolicy.Category(context,category.name))continue;
                var factory=ReInput.mapping.GetControllerMapInstance(joystick,map.categoryId,map.layoutId);var slots=new Dictionary<string,int>();
                foreach(var element in map.GetElementMaps()){
                    var action=ReInput.mapping.GetAction(element.actionId);if(action==null)continue;
                    string group=element.actionId+"/"+element.axisContribution;int slot;slots.TryGetValue(group,out slot);slots[group]=slot+1;
                    bool visible=ControllerBindingPolicy.Include(context,category.name,action.name);
                    bool full=element.elementType==ControllerElementType.Axis&&element.axisRange==AxisRange.Full;
                    string scope=ControllerBindingPolicy.Scope(context,category.name,action.name),key=scope+"/"+map.layoutId+"/"+group+"/"+slot+"/"+full;
                    Row row;if(!index.TryGetValue(key,out row)){
                        string localized;Localization.Get(("Text.RewiredAction."+action.name).Replace(" ",string.Empty),out localized,Localization.GameSupportedLanguages.Unset);
                        // Keyboard captions intentionally fold several actions; a
                        // controller keeps the game's individual native actions.
                        string name=Caption(action,localized,element.axisContribution,full);
                        if(full)name=FullAxisName(action.name,name);
                        if(slot>0)name+="（备用"+slot+"）";
                        if(map.layoutId!=0){var layout=ReInput.mapping.GetJoystickLayout(map.layoutId);if(layout!=null)name+="（"+layout.name+"）";}
                        row=new Row{Action=action.id,Name=name,Pole=element.axisContribution,FullAxis=full};index.Add(key,row);_conflicts.Add(row);
                    }
                    if(visible&&!_rows.Contains(row))_rows.Add(row);
                    row.Targets.Add(new Target{Id=ControllerBindingStore.Id(player,joystick,context,map,element,slot),Scope=scope,Original=element,
                        Factory=ControllerBindingStore.Find(factory,element.actionId,element.axisContribution,slot)});
                }
            }
        }
        private static string FullAxisName(string action,string fallback)
        {if(action.EndsWith("Horizontal"))return action.StartsWith("Combat")?"左右切换目标":action.StartsWith("UI_")?"左右选择":"左右移动";if(action.EndsWith("Vertical"))return action.StartsWith("Combat")?"上下切换目标":action.StartsWith("UI_")?"上下选择":"上下移动";return fallback;}
        private static string Caption(InputAction action,string localized,Pole pole,bool full)
        {
            switch(action.name){
                case "PrimaryInteraction":return "主要互动";case "Pickup":return "拾取";case "Open":return "打开";
                case "SecondaryInteraction":return "次要互动";case "Use":return "使用手持物品";case "UI_Close":return "关闭界面";
                case "Open Ingame Menu":return "打开随身界面";case "UI_PrevPage":return "上一页";case "UI_NextPage":return "下一页";
                default:return BindingDescriptions.Caption(action.name,localized,pole==Pole.Positive,full)??action.name;
            }
        }
        internal void Populate(Func<string,string,UnityEngine.Events.UnityAction,T17Text> add)
        {
            if(_rows.Count==0){add("此手柄没有可编辑的原版映射","请确认手柄已分配给当前玩家。",null);return;}
            foreach(var item in _rows){var row=item;row.Text=add(row.Name,string.Empty,delegate{Edit(row);});Display(row);}
        }
        internal void Defaults()
        {foreach(var row in _rows)foreach(var target in row.Targets)if(target.Scope==_context){if(ControllerBindingStore.Raw(target.Id)=="native")_pending.Remove(target.Id);else _pending[target.Id]="native";}foreach(var row in _rows)Display(row);}
        private string Label(ControllerBinding binding)
        {
            if(!binding.Bound)return "未绑定";
            var elements=binding.Type==ControllerElementType.Button?_joystick.ButtonElementIdentifiers:_joystick.AxisElementIdentifiers;
            string name=null;foreach(var element in elements)if(element.id==binding.Element){name=element.name;break;}
            if(name==null)name=(binding.Type==ControllerElementType.Button?"Button ":"Axis ")+binding.Element;
            if(binding.Type==ControllerElementType.Axis)name+=binding.Range==AxisRange.Full?(binding.Invert?"（整轴，反向）":"（整轴）"):binding.Range==AxisRange.Negative?" −":" +";
            return name;
        }
        private void Display(Row row)
        {
            if(row.Text==null)return;var labels=new List<string>();ControllerBinding first=null;
            foreach(var target in row.Targets){var binding=Read(target);string name=Label(binding);if(!labels.Contains(name))labels.Add(name);if(first==null&&binding.Bound)first=binding;}
            var icon=first!=null?TextIconManager.GetIconData(_joystick.hardwareTypeGuid,first.Element,first.Range,row.Text.fontSize):null;
            if(icon!=null&&icon.Sprite!=null){
                if(row.Icon==null){var go=new GameObject("ControllerBindingGlyph",typeof(RectTransform),typeof(Image));go.transform.SetParent(row.Text.transform,false);row.Icon=go.GetComponent<Image>();row.Icon.raycastTarget=false;row.Icon.preserveAspect=true;}
                row.Icon.sprite=icon.Sprite;row.Icon.gameObject.SetActive(true);var rect=row.Icon.rectTransform;
                float size=row.Text.fontSize*1.35f;rect.anchorMin=rect.anchorMax=new Vector2(0,0.5f);rect.pivot=new Vector2(0,0.5f);rect.anchoredPosition=Vector2.zero;rect.sizeDelta=new Vector2(size,size);
            }else if(row.Icon!=null)row.Icon.gameObject.SetActive(false);
            row.Text.SetNonLocalizedText((icon!=null&&icon.Sprite!=null?"     ":string.Empty)+string.Join(" / ",labels.ToArray()),false);
            BindingEditor.FitRow(row.Text);
        }
        private void Edit(Row row)
        {
            if(Open||BindingCaptureLock.Blocked)return;_editing=row;
            _dialog=T17DialogBoxManager.GetDialog(false,_menu.CurrentGamePlayer,false);
            _dialog.SetGamerForEventSystem(_menu.CurrentGamer,_menu.CachedEventSystem);
            _dialog.Initialize(true,true,true,"设置手柄按键",row.Name+"：仅修改当前玩家的 "+_joystick.name+"。", "重新绑定","清空","取消",T17DialogBox.Symbols.Keybinding,false,false,ErrorDialogHandler.Type.None);
            _dialog.OnConfirm=delegate(T17DialogBox d){BeginCapture();};
            _dialog.OnDecline=delegate(T17DialogBox d){Queue(_editing,ControllerBinding.Empty().Serialize());Close();};
            _dialog.OnCancel=delegate(T17DialogBox d){Close();};_dialog.OnUpdate=CheckConnected;_dialog.Show();
            if(_dialog.IsActive&&_menu.CachedEventSystem!=null)_menu.CachedEventSystem.SetSelectedGameObject(_dialog.m_ConfirmButton.gameObject);
        }
        private void CheckConnected(T17DialogBox dialog){if(!ControllerDevices.Connected(_player,_joystick))Close();}
        internal void Tick()
        {
            if(_dialog==null)return;
            if(_dialog.OnUpdate!=Poll&&_dialog.OnUpdate!=CheckConnected){
                // Native dialogs are pooled. If another flow has recycled this
                // box, release our capture without hiding the new owner's dialog.
                _dialog=null;_editing=null;if(_capture!=null){_capture=null;BindingCaptureLock.End();}return;
            }
            if(!ControllerDevices.Connected(_player,_joystick)||_capture!=null&&(Time.realtimeSinceStartup>=_deadline||Time.frameCount>_frame+2&&!_dialog.IsActive))Close();
        }
        private void BeginCapture()
        {
            var original=Read(_editing.Targets[0]);_capture=new ControllerInputCapture(_joystick,_editing.FullAxis,original.Invert);_deadline=Time.realtimeSinceStartup+12;_frame=Time.frameCount;
            _dialog.Initialize(false,false,false,"设置手柄按键",_editing.Name+"：先松开按键和摇杆，再"+(_editing.FullAxis?"推动要绑定的摇杆轴":"按下手柄按键或推动摇杆")+"。只接受此手柄输入；12秒无操作自动取消。",string.Empty,string.Empty,string.Empty,T17DialogBox.Symbols.Keybinding,false,false,ErrorDialogHandler.Type.None);
            _dialog.OnConfirm=null;_dialog.OnDecline=null;_dialog.OnCancel=null;_dialog.OnUpdate=Poll;BindingCaptureLock.Begin(_joystick);_dialog.Show();
        }
        private static bool NativeShared(Row a,Row b)
        {foreach(var first in a.Targets)foreach(var second in b.Targets)if(ControllerBinding.From(first.Original).Overlaps(ControllerBinding.From(second.Original)))return true;return false;}
        private void Poll(T17DialogBox dialog)
        {
            if(!ControllerDevices.Connected(_player,_joystick)||Time.realtimeSinceStartup>=_deadline){Close();return;}
            if(Time.frameCount<=_frame+1||!KeyboardRuntime.Focused)return;
            var chosen=_capture.Poll();if(chosen==null)return;
            foreach(var other in _conflicts){
                if(other==_editing||other.Action==_editing.Action||NativeShared(_editing,other))continue;
                foreach(var target in other.Targets)if(chosen.Overlaps(Read(target))){
                    dialog.Initialize(false,false,false,"按键冲突","此界面已由“"+other.Name+"”使用该输入，请松开后选择其他输入。12秒无操作自动取消。",string.Empty,string.Empty,string.Empty,T17DialogBox.Symbols.Warning,false,false,ErrorDialogHandler.Type.None);
                    dialog.OnUpdate=Poll;_capture=new ControllerInputCapture(_joystick,_editing.FullAxis,Read(_editing.Targets[0]).Invert);_frame=Time.frameCount;_deadline=Time.realtimeSinceStartup+12;return;
                }
            }
            Queue(_editing,chosen.Serialize());Close();
        }
        internal void Close()
        {
            var dialog=_dialog;_dialog=null;_editing=null;
            if(_capture!=null){_capture=null;BindingCaptureLock.End();}
            if(dialog!=null&&(dialog.OnUpdate==Poll||dialog.OnUpdate==CheckConnected)){dialog.OnUpdate=null;dialog.OnConfirm=null;dialog.OnDecline=null;dialog.OnCancel=null;dialog.Hide();}
        }
    }
}
