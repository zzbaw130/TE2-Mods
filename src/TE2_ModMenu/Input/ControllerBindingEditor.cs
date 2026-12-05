using System;
using System.Collections.Generic;
using Rewired;
using UnityEngine;
using UnityEngine.UI;

namespace TE2_ModMenu
{
    internal sealed class ControllerBindingEditor
    {
        private sealed class Row:ControllerBindingRow
        {
            public Row(){}
            internal string Name;
            internal T17Text Text;
            internal ExternalBinding Custom;
        }
        private readonly Dictionary<string,string> _pending=new Dictionary<string,string>();
        private readonly List<Row> _rows=new List<Row>(),_conflicts=new List<Row>();
        private OptionsControlsMenu _menu;private Rewired.Player _player;private Joystick _joystick;private string _context;
        private Row _editing;private ControllerInputCapture _capture;private T17DialogBox _dialog;private float _deadline;private int _frame;
        internal bool Open {get{return _dialog!=null;}}
        internal bool Dirty {get{return _pending.Count>0;}}
        internal void Discard(){Close();_pending.Clear();}
        internal void Apply(){foreach(var entry in _pending)ControllerBindingStore.Set(entry.Key,entry.Value);_pending.Clear();}
        private string Raw(ControllerBindingTarget target){string raw;return _pending.TryGetValue(target.Id,out raw)?raw:ControllerBindingStore.Raw(target.Id);}
        private ControllerBinding Read(ControllerBindingTarget target)
        {ControllerBinding binding;if(target.Original!=null&&ControllerMovement.Locked(ReInput.mapping.GetAction(target.Original.actionId).name))return target.DefaultBinding;if(target.DefaultBinding!=null)return ControllerBinding.TryParse(Raw(target),out binding)?binding:target.DefaultBinding;return ControllerBindingStore.Read(Raw(target),target.Original,target.Factory);}
        private void Queue(Row row,string raw)
        {foreach(var value in ControllerBindingRows.Assign(row,raw)){if(value.Value==ControllerBindingStore.Raw(value.Key))_pending.Remove(value.Key);else _pending[value.Key]=value.Value;}Display(row);}

