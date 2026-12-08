using TE2_ModMenu;
using UnityEngine;
using Rewired;
using BepInEx.Configuration;

// Regression traces reproduce the four differences found against 52121da.
// Physical maps and edges are supplied at the engine boundary, not mocked routing results.
internal static class ParityRegressionChecks
{
 internal static (Rewired.Player Player,Joystick Pad,T17EventSystem Events) Setup()
 {
  BindingRuntime.RestoreAll();InputApi.Reset();BindingCaptureLock.Reset();ControllerNeutral.ResetHistory();NativeInputRules.Reset();LifecycleControl.Disabled.Clear();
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
 internal static void Focus(T17EventSystem events,GameObject target)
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
  HudNavigation(check);Cleanup();
 }
 static void HudNavigation(Action<bool,string> check)
 {
  var(p,pad,events)=Setup();
  NativeInputRules.Set("qol",new[]{new NativeInputDeclaration{Id="ui.navigate.leftStick",ActiveIn=InputArea.World|InputArea.Panels|InputArea.Map|InputArea.Minigame|InputArea.Pause|InputArea.Menus}});
  pad.AxisElementIdentifiers=new List<ControllerElementIdentifier>{new(){id=0,name="Left Stick X"},new(){id=1,name="Left Stick Y"},new(){id=10,name="Right Stick X"},new(){id=11,name="Right Stick Y"},new(){id=20,name="D-Pad X"},new(){id=21,name="D-Pad Y"}};
  pad.ButtonElementIdentifiers.Add(new(){id=4});
  var map=new JoystickMap{controllerId=pad.id,categoryId=0,enabled=true};p.controllers.maps.All.Add(map);
  var keyboard=NativeMapFactory.Create(ControllerType.Keyboard,0,0);keyboard.enabled=true;p.controllers.maps.All.Add(keyboard);
  int next=9000;
  void Axis(string name,int element,bool ui=false){
   var action=new InputAction{id=next++,name=name,type=InputActionType.Axis};ReInput.mapping.Actions.Add(action);
   map.Elements.Add(new ActionElementMap{actionId=action.id,elementType=ControllerElementType.Axis,elementIdentifierId=element,axisRange=AxisRange.Full});
   if(ui){map.Elements.Add(new ActionElementMap{actionId=action.id,elementType=ControllerElementType.Axis,elementIdentifierId=element==0?20:21,axisRange=AxisRange.Full});
    keyboard.Elements.Add(new ActionElementMap{actionId=action.id,elementType=ControllerElementType.Button,keyCode=KeyCode.R,axisContribution=Pole.Positive});
    keyboard.Elements.Add(new ActionElementMap{actionId=action.id,elementType=ControllerElementType.Button,keyCode=KeyCode.E,axisContribution=Pole.Negative});}
  }
  Axis("Move_Horizontal",0);Axis("Move_Vertical",1);Axis("UIHorizontal",0,true);Axis("UIVertical",1,true);Axis("UI_Horizontal",0,true);Axis("UI_Vertical",1,true);
  foreach(var item in new[]{("HUD_CycleLeft",1),("HUD_CycleRight",2),("UI_Submit",4)}){
   var action=new InputAction{id=next++,name=item.Item1};ReInput.mapping.Actions.Add(action);map.Elements.Add(new ActionElementMap{actionId=action.id,elementType=ControllerElementType.Button,elementIdentifierId=item.Item2,axisRange=AxisRange.Positive});
  }
  var hud=new GameObject("HUD");hud.AddComponent<PlayerInventoryHUD>();Focus(events,hud);Time.frameCount++;
  foreach(float value in new[]{.8f,-.8f}){
   pad.Values[0]=value;pad.Values[1]=value;pad.Previous[0]=0;pad.Previous[1]=0;Time.frameCount++;
   foreach(string action in new[]{"UIHorizontal","UIVertical","UI_Horizontal","UI_Vertical"}){
    p.Buttons[action]=(value>0,value>0,false);p.Buttons["negative:"+action]=(value<0,value<0,false);
    check(InputRouting.FilterAxis(p,action,value)==0&&!InputRouting.FilterButton(p,action,0,true)&&!InputRouting.FilterButton(p,action,1,true,true),"HUD left movement axis cannot produce native navigation for "+action+" value="+value);
   }
   check(InputRouting.FilterAxis(p,"Move_Horizontal",value)==value&&InputRouting.FilterAxis(p,"Move_Vertical",value)==value,"both left-stick movement axes remain intact on HUD");
  }
  pad.Values[0]=.8f;pad.Values[1]=0;pad.Values[10]=.7f;pad.Values[11]=-.6f;Time.frameCount++;
  var right=InputApi.ReadRightStick(p,InputArea.InventoryHud);
  check(Math.Abs(right.x-.7f)<.001f&&Math.Abs(right.y+.6f)<.001f,"right-stick HUD browsing remains available independently of the left stick");
  pad.Held.Add(1);pad.Down.Add(1);p.Buttons["HUD_CycleLeft"]=(true,true,false);
  check(InputApi.ButtonDown(p,"HUD_CycleLeft",InputArea.InventoryHud),"HUD shoulder cycling remains available");
  pad.Held.Clear();pad.Down.Clear();pad.Values[20]=-1;pad.Previous[20]=0;Time.frameCount++;
  // The native aggregate may cancel an opposing D-pad with the movement stick.
  // Removing movement must preserve the remaining D-pad direction and edge.
  p.Buttons["UIHorizontal"]=(false,false,false);p.Buttons["negative:UIHorizontal"]=(false,false,false);
  check(InputRouting.FilterAxis(p,"UIHorizontal",0)==-1&&InputRouting.FilterButton(p,"UIHorizontal",0,false,true),"D-pad navigation survives simultaneous opposing left-stick movement");
  check(InputRouting.ReadNative(p,"UIHorizontal",InputArea.InventoryHud,true).Down,"explicit native navigation reads the filtered D-pad input");
  check(InputRouting.FilterAxis(p,"Move_Horizontal",.8f)==.8f,"a D-pad navigation consumer never claims the reserved movement axis");
  pad.Values[20]=0;pad.Previous[20]=-1;Time.frameCount++;InputRouting.FilterAxis(p,"UIHorizontal",.8f);
  Time.frameCount++;InputRouting.FilterAxis(p,"UIHorizontal",.8f);Input.Keys.Add(KeyCode.E);Input.DownKeys.Add(KeyCode.E);Time.frameCount++;
  check(InputRouting.FilterAxis(p,"UIHorizontal",.8f)==-1&&InputRouting.FilterButton(p,"UIHorizontal",0,false,true),"keyboard navigation survives simultaneous left-stick movement");
  Input.Keys.Clear();Input.DownKeys.Clear();Time.frameCount++;
  p.Buttons["UI_Submit"]=(true,true,false);pad.Held.Add(4);pad.Down.Add(4);
  check(InputRouting.FilterButton(p,"UI_Submit",0,true),"unclaimed native HUD confirmation remains available without QoL");
  check(InputApi.ReadNative(p,"UI_Submit",InputArea.InventoryHud).Down&&!InputRouting.FilterButton(p,"UI_Submit",0,true),"native confirm ownership still prevents duplicate submission");
  pad.Values[0]=.8f;pad.Previous[0]=0;pad.Values[1]=-.8f;pad.Previous[1]=0;
  Focus(events,null);Time.frameCount++;T17EventSystem.State=T17EventSystem.InputCateogryStates.InGamePaused;
  check(InputRouting.FilterAxis(p,"UIHorizontal",.8f)==.8f&&InputRouting.FilterAxis(p,"UIVertical",-.8f)==-.8f,"pause keeps normal left-stick navigation");
  Time.frameCount++;T17EventSystem.State=T17EventSystem.InputCateogryStates.InGameMenu;
  check(InputRouting.FilterAxis(p,"UIHorizontal",.8f)==.8f,"ordinary panels keep normal left-stick navigation");
  Time.frameCount++;T17EventSystem.State=T17EventSystem.InputCateogryStates.InGameMainMap;
  check(InputRouting.FilterAxis(p,"UIHorizontal",.8f)==.8f,"map UI navigation is outside the HUD-only rule");
  using(var native=Mono.Cecil.AssemblyDefinition.ReadAssembly(Path.Combine(TestPaths.GameRoot,"TheEscapists2_Data/Managed/Assembly-CSharp.dll"))){
   var reader=native.MainModule.Types.Single(t=>t.FullName=="Rewired.Integration.UnityUI.RewiredStandaloneInputModule").Methods.Single(m=>m.Name=="GetRawMoveVector");
   check(new[]{"GetAxisRaw","GetButtonDown","GetNegativeButtonDown"}.All(name=>reader.Body.Instructions.Any(i=>i.Operand is Mono.Cecil.MethodReference method&&method.DeclaringType.FullName=="Rewired.Player"&&method.Name==name)),"actual native UI navigation reads both raw axes and directional button edges through the routed APIs");
  }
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
