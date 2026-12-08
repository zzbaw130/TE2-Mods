using TE2_ModMenu;
using UnityEngine;
using Rewired;
using BepInEx.Configuration;

internal static class RoutingChecks
{
 internal static void Run(Action<bool,string> check)
 {
  var core=new InputRouteCore();
  InputRouteCore.Candidate C(string id,int priority=0,bool held=true,bool down=true,bool eligible=true)=>new(){Key="button",Action=id,Priority=priority,PhysicalHeld=held,Down=down,Eligible=eligible,Value=held?1:0};
  core.Prepare(1,1,new[]{C("z"),C("a",2)});
  check(core.Allows("button","a")&&!core.Allows("button","z"),"one deterministic gesture owner independent of polling order");
  core.Prepare(2,1,new[]{C("z",99,true,false),C("a",2,true,false)});
  check(core.Allows("button","a"),"a later candidate cannot steal a held gesture");
  core.Prepare(3,2,new[]{C("a",2,true,false),C("z",99,true,false)});
  check(core.Cancelled("button")&&!core.Allows("button","z")&&core.Blocks("button"),"changing area cancels ownership and blocks the underlying action through release");
  core.Prepare(4,2,new[]{C("a",2,false,false),C("z",99,false,false)});
  check(core.Blocks("button"),"the release frame remains consumed");
  core.Prepare(5,2,new[]{C("z",99)});
  check(core.Allows("button","z"),"a new press after release can choose a new owner");
  core.Clear();core.Prepare(6,1,new[]{C("unused",0,true,true,false)});
  check(!core.Blocks("button"),"a custom binding outside its area does not consume the native fallback");
  core.Clear();core.Prepare(7,1,new[]{C("a",0,true,false)});
  check(!core.Allows("button","a"),"entering with a held button requires a fresh press");
  check((InputAreas.Parse("game")&InputArea.InventoryHud)!=0&&(InputAreas.Parse("self")&InputArea.SelfTooltip)!=0,"activeIn accepts page options and includes their child regions");
  check((InputAreas.Parse("self")&InputArea.InteractionPanels)==0&&InputAreas.Parse("interaction.inventory")==InputArea.InteractionPanels,"self and interaction remain independent active regions");
  Integration(check);
  Areas(check);
  ParityRegressionChecks.Routing(check);
 }
 static void Areas(Action<bool,string> check)
 {
  var root=new InGameRootMenu();
  foreach(var item in new (Page Page,string Id)[]{(new CharacterInformation(),"self.profile"),(new CraftingMenu(),"self.crafting"),(new JournalFavoursMenu(),"self.journal"),(new JournalHintsMenu(),"self.journal")}){
   root.Current=item.Page;var area=InputAreas.Panel(root,true);
   check(area==InputAreas.Parse(item.Id),"native self page classified: "+item.Id);
   check(InputAreas.Matches(InputArea.SelfPanel,area)&&InputAreas.Matches(InputArea.InventoryPanel,area),"compiled legacy panel consumers cover "+item.Id);
   check((InputAreas.Parse("self")&area)!=0&&(InputAreas.Parse("interaction")&area)==0,"self collection excludes interactions: "+item.Id);
  }
  foreach(var item in new (Page Page,string Id)[]{(new CharacterInformation(),"profile"),(new GiftingMenu(),"gift"),(new LootingMenu(),"pockets"),(new ShopMenu(),"shop"),(new FavourMenu(),"quest"),(new RobinsonFavourMenu(),"quest")}){
   root.Current=item.Page;root.m_CurrentInGameMenuType=InGameRootMenu.InGameMenuTypeToOpen.Inmate;
   var area=InputAreas.Panel(root,false);
   check(area==InputAreas.Parse("interaction.npc."+item.Id),"native NPC page classified: "+item.Id);
   check((InputAreas.Parse("interaction.npc")&area)!=0&&(InputAreas.Parse("interaction.container")&area)==0,"NPC and container collections are independent: "+item.Id);
   check(InputAreas.Matches(InputArea.InteractionPanel,area),"legacy interaction consumer covers NPC "+item.Id);
  }
  foreach(var item in new (InGameRootMenu.InGameMenuTypeToOpen Type,string Id)[]{(InGameRootMenu.InGameMenuTypeToOpen.Desk,"desk"),(InGameRootMenu.InGameMenuTypeToOpen.Toilet,"toilet"),(InGameRootMenu.InGameMenuTypeToOpen.SwagBag,"bag"),(InGameRootMenu.InGameMenuTypeToOpen.Cutlrey,"cutlery")}){
   root.m_CurrentInGameMenuType=item.Type;root.Current=new CharacterInformation();
   var area=InputAreas.Panel(root,false);
   check(area==InputAreas.Parse("interaction.container."+item.Id),"container root wins over shared child page: "+item.Id);
   check((InputAreas.Parse("interaction.npc")&area)==0&&InputAreas.Matches(InputArea.InventoryPanel,area),"container remains independent and legacy-compatible: "+item.Id);
  }
  foreach(var alias in new (string Old,string New)[]{("world","game.world"),("inventoryHud","game.hud"),("game.inventoryHud","game.hud"),("self.inventory","self.panel"),("interaction.inventory","interaction.panel"),("game.itemTooltip","game.tooltip"),("self.itemTooltip","self.tooltip"),("interaction.itemTooltip","interaction.tooltip"),("inventoryPanel","panel"),("itemTooltip","tooltip")})
   check(InputAreas.Parse(alias.Old)==InputAreas.Parse(alias.New),"old selector preserves its range: "+alias.Old);
  check((InputAreas.Parse("*")&InputArea.BindingCapture)==0&&InputAreas.Matches((InputArea)2047,InputArea.NpcShop),"old and new all flags cover refinements and exclude recording");
  var crafting=new ExternalBinding{ActiveIn=InputAreas.Parse("self.crafting")};var profile=new ExternalBinding{ActiveIn=InputAreas.Parse("self.profile")};
  check(!InputAreas.Overlap(crafting,profile)&&InputAreas.Specificity(InputAreas.Declared(crafting))>InputAreas.Specificity(InputAreas.Parse("self")),"sibling pages do not conflict and a specific page outranks its group");
  check((InputAreas.Parse("self.crafting")&InputAreas.Parse("self.tooltip"))==0,"a focused tooltip is independent of the underlying page");
  check(InputAreas.Panel(null,true)==InputArea.SelfPanel&&InputAreas.Panel(null,false)==InputArea.InteractionPanel,"unknown pages retain group fallback without guessing a subpage");
  BindingRuntime.RestoreAll();Gamer.Local.Clear();ExternalBindings.All.Clear();InputApi.Reset();BindingCaptureLock.Reset();
  BindingStore.Initialize(new ConfigFile());Input.DownKeys=new();InputRouting.Enabled=true;
  var player=new Rewired.Player{id=991};var gamer=new Gamer{m_RewiredPlayer=player,m_eCharacterSelectionStage=Gamer.CharacterSelectionStage.EnabledInGame};Gamer.Local.Add(gamer);
  var events=new T17EventSystem();T17EventSystemsManager.Instance.Systems[gamer]=events;
  var action=new ExternalBinding{Id="fixture/Area",Page="游戏",Contexts=new[]{"游戏"},ActiveIn=InputArea.SelfCrafting,Default=new KeyBinding(KeyCode.Q)};ExternalBindings.All.Add(action);
  root.m_CurrentInGameMenuType=InGameRootMenu.InGameMenuTypeToOpen.MainSelf;root.Current=new CraftingMenu();
  T17EventSystem.State=T17EventSystem.InputCateogryStates.InGameMenu;GlobalStart.Instance.Mode=GlobalStart.GLOBALSTART_MODE.IN_LEVEL;BindingRuntime.Root(root,gamer);Input.Keys.Clear();Time.frameCount++;
  check(InputApi.CurrentArea(player)==InputArea.SelfCrafting&&InputApi.IsArea(player,InputArea.SelfPanel),"public area query returns the native leaf and accepts the old parent flag");
  var otherPlayer=new Rewired.Player{id=992};var otherGamer=new Gamer{m_RewiredPlayer=otherPlayer,m_eCharacterSelectionStage=Gamer.CharacterSelectionStage.EnabledInGame};Gamer.Local.Add(otherGamer);
  BindingRuntime.Root(new InGameRootMenu{Current=new CharacterInformation(),m_CurrentInGameMenuType=InGameRootMenu.InGameMenuTypeToOpen.MainSelf},otherGamer);
  check(InputApi.CurrentArea(player)==InputArea.SelfCrafting&&InputApi.CurrentArea(otherPlayer)==InputArea.SelfProfile,"split-screen players classify their own native root and tab independently");
  InputApi.Read(player,"fixture","Area");Input.Keys.Add(KeyCode.Q);Input.DownKeys.Add(KeyCode.Q);Time.frameCount++;
  check(InputApi.Read(player,"fixture","Area").Down,"specific crafting action receives a fresh input");
  player.Buttons["UI_Cancel"]=(true,true,false);player.Buttons["PrimaryInteraction"]=(true,true,false);
  check(InputApi.ReadNative(player,"UI_Cancel",InputArea.InventoryPanel).Down&&!InputRouting.FilterButton(player,"PrimaryInteraction",0,true),"legacy native panel reader works on a refined page while world input stays blocked");
  player.Buttons.Clear();
  root.Current=new CharacterInformation();Input.DownKeys.Clear();Time.frameCount++;
  check(InputApi.CurrentArea(player)==InputArea.SelfProfile&&!InputApi.Read(player,"fixture","Area").Held,"switching native tabs cancels the previous page gesture");
  root.Current=new CraftingMenu();Time.frameCount++;
  check(!InputApi.Read(player,"fixture","Area").Held,"switching back with a held key requires release");
  Input.Keys.Clear();Input.DownKeys.Clear();Time.frameCount++;InputApi.Read(player,"fixture","Area");
  var submit=ReInput.mapping.GetAction("UI_Submit");
  if(submit==null){submit=new InputAction{id=3101,name="UI_Submit"};ReInput.mapping.Actions.Add(submit);}
  var menuMap=NativeMapFactory.Create(ControllerType.Keyboard,0,0);menuMap.enabled=true;menuMap.Elements.Add(new ActionElementMap{actionId=submit.id,elementType=ControllerElementType.Button,keyCode=KeyCode.Q});player.controllers.maps.All.Add(menuMap);
  foreach(var item in new (T17EventSystem.InputCateogryStates State,InputArea Area)[]{(T17EventSystem.InputCateogryStates.MainFrontend,InputArea.Frontend),(T17EventSystem.InputCateogryStates.Dialogbox,InputArea.Dialog)}){
   action.ActiveIn=item.Area;T17EventSystem.State=item.State;GlobalStart.Instance.Mode=GlobalStart.GLOBALSTART_MODE.FRONTEND;gamer.m_eCharacterSelectionStage=Gamer.CharacterSelectionStage.Disabled;Time.frameCount++;InputApi.Read(player,"fixture","Area");
   check(InputApi.CurrentArea(player)==item.Area&&InputApi.IsArea(player,InputArea.Menu),"frontend and dialog classified separately with legacy menu coverage");
   Input.Keys.Add(KeyCode.Q);Input.DownKeys.Add(KeyCode.Q);Time.frameCount++;
   check(InputApi.Read(player,"fixture","Area").Down,"explicit menu area works outside an active level: "+item.Area);
   player.Buttons["UI_Submit"]=(true,true,false);
   check(!InputRouting.FilterButton(player,"UI_Submit",0,true)&&InputRouting.FilterAxis(player,"UI_Submit",1)==0,"menu custom input consumes the native button and axis on the same physical key: "+item.Area);
   player.Buttons.Clear();
   Input.Keys.Clear();Input.DownKeys.Clear();Time.frameCount++;InputApi.Read(player,"fixture","Area");
  }
  T17EventSystem.State=T17EventSystem.InputCateogryStates.MainFrontend;Time.frameCount++;
  player.Buttons["LobbyStart"]=(true,true,false);
  check(InputRouting.FilterButton(player,"LobbyStart",0,true)&&InputRouting.FilterAxis(player,"LobbyStart",.8f)==.8f,"frontend keeps its non-UI native actions when no matching custom key is pressed");
  T17EventSystem.State=T17EventSystem.InputCateogryStates.Disabled;Time.frameCount++;
  check(InputApi.CurrentArea(player)==InputArea.None,"unknown native states are not misidentified as the frontend");
  player.Buttons.Clear();
  BindingRuntime.RestoreAll();Gamer.Local.Clear();ExternalBindings.All.Clear();InputApi.Reset();Input.DownKeys=null;InputRouting.Enabled=false;GlobalStart.Instance.Mode=GlobalStart.GLOBALSTART_MODE.IN_LEVEL;T17EventSystem.State=T17EventSystem.InputCateogryStates.InGame;
 }
 static void Integration(Action<bool,string> check)
 {
  BindingRuntime.RestoreAll();Gamer.Local.Clear();ExternalBindings.All.Clear();InputApi.Reset();Input.Keys.Clear();BindingCaptureLock.Reset();
  ControllerBindingStore.Initialize(new ConfigFile());KeyboardRuntime.Focused=true;InputRouting.Enabled=true;ReInput.isReady=true;
  GlobalStart.Instance.Mode=GlobalStart.GLOBALSTART_MODE.IN_LEVEL;T17EventSystem.State=T17EventSystem.InputCateogryStates.InGame;
  var player=new Rewired.Player{id=912};var gamer=new Gamer{m_RewiredPlayer=player,m_eCharacterSelectionStage=Gamer.CharacterSelectionStage.EnabledInGame};Gamer.Local.Add(gamer);
  var events=new T17EventSystem();T17EventSystemsManager.Instance.Systems[gamer]=events;
  var hud=new GameObject("HUD");hud.AddComponent<PlayerInventoryHUD>();var slot=new GameObject("slot");slot.transform.SetParent(hud.transform,false);
  player.controllers.Keyboard=new Keyboard();
  void Target(GameObject target){events.Hits.Clear();if(target!=null)events.Hits.Add(new UnityEngine.EventSystems.RaycastResult{gameObject=target});events.currentSelectedGameObject=target;Time.frameCount++;}
  var inspect=new ExternalBinding{Id="fixture/Inspect",Name="inspect",Page="游戏",Contexts=new[]{"游戏"},ActiveIn=InputArea.InventoryHud|InputArea.ItemTooltip,Default=new KeyBinding(KeyCode.Q)};
  var global=new ExternalBinding{Id="fixture/Global",Name="global",Page="游戏",Contexts=new[]{"游戏"},ActiveIn=InputArea.All,Default=new KeyBinding(KeyCode.Q)};
  ExternalBindings.All.AddRange(new[]{global,inspect});
  Target(slot);Input.Keys.Add(KeyCode.Q);
  check(!InputApi.Read(player,"fixture","Global").Down&&InputApi.Read(player,"fixture","Inspect").Down,"the narrower activeIn wins even when the broad action is polled first");
  check(InputApi.Read(player,"fixture","Inspect").Down,"same-frame reads are stable for the one owning action");
  player.Buttons["Pause"]=(true,true,false);
  check(InputRouting.FilterButton(player,"Pause",0,true),"mouse hovering HUD retains keyboard menu shortcuts");player.Buttons.Clear();
  var tip=new GameObject("tip");tip.AddComponent<T17ItemTooltip>();var card=new GameObject("card");card.transform.SetParent(tip.transform,false);Target(card);
  check(InputApi.CurrentArea(player)==InputArea.GameTooltip&&!InputApi.Read(player,"fixture","Inspect").Held,"standard UI focus identifies tooltip and suppresses held entry in the new region");
  Input.Keys.Clear();Target(card);InputApi.Read(player,"fixture","Inspect");Target(card);Input.Keys.Add(KeyCode.Q);
  check(InputApi.Read(player,"fixture","Inspect").Down,"the tooltip accepts a fresh press without a QoL availability callback");
  Input.Keys.Clear();Target(slot);InputApi.Read(player,"fixture","Inspect");
  var cancelAction=ReInput.mapping.GetAction("UI_Cancel");if(cancelAction==null){cancelAction=new InputAction{id=90101,name="UI_Cancel"};ReInput.mapping.Actions.Add(cancelAction);}
  var cancelMap=NativeMapFactory.Create(ControllerType.Keyboard,0,0);cancelMap.enabled=true;cancelMap.Elements.Add(new ActionElementMap{actionId=cancelAction.id,elementType=ControllerElementType.Button,keyCode=KeyCode.E});player.controllers.maps.All.Add(cancelMap);
  Input.Keys.Add(KeyCode.E);player.Buttons["UI_Cancel"]=(true,true,false);
  check(InputApi.ReadNative(player,"UI_Cancel",InputArea.InventoryHud).Down,"the focused UI can read its native button state");
  check(!InputRouting.FilterButton(player,"UI_Cancel",0,true),"the underlying native UI does not also receive a HUD-owned button");
  Input.Keys.Remove(KeyCode.E);Target(null);player.Buttons["UI_Cancel"]=(false,false,true);
  check(!InputRouting.FilterButton(player,"UI_Cancel",2,true),"leaving the focused UI does not leak its return-key release");
  player.Buttons.Clear();Target(null);InputApi.ReadNative(player,"UI_Cancel",InputArea.None);
  var other=new Rewired.Player{id=913};var otherGamer=new Gamer{m_RewiredPlayer=other,m_eCharacterSelectionStage=Gamer.CharacterSelectionStage.EnabledInGame};Gamer.Local.Add(otherGamer);other.controllers.Keyboard=new Keyboard();T17EventSystemsManager.Instance.Systems[otherGamer]=new T17EventSystem();
  Input.Keys.Add(KeyCode.Q);Target(slot);
  check(InputApi.Read(player,"fixture","Inspect").Down&&!InputApi.Read(other,"fixture","Inspect").Down,"split-screen players resolve areas independently");
  // Cancel the owning action by moving area while released: no synthetic Up.
  Input.Keys.Clear();Target(slot);InputApi.Read(player,"fixture","Inspect");
  Target(slot);Input.Keys.Add(KeyCode.Q);InputApi.Read(player,"fixture","Inspect");
  Input.Keys.Clear();Target(null);
  check(!InputApi.Read(player,"fixture","Inspect").Up,"area cancellation emits no business release event");
  check(InputApi.ButtonDown(player,"HUD_CycleLeft",InputArea.InventoryHud)==false,"HUD activation reads no manufactured native edge");
  player.Buttons["HUD_CycleLeft"]=(true,true,false);Target(null);
  check(InputApi.ButtonDown(player,"HUD_CycleLeft",InputArea.InventoryHud),"an explicitly bound native cycle key can enter the HUD from the world");
  player.Buttons.Clear();
  // Old mouse input must stay owned while a new mapping is saved mid-press.
  inspect.Default=new KeyBinding(KeyCode.Mouse0);BindingStore.Revision++;Input.Keys.Clear();Target(slot);InputApi.Read(player,"fixture","Inspect");
  Input.Keys.Add(KeyCode.Mouse0);Target(slot);check(InputApi.Read(player,"fixture","Inspect").Down,"mouse gesture acquires the declared action");
  var button=slot.AddComponent<T17Button>();var click=new UnityEngine.EventSystems.PointerEventData(events){button=UnityEngine.EventSystems.PointerEventData.InputButton.Left};
  inspect.Default=new KeyBinding(KeyCode.E);BindingStore.Revision++;Target(slot);
  check(!InputRouting.PointerAllowed(button,click),"remapping while held still consumes the old mouse key");
  Target(slot);check(!InputRouting.PointerAllowed(button,click),"removed mappings keep tracking their held physical key across frames");
  Input.Keys.Clear();Target(slot);check(!InputRouting.PointerAllowed(button,click),"the old mouse key release cannot leak a native click");
  Target(slot);check(InputRouting.PointerAllowed(button,click),"a neutral old mapping releases pointer ownership");
  // Actual adapter path for gamepad bindings, native overlap and tap/hold input.
  var pad=new Joystick{id=914,name="routing pad",hardwareIdentifier="routing pad",hardwareTypeGuid=Guid.NewGuid(),ButtonElementIdentifiers=new List<ControllerElementIdentifier>{new(){id=3}}};
  player.controllers.Joysticks.Add(pad);player.controllers.Last=pad;
  ControllerBindingStore.Set(InputApi.ControllerId(player,pad,inspect),new ControllerBinding{Type=ControllerElementType.Button,Element=3,Range=AxisRange.Positive}.Serialize());
  var drop=ReInput.mapping.GetAction("UI_Drop");if(drop==null){drop=new InputAction{id=90100,name="UI_Drop"};ReInput.mapping.Actions.Add(drop);}
  var map=new JoystickMap{controllerId=pad.id,enabled=true};map.Elements.Add(new ActionElementMap{actionId=drop.id,elementType=ControllerElementType.Button,elementIdentifierId=3,axisRange=AxisRange.Positive});player.controllers.maps.All.Add(map);
  Target(slot);InputApi.Read(player,"fixture","Inspect");pad.Held.Add(3);pad.Down.Add(3);player.Buttons["UI_Drop"]=(true,true,false);Target(slot);
  check(InputApi.Read(player,"fixture","Inspect").Down&&!InputApi.ReadNative(player,"UI_Drop",InputArea.InventoryHud).Down,"a routed controller action consumes the native action on its physical button");
  pad.Held.Clear();pad.Down.Clear();player.Buttons.Clear();Target(slot);InputApi.Read(player,"fixture","Inspect");InputApi.ReadNative(player,"UI_Drop",InputArea.InventoryHud);
  inspect.Kind=InputValueKind.Tap;pad.Held.Add(3);pad.Down.Add(3);player.Buttons["UI_Drop"]=(true,true,false);Target(slot);
  check(InputApi.Read(player,"fixture","Inspect").Down&&InputApi.ReadNative(player,"UI_Drop",InputArea.InventoryHud).Down&&!InputRouting.FilterButton(player,"UI_Drop",0,true),"tap/hold business can read the companion drop while ordinary native readers remain consumed");
  BindingCaptureLock.Begin(pad);check(!InputApi.Read(player,"fixture","Inspect").Held&&!InputApi.ReadNative(player,"UI_Drop",InputArea.InventoryHud).Held,"opening capture invalidates custom and explicit native reads in the same frame");BindingCaptureLock.Reset();
  pad.Held.Clear();pad.Down.Clear();player.Buttons.Clear();Target(slot);InputApi.Read(player,"fixture","Inspect");
  // Simulate an absent native consumer while a popup hides its interface.
  pad.Held.Add(3);pad.Down.Add(3);player.Buttons["UI_Drop"]=(true,true,false);Target(null);InputApi.Read(player,"fixture","Inspect");
  Target(slot);
  check(InputApi.ReadNative(player,"UI_Drop",InputArea.InventoryHud).Down,"a fresh physical press works when a native consumer resumes after missing the old neutral frame");
  pad.Held.Clear();pad.Down.Clear();player.Buttons.Clear();Target(slot);
  var horizontal=ReInput.mapping.GetAction("UI_Horizontal");if(horizontal==null){horizontal=new InputAction{id=90102,name="UI_Horizontal"};ReInput.mapping.Actions.Add(horizontal);}
  pad.AxisElementIdentifiers.Add(new ControllerElementIdentifier{id=10,name="D-Pad X"});map.Elements.Add(new ActionElementMap{actionId=horizontal.id,elementType=ControllerElementType.Axis,elementIdentifierId=10,axisRange=AxisRange.Full});
  pad.Values[10]=-.8f;pad.Previous[10]=0;player.Buttons["negative:UI_Horizontal"]=(true,true,false);Target(slot);
  check(InputRouting.ReadNative(player,"UI_Horizontal",InputArea.InventoryHud,true).Down,"a focused native navigation reader takes ownership before dispatch");
  check(!InputRouting.FilterButton(player,"UI_Horizontal",0,true,true)&&InputRouting.FilterAxis(player,"UI_Horizontal",-.8f)==0,"HUD consumes both negative-button and axis forms of native UI navigation");
  check(InputRouting.FilterAxis(player,"Move_Horizontal",-.8f)==-.8f,"HUD navigation does not freeze character movement");
  pad.Values[10]=0;pad.Previous[10]=0;player.Buttons.Clear();Target(null);InputApi.Read(player,"fixture","Inspect");T17EventSystem.State=T17EventSystem.InputCateogryStates.InGamePaused;Target(null);
  pad.Values[10]=-.8f;pad.Previous[10]=0;
  check(InputRouting.FilterAxis(player,"UI_Horizontal",-.8f)==-.8f&&InputRouting.FilterAxis(player,"UIHorizontal",.8f)==.8f,"pause preserves native UI axis names and aliases");
  pad.Values[10]=0;pad.Previous[10]=-.8f;Target(null);InputRouting.FilterAxis(player,"UI_Horizontal",0);pad.Values[10]=-.8f;pad.Previous[10]=0;Target(null);player.Buttons["negative:UI_Horizontal"]=(true,true,false);
  check(InputRouting.FilterButton(player,"UI_Horizontal",0,true,true),"fresh negative-direction UI presses navigate pause normally");
  T17EventSystem.State=T17EventSystem.InputCateogryStates.InGame;player.Buttons.Clear();
  Input.Keys.Clear();InputApi.Reset();ExternalBindings.All.Clear();Gamer.Local.Clear();InputRouting.Enabled=false;
 }
}