        internal void Build(OptionsControlsMenu menu,Joystick joystick,string context)
        {
            _menu=menu;_player=menu.CurrentGamer.m_RewiredPlayer;_joystick=joystick;_context=context;_rows.Clear();_conflicts.Clear();
            foreach(var row in ControllerBindingRows.Build<Row>(_player,joystick,context,BindingRuntime.Originals(_player))){
                _conflicts.Add(row);
                if(row.Locked){row.Name="移动";if(row.Visible)_rows.Add(row);continue;}
                string localized;Localization.Get(("Text.RewiredAction."+row.Action).Replace(" ",string.Empty),out localized,Localization.GameSupportedLanguages.Unset);
                row.Name=BindingDescriptions.Caption(row.Action,localized,row.Pole==Pole.Positive,row.FullAxis);
                if(string.IsNullOrEmpty(row.Name)||!row.Visible)continue;
                if(row.FullAxis)row.Name=FullAxisName(row.Action,row.Name);
                if(row.Layout!=0){var layout=ReInput.mapping.GetJoystickLayout(row.Layout);if(layout!=null)row.Name+="（"+layout.name+"）";}
                _rows.Add(row);
            }
            foreach(var action in ExternalBindings.All){
                bool visible=action.Visible&&action.Page==context;if(!visible&&!action.Active(context))continue;
                var row=new Row{Action=action.Id,Custom=action,Name=action.DisplayName,FullAxis=action.Kind==InputValueKind.Axis,Visible=visible};
                row.Targets.Add(new ControllerBindingTarget{Id=InputApi.ControllerId(_player,joystick,action),Scope=action.Page,AssignmentGroup=action.Id,DefaultBinding=InputApi.ControllerDefault(_player,joystick,action)});
                _conflicts.Add(row);if(visible)_rows.Add(row);
            }
        }
        private static string FullAxisName(string action,string fallback)
        {if(action.EndsWith("Horizontal"))return action.StartsWith("Combat")?"左右切换目标":action.StartsWith("UI_")?"左右选择":"左右移动";if(action.EndsWith("Vertical"))return action.StartsWith("Combat")?"上下切换目标":action.StartsWith("UI_")?"上下选择":"上下移动";return fallback;}
        internal void Populate(Func<string,string,UnityEngine.Events.UnityAction,T17Text> add)
        {
            if(_rows.Count==0){add("此手柄没有可编辑的原版映射","请确认手柄已分配给当前玩家。",null);return;}
            foreach(var item in _rows){var row=item;row.Text=add(row.Name,row.Locked?"左摇杆（固定）":string.Empty,row.Locked?(UnityEngine.Events.UnityAction)null:delegate{Edit(row);});BindingEditor.Identify(row.Text,row.Action,row.Pole,row.FullAxis);if(row.Locked)DisplayMovement(row);else Display(row);}
        }
        private void DisplayMovement(Row row)
        {
            if(row.Text==null||row.Targets.Count==0)return;var binding=row.Targets[0].DefaultBinding;
            var icon=binding!=null&&binding.Bound?TextIconManager.GetIconData(_joystick.hardwareTypeGuid,binding.Element,binding.Range,row.Text.fontSize):null;
            if(icon==null||icon.Sprite==null)return;
            ControllerBindingValue.Show(row.Text,new List<ControllerBindingValue.Part>{new ControllerBindingValue.Part{Glyph=icon.Sprite,Text="左摇杆"},new ControllerBindingValue.Part{Text="（固定）"}});
            BindingEditor.FitRow(row.Text);
        }
        internal void Defaults()
        {foreach(var row in _rows)if(!row.Locked)foreach(var target in row.Targets)if(target.Scope==_context){if(ControllerBindingStore.Raw(target.Id)=="native")_pending.Remove(target.Id);else _pending[target.Id]="native";}foreach(var row in _rows)if(!row.Locked)Display(row);}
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
            if(row.Text==null)return;var parts=new List<ControllerBindingValue.Part>();
            foreach(var binding in ControllerBindingRows.Values(row,Read)){
                var icon=TextIconManager.GetIconData(_joystick.hardwareTypeGuid,binding.Element,binding.Range,row.Text.fontSize);
                parts.Add(new ControllerBindingValue.Part{Text=Label(binding),Glyph=icon!=null?icon.Sprite:null});
            }
            if(parts.Count==0)parts.Add(new ControllerBindingValue.Part{Text="未绑定"});
            ControllerBindingValue.Show(row.Text,parts);
            BindingEditor.FitRow(row.Text);
        }
        private void Edit(Row row)
        {
            if(Open||BindingCaptureLock.Blocked)return;_editing=row;
            _dialog=T17DialogBoxManager.GetDialog(false,_menu.CurrentGamePlayer,false);
            _dialog.SetGamerForEventSystem(_menu.CurrentGamer,_menu.CachedEventSystem);
            _dialog.Initialize(true,true,true,"设置手柄按键",row.Name+"：仅修改当前玩家的 "+_joystick.name+"。", "重新绑定","清空","取消",T17DialogBox.Symbols.Keybinding,false,false,ErrorDialogHandler.Type.None);
            BindingDialogView.Configure(_dialog,"设置手柄按键",row.Name+"：仅修改当前玩家的 "+_joystick.name+"。","重新绑定","清空","取消");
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
            BindingDialogView.Configure(_dialog,"设置手柄按键",_editing.Name+"：先松开按键和摇杆，再"+(_editing.FullAxis?"推动要绑定的摇杆轴":"按下手柄按键或推动摇杆")+"。只接受此手柄输入；12秒无操作自动取消。",null,null,null);
            _dialog.OnConfirm=null;_dialog.OnDecline=null;_dialog.OnCancel=null;_dialog.OnUpdate=Poll;BindingCaptureLock.Begin(_joystick);_dialog.Show();
        }
        private static bool NativeShared(Row a,Row b)
        {if(ExternalBindings.Shared(a.Action,b.Action))return true;foreach(var first in a.Targets)foreach(var second in b.Targets)if(first.Original!=null&&second.Original!=null&&ControllerBinding.From(first.Original).Overlaps(ControllerBinding.From(second.Original)))return true;return false;}
        private void Poll(T17DialogBox dialog)
        {
            if(!ControllerDevices.Connected(_player,_joystick)||Time.realtimeSinceStartup>=_deadline){Close();return;}
            if(Time.frameCount<=_frame+1||!KeyboardRuntime.Focused)return;
            var chosen=_capture.Poll();if(chosen==null)return;
            string extra=_editing.Custom!=null?InputConflicts.Controller(_player,_joystick,_editing.Custom,chosen,delegate(string id){string raw;return _pending.TryGetValue(id,out raw)?raw:ControllerBindingStore.Raw(id);}):null;
            if(extra!=null){Conflict(dialog,extra);return;}
            foreach(var other in _conflicts){
                if(other==_editing||other.Action==_editing.Action||NativeShared(_editing,other))continue;
                foreach(var target in other.Targets)if(chosen.Overlaps(Read(target))){
                    Conflict(dialog,other.Name??other.Action);return;
                }
            }
            Queue(_editing,chosen.Serialize());Close();
        }
        private void Conflict(T17DialogBox dialog,string name)
        {
            dialog.Initialize(false,false,false,"按键冲突","活动界面已由“"+name+"”使用该输入，请松开后选择其他输入。12秒无操作自动取消。",string.Empty,string.Empty,string.Empty,T17DialogBox.Symbols.Warning,false,false,ErrorDialogHandler.Type.None);
            BindingDialogView.Configure(dialog,"按键冲突","活动界面已由“"+name+"”使用该输入，请松开后选择其他输入。12秒无操作自动取消。",null,null,null);
            dialog.OnUpdate=Poll;_capture=new ControllerInputCapture(_joystick,_editing.FullAxis,Read(_editing.Targets[0]).Invert);_frame=Time.frameCount;_deadline=Time.realtimeSinceStartup+12;
        }
        internal void Close()
        {
            var dialog=_dialog;_dialog=null;_editing=null;
            if(_capture!=null){_capture=null;BindingCaptureLock.End();}
            if(dialog!=null&&(dialog.OnUpdate==Poll||dialog.OnUpdate==CheckConnected)){dialog.OnUpdate=null;dialog.OnConfirm=null;dialog.OnDecline=null;dialog.OnCancel=null;dialog.Hide();}
        }
    }
}
