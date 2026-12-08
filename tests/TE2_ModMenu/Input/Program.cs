using TE2_ModMenu;
using Rewired;
using UnityEngine;
using BepInEx.Configuration;
int passed=0;void Check(bool ok,string name){if(!ok)throw new Exception(name);passed++;}
if(args.Contains("--performance")){InputPerformanceChecks.Run(Check);Console.WriteLine("PASS "+passed+" input performance and invalidation checks");return;}
if(args.Contains("--native-inputs")){NativeInputPolicyChecks.Run(Check);Console.WriteLine("PASS "+passed+" native input policy checks");return;}
if(args.Contains("--storage")){NativeStorageChecks.Run(Check);Console.WriteLine("PASS "+passed+" native binding storage checks");return;}
if(args.Contains("--capture")){CaptureRoutingChecks.Run(Check);Console.WriteLine("PASS "+passed+" binding capture checks");return;}
if(args.Contains("--routing")){RoutingChecks.Run(Check);Console.WriteLine("PASS "+passed+" central routing checks");return;}
Check(BindingGroups.Canonical("Pickup")=="PrimaryInteraction"&&BindingGroups.Canonical("Open")=="PrimaryInteraction","primary interaction aliases merge");
Check(BindingGroups.Canonical("SecondaryInteraction")=="Use","secondary interaction merges use");
Check(BindingGroups.Canonical("TertiaryInteraction")!="Open Ingame Menu","tertiary and profile stay independent");
Check(BindingGroups.Caption("Open Ingame Menu")=="档案"&&BindingGroups.Caption("Hotkey_CraftingMenu")=="制作"&&BindingGroups.Caption("Hotkey_Journal")=="日志","three self-menu hotkeys have explicit names");
Check(BindingPolicy.Include("游戏","UI","Hotkey_CraftingMenu")&&BindingPolicy.Include("游戏","UI","Hotkey_Journal"),"UI-category hotkeys are visible");
foreach(var action in new[]{"Pause","UI_Cancel","Cancel","Close","CloseMap"}){
 Check(!BindingPolicy.Include("游戏","Default",action),"fixed Escape action hidden: "+action);
 Check(BindingGroups.Effective(action,new KeyBinding(KeyCode.Q),"0:0","游戏").Key==KeyCode.Escape,"fixed Escape cannot be removed: "+action);
}
Check(BindingGroups.Effective("Open Ingame Menu",new KeyBinding(KeyCode.Q),"inherit","游戏").Key==KeyCode.X,"inherited profile defaults X");
Check(BindingGroups.Effective("Open Ingame Menu",new KeyBinding(KeyCode.Q),"native","游戏").Key==KeyCode.X,"default preset profile X");
Check(BindingGroups.Effective("Open Ingame Menu",new KeyBinding(KeyCode.Q),"114:0","游戏").Key==KeyCode.R,"explicit profile custom binding preserved");
Check(BindingGroups.Effective("UI_Close",new KeyBinding(KeyCode.Backspace),"inherit","游戏").Key==KeyCode.E,"editable close defaults E");
Check(BindingGroups.Effective("UI_Close",new KeyBinding(KeyCode.Backspace),"113:0","地图").Key==KeyCode.Escape,"map close remains Escape instead of legend Q");
Check(BindingGroups.Effective("UI_Close",new KeyBinding(KeyCode.Escape),"114:0","游戏").Key==KeyCode.Escape,"native Escape close alias is locked");
Check(BindingGroups.Collapsed("Alternate_Key1")&&BindingGroups.Collapsed("Alternate_Key2"),"mini-game poles form two logical rows");
var assigned=new HashSet<string>();foreach(var action in new[]{"PrimaryInteraction","Pickup","Open"})Check(BindingGroups.Assign(action,"114:0",assigned)=="114:0","each grouped native action receives key: "+action);
Check(BindingGroups.Assign("Pickup","114:0",assigned)=="0:0","duplicate alternative clears without unbinding sibling actions");
Check(BindingInputLabels.Axis(ControllerType.Mouse,"Mouse Wheel",2,AxisRange.Full,new KeyBinding(KeyCode.None))=="鼠标滚轮","unknown original input becomes concrete wheel label");
Check(BindingInputLabels.Axis(ControllerType.Mouse,"Mouse Wheel",2,AxisRange.Negative,new KeyBinding(KeyCode.None))=="鼠标滚轮向下","negative wheel label identifies physical direction");
Check(BindingInputLabels.Axis(ControllerType.Mouse,"Mouse X",0,AxisRange.Full,new KeyBinding(KeyCode.None))=="鼠标左右","mouse axis is named");
BindingStore.Initialize(new ConfigFile{ConfigFilePath=Path.Combine(TestPaths.Work("TE2_ModMenu","input"),"missing.cfg")});
ReInput.mapping.Categories.AddRange(new[]{new InputMapCategory{id=0,name="Default"},new InputMapCategory{id=1,name="UI"},new InputMapCategory{id=2,name="InGame"},new InputMapCategory{id=5,name="MiniGames"},new InputMapCategory{id=6,name="MainMap"}});
string[] names={"Open Ingame Menu","Hotkey_CraftingMenu","Hotkey_Journal","UI_Close","UI_Cancel","Pause","PrimaryInteraction","Pickup","Open","Use","SecondaryInteraction","TertiaryInteraction","CycleFilter2","Alternate_Key1","Alternate_Key2"};
for(int i=0;i<names.Length;i++)ReInput.mapping.Actions.Add(new InputAction{id=i+1,name=names[i],type=(i==13||i==14)?InputActionType.Axis:InputActionType.Button});
ActionElementMap Key(int a,KeyCode k,Pole pole=Pole.Positive)=>new(){actionId=a,keyCode=k,elementType=ControllerElementType.Button,axisContribution=pole};
ControllerMap Map(int category,params ActionElementMap[] keys){var map=NativeMapFactory.Create(ControllerType.Keyboard,category,0);map.enabled=true;foreach(var k in keys)map.Elements.Add(k);return map;}
bool Has(Rewired.Player input,int action,KeyCode key)=>input.controllers.maps.All.Any(m=>m.enabled&&m.GetElementMaps().Any(e=>e.actionId==action&&e.keyCode==key));
var input=new Rewired.Player{id=1};Gamer.Local.Add(new Gamer{m_RewiredPlayer=input});
var defaults=Map(0,Key(1,KeyCode.Q),Key(2,KeyCode.C),Key(3,KeyCode.J),Key(6,KeyCode.Escape));
var ui=Map(1,Key(4,KeyCode.Backspace),Key(4,KeyCode.Escape),Key(5,KeyCode.Escape));
var game=Map(2,Key(7,KeyCode.E),Key(8,KeyCode.E),Key(9,KeyCode.E),Key(10,KeyCode.Space),Key(11,KeyCode.Space),Key(12,KeyCode.Q));
var map=Map(6,Key(13,KeyCode.Q));BindingStore.Set(BindingStore.Id("游戏",defaults,1,Pole.Positive,0),"113:0");BindingStore.Set(BindingStore.Id("游戏",game,7,Pole.Positive,0),"114:0");BindingStore.Set(BindingStore.Id("地图",map,13,Pole.Positive,0),"114:0");input.controllers.maps.All.AddRange(new[]{defaults,ui,game,map});T17EventSystem.State=T17EventSystem.InputCateogryStates.InGame;BindingRuntime.Tick();
Check(Has(input,1,KeyCode.Q),"upgrade preserves explicit profile key instead of applying a new preset");
Check(Has(input,7,KeyCode.R),"upgrade preserves explicit interaction key");
Check(Has(input,13,KeyCode.R),"first upgrade preserves existing map remap");
Check(Has(input,2,KeyCode.C)&&Has(input,3,KeyCode.V),"runtime crafting retains C and journal defaults V");
Check(Has(input,4,KeyCode.E)&&Has(input,4,KeyCode.Escape)&&!Has(input,4,KeyCode.Backspace),"runtime close offers E and fixed Escape");
Check(!Has(input,12,KeyCode.Q),"hidden tertiary interaction is unbound");
assigned.Clear();foreach(var a in new[]{7,8,9})BindingStore.Set(BindingStore.Id("游戏",game,a,Pole.Positive,0),BindingGroups.Assign(names[a-1],"114:0",assigned));BindingRuntime.Tick();
Check(Has(input,7,KeyCode.R)&&Has(input,8,KeyCode.R)&&Has(input,9,KeyCode.R),"one grouped edit drives all three gameplay actions");
BindingStore.Set(BindingStore.Id("地图",map,13,Pole.Positive,0),"113:0");BindingRuntime.RestoreAll();game.enabled=false;T17EventSystem.State=T17EventSystem.InputCateogryStates.InGameMainMap;BindingRuntime.Tick();
Check(Has(input,4,KeyCode.Escape)&&!Has(input,4,KeyCode.Q)&&Has(input,13,KeyCode.Q),"map legend Q never conflicts with new workbench close Q");
BindingRuntime.RestoreAll();Gamer.Local.Clear();
var mini=new Rewired.Player{id=2};Gamer.Local.Add(new Gamer{m_RewiredPlayer=mini});var miniDefault=Map(0);var miniKeys=Map(5,Key(14,KeyCode.Q),Key(15,KeyCode.E,Pole.Negative));mini.controllers.maps.All.AddRange(new[]{miniDefault,miniKeys});T17EventSystem.State=T17EventSystem.InputCateogryStates.MiniGames;BindingRuntime.Tick();
Check(Has(mini,14,KeyCode.Q)&&Has(mini,15,KeyCode.E),"mini-game Q/E survive collapsed settings");
Check(mini.controllers.maps.All.Where(m=>m.enabled).SelectMany(m=>m.GetElementMaps()).Any(e=>e.actionId==15&&e.axisContribution==Pole.Negative&&e.keyCode==KeyCode.E),"mini-game right native negative contribution is retained");
BindingRuntime.RestoreAll();Gamer.Local.Clear();
var missing=new Rewired.Player{id=3};Gamer.Local.Add(new Gamer{m_RewiredPlayer=missing});missing.controllers.maps.All.Add(Map(0));T17EventSystem.State=T17EventSystem.InputCateogryStates.InGame;BindingRuntime.Tick();
Check(Has(missing,1,KeyCode.Q)&&Has(missing,2,KeyCode.C)&&Has(missing,3,KeyCode.V),"missing desktop hotkeys use existing saved preference and defaults for missing preferences");

