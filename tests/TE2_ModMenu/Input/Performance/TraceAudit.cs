using TE2_ModMenu;
using Rewired;
using UnityEngine;
using System.Globalization;
static class TraceAudit
{
 internal static void Run()
 {
  var first=ParityRegressionChecks.Setup();var second=new Rewired.Player{id=3333};var pad=new Joystick{id=3334,name="pad",hardwareIdentifier="trace",hardwareTypeGuid=Guid.Empty};
  pad.ButtonElementIdentifiers=new List<ControllerElementIdentifier>{new(){id=1},new(){id=2}};pad.AxisElementIdentifiers=new List<ControllerElementIdentifier>{new(){id=37,name="Left Stick X"},new(){id=70,name="Right Stick X"},new(){id=71,name="Right Stick Y"}};
  second.controllers.Joysticks.Add(pad);second.controllers.Last=pad;ReInput.controllers.Joysticks.Add(pad);
  var gamer=new Gamer{m_RewiredPlayer=second,m_eCharacterSelectionStage=Gamer.CharacterSelectionStage.EnabledInGame};Gamer.Local.Add(gamer);var events=new T17EventSystem{AssignedGamer=gamer};T17EventSystemsManager.Instance.Systems[gamer]=events;
  first.Player.controllers.Last=first.Player.controllers.Keyboard;
  var names=new[]{"UI_Submit","UI_Cancel","UI_Close","Cancel","Close","UI_Drop","UI_PutIntoHidden","PrimaryInteraction","HUD_CycleLeft","Pause","UIHorizontal","Move_Horizontal"};
  for(int i=0;i<names.Length;i++)ReInput.mapping.Actions.Add(new InputAction{id=20000+i,name=names[i],type=i>=10?InputActionType.Axis:InputActionType.Button});
  foreach(var p in new[]{first.Player,second}){
   ControllerMap map=p==first.Player?new KeyboardMap{enabled=true}:new JoystickMap{enabled=true,controllerId=pad.id};p.controllers.maps.All.Add(map);
   for(int i=0;i<names.Length;i++)map.Elements.Add(new ActionElementMap{actionId=20000+i,elementType=i>=10?ControllerElementType.Axis:ControllerElementType.Button,elementIdentifierId=i>=10?37:1,axisRange=AxisRange.Full,keyCode=KeyCode.E});
  }
  for(int i=0;i<7;i++)ExternalBindings.All.Add(new ExternalBinding{Id="trace/A"+i,Page="游戏",Contexts=new[]{"游戏"},ActiveIn=i==0?InputArea.World:i==1?InputArea.InventoryHud:InputArea.All,Default=new KeyBinding(KeyCode.E),ControllerDefault="None",Kind=i==4?InputValueKind.Tap:InputValueKind.Button});
  var random=new Random(72431);var hud=new GameObject("HUD");hud.AddComponent<PlayerInventoryHUD>();var tip=new GameObject("tooltip");tip.AddComponent<T17ItemTooltip>();
  string State(InputActionState s)=>$"{s.Down},{s.Held},{s.Up},{s.Value.ToString("R",CultureInfo.InvariantCulture)}";
  bool held=false;float previous=0;
  for(int frame=0;frame<720;frame++){
   bool next=random.Next(5)!=0?held:!held;bool down=next&&!held,up=!next&&held;held=next;
   float axis=new[]{0f,.2f,.4f,.6f,.8f,-.8f}[random.Next(6)];Time.frameCount++;KeyboardRuntime.Focused=frame%89<84;
   Input.Keys.Clear();Input.DownKeys.Clear();if(held)Input.Keys.Add(KeyCode.E);if(down)Input.DownKeys.Add(KeyCode.E);
   pad.Held.Clear();pad.Down.Clear();if(held)pad.Held.Add(1);if(down)pad.Down.Add(1);pad.Previous[37]=previous;pad.Values[37]=axis;pad.Previous[70]=previous;pad.Values[70]=axis;previous=axis;
   if(frame%83==0){ExternalBindings.All[6].Default=new KeyBinding(frame%166==0?KeyCode.R:KeyCode.E);BindingStore.Revision++;}
   if(frame%131==0)NativeInputRules.Set("range",new[]{new NativeInputDeclaration{Id="ui.navigate.leftStick",ActiveIn=frame%262==0?InputArea.Map:NativeInputRules.Ordinary}});
   foreach(var pair in new[]{(p:first.Player,e:first.Events),(p:second,e:events)}){
    var p=pair.p;foreach(string name in names)p.Buttons[name]=(down,held,up);
    T17EventSystem.State=frame%61<45?T17EventSystem.InputCateogryStates.InGame:T17EventSystem.InputCateogryStates.InGamePaused;
    ParityRegressionChecks.Focus(pair.e,frame%37<12?null:frame%37<28?hud:tip);
    foreach(var action in ExternalBindings.All)Console.WriteLine($"{frame}/{p.id}/{action.Id}:"+State(InputApi.Read(p,"trace",action.Id.Substring(6))));
    foreach(string name in names.Take(10)){
     bool[] raw={down,held,up};for(int phase=0;phase<3;phase++)Console.WriteLine($"{frame}/{p.id}/{name}/{phase}:"+InputRouting.FilterButton(p,name,phase,raw[phase]));
    }
    Console.WriteLine($"{frame}/{p.id}/axis:"+InputRouting.FilterAxis(p,"UIHorizontal",axis).ToString("R",CultureInfo.InvariantCulture));
    var stick=InputApi.ReadRightStick(p,InputArea.InventoryHud);Console.WriteLine($"{frame}/{p.id}/stick:"+stick.x.ToString("R",CultureInfo.InvariantCulture));
    if(frame%29==0){Console.WriteLine($"{frame}/{p.id}/consume:"+State(InputApi.ReadNative(p,"UI_Submit",InputArea.InventoryHud)));ParityRegressionChecks.Focus(pair.e,null);Console.WriteLine($"{frame}/{p.id}/after-focus:"+InputRouting.FilterButton(p,"PrimaryInteraction",1,held));}
   }
  }
 }
}
