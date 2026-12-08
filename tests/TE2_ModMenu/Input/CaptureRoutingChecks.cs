using TE2_ModMenu;
using UnityEngine;
using UnityEngine.EventSystems;
using Rewired;
using Mono.Cecil;

internal static class CaptureRoutingChecks
{
 internal static void Run(Action<bool,string> check)
 {
  InputApi.Reset();BindingCaptureLock.Reset();ControllerNeutral.ResetHistory();Gamer.Local.Clear();ExternalBindings.All.Clear();Input.Keys.Clear();ReInput.controllers.Joysticks.Clear();ReInput.isReady=true;InputRouting.Enabled=true;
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
  pad.Active=press;pad.Held.Add(3);pad.Presses.Add(press);
  check(capture.Poll()?.Element==3,"raw physical RB is still recorded while its mapped UI action is blocked");
  BindingCaptureLock.End();Time.frameCount=120;
  check(!InputRouting.FilterButton(player,"CycleRight",1,true),"holding captured RB after the dialog closes cannot affect the settings page");
  pad.Active=default;pad.Held.Clear();pad.Presses.Clear();Time.frameCount=121;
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
  // Signed triggers can rest at -1 while Rewired polling still reports activity.
  pad.AxisElementIdentifiers=new List<ControllerElementIdentifier>{new(){id=11,name="Left Trigger"},new(){id=12,name="Right Stick X"}};
  pad.Values[11]=-1;pad.Values[12]=0;pad.Active=new(){success=true,controllerType=ControllerType.Joystick,controllerId=pad.id,elementType=ControllerElementType.Axis,elementIdentifierId=11,axisPole=Pole.Negative};
  ControllerNeutral.Observe(pad);BindingCaptureLock.Begin(pad);var triggerCapture=new ControllerInputCapture(pad,false,false);
  check(triggerCapture.Poll()==null,"LT resting at -1 does not prevent capture from arming");
  pad.Presses.Add(pad.Active);check(triggerCapture.Poll()==null,"idle signed-trigger polling cannot be mistaken for a new binding");
  pad.Presses.Clear();pad.Values[11]=1;pad.Presses.Add(new(){success=true,controllerType=ControllerType.Joystick,controllerId=pad.id,elementType=ControllerElementType.Axis,elementIdentifierId=11,axisPole=Pole.Positive});
  var trigger=triggerCapture.Poll();check(trigger!=null&&trigger.Element==11&&trigger.Range==AxisRange.Positive,"pressing LT records its positive actuation from the signed rest value");
  BindingCaptureLock.End(triggerCapture.ReleaseInput,triggerCapture.ReleaseRest);Time.frameCount+=10;
  check(BindingCaptureLock.Blocked,"recorded LT remains consumed while pressed");
  pad.Values[11]=-1;pad.Values[12]=.9f;Time.frameCount++;
  check(BindingCaptureLock.Blocked,"LT release frame is still consumed with an unrelated stick deflected");Time.frameCount++;
  check(!BindingCaptureLock.Blocked,"LT release restores all UI even if global joystick polling remains active");
  pad.Values[12]=0;pad.Values[11]=0;pad.Presses.Clear();pad.Active=default;ControllerNeutral.ResetHistory();ControllerNeutral.Observe(pad);BindingCaptureLock.Begin(pad);triggerCapture=new ControllerInputCapture(pad,false,false);triggerCapture.Poll();
  pad.Values[11]=1;pad.Presses.Add(new(){success=true,controllerType=ControllerType.Joystick,controllerId=pad.id,elementType=ControllerElementType.Axis,elementIdentifierId=11,axisPole=Pole.Positive});trigger=triggerCapture.Poll();
  BindingCaptureLock.End(triggerCapture.ReleaseInput,triggerCapture.ReleaseRest);Time.frameCount+=2;check(BindingCaptureLock.Blocked,"zero-rest triggers also stay consumed while pressed");
  pad.Values[11]=0;Time.frameCount++;check(BindingCaptureLock.Blocked,"zero-rest LT release is consumed");Time.frameCount++;check(!BindingCaptureLock.Blocked,"zero-rest LT capture also restores the UI");
  pad.AxisElementIdentifiers[0].name="Axis 4";pad.Values[11]=-1;pad.Values[12]=0;ControllerNeutral.ResetHistory();ControllerNeutral.Observe(pad);BindingCaptureLock.Begin(pad);triggerCapture=new ControllerInputCapture(pad,false,false);
  check(triggerCapture.Poll()==null&&triggerCapture.ReleaseInput==null,"generic HID axis endpoint can arm without treating idle as a binding");
  pad.Values[11]=1;trigger=triggerCapture.Poll();BindingCaptureLock.End(triggerCapture.ReleaseInput,triggerCapture.ReleaseRest);pad.Values[11]=-1;Time.frameCount+=3;
  check(BindingCaptureLock.Blocked,"generic LT release is consumed once");Time.frameCount++;check(!BindingCaptureLock.Blocked,"generic HID LT also releases the exclusive area");
  foreach(string role in new[]{"LT","RT"})foreach(float rest in new[]{0f,-1f,1f}){
   int axis=role=="LT"?11:12;float pressed=rest==1f?-1f:1f;
   pad.AxisElementIdentifiers=new List<ControllerElementIdentifier>{new(){id=11,name="LT"},new(){id=12,name="RT"}};
   pad.Values[11]=0;pad.Values[12]=0;pad.Values[axis]=rest;pad.Presses.Clear();
   ControllerNeutral.ResetHistory();ControllerNeutral.Observe(pad);var sessionNeutral=new ControllerNeutral(pad);BindingCaptureLock.Begin(pad,sessionNeutral);
   var retry=new ControllerInputCapture(pad,false,false,sessionNeutral);retry.Poll();
   var down=new ControllerPollingInfo{success=true,controllerType=ControllerType.Joystick,controllerId=pad.id,elementType=ControllerElementType.Axis,elementIdentifierId=axis,axisPole=pressed>rest?Pole.Positive:Pole.Negative};
   pad.Values[axis]=pressed;pad.Presses.Add(down);check(retry.Poll()!=null,"initial "+role+" proposal is recognized, rest="+rest);
   retry.Retry();
   check(retry.Poll()==null&&retry.ReleaseInput==null,"a conflict retry while "+role+" is held waits for real release, rest="+rest);
   pad.Values[axis]=rest;pad.Presses.Clear();var release=down;release.axisPole=down.axisPole==Pole.Positive?Pole.Negative:Pole.Positive;pad.Presses.Add(release);
   check(retry.Poll()==null&&retry.Poll()==null,"returning "+role+" to rest cannot become a new reversed binding, rest="+rest);
   pad.Values[axis]=pressed;pad.Presses.Clear();pad.Presses.Add(down);var accepted=retry.Poll();
   check(accepted!=null&&retry.ReleaseRest==rest&&accepted.Range==(down.axisPole==Pole.Positive?AxisRange.Positive:AxisRange.Negative),"retry retains original "+role+" neutral and actuation direction, rest="+rest);
   BindingCaptureLock.End(retry.ReleaseInput,retry.ReleaseRest);Time.frameCount+=2;check(BindingCaptureLock.Blocked,"accepted "+role+" remains consumed until its first release, rest="+rest);
   pad.Values[axis]=rest;pad.Presses.Clear();Time.frameCount++;check(BindingCaptureLock.Blocked,"first "+role+" release is consumed, rest="+rest);Time.frameCount++;
   check(!BindingCaptureLock.Blocked&&InputRouting.FilterButton(player,"CycleRight",2,true),"UI resumes without another "+role+" press after a conflict retry, rest="+rest);
  }
  pad.Values[11]=0;pad.Values[12]=0;pad.Presses.Clear();pad.Active=default;ControllerNeutral.ResetHistory();ControllerNeutral.Observe(pad);var beforeDialog=new ControllerNeutral(pad);pad.Values[11]=1;
  var delayed=new ControllerInputCapture(pad,false,false,beforeDialog);check(delayed.Poll()==null,"starting capture while LT is held uses the pre-dialog resting values");
  pad.Values[11]=0;delayed.Poll();pad.Values[11]=1;pad.Presses.Add(new(){success=true,controllerType=ControllerType.Joystick,controllerId=pad.id,elementType=ControllerElementType.Axis,elementIdentifierId=11,axisPole=Pole.Positive});
  check(delayed.Poll()!=null&&delayed.ReleaseRest==0,"a delayed capture does not calibrate the pressed LT as its release position");
  using(var plugin=AssemblyDefinition.ReadAssembly(Path.Combine(TestPaths.RepoRoot,"src/TE2_ModMenu/bin/Release/TE2_ModMenu.dll"))){
   var tick=plugin.MainModule.Types.Single(t=>t.Name=="KeyboardRuntime").Methods.Single(m=>m.Name=="Tick");
   check(tick.Body.Instructions.Any(i=>i.Operand is MethodReference r&&r.DeclaringType.Name=="ControllerNeutral"&&r.Name=="Observe"),"the production runtime samples neutral before opening a binding editor");
   var conflict=plugin.MainModule.Types.Single(t=>t.Name=="ControllerBindingEditor").Methods.Single(m=>m.Name=="Conflict");
   check(conflict.Body.Instructions.Any(i=>i.Operand is MethodReference r&&r.Name=="Retry")&&!conflict.Body.Instructions.Any(i=>i.OpCode.Code==Mono.Cecil.Cil.Code.Newobj&&i.Operand is MethodReference r&&r.DeclaringType.Name=="ControllerInputCapture"),"actual conflict UI reuses its capture session instead of sampling new trigger rest values");
  }
  using(var native=AssemblyDefinition.ReadAssembly(Path.Combine(TestPaths.GameRoot,"TheEscapists2_Data/Managed/Assembly-CSharp.dll"))){
   var update=native.MainModule.Types.Single(t=>t.Name=="T17TabPanel").Methods.Single(m=>m.Name=="Update");
   check(update.Body.Instructions.Count(i=>i.Operand is MethodReference m&&m.DeclaringType.FullName=="Rewired.Player"&&m.Name=="GetButtonUp")==2,"actual native settings tabs read both shoulder actions on release through the routed Player API");
  }
  InputApi.Reset();BindingCaptureLock.Reset();Gamer.Local.Clear();Input.Keys.Clear();ReInput.controllers.Joysticks.Clear();ExternalBindings.All.Clear();InputRouting.Enabled=false;GlobalStart.Instance.Mode=GlobalStart.GLOBALSTART_MODE.IN_LEVEL;
  ParityRegressionChecks.Capture(check);
 }
}