Check(!BindingPolicy.Include("游戏","UI","UI_Submit")&&!BindingPolicy.Include("游戏","UI","UI_PutIntoHidden")&&!BindingPolicy.Include("游戏","InGame","TertiaryInteraction"),"hidden actions are excluded from game rows");
string Id(string device,int slot=0)=>"游戏/3/0/"+device+"/1/Positive/"+slot;
foreach(var pair in new[]{("Open Ingame Menu",KeyCode.X),("Hotkey_CraftingMenu",KeyCode.C),("Hotkey_Journal",KeyCode.V),("StopInteraction",KeyCode.Z),("PrimaryInteraction",KeyCode.E),("Pickup",KeyCode.E),("Open",KeyCode.E),("Use",KeyCode.Space),("SecondaryInteraction",KeyCode.Space)}){
 Check(BindingGroups.Effective(pair.Item1,new KeyBinding(KeyCode.R),"native","游戏",Id("Keyboard")).Key==pair.Item2,"default keyboard primary: "+pair.Item1);
 Check(BindingGroups.Effective(pair.Item1,new KeyBinding(KeyCode.R),"native","游戏",Id("Keyboard",1)).Key==KeyCode.None,"unused duplicate key cleared: "+pair.Item1);
 Check(BindingGroups.Effective(pair.Item1,new KeyBinding(KeyCode.Mouse0),"native","游戏",Id("Mouse")).Key==KeyCode.None,"no duplicate mouse alternative: "+pair.Item1);
}
foreach(var pair in new[]{("Attack",KeyCode.Mouse0),("Block",KeyCode.Mouse1),("CombatTargetting",KeyCode.Mouse2),("UI_PutIntoHidden",KeyCode.Mouse1)}){
 Check(BindingGroups.Effective(pair.Item1,new KeyBinding(KeyCode.H),"native","游戏",Id("Keyboard")).Key==KeyCode.None,"keyboard combat/hide alternative removed: "+pair.Item1);
 Check(BindingGroups.Effective(pair.Item1,new KeyBinding(KeyCode.Mouse0),"native","游戏",Id("Mouse")).Key==pair.Item2,"mouse-only default: "+pair.Item1);
 Check(BindingGroups.Effective(pair.Item1,new KeyBinding(KeyCode.Mouse0),"native","游戏",Id("Mouse",1)).Key==KeyCode.None,"duplicate mouse slot cleared: "+pair.Item1);
}
Check(BindingGroups.Effective("TertiaryInteraction",new KeyBinding(KeyCode.Q),"113:0","游戏",Id("Keyboard")).Key==KeyCode.None,"hidden tertiary stays disabled with legacy saved key");
Check(BindingGroups.Effective("UI_PutIntoHidden",new KeyBinding(KeyCode.H),"104:0","游戏",Id("Keyboard")).Key==KeyCode.None,"legacy H cannot trigger hidden transfer");
Check(BindingGroups.Effective("Attack",new KeyBinding(KeyCode.R),"114:0","游戏",Id("Keyboard")).Key==KeyCode.R,"future visible user remaps remain editable");
Check(BindingGroups.Effective("Tag",new KeyBinding(KeyCode.R),"native","游戏",Id("Keyboard")).Key==KeyCode.R,"unlisted defaults unchanged");

