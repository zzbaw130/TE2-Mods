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
  check((InputAreas.Parse("self")&InputArea.InteractionPanel)==0&&InputAreas.Parse("interaction.inventory")==InputArea.InteractionPanel,"self and interaction remain independent active regions");
  Integration(check);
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
  player.Buttons["UI_Cancel"]=(true,true,false);
  check(InputApi.ReadNative(player,"UI_Cancel",InputArea.InventoryHud).Down,"the focused UI can read its native button state");
  check(!InputRouting.FilterButton(player,"UI_Cancel",0,true),"the underlying native UI does not also receive a HUD-owned button");
  Target(null);player.Buttons["UI_Cancel"]=(false,false,true);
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
  player.Buttons["negative:UI_Horizontal"]=(true,true,false);Target(slot);
  check(!InputRouting.FilterButton(player,"UI_Horizontal",0,true,true)&&InputRouting.FilterAxis(player,"UI_Horizontal",-.8f)==0,"HUD consumes both negative-button and axis forms of native UI navigation");
  check(InputRouting.FilterAxis(player,"Move_Horizontal",-.8f)==-.8f,"HUD navigation does not freeze character movement");
  player.Buttons.Clear();T17EventSystem.State=T17EventSystem.InputCateogryStates.InGamePaused;Target(null);
  check(InputRouting.FilterAxis(player,"UI_Horizontal",-.8f)==-.8f&&InputRouting.FilterAxis(player,"UIHorizontal",.8f)==.8f,"pause preserves native UI axis names and aliases");
  InputRouting.FilterButton(player,"UI_Horizontal",1,false,true);Target(null);player.Buttons["negative:UI_Horizontal"]=(true,true,false);
  check(InputRouting.FilterButton(player,"UI_Horizontal",0,true,true),"fresh negative-direction UI presses navigate pause normally");
  T17EventSystem.State=T17EventSystem.InputCateogryStates.InGame;player.Buttons.Clear();
  Input.Keys.Clear();InputApi.Reset();ExternalBindings.All.Clear();Gamer.Local.Clear();InputRouting.Enabled=false;
 }
}
