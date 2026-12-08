using TE2_ModMenu;
using UnityEngine;
using UnityEngine.EventSystems;
using Rewired;
using Mono.Cecil;

internal static class CaptureRoutingChecks
{
 internal static void Run(Action<bool,string> check)
 {
  InputApi.Reset();BindingCaptureLock.Reset();Gamer.Local.Clear();ExternalBindings.All.Clear();Input.Keys.Clear();ReInput.controllers.Joysticks.Clear();ReInput.isReady=true;InputRouting.Enabled=true;
  var player=new Rewired.Player{id=925};
  var pad=new Joystick{id=926,name="capture pad",ButtonElementIdentifiers=new List<ControllerElementIdentifier>{new(){id=3,name="RB"}}};
  ReInput.controllers.Joysticks.Add(pad);player.controllers.Joysticks.Add(pad);player.controllers.Last=pad;
  var press=new ControllerPollingInfo{success=true,controllerType=ControllerType.Joystick,controllerId=pad.id,elementType=ControllerElementType.Button,elementIdentifierId=3};
  var pointer=new PointerEventData(new T17EventSystem());
  var button=new GameObject("settings row").AddComponent<T17Button>();
  GlobalStart.Instance.Mode=GlobalStart.GLOBALSTART_MODE.FRONTEND;
  check(InputRouting.FilterButton(player,"CycleRight",2,true)&&InputRouting.FilterAxis(player,"UI_Horizontal",.8f)==.8f,"ordinary frontend input passes through when no binding capture is active");
  ExternalBindings.All.Add(new ExternalBinding{Id="fixture/CaptureLeak",Page="游戏",Contexts=new[]{"游戏"},ActiveIn=InputArea.All,Default=new KeyBinding(KeyCode.R)});
  ControllerBindingStore.Initialize(new BepInEx.Configuration.ConfigFile());Input.Keys.Add(KeyCode.R);
  foreach(var mode in new[]{GlobalStart.GLOBALSTART_MODE.FRONTEND,GlobalStart.GLOBALSTART_MODE.IN_LEVEL})foreach(bool registered in new[]{false,true}){
   GlobalStart.Instance.Mode=mode;Gamer.Local.Clear();if(registered)Gamer.Local.Add(new Gamer{m_RewiredPlayer=player});
   BindingCaptureLock.Begin(pad);
   check(InputApi.CurrentArea(player)==InputArea.BindingCapture&&(InputAreas.Parse("game")&InputApi.CurrentArea(player))==0&&(InputAreas.Parse("*")&InputApi.CurrentArea(player))==0,"binding capture overrides page areas and ordinary activeIn including wildcard in "+mode+", registered="+registered);
   check(!InputApi.Read(player,"fixture","CaptureLeak").Held,"ordinary custom actions are rejected by activeIn during recording in "+mode+", registered="+registered);
   check(Enumerable.Range(0,3).All(phase=>!InputRouting.FilterButton(player,"CycleRight",phase,true)&&!InputRouting.FilterButton(player,"UI_Cancel",phase,true)&&!InputRouting.FilterButton(player,"UI_Horizontal",phase,true,true)),"recording consumes button down/hold/up and negative direction in "+mode+", registered="+registered);
   check(InputRouting.FilterAxis(player,"UI_Horizontal",.8f)==0&&InputRouting.FilterAxis(player,"UI_Vertical",-.8f)==0,"recording consumes both UI axis directions in "+mode+", registered="+registered);
   check(!InputRouting.PointerAllowed(button,pointer),"recording consumes pointer clicks in "+mode+", registered="+registered);
   BindingCaptureLock.Reset();
  }
  Gamer.Local.Clear();Input.Keys.Clear();GlobalStart.Instance.Mode=GlobalStart.GLOBALSTART_MODE.FRONTEND;
  Time.frameCount=100;BindingCaptureLock.Begin(pad);var capture=new ControllerInputCapture(pad,false,false);
  check(capture.Poll()==null,"raw capture first waits for neutral while mapped UI is blocked");
  pad.Active=press;pad.Presses.Add(press);
  check(capture.Poll()?.Element==3,"raw physical RB is still recorded while its mapped UI action is blocked");
  BindingCaptureLock.End();Time.frameCount=120;
  check(!InputRouting.FilterButton(player,"CycleRight",1,true),"holding captured RB after the dialog closes cannot affect the settings page");
  pad.Active=default;pad.Presses.Clear();Time.frameCount=121;
  check(InputApi.CurrentArea(player)==InputArea.BindingCapture,"the first neutral frame keeps the exclusive capture area");
  check(!InputRouting.FilterButton(player,"CycleRight",2,true)&&!InputRouting.FilterButton(player,"CycleLeft",2,true)&&!InputRouting.FilterButton(player,"UI_Submit",2,true),"the RB release frame cannot switch tabs, confirm or close underlying settings");
  check(!InputRouting.PointerAllowed(button,pointer)&&InputRouting.FilterAxis(player,"UI_Horizontal",.8f)==0,"all readers stay blocked throughout the same release frame");
  Time.frameCount++;
  check(InputApi.CurrentArea(player)!=InputArea.BindingCapture&&InputRouting.FilterButton(player,"CycleRight",2,true)&&InputRouting.PointerAllowed(button,pointer),"frontend UI becomes available on the following neutral frame");
  Time.frameCount=200;BindingCaptureLock.Begin(null);Input.Keys.Add(KeyCode.R);BindingCaptureLock.End();Time.frameCount=220;
  check(!InputRouting.FilterButton(player,"UI_Submit",1,true),"keyboard/mouse capture holds the same global input lock");
  Input.Keys.Clear();Time.frameCount++;
  check(!InputRouting.FilterButton(player,"CycleRight",2,true)&&!InputRouting.PointerAllowed(button,pointer),"keyboard or mouse release cannot click or switch a settings tab");
  Time.frameCount++;check(InputRouting.FilterButton(player,"CycleRight",2,true),"keyboard capture recovers after consuming its release frame");
  Time.frameCount=300;BindingCaptureLock.Begin(null);BindingCaptureLock.End();Time.frameCount=330;
  check(BindingCaptureLock.Blocked,"a delayed first poll still consumes the first neutral frame after closing capture");
  Time.frameCount++;check(!BindingCaptureLock.Blocked,"delayed polling does not leave a permanent capture lock");
  using(var native=AssemblyDefinition.ReadAssembly(Path.Combine(TestPaths.GameRoot,"TheEscapists2_Data/Managed/Assembly-CSharp.dll"))){
   var update=native.MainModule.Types.Single(t=>t.Name=="T17TabPanel").Methods.Single(m=>m.Name=="Update");
   check(update.Body.Instructions.Count(i=>i.Operand is MethodReference m&&m.DeclaringType.FullName=="Rewired.Player"&&m.Name=="GetButtonUp")==2,"actual native settings tabs read both shoulder actions on release through the routed Player API");
  }
  InputApi.Reset();BindingCaptureLock.Reset();Gamer.Local.Clear();Input.Keys.Clear();ReInput.controllers.Joysticks.Clear();ExternalBindings.All.Clear();InputRouting.Enabled=false;GlobalStart.Instance.Mode=GlobalStart.GLOBALSTART_MODE.IN_LEVEL;
 }
}
