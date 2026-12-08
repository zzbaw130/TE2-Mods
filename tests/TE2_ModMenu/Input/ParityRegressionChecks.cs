using TE2_ModMenu;
using UnityEngine;
using Rewired;
using BepInEx.Configuration;

// Regression traces reproduce the four differences found against 52121da.
// Physical maps and edges are supplied at the engine boundary, not mocked routing results.
internal static class ParityRegressionChecks
{
 static (Rewired.Player Player,Joystick Pad,T17EventSystem Events) Setup()
 {
  BindingRuntime.RestoreAll();InputApi.Reset();BindingCaptureLock.Reset();ControllerNeutral.ResetHistory();
  ExternalBindings.All.Clear();Gamer.Local.Clear();ReInput.mapping.Actions.Clear();ReInput.mapping.Categories.Clear();ReInput.controllers.Joysticks.Clear();
  Input.Keys.Clear();Input.DownKeys=new();KeyboardRuntime.Focused=true;InputRouting.Enabled=true;ReInput.isReady=true;
  BindingStore.Initialize(new ConfigFile());ControllerBindingStore.Initialize(new ConfigFile());
  GlobalStart.Instance.Mode=GlobalStart.GLOBALSTART_MODE.IN_LEVEL;T17EventSystem.State=T17EventSystem.InputCateogryStates.InGame;
  var player=new Rewired.Player{id=1971};var pad=new Joystick{id=1972,hardwareIdentifier="parity",hardwareTypeGuid=Guid.NewGuid(),ButtonElementIdentifiers=new List<ControllerElementIdentifier>{new(){id=1},new(){id=2}},AxisElementIdentifiers=new List<ControllerElementIdentifier>{new(){id=10,name="Right Stick X"}}};
  player.controllers.Joysticks.Add(pad);player.controllers.Last=pad;ReInput.controllers.Joysticks.Add(pad);
  var gamer=new Gamer{m_RewiredPlayer=player,m_eCharacterSelectionStage=Gamer.CharacterSelectionStage.EnabledInGame};Gamer.Local.Add(gamer);
  var events=new T17EventSystem{AssignedGamer=gamer};T17EventSystemsManager.Instance.Systems[gamer]=events;Time.frameCount++;
  return(player,pad,events);
 }
 static void Focus(T17EventSystem events,GameObject target)
 {events.currentSelectedGameObject=target;events.Hits.Clear();if(target!=null)events.Hits.Add(new(){gameObject=target});}
 static ExternalBinding Action(string name,InputArea area,InputValueKind kind=InputValueKind.Button)
 {var action=new ExternalBinding{Id="fixture/"+name,Page="游戏",Contexts=new[]{"游戏"},ActiveIn=area,Kind=kind,Default=new KeyBinding(KeyCode.None)};ExternalBindings.All.Add(action);return action;}
 static void Bind(Rewired.Player p,Joystick pad,ExternalBinding action,ControllerBinding binding)
 {ControllerBindingStore.Set(InputApi.ControllerId(p,pad,action),binding.Serialize());}
 static void Cleanup()
 {BindingRuntime.RestoreAll();InputApi.Reset();BindingCaptureLock.Reset();ControllerNeutral.ResetHistory();Gamer.Local.Clear();ExternalBindings.All.Clear();Input.Keys.Clear();Input.DownKeys=null;InputRouting.Enabled=false;}
 internal static void Routing(Action<bool,string> check)
 {
  foreach(var kind in new[]{InputValueKind.Button,InputValueKind.Axis,InputValueKind.Tap})foreach(float sign in new[]{1f,-1f}){
   var(p,pad,events)=Setup();var action=Action("SlowAxis",InputArea.World,kind);
   Bind(p,pad,action,new ControllerBinding{Type=ControllerElementType.Axis,Element=10,Range=AxisRange.Full});
   float previous=0;var trace=new[]{0f,.2f,.4f,.6f,.8f,.4f,.35f,.2f,0f};
   for(int i=0;i<trace.Length;i++){
    float value=sign*trace[i];pad.Previous[10]=previous;pad.Values[10]=value;Time.frameCount++;
    var state=InputApi.Read(p,"fixture","SlowAxis");float expected=kind==InputValueKind.Button?trace[i]:value;
    check(state.Down==(i==3)&&state.Held==(i>=3&&i<=6)&&state.Up==(i==7)&&Math.Abs(state.Value-expected)<.0001f,"old-version slow-axis trace: "+kind+" sign="+sign+" step="+i);
    previous=value;
   }
   pad.Previous[10]=0;pad.Values[10]=sign*.8f;Time.frameCount++;check(InputApi.Read(p,"fixture","SlowAxis").Down,"axis can start a new gesture after neutral");
   var hud=new GameObject("HUD");hud.AddComponent<PlayerInventoryHUD>();Focus(events,hud);Time.frameCount++;
   check(!InputApi.Read(p,"fixture","SlowAxis").Held,"a held axis cancels on leaving its area");Focus(events,null);pad.Previous[10]=pad.Values[10];Time.frameCount++;
   var cancelled=InputApi.Read(p,"fixture","SlowAxis");check(!cancelled.Down&&!cancelled.Held&&!cancelled.Up,"returning with a held axis produces no new edge or business release");
  }
  foreach(var device in new[]{ControllerType.Joystick,ControllerType.Keyboard,ControllerType.Mouse}){
   var(p,pad,events)=Setup();p.controllers.Last=device==ControllerType.Joystick?pad:device==ControllerType.Mouse?p.controllers.Mouse:p.controllers.Keyboard;
   var map=device==ControllerType.Joystick?new JoystickMap{controllerId=pad.id,enabled=true}:NativeMapFactory.Create(device,0,0);map.enabled=true;
   int id=7000;
   void Native(string name,bool separate=false){var a=new InputAction{id=id++,name=name};ReInput.mapping.Actions.Add(a);map.Elements.Add(new ActionElementMap{actionId=a.id,elementType=ControllerElementType.Button,elementIdentifierId=separate?2:1,elementIndex=separate?1:0,axisRange=AxisRange.Positive,keyCode=separate?KeyCode.R:KeyCode.E});}
   Native("UI_Submit");Native("PrimaryInteraction");Native("Pickup");Native("Attack",true);p.controllers.maps.All.Add(map);
   var hud=new GameObject("HUD");hud.AddComponent<PlayerInventoryHUD>();Focus(events,hud);
   KeyCode physical=device==ControllerType.Mouse?KeyCode.Mouse0:KeyCode.E;
   void Press(){if(device==ControllerType.Joystick){pad.Held.Add(1);pad.Down.Add(1);}else{Input.Keys.Add(physical);Input.DownKeys.Add(physical);}}
   void Held(){pad.Down.Clear();Input.DownKeys.Clear();}
   void Release(){pad.Down.Clear();pad.Held.Clear();Input.DownKeys.Clear();Input.Keys.Clear();}
   Press();p.Buttons["UI_Submit"]=(true,true,false);p.Buttons["PrimaryInteraction"]=(true,true,false);p.Buttons["Pickup"]=(true,true,false);
   check(InputRouting.FilterButton(p,"UI_Submit",0,true)&&InputRouting.FilterAxis(p,"UI_Horizontal",.8f)==.8f,"native HUD UI works with no QoL/custom actions: "+device);
   check(InputApi.ReadNative(p,"UI_Submit",InputArea.InventoryHud).Down,"explicit UI consumer receives confirm: "+device);
   check(!InputRouting.FilterButton(p,"UI_Submit",0,true),"ordinary native UI cannot submit again after explicit delivery: "+device);
   if(device==ControllerType.Mouse){var button=hud.AddComponent<T17Button>();var click=new UnityEngine.EventSystems.PointerEventData(events){button=UnityEngine.EventSystems.PointerEventData.InputButton.Left};check(!InputRouting.PointerAllowed(button,click),"an explicit native mouse delivery also consumes the pointer click");}
   Focus(events,null);
   check(!InputRouting.FilterButton(p,"PrimaryInteraction",0,true)&&!InputRouting.FilterButton(p,"Pickup",0,true)&&InputRouting.FilterAxis(p,"PrimaryInteraction",1)==0,"same confirm cannot leak through focus exit to native aliases/axis: "+device);
   if(device==ControllerType.Joystick){
    var otherPad=new Joystick{id=1974,ButtonElementIdentifiers=new List<ControllerElementIdentifier>{new(){id=1}}};otherPad.Held.Add(1);otherPad.Down.Add(1);
    var other=new Rewired.Player{id=1973};other.controllers.Joysticks.Add(otherPad);other.controllers.Last=otherPad;var otherGamer=new Gamer{m_RewiredPlayer=other,m_eCharacterSelectionStage=Gamer.CharacterSelectionStage.EnabledInGame};Gamer.Local.Add(otherGamer);T17EventSystemsManager.Instance.Systems[otherGamer]=new T17EventSystem();
    var otherMap=NativeMapFactory.Clone(map);otherMap.controllerId=otherPad.id;other.controllers.maps.All.Add(otherMap);other.Buttons["PrimaryInteraction"]=(true,true,false);
    check(InputRouting.FilterButton(other,"PrimaryInteraction",0,true),"a UI-owned press does not consume another local player's controller");
   }
   var competing=Action("AfterUI",InputArea.World);if(device==ControllerType.Joystick)Bind(p,pad,competing,new ControllerBinding{Type=ControllerElementType.Button,Element=1,Range=AxisRange.Positive});else competing.Default=new KeyBinding(physical);
   BindingStore.Revision++;
   check(!InputApi.Read(p,"fixture","AfterUI").Down,"even a newly mapped custom action cannot steal the UI-owned press: "+device);
   p.Buttons["Attack"]=(true,true,false);
   check(InputRouting.FilterButton(p,"Attack",0,true),"a different physical key remains usable: "+device);
   Held();Time.frameCount++;p.Buttons["PrimaryInteraction"]=(false,true,false);check(!InputRouting.FilterButton(p,"PrimaryInteraction",1,true),"native hold remains consumed after UI exit: "+device);
   Release();Time.frameCount++;p.Buttons["PrimaryInteraction"]=(false,false,true);check(!InputRouting.FilterButton(p,"PrimaryInteraction",2,true),"native release remains consumed after UI exit: "+device);
   Time.frameCount++;p.Buttons.Clear();InputApi.Read(p,"fixture","AfterUI");ExternalBindings.All.Clear();BindingStore.Revision++;
   Press();Time.frameCount++;p.Buttons["PrimaryInteraction"]=(true,true,false);
   check(InputRouting.FilterButton(p,"PrimaryInteraction",0,true),"a fresh press after the protected release reaches gameplay normally: "+device);
  }
  Cleanup();
 }
 internal static void Capture(Action<bool,string> check)
 {
  foreach(string role in new[]{"LT","RT"})foreach(float rest in new[]{0f,-1f,1f})foreach(bool history in new[]{true,false}){
   var(p,pad,events)=Setup();pad.AxisElementIdentifiers=new List<ControllerElementIdentifier>{new(){id=10,name=role}};
   float pressed=rest==1?-1:1;pad.Values[10]=rest;
   if(history){ControllerNeutral.Observe(pad);Time.frameCount++;}
   pad.Values[10]=pressed;pad.Active=new ControllerPollingInfo{success=true,controllerType=ControllerType.Joystick,controllerId=pad.id,elementType=ControllerElementType.Axis,elementIdentifierId=10,axisPole=pressed>rest?Pole.Positive:Pole.Negative};
   if(history)ControllerNeutral.Observe(pad); // Runtime tick while held must not replace the earlier idle sample.
   var neutral=new ControllerNeutral(pad);var capture=new ControllerInputCapture(pad,false,false,neutral);BindingCaptureLock.Begin(pad,neutral);
   check(capture.Poll()==null,"already-held "+role+" waits before Edit, rest="+rest+" history="+history);
   var release=pad.Active;release.axisPole=release.axisPole==Pole.Positive?Pole.Negative:Pole.Positive;
   pad.Values[10]=rest;pad.Active=default;pad.Presses.Add(release);
   check(capture.Poll()==null&&capture.Poll()==null&&capture.ReleaseInput==null,"release before recording cannot bind reversed "+role+", rest="+rest+" history="+history);
   pad.Values[10]=pressed;pad.Presses.Clear();var down=release;down.axisPole=release.axisPole==Pole.Positive?Pole.Negative:Pole.Positive;pad.Presses.Add(down);pad.Active=down;
   var chosen=capture.Poll();
   check(chosen!=null&&chosen.Range==(down.axisPole==Pole.Positive?AxisRange.Positive:AxisRange.Negative)&&capture.ReleaseRest==rest,"next real "+role+" press has the correct direction and release rest, rest="+rest+" history="+history);
   BindingCaptureLock.End(capture.ReleaseInput,capture.ReleaseRest);Time.frameCount+=2;check(BindingCaptureLock.Blocked,"newly recorded trigger remains protected while held");
   pad.Values[10]=rest;pad.Active=default;pad.Presses.Clear();Time.frameCount++;check(BindingCaptureLock.Blocked,"first release after already-held capture is consumed");Time.frameCount++;
   check(!BindingCaptureLock.Blocked,"first release restores UI without another trigger press");
  }
  foreach(bool history in new[]{true,false}){
   var(p,pad,events)=Setup();pad.AxisElementIdentifiers=new List<ControllerElementIdentifier>{new(){id=10,name="LT"}};
   if(history)ControllerNeutral.Observe(pad);
   pad.Values[10]=.4f;if(history)ControllerNeutral.Observe(pad);
   var neutral=new ControllerNeutral(pad);var capture=new ControllerInputCapture(pad,false,false,neutral);
   check(neutral.Rest(10)==0&&capture.Poll()==null,"a partially pressed trigger below the native polling threshold is not learned as rest, history="+history);
   pad.Values[10]=0;capture.Poll();pad.Values[10]=1;pad.Presses.Add(new(){success=true,controllerType=ControllerType.Joystick,controllerId=pad.id,elementType=ControllerElementType.Axis,elementIdentifierId=10,axisPole=Pole.Positive});
   check(capture.Poll()!=null&&capture.ReleaseRest==0,"release and repress after a partial initial trigger preserve zero rest, history="+history);
  }
  Cleanup();
 }
}