foreach(var action in new[]{"MoveMap_Horizontal","MoveMap_Vertical","ZoomIn","ZoomOut","ToggleKey"})Check(BindingGroups.Effective(action,new KeyBinding(KeyCode.Q),"native","地图","地图/6/0/Keyboard/1/Positive/0").Key==KeyCode.None,"unbound map preset: "+action);
foreach(var pair in new[]{("UpAFloor",KeyCode.W),("DownAFloor",KeyCode.S),("CycleFilter2",KeyCode.A),("CycleFilter1",KeyCode.D),("MoveMap0",KeyCode.Mouse0)}){
 string device=pair.Item2==KeyCode.Mouse0?"Mouse":"Keyboard";Check(BindingGroups.Effective(pair.Item1,new KeyBinding(pair.Item2),"native","地图","地图/6/0/"+device+"/1/Positive/0").Key==pair.Item2,"map preset: "+pair.Item1);
}
Check(BindingGroups.Effective("MoveMap0",new KeyBinding(KeyCode.None),"native","地图","地图/6/0/Keyboard/1/Positive/0").Key==KeyCode.Mouse0,"virtual drag source may bind mouse");
foreach(var page in new[]{"随身","交互"})foreach(var action in new[]{"UI_Horizontal","UI_Vertical","CycleLeft","CycleRight","UI_CycleLeft","UI_CycleRight"})Check(BindingGroups.Effective(action,new KeyBinding(KeyCode.A),"native",page,page+"/1/0/Keyboard/1/Positive/0").Key==KeyCode.None,"page navigation defaults unbound: "+page+action);
Check(BindingGroups.Effective("UI_Close",new KeyBinding(KeyCode.Backspace),"native","随身").Key==KeyCode.E,"shared non-Escape close remains available");
Check(BindingGroups.Effective("CycleFilter2",new KeyBinding(KeyCode.Q),"113:0","地图").Key==KeyCode.Q,"existing explicit map preference preserved");

