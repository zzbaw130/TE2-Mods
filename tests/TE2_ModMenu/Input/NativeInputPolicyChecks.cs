using TE2_ModMenu;
using Rewired;
using UnityEngine;

internal static class NativeInputPolicyChecks
{
 internal static void Run(Action<bool,string> check)
 {
  var(p,pad,events)=ParityRegressionChecks.Setup();ReInput.mapping.Factories.Clear();
  pad.AxisElementIdentifiers=new List<ControllerElementIdentifier>{new(){id=37,name="Axis 7"},new(){id=41,name="Axis 8"},new(){id=70,name="Right Stick X"},new(){id=71,name="Right Stick Y"},new(){id=90,name="D-Pad X"}};
  var movement=new JoystickMap{controllerId=pad.id,categoryId=0,enabled=true};var ui=new JoystickMap{controllerId=pad.id,categoryId=1,enabled=true};p.controllers.maps.All.AddRange(new[]{movement,ui});
  ReInput.mapping.Actions.AddRange(new[]{new InputAction{id=9100,name="Move_Horizontal",type=InputActionType.Axis},new InputAction{id=9101,name="Move_Vertical",type=InputActionType.Axis},new InputAction{id=9102,name="UIHorizontal",type=InputActionType.Axis},new InputAction{id=9103,name="UI_Submit"}});
  movement.Elements.Add(new ActionElementMap{actionId=9100,elementType=ControllerElementType.Axis,elementIdentifierId=37,axisRange=AxisRange.Full});
  movement.Elements.Add(new ActionElementMap{actionId=9101,elementType=ControllerElementType.Axis,elementIdentifierId=41,axisRange=AxisRange.Full});ReInput.mapping.Factories[pad.id+"/0/0"]=movement;
  foreach(int element in new[]{37,70,90})ui.Elements.Add(new ActionElementMap{actionId=9102,elementType=ControllerElementType.Axis,elementIdentifierId=element,axisRange=AxisRange.Full});
  ui.Elements.Add(new ActionElementMap{actionId=9103,elementType=ControllerElementType.Button,elementIdentifierId=1,axisRange=AxisRange.Positive});
  var hud=new GameObject("HUD");hud.AddComponent<PlayerInventoryHUD>();ParityRegressionChecks.Focus(events,hud);
  pad.Values[37]=.8f;pad.Previous[37]=0;Time.frameCount++;
  check(InputRouting.FilterAxis(p,"UIHorizontal",.8f)==.8f,"base native navigation remains available without an overriding mod");
  var originalKeys=BindingStore.Ids();var controllerKeys=ControllerBindingStore.Ids();
  NativeInputDeclaration Range(string id,InputArea areas)=>new(){Id=id,ActiveIn=areas};
  InputArea qolAreas=NativeInputRules.Ordinary&~InputArea.InventoryHud;
  var declaration=Range("ui.navigate.leftStick",qolAreas);NativeInputRules.Set("qol",new[]{declaration});declaration.ActiveIn=InputArea.None;
  Time.frameCount++;pad.Previous[37]=.8f;
  check(InputApi.GetNativeInputAreas("ui.navigate.leftStick")==qolAreas,"declarations are copied and use the shared input-area catalog");
  check(InputRouting.FilterAxis(p,"UIHorizontal",.8f)==0,"QoL's declaration excludes left-stick native HUD navigation");
  check(!InputApi.ReadNative(p,"UIHorizontal",InputArea.InventoryHud).Held,"explicit native reads cannot bypass the declared source scope");
  p.Sources["UIHorizontal"]=new List<InputActionSourceData>{new(){controller=pad,controllerType=ControllerType.Joystick,controllerMap=ui,actionElementMap=ui.Elements.First(e=>e.actionId==9102&&e.elementIdentifierId==37)}};
  p.Buttons["UIHorizontal"]=(false,true,false);
  check(ActionInputReader.Read(p,"UIHorizontal",ControllerType.Joystick).Pulse==0&&!ActionInputReader.HeldExcept(p,"UIHorizontal",ControllerType.Keyboard),"legacy mapped-input APIs cannot bypass a declared native source restriction");
  check(InputRouting.FilterAxis(p,"Move_Horizontal",.8f)==.8f,"navigation policy leaves the real movement binding intact");
  pad.Values[90]=-1;pad.Previous[90]=0;Time.frameCount++;
  check(InputRouting.FilterAxis(p,"UIHorizontal",0)==-1,"the allowed D-pad survives simultaneous excluded movement input");
  pad.Values[90]=0;pad.Previous[90]=-1;Time.frameCount++;InputRouting.FilterAxis(p,"UIHorizontal",.8f);
  LifecycleControl.Disabled.Add("qol");NativeInputRules.Invalidate();BindingStore.Revision++;InputApi.RefreshBindings();Time.frameCount++;
  check(InputApi.GetNativeInputAreas("ui.navigate.leftStick")==NativeInputRules.Ordinary,"disabling an owner restores the framework's base policy");
  check(InputRouting.FilterAxis(p,"UIHorizontal",.8f)==0,"restoring navigation does not reactivate a held stick as a new UI gesture");
  check(ActionInputReader.Read(p,"UIHorizontal",ControllerType.Joystick).Pulse==0,"legacy mapped-input APIs preserve the same release protection after scope restoration");
  pad.Values[37]=0;pad.Previous[37]=.8f;Time.frameCount++;InputRouting.FilterAxis(p,"UIHorizontal",0);
  pad.Values[37]=.8f;pad.Previous[37]=0;Time.frameCount++;
  check(InputRouting.FilterAxis(p,"UIHorizontal",.8f)==.8f,"fresh native navigation works after release under the restored policy");
  check(ActionInputReader.Read(p,"UIHorizontal",ControllerType.Joystick).Pulse>.7f,"a fresh mapped-input read resumes under the restored policy");
  LifecycleControl.Disabled.Clear();NativeInputRules.Invalidate();NativeInputRules.Set("other",new[]{Range("ui.navigate.leftStick",InputArea.Map)});
  check(InputApi.GetNativeInputAreas("ui.navigate.leftStick")==InputArea.Map,"multiple enabled owners intersect scopes without load-order priority");
  NativeInputRules.Set("qol",new[]{Range("ui.navigate.leftStick",qolAreas)});
  check(InputApi.GetNativeInputAreas("ui.navigate.leftStick")==InputArea.Map,"replacing an owner's declaration does not overwrite another owner");
  movement.enabled=false;BindingStore.Revision++;T17EventSystem.State=T17EventSystem.InputCateogryStates.InGameMenu;Time.frameCount++;
  check(InputRouting.FilterAxis(p,"UIHorizontal",.8f)==0,"factory movement axes remain identifiable with unknown names while movement maps are disabled");
  T17EventSystem.State=T17EventSystem.InputCateogryStates.InGameMainMap;pad.Previous[37]=0;Time.frameCount++;
  check(InputRouting.FilterAxis(p,"UIHorizontal",.8f)==.8f,"the same rule enables navigation on a different declared page without an area-specific branch");
  NativeInputRules.Set("confirm-a",new[]{Range("ui.confirm",InputArea.InventoryHud)});NativeInputRules.Set("confirm-b",new[]{Range("ui.confirm",InputArea.Map)});
  check(InputApi.GetNativeInputAreas("ui.confirm")==InputArea.None,"disjoint declarations deterministically disable that route");
  T17EventSystem.State=T17EventSystem.InputCateogryStates.InGame;pad.Held.Add(1);pad.Down.Add(1);p.Buttons["UI_Submit"]=(true,true,false);Time.frameCount++;
  check(!InputRouting.FilterButton(p,"UI_Submit",0,true)&&!InputApi.ReadNative(p,"UI_Submit",InputArea.All).Down,"neither automatic nor explicit native delivery escapes an empty intersection");
  LifecycleControl.Disabled.Add("confirm-b");NativeInputRules.Invalidate();
  check(InputApi.GetNativeInputAreas("ui.confirm")==InputArea.InventoryHud,"disabling one conflicting owner removes only its restriction");
  NativeInputRules.Set("reader",new[]{Range("ui.browse.rightStick",InputArea.Map)});pad.Values[70]=.8f;pad.Previous[70]=0;Time.frameCount++;
  check(InputApi.ReadRightStick(p).x==0&&InputApi.ReadRightStick(p,InputArea.InventoryHud).x==0,"both right-stick APIs obey the same declared scope");
  NativeInputRules.Set("reader",new[]{Range("ui.browse.rightStick",NativeInputRules.Ordinary)});pad.Previous[70]=.8f;Time.frameCount++;
  check(InputApi.ReadRightStick(p).x==0,"expanding a scope while held waits for a release");
  pad.Values[70]=0;pad.Previous[70]=.8f;Time.frameCount++;InputApi.ReadRightStick(p);
  pad.Values[70]=.8f;pad.Previous[70]=0;Time.frameCount++;
  check(Math.Abs(InputApi.ReadRightStick(p).x-.8f)<.001f,"fresh right-stick input resumes after scope expansion");
  pad.Previous[70]=.8f;Time.frameCount++;check(InputApi.ReadRightStick(p,InputArea.Map).x==0&&InputApi.ReadRightStick(p,InputArea.InventoryHud).x>.7f,"an inactive-scope reader cannot cancel another reader of the same right-stick route");
  pad.Values[70]=0;pad.Previous[70]=.8f;ParityRegressionChecks.Focus(events,null);Time.frameCount++;InputApi.ReadRightStick(p,InputArea.InventoryHud);
  pad.Values[70]=.8f;pad.Previous[70]=0;Time.frameCount++;
  check(InputApi.ReadRightStick(p,InputArea.InventoryHud).x>.7f,"the catalog preserves the world-to-HUD entry route");
  ParityRegressionChecks.Focus(events,hud);pad.Previous[70]=.8f;Time.frameCount++;
  check(InputApi.ReadRightStick(p,InputArea.InventoryHud).x>.7f,"the declared entry handoff preserves held right-stick repeat on entering HUD");
  check(originalKeys.SequenceEqual(BindingStore.Ids())&&controllerKeys.SequenceEqual(ControllerBindingStore.Ids()),"native policies do not allocate binding keys or rewrite personal remaps");
  var ids=InputApi.GetNativeInputIds();string first=ids[0];ids[0]="mutated";
  check(InputApi.GetNativeInputIds().Contains(first)&&InputApi.GetNativeInputIds().SequenceEqual(InputApi.GetNativeInputIds().OrderBy(x=>x,StringComparer.Ordinal)),"SDK route discovery returns a sorted independent copy");
  foreach(bool desktop in new[]{false,true}){
   var(owner,device,system)=ParityRegressionChecks.Setup();ControllerMap source=new JoystickMap{controllerId=device.id,categoryId=1,enabled=true};ControllerMap game=new JoystickMap{controllerId=device.id,categoryId=0,enabled=true};
   if(desktop){owner.controllers.Last=owner.controllers.Keyboard;source=new KeyboardMap{enabled=true};game=new KeyboardMap{enabled=true};}
   ReInput.mapping.Actions.AddRange(new[]{new InputAction{id=9300,name="UI_Submit"},new InputAction{id=9301,name="PrimaryInteraction"}});
   source.Elements.Add(new ActionElementMap{actionId=9300,elementType=ControllerElementType.Button,elementIdentifierId=1,axisRange=AxisRange.Positive,keyCode=KeyCode.R});
   game.Elements.Add(new ActionElementMap{actionId=9301,elementType=ControllerElementType.Button,elementIdentifierId=1,axisRange=AxisRange.Positive,keyCode=KeyCode.R});owner.controllers.maps.All.AddRange(new[]{source,game});
   var uiTarget=new GameObject("claimed HUD");uiTarget.AddComponent<PlayerInventoryHUD>();ParityRegressionChecks.Focus(system,uiTarget);
   if(desktop){Input.Keys.Add(KeyCode.R);Input.DownKeys.Add(KeyCode.R);}else{device.Held.Add(1);device.Down.Add(1);}owner.Buttons["UI_Submit"]=(true,true,false);
   check(InputApi.ReadNative(owner,"UI_Submit",InputArea.InventoryHud).Down,"a native consumer claims a real mapped press before its UI map is removed, desktop="+desktop);
   source.enabled=false;BindingStore.Revision++;ParityRegressionChecks.Focus(system,null);Input.DownKeys.Clear();device.Down.Clear();owner.Buttons["PrimaryInteraction"]=(false,true,false);bool protectedHold=true;
   for(int frame=0;frame<4;frame++){Time.frameCount++;protectedHold&=!InputRouting.FilterButton(owner,"PrimaryInteraction",1,true);}
   Input.Keys.Clear();device.Held.Clear();owner.Buttons["PrimaryInteraction"]=(false,false,true);Time.frameCount++;protectedHold&=!InputRouting.FilterButton(owner,"PrimaryInteraction",2,true);
   check(protectedHold,"physical ownership survives disabling/removing the original UI map through hold and release, desktop="+desktop);
  }
  NativeInputRules.Reset();LifecycleControl.Disabled.Clear();InputApi.Reset();Gamer.Local.Clear();ExternalBindings.All.Clear();Input.Keys.Clear();Input.DownKeys=null;InputRouting.Enabled=false;
 }
}
