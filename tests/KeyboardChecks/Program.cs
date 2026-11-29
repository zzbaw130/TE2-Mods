using System;using System.Linq;using Rewired;using UnityEngine;using TE2_KeyboardTweak;
class Checks {
 static int count;static void Assert(bool ok,string why){count++;if(!ok)throw new Exception(why);}
 static int Main(){try{Run();Console.WriteLine("PASS "+count+" contextual binding and lifecycle checks");return 0;}catch(Exception e){Console.Error.WriteLine(e);return 1;}}
 static KeyboardMap Map(int category,bool enabled,params ActionElementMap[] elements){var map=new KeyboardMap{categoryId=category,enabled=enabled};map.Elements.AddRange(elements);return map;}
 static ActionElementMap Key(int action,KeyCode key,Pole pole=Pole.Positive){return new ActionElementMap{actionId=action,keyCode=key,axisContribution=pole,elementType=ControllerElementType.Button};}
 static bool Has(Rewired.Player input,int category,int action,KeyCode key){return input.controllers.maps.All.Any(m=>m.categoryId==category&&m.enabled&&m.Elements.Any(e=>e.actionId==action&&e.keyCode==key));}
 static void Run(){
  foreach(var a in new[]{"游戏","地图","档案","制作","日志","交互/Desk","主菜单"})foreach(var b in new[]{"游戏","地图","档案","制作","日志","交互/Desk","主菜单"}){Assert(BindingPolicy.Conflicts(a,b,"119:0","119:0")== (BindingPolicy.Normalize(a)==BindingPolicy.Normalize(b)),"Only simultaneous context conflicts");Assert(!BindingPolicy.Conflicts(a,b,"None","None"),"Unbound never conflicts");}
  Assert(BindingPolicy.Contexts.Length==5,"Exactly five gameplay categories");
  Assert(BindingPolicy.Include("地图","UI","ToggleKey")&&BindingPolicy.Include("地图","UI","CycleFilter2"),"Map-specific actions remain visible even when stored in the enabled native UI category");
  foreach(string action in new[]{"UI_Submit","Pause","Move_Horizontal","Alternate_Key3"})Assert(!BindingPolicy.Include("小游戏","MiniGames",action),"Minigame page hides unrelated action: "+action);
  Assert(BindingPolicy.Include("小游戏","MiniGames","Alternate_Key1")&&BindingPolicy.Include("小游戏","MiniGames","Alternate_Key2"),"Minigame page retains only left and right");
  Assert(!BindingCatalog.ShowElement("地图","ZoomIn",true)&&BindingCatalog.ShowElement("地图","ZoomIn",false),"Zoom shows editable button binding rather than native analog input");
  foreach(string action in new[]{"CloseMap","Center","Zoom"})Assert(!BindingPolicy.Include("地图","MainMap",action),"Map list hides unused or duplicate action: "+action);
  foreach(string action in new[]{"MoveMap0","ZoomIn","ZoomOut","CycleFilter1","CycleFilter2"})Assert(BindingPolicy.Include("地图","MainMap",action),"Map list retains real map action: "+action);
  Assert(!BindingPolicy.OfferUnbound("地图","MainMap","ZoomIn")&&!BindingPolicy.OfferUnbound("地图","MainMap","ZoomOut"),"Absent map elements do not create duplicate phantom zoom entries");
  Assert(!BindingPolicy.MapCommon("UI_Submit")&&!BindingPolicy.MapCommon("ItemPrimary"),"Map drag can reuse the item primary mouse button from gameplay");
  Assert(BindingPolicy.MapCommon("UI_Cancel")&&BindingPolicy.MapCommon("OpenMainMap"),"Map exit commands still participate in same-context conflict checks");
  Assert(BindingPolicy.DefaultUnbound("制作","CycleRight"),"Shared self-menu Tab defaults unbound");Assert(BindingPolicy.DefaultUnbound("档案","CycleRight"),"Profile uses the same shared tab binding");
  Assert(!BindingPolicy.Include("地图","Default","UI_Close")&&BindingPolicy.Include("游戏","UI","UI_Close"),"Common close action appears only on game page");
  Assert(!BindingPolicy.Include("随身","InGame","Move_Horizontal")&&BindingPolicy.Scope("随身","InGame","Move_Horizontal")=="游戏","Self-menu movement inherits game settings without duplicate rows");
  Assert(BindingPolicy.Include("小游戏","MiniGames","Alternate_Key1")&&!BindingPolicy.Include("游戏","Default","Alternate_Key1"),"Minigame actions appear only in minigame group");
  foreach(var page in new[]{"档案","制作","日志"})Assert(BindingPolicy.DefaultUnbound(page,"UI_Horizontal"),"Self navigation default is a binding policy");
  BindingStore.Initialize(new BepInEx.Configuration.ConfigFile());
  Assert(BindingStore.Synthetic("地图","MapNpcNames",KeyCode.R).Key==KeyCode.R&&BindingStore.Synthetic("地图","MapPlaceNames",KeyCode.G).Key==KeyCode.G,"Map name actions default to separate R and G shortcuts");
  Assert(BindingStore.SyntheticScope("MapNpcNames")=="地图"&&BindingStore.SyntheticScope("ItemPrimary")=="游戏","Map shortcuts use map scope while old item shortcuts keep their saved game scope");
  BindingStore.Set(BindingStore.SyntheticId("MapNpcNames"),"0:0");Assert(BindingStore.Synthetic("地图","MapNpcNames",KeyCode.R).Key==KeyCode.None,"NPC name shortcut supports explicit unbinding");
  BindingStore.Set(BindingStore.SyntheticId("MapNpcNames"),new KeyBinding(KeyCode.Q).Serialize());Assert(BindingStore.Synthetic("地图","MapNpcNames",KeyCode.R).Key==KeyCode.Q,"NPC name shortcut follows rebind instead of a hardcoded R check");
  Assert(BindingStore.Synthetic("地图","MapPlaceNames",KeyCode.G).Key==KeyCode.G,"NPC and place name bindings are independent");
  Assert(MapBindingOrder.Rank("CycleFilter1")==MapBindingOrder.Rank("CycleFilter2")+1,"Up and down legend switches are consecutive display rows");
  foreach(string action in new[]{"UI_Horizontal","UI_Vertical","UI_Submit","UI_Cancel"})Assert(KeyboardFocusPolicy.UiAction(action,"UI_Horizontal","UI_Vertical","UI_Submit","UI_Cancel"),"Bound menu actions may request keyboard focus");
  foreach(string action in new[]{"Move_Horizontal","Move_Vertical","MapNpcNames","UnusedPhysicalKey"})Assert(!KeyboardFocusPolicy.UiAction(action,"UI_Horizontal","UI_Vertical","UI_Submit","UI_Cancel"),"Non-UI keys do not request menu focus: "+action);
  ReInput.mapping.Categories.AddRange(new[]{new InputMapCategory{id=1,name="UI"},new InputMapCategory{id=2,name="InGame"},new InputMapCategory{id=3,name="MainMap"}});
  ReInput.mapping.Actions.AddRange(new[]{new InputAction{id=1,name="UI_Horizontal",type=InputActionType.Axis},new InputAction{id=2,name="CycleRight"},new InputAction{id=3,name="Move_Horizontal",type=InputActionType.Axis},new InputAction{id=4,name="Use"},new InputAction{id=5,name="MoveMap_Horizontal",type=InputActionType.Axis}});
  var input=new Rewired.Player{id=7};var gamer=new Gamer{m_RewiredPlayer=input};Gamer.Local.Add(gamer);
  var ui=Map(1,true,Key(1,KeyCode.D),Key(1,KeyCode.A,Pole.Negative),Key(2,KeyCode.Tab));var game=Map(2,false,Key(3,KeyCode.D),Key(3,KeyCode.A,Pole.Negative),Key(4,KeyCode.E));var map=Map(3,false,Key(5,KeyCode.D));input.controllers.maps.All.AddRange(new[]{ui,game,map});
  var root=new InGameRootMenu();T17EventSystem.State=T17EventSystem.InputCateogryStates.InGameMenu;BindingRuntime.Root(root,gamer);
  Assert(!Has(input,1,1,KeyCode.D),"Craft navigation removed from copied elements with NEW ids");Assert(!Has(input,1,2,KeyCode.Tab),"Craft Tab removed through map, not polling interception");Assert(Has(input,2,3,KeyCode.D),"Movement-only map active in crafting");Assert(!Has(input,2,4,KeyCode.E),"No world item use activated by menu movement");Assert(ui.Elements.Count==3&&game.Elements.Count==3,"Original maps untouched");
  int adds=input.controllers.maps.Adds;for(int i=0;i<1000;i++)BindingRuntime.Tick();Assert(adds==input.controllers.maps.Adds,"No map rebuild or element allocation each frame");
  for(int i=0;i<1000;i++){BindingRuntime.CategoryChanging(input,T17EventSystem.InputCateogryStates.InGameMenu);foreach(var active in input.controllers.maps.All)active.enabled=false;BindingRuntime.CategoryApplied(input);}
  Assert(adds==input.controllers.maps.Adds,"Repeated native category requests reuse maps instead of rebuilding each frame");Assert(Has(input,2,3,KeyCode.D),"Native category application reenables the self-menu movement overlay");
  string id=BindingStore.Id("制作",ui,1,Pole.Positive,0);BindingStore.Set(id,new KeyBinding(KeyCode.Q).Serialize());BindingRuntime.Tick();Assert(Has(input,1,1,KeyCode.Q),"User can restore navigation on a new key");Assert(!Has(input,1,1,KeyCode.D),"Old direction remains cleared");
  BindingStore.Set(id,new KeyBinding(KeyCode.None).Serialize());BindingRuntime.Tick();Assert(!Has(input,1,1,KeyCode.Q),"Explicit unbind removes action immediately after apply");
  var cross=BindingStore.Id("制作",ui,2,Pole.Positive,0);BindingStore.Set(cross,new KeyBinding(KeyCode.Mouse4).Serialize());BindingRuntime.Tick();var mouse=input.controllers.maps.All.Single(m=>m.controllerType==ControllerType.Mouse);Assert(mouse.Elements.Any(e=>e.actionId==2&&e.elementIdentifierId==14),"Cross-device mapping uses actual mouse identifier, not button index");
  BindingRuntime.Suspend();Assert(input.controllers.maps.All.Contains(ui)&&input.controllers.maps.All.Contains(game),"Native save sees exact original map objects");Assert(!input.controllers.maps.All.Any(m=>m.controllerType==ControllerType.Mouse),"Temporary target-only mouse maps removed");BindingRuntime.Resume();Assert(input.controllers.maps.All.Any(m=>m.controllerType==ControllerType.Mouse),"Overrides restored after save");
  root.Current=new JournalMenu();BindingRuntime.Tick();Assert(Has(input,1,2,KeyCode.Mouse4),"Craft and journal intentionally share tab binding");
  BindingStore.Set(BindingStore.Id("游戏",game,3,Pole.Positive,0),new KeyBinding(KeyCode.W).Serialize());BindingRuntime.Tick();Assert(Has(input,2,3,KeyCode.W)&&!Has(input,2,3,KeyCode.D),"Self-menu movement inherits game-page rebind immediately");
  root.m_CurrentInGameMenuType=InGameRootMenu.InGameMenuTypeToOpen.Desk;BindingRuntime.Tick();Assert(!Has(input,2,3,KeyCode.W),"Interaction group does not activate self-menu walking");
  BindingStore.Set(BindingStore.Id("交互",ui,1,Pole.Positive,0),new KeyBinding(KeyCode.Q).Serialize());BindingRuntime.Tick();Assert(Has(input,1,1,KeyCode.Q),"Shared interaction selection rebind applies");
  root.m_CurrentInGameMenuType=InGameRootMenu.InGameMenuTypeToOpen.Inmate;BindingRuntime.Tick();Assert(Has(input,1,1,KeyCode.Q),"NPC and desk menus share selection binding");
  root.m_CurrentInGameMenuType=InGameRootMenu.InGameMenuTypeToOpen.MainSelf;root.Current=new CharacterMenu();BindingRuntime.Tick();Assert(!Has(input,1,1,KeyCode.Q),"Interaction bindings stay independent from merged self menus");
  BindingRuntime.Restore(input);ui.enabled=game.enabled=map.enabled=true;T17EventSystem.State=T17EventSystem.InputCateogryStates.InGame;BindingRuntime.Refresh(input,true);Assert(Has(input,2,4,KeyCode.E),"Closing menu restores gameplay actions");Assert(Has(input,1,1,KeyCode.D),"Craft navigation default does not affect game");
  BindingRuntime.Restore(input);ui.enabled=map.enabled=true;game.enabled=false;T17EventSystem.State=T17EventSystem.InputCateogryStates.InGameMainMap;BindingStore.Set(BindingStore.Id("地图",map,5,Pole.Positive,0),new KeyBinding(KeyCode.W).Serialize());BindingRuntime.Refresh(input,true);Assert(Has(input,3,5,KeyCode.W),"Map WASD rebind independent of character motion");Assert(!Has(input,2,3,KeyCode.D),"Map does not enable character movement");
  BindingRuntime.RestoreAll();Assert(input.controllers.maps.All.Count==3,"No stale temporary maps after repeated transitions");Assert(ui.Elements.Count==3&&game.Elements.Count==3,"Baseline remains intact through all operations");
  foreach(KeyCode key in Enum.GetValues(typeof(KeyCode))){var binding=new KeyBinding(key,ModifierKeyFlags.LeftControl);var decoded=KeyBinding.Parse(binding.Serialize());Assert(decoded.Key==key&&decoded.Modifiers==binding.Modifiers,"Persistent binding round trip");}
  foreach(string malformed in new[]{"","garbage","1:2:3","999999:0"})Assert(KeyBinding.Parse(malformed).Key==KeyCode.None,"Invalid config cannot invoke arbitrary key");
  string merged=BindingStore.Id("随身",ui,999,Pole.Positive,0),suffix=merged.Substring(merged.IndexOf('/'));BindingStore.Set("制作"+suffix,new KeyBinding(KeyCode.Q).Serialize());Assert(BindingStore.Get(merged,new KeyBinding(KeyCode.D),"随身","UI_Horizontal").Key==KeyCode.Q,"Legacy crafting override migrates into merged self-menu group");
  merged=BindingStore.Id("交互",ui,998,Pole.Positive,0);suffix=merged.Substring(merged.IndexOf('/'));BindingStore.Set("交互/Desk"+suffix,new KeyBinding(KeyCode.E).Serialize());Assert(BindingStore.Get(merged,new KeyBinding(KeyCode.D),"交互","UI_Horizontal").Key==KeyCode.E,"Legacy desk override migrates into shared interaction group");
  Assert(BindingPolicy.Scope("交互","UI","UI_Close")=="游戏"&&BindingPolicy.Scope("地图","UI","UI_Submit")=="游戏","Common menu commands inherit game scope");
  BindingStore.Set("游戏/mouse/ItemPrimary",new KeyBinding(KeyCode.Q).Serialize());foreach(var group in BindingPolicy.Contexts)Assert(BindingStore.Synthetic(group,"ItemPrimary",KeyCode.Mouse0).Key==KeyCode.Q,"Mouse item shortcuts share game-page configuration");
  ReInput.mapping.Actions.Add(new InputAction{id=8,name="MoveMap_Vertical",type=InputActionType.Axis});ReInput.mapping.Actions.Add(new InputAction{id=9,name="ZoomIn"});ReInput.mapping.Actions.Add(new InputAction{id=10,name="ZoomOut"});
  var mapInput=new Rewired.Player{id=8};var sourceMouse=(MouseMap)NativeMapFactory.Create(ControllerType.Mouse,3,0);
  sourceMouse.AxisMaps.Add(new ActionElementMap{actionId=5,elementType=ControllerElementType.Axis});sourceMouse.AxisMaps.Add(new ActionElementMap{actionId=8,elementType=ControllerElementType.Axis});
  var sourceKeyboard=Map(3,true,Key(9,KeyCode.PageUp),Key(10,KeyCode.PageDown));mapInput.controllers.maps.All.AddRange(new ControllerMap[]{sourceMouse,sourceKeyboard});T17EventSystem.State=T17EventSystem.InputCateogryStates.InGameMainMap;
  BindingStore.Set(BindingStore.Id("地图",sourceMouse,5,Pole.Positive,0),"0:0");BindingStore.Set(BindingStore.Id("地图",sourceMouse,8,Pole.Positive,0),"0:0");BindingStore.Set(BindingStore.Id("地图",sourceKeyboard,9,Pole.Positive,0),new KeyBinding(KeyCode.W).Serialize());
  BindingStore.Set(BindingStore.Id("地图",sourceKeyboard,10,Pole.Positive,0),new KeyBinding(KeyCode.S).Serialize());
  Localization.SetCache("old PageUp legend");BindingRuntime.Refresh(mapInput,true);
  Assert(!mapInput.controllers.maps.All.Any(m=>m.enabled&&m.GetElementMaps().Any(e=>e.actionId==5||e.actionId==8)),"Cleared mouse axes cannot keep map panning or force fallback");
  Assert(Has(mapInput,3,9,KeyCode.W)&&!Has(mapInput,3,9,KeyCode.PageUp),"Zoom rebind replaces PageUp with W in the active native maps");
  Assert(Has(mapInput,3,10,KeyCode.S)&&!Has(mapInput,3,10,KeyCode.PageDown),"Zoom-out rebind replaces PageDown with S in the same unified mapping path");
  Assert(Localization.Cache()==null,"Binding changes invalidate the native rendered prompt cache");
  Assert(sourceMouse.AxisMaps.Count==2&&sourceKeyboard.Elements[0].keyCode==KeyCode.PageUp,"Axis unbinding and zoom replacement do not mutate original maps");BindingRuntime.Restore(mapInput);
  ReInput.mapping.Actions.Add(new InputAction{id=11,name="ToggleKey"});ReInput.mapping.Actions.Add(new InputAction{id=12,name="CycleFilter2"});
  var originals=new System.Collections.Generic.List<ControllerMap>{sourceMouse,sourceKeyboard};
  var missing=BindingCatalog.MissingMapButtons(originals).Select(a=>a.id).ToArray();
  Assert(missing.Count(a=>a==11)==1&&missing.Count(a=>a==12)==1&&!missing.Contains(9),"Unmapped legend buttons receive one row, existing keyboard zoom receives no duplicate");
  Assert(BindingCatalog.MapKeyboard(originals)==sourceKeyboard,"Unmapped map buttons have a stable single keyboard source");
  BindingStore.Set(BindingStore.Id("地图",sourceKeyboard,11,Pole.Positive,0),new KeyBinding(KeyCode.Q).Serialize());BindingStore.Set(BindingStore.Id("地图",sourceKeyboard,12,Pole.Positive,0),new KeyBinding(KeyCode.E).Serialize());
  BindingRuntime.Refresh(mapInput,true);
  Assert(Has(mapInput,3,11,KeyCode.Q)&&Has(mapInput,3,12,KeyCode.E),"Previously unmapped legend actions execute through native map bindings");
  BindingStore.Set(BindingStore.Id("地图",sourceKeyboard,11,Pole.Positive,0),"0:0");BindingRuntime.Refresh(mapInput,true);
  Assert(!Has(mapInput,3,11,KeyCode.Q)&&BindingCatalog.MissingMapButtons(originals).Any(a=>a.id==11),"Unbinding a legend action removes input while retaining its editable settings row");
  BindingRuntime.Restore(mapInput);
  originals.Add(Map(1,false,Key(11,KeyCode.Tab)));
  Assert(!BindingCatalog.MissingMapButtons(originals).Any(a=>a.id==11),"Existing UI-category legend mapping is used instead of a synthesized duplicate");
  ReInput.mapping.Categories.Add(new InputMapCategory{id=0,name="Default"});
  var legacy=Map(0,true);originals.Add(legacy);mapInput.controllers.maps.All.Add(legacy);
  BindingStore.Set(BindingStore.Id("地图",sourceKeyboard,12,Pole.Positive,0),"0:0");BindingStore.Set(BindingStore.Id("地图",legacy,12,Pole.Positive,0),new KeyBinding(KeyCode.E).Serialize());
  Assert(BindingCatalog.MapSources(originals,ReInput.mapping.GetAction(12)).Contains(legacy),"Earlier virtual-action bindings remain part of the single visible settings row");
  BindingRuntime.Refresh(mapInput,true);Assert(Has(mapInput,0,12,KeyCode.E),"Legacy legend binding survives consolidation into one editable row");BindingRuntime.Restore(mapInput);
 }
}