BindingRuntime.RestoreAll();Gamer.Local.Clear();
ReInput.mapping.Categories.Add(new InputMapCategory{id=7,name="PCPause"});
var menuPlayer=new Rewired.Player{id=4};var menuGamer=new Gamer{m_RewiredPlayer=menuPlayer};Gamer.Local.Add(menuGamer);
var menuDefaults=Map(0);var escapeOnly=Map(1,Key(4,KeyCode.Escape),Key(5,KeyCode.Escape));var inactiveClose=Map(7,Key(4,KeyCode.Backspace),Key(10,KeyCode.Space));inactiveClose.enabled=false;menuPlayer.controllers.maps.All.AddRange(new[]{menuDefaults,escapeOnly,inactiveClose});
BindingStore.Set(BindingCatalog.CloseBindingId,"native");T17EventSystem.State=T17EventSystem.InputCateogryStates.InGameMenu;
var root=new InGameRootMenu{m_CurrentInGameMenuType=InGameRootMenu.InGameMenuTypeToOpen.MainSelf};BindingRuntime.Root(root,menuGamer);
Check(Has(menuPlayer,4,KeyCode.E)&&Has(menuPlayer,4,KeyCode.Escape),"self menu gets editable E alongside fixed Escape even when its original close key is Escape only");
Check(menuPlayer.controllers.maps.All.Any(m=>m.enabled&&m.categoryId==1&&m.GetElementMaps().Any(e=>e.actionId==4&&e.keyCode==KeyCode.E)),"close is assigned to the enabled native UI category");
Check(!Has(menuPlayer,10,KeyCode.Space)&&!Has(menuPlayer,4,KeyCode.Backspace),"inactive gameplay keys and stale Backspace are not enabled");
root.m_CurrentInGameMenuType=InGameRootMenu.InGameMenuTypeToOpen.Desk;BindingRuntime.Root(root,menuGamer);Check(Has(menuPlayer,4,KeyCode.E),"workbench/interaction context has the same E close action");
BindingStore.Set(BindingCatalog.CloseBindingId,"114:0");BindingRuntime.Tick();Check(Has(menuPlayer,4,KeyCode.R)&&!Has(menuPlayer,4,KeyCode.E),"remapping common close replaces E on the active UI map");
BindingStore.Set(BindingCatalog.CloseBindingId,"0:0");BindingRuntime.Tick();Check(!Has(menuPlayer,4,KeyCode.R)&&!Has(menuPlayer,4,KeyCode.E)&&Has(menuPlayer,4,KeyCode.Escape),"unbinding common close leaves fixed Escape intact");
BindingStore.Set(BindingCatalog.CloseBindingId,"native");BindingRuntime.Tick();Check(Has(menuPlayer,4,KeyCode.E),"restoring common close default restores E");

Check(BindingGroups.GameOrder("UI_Close",true)==BindingGroups.GameOrder("Use",true)+1,"close row follows secondary interaction");
Check(!BindingPolicy.Include("游戏","InGame","CombatTarget_Next"),"next combat target row hidden");

BindingRuntime.RestoreAll();ReInput.mapping.Actions.Add(new InputAction{id=16,name="UI_Submit",type=InputActionType.Button});
escapeOnly.Elements.Add(Key(16,KeyCode.E));escapeOnly.Elements.Add(Key(16,KeyCode.Space));
var mouseConfirm=NativeMapFactory.Create(ControllerType.Mouse,1,0);mouseConfirm.enabled=true;mouseConfirm.Elements.Add(new ActionElementMap{actionId=16,elementType=ControllerElementType.Button,elementIndex=0,axisContribution=Pole.Positive});menuPlayer.controllers.maps.All.Add(mouseConfirm);
BindingRuntime.Root(root,menuGamer);
Check(Has(menuPlayer,4,KeyCode.E)&&!Has(menuPlayer,16,KeyCode.E),"closing E takes priority over hidden native confirm on the same key");
Check(Has(menuPlayer,16,KeyCode.Space),"other confirm keys remain enabled");
Check(menuPlayer.controllers.maps.All.Any(m=>m.enabled&&m.controllerType==ControllerType.Mouse&&m.GetElementMaps().Any(e=>e.actionId==16)),"mouse confirm is preserved while closing keyboard conflicts are filtered");
BindingStore.Set(BindingCatalog.CloseBindingId,"114:0");BindingRuntime.Tick();Check(Has(menuPlayer,16,KeyCode.E),"changing close away from E restores native confirm mapping");
Check(!KeyboardFocusPolicy.UiAction("UI_Close","UI_Horizontal","UI_Vertical","UI_Submit","UI_Cancel"),"close never requests keyboard navigation focus");

ControllerChecks.Run(Check);
BindingViewChecks.Run(Check);
UnifiedInputChecks.Run(Check);
ControllerInteractionChecks.Run(Check);
ControllerDefaultsChecks.Run(Check);
InventoryScopesChecks.Run(Check);
Console.WriteLine(passed+" grouped binding, controller and runtime checks passed.");
