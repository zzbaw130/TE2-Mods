using TE2_ModMenu;
using Rewired;
using UnityEngine;

internal static class InventoryScopesChecks
{
    internal static void Run(Action<bool,string> check)
    {
        BindingRuntime.RestoreAll();Gamer.Local.Clear();ExternalBindings.All.Clear();InputApi.Reset();ReInput.controllers.Joysticks.Clear();
        ReInput.mapping.Actions.Clear();ReInput.mapping.Categories.Clear();ReInput.mapping.Factories.Clear();
        ReInput.mapping.Categories.Add(new InputMapCategory{id=1,name="UI"});
        foreach(var pair in new[]{(501,"UI_Save"),(502,"PrimaryInteraction"),(503,"UI_Drop"),(504,"HUD_CycleLeft"),(505,"HUD_CycleRight"),(507,"TertiaryInteraction")})ReInput.mapping.Actions.Add(new InputAction{id=pair.Item1,name=pair.Item2});
        var player=new Rewired.Player{id=1990};var pad=new Joystick{id=1991,hardwareIdentifier="fixture",hardwareTypeGuid=Guid.NewGuid()};
        pad.ButtonElementIdentifiers.Add(new ControllerElementIdentifier{id=9,name="X"});
        pad.AxisElementIdentifiers.Add(new ControllerElementIdentifier{id=41,name="Right Stick X"});pad.AxisElementIdentifiers.Add(new ControllerElementIdentifier{id=49,name="Right Stick Y"});
        ReInput.controllers.Joysticks.Add(pad);player.controllers.Joysticks.Add(pad);player.controllers.Last=pad;
        var map=new JoystickMap{controllerId=pad.id,categoryId=1};
        ActionElementMap Button(int action)=>new ActionElementMap{actionId=action,elementIdentifierId=9,elementType=ControllerElementType.Button,axisRange=AxisRange.Positive,axisContribution=Pole.Positive};
        map.Elements.Add(Button(501));player.controllers.maps.All.Add(map);
        var consume=new ExternalBinding{Default=new KeyBinding(KeyCode.None),Id="fixture/Consume",Name="consume",Page="游戏",Contexts=new[]{"游戏"},Scopes=InputUseScope.InventoryHud};ExternalBindings.All.Add(consume);
        var chosen=new ControllerBinding{Type=ControllerElementType.Button,Element=9,Range=AxisRange.Positive};
        check(InputConflicts.Controller(player,pad,consume,chosen,_=>"inherit")==null,"hidden UI_Save in the shared UI map cannot block a HUD action on X");
        map.Elements.Add(Button(502));
        check(InputConflicts.Controller(player,pad,consume,chosen,_=>"inherit")==null,"world interaction and HUD consumption may share a physical button");
        foreach(var pair in new[]{(507,"CombatTargetting"),(508,"Tag"),(509,"ShowNamePlates")}){ReInput.mapping.Actions.Add(new InputAction{id=pair.Item1,name=pair.Item2});map.Elements.Add(Button(pair.Item1));}
        check(InputConflicts.Controller(player,pad,consume,chosen,_=>"inherit")==null,"a stick press used by combat lock or world tagging is separate from focused-item input");
        check(!ActionScopes.CanConflict("交互",consume.Id,"CombatTargetting")&&!ActionScopes.CanConflict("游戏",consume.Id,"CombatTargetting"),"native lock-on is excluded by both page and focused-item scene checks");
        map.Elements.Add(Button(503));
        check(InputConflicts.Controller(player,pad,consume,chosen,_=>"inherit")!=null,"a simultaneous HUD drop action still reports a real overlap");
        consume.SharedInputWith=new[]{"UI_Drop"};
        check(InputConflicts.Controller(player,pad,consume,chosen,_=>"inherit")==null,"explicit shared gesture declarations remain respected");
        var track=new ExternalBinding{Default=new KeyBinding(KeyCode.None),Id="fixture/Track",Name="track",Page="游戏",Contexts=new[]{"游戏","交互"},Scopes=InputUseScope.InventoryHud|InputUseScope.InventoryPanel};ExternalBindings.All.Add(track);
        check(InputConflicts.Controller(player,pad,consume,chosen,id=>id==InputApi.ControllerId(player,pad,track)?chosen.Serialize():"inherit")=="track","tracking and consumption on the same selected HUD item remain a real conflict");
        track.Scopes=InputUseScope.InventoryPanel;
        check(InputConflicts.Controller(player,pad,consume,chosen,id=>id==InputApi.ControllerId(player,pad,track)?chosen.Serialize():"inherit")==null,"mutually exclusive HUD and storage-panel actions can share X");
        check(!ActionScopes.CanConflict("游戏",consume.Id,"UI_Save")&&!ActionScopes.CanConflict("游戏","UI_Save",consume.Id),"native/custom conflict order uses the same scene rules in both editors");
        check(!ActionScopes.CanConflict("交互",track.Id,"PrimaryInteraction")&&ActionScopes.CanConflict("交互",track.Id,"UI_Submit"),"tracking in a storage panel ignores world interaction but still conflicts with that panel's confirmation");
        check(ActionScopes.Overlap(InputUseScope.Any,InputUseScope.InventoryHud)&&!ActionScopes.Overlap(InputUseScope.World,InputUseScope.InventoryHud),"legacy declarations stay broad while declared disjoint scopes do not overlap");
        check(!BindingPolicy.Include("游戏","UI","HUD_CycleLeft")&&ControllerBindingPolicy.Include("游戏","UI","HUD_CycleLeft"),"cycle controls are offered only in controller settings");
        check(!ControllerDefaults.MapDefault(player,pad,"游戏","HUD_CycleLeft",0).Bound&&!ControllerDefaults.MapDefault(player,pad,"游戏","HUD_CycleRight",1).Bound,"all inherited controller cycle slots default to unbound");
        var tertiary=Button(507);
        check(!ControllerDefaults.Effective(player,pad,"游戏","inherit",tertiary,null,0).Bound&&!ControllerDefaults.Effective(player,pad,"游戏","native",tertiary,null,1).Bound,"hidden inherited tertiary interaction cannot retain the crafting face button");
        check(ControllerDefaults.Effective(player,pad,"游戏",chosen.Serialize(),tertiary,null,0).Element==9,"explicit tertiary remaps remain user-owned");
        var cycle=Button(504);check(!ControllerDefaults.Effective(player,pad,"游戏","inherit",cycle,null,0).Bound&&ControllerDefaults.Effective(player,pad,"游戏",chosen.Serialize(),cycle,null,0).Element==9,"cycle default changes preserve explicit user bindings");
        var gamer=new Gamer{m_RewiredPlayer=player,m_eCharacterSelectionStage=Gamer.CharacterSelectionStage.EnabledInGame};Gamer.Local.Add(gamer);GlobalStart.Instance.Mode=GlobalStart.GLOBALSTART_MODE.IN_LEVEL;T17EventSystem.State=T17EventSystem.InputCateogryStates.InGame;KeyboardRuntime.Focused=true;
        pad.Values[41]=.75f;pad.Values[49]=-.8f;var stick=InputApi.ReadRightStick(player);
        check(Math.Abs(stick.x-.75f)<.001f&&Math.Abs(stick.y+.8f)<.001f,"right-stick navigation reads the calibrated device axes by semantic identifiers");
        var vertical=new InputAction{id=506,name="Move_Vertical",type=InputActionType.Axis};ReInput.mapping.Actions.Add(vertical);
        var movement=new JoystickMap{controllerId=pad.id,categoryId=0};movement.Elements.Add(new ActionElementMap{actionId=506,elementIdentifierId=3,elementType=ControllerElementType.Axis,axisRange=AxisRange.Full,invert=true});
        player.controllers.maps.All.Add(movement);ReInput.mapping.Factories[pad.id+"/0/0"]=movement;GamepadStick.Reset();
        check(Math.Abs(InputApi.ReadRightStick(player).y-.8f)<.001f,"right-stick up follows the device factory's vertical convention after calibration");
        ReInput.controllers.Joysticks.Remove(pad);check(InputApi.ReadRightStick(player).x==0,"a stale assigned pad reference cannot produce navigation after disconnect");ReInput.controllers.Joysticks.Add(pad);
        player.controllers.Last=player.controllers.Mouse;check(InputApi.ReadRightStick(player).x==0,"an inactive gamepad cannot navigate another input device's UI");player.controllers.Last=pad;
        T17EventSystem.State=T17EventSystem.InputCateogryStates.InGame;
        var events=new T17EventSystem{AssignedGamer=gamer};events.m_RewiredInputModule=new T17RewiredStandaloneInputModule{Events=events};T17EventSystemsManager.Instance.Systems[gamer]=events;
        check(!InputApi.Available(player,consume),"a HUD-scoped action is unavailable without a HUD target");
        var hud=new GameObject("HUD");hud.AddComponent<PlayerInventoryHUD>();var slot=new GameObject("slot");slot.transform.SetParent(hud.transform,false);events.SetSelectedGameObject(slot);
        check(InputApi.Available(player,consume),"the owning controller's HUD selection activates its declared action scope");
        consume.ControllerOnly=true;player.controllers.Last=player.controllers.Mouse;check(!InputApi.Available(player,consume),"controller-only actions cannot become available from keyboard or mouse focus");player.controllers.Last=pad;check(InputApi.Available(player,consume),"the same controller-only declaration remains available to its owning pad");consume.ControllerOnly=false;
        pad.ButtonElementIdentifiers.Add(new ControllerElementIdentifier{id=43,name="Y"});check(ControllerDefaults.Resolve(player,pad,"FaceNorth").Element==43,"Xbox tooltip entry uses the labeled Y element instead of a fixed index");
        var ps=new Joystick{id=700,hardwareIdentifier="Wireless Controller"};ps.ButtonElementIdentifiers.Add(new ControllerElementIdentifier{id=77,name="Triangle"});
        var sw=new Joystick{id=701,hardwareIdentifier="Nintendo Switch Pro Controller"};sw.ButtonElementIdentifiers.Add(new ControllerElementIdentifier{id=81,name="X"});sw.ButtonElementIdentifiers.Add(new ControllerElementIdentifier{id=82,name="Y"});
        check(ControllerDefaults.Resolve(player,ps,"FaceNorth").Element==77&&ControllerDefaults.Resolve(player,sw,"FaceNorth").Element==81,"PS Triangle and Switch top X provide the same physical north-face default");
        InputApi.FocusUi(player,slot);check(events.currentSelectedGameObject==slot&&events.m_RewiredInputModule.m_LastControllerSelected==slot,"public focus handoff synchronizes native restoration references");
        InputApi.FocusUi(player,null);check(events.currentSelectedGameObject==null&&events.m_RewiredInputModule.m_LastControllerSelected==null,"leaving HUD browsing clears both current and cached focus");
        BindingRuntime.RestoreAll();player.controllers.maps.All.Clear();
        ReInput.mapping.Actions.Add(new InputAction{id=510,name="Open Ingame Menu"});ReInput.mapping.Actions.Add(new InputAction{id=511,name="Hotkey_CraftingMenu"});
        var opener=new JoystickMap{controllerId=pad.id,categoryId=1};var openElement=Button(510);opener.Elements.Add(openElement);player.controllers.maps.All.Add(opener);
        ReInput.mapping.Factories[pad.id+"/1/0"]=opener;
        var supplied=ControllerMenuDefaults.Augment(player,pad,"游戏",opener);var craftElement=supplied.GetElementMaps().Single(e=>e.actionId==511);
        string craftId=ControllerBindingStore.Id(player,pad,"游戏",supplied,craftElement,0),profileId=ControllerBindingStore.Id(player,pad,"游戏",opener,openElement,0);
        check(opener.GetElementMaps().Length==1&&supplied.ContainsAction(511),"a missing controller crafting row is supplied without mutating the native map");
        check(!ControllerDefaults.MapDefault(player,pad,"游戏","Open Ingame Menu",0).Bound&&ControllerDefaults.MapDefault(player,pad,"游戏","Hotkey_CraftingMenu",0).Element==9,"the inherited self-menu button defaults to crafting instead of profile");
        var actual=ControllerBindingStore.Apply(player,opener,"游戏");
        check(actual.ContainsAction(511)&&!actual.ContainsAction(510)&&actual.GetElementMaps().Single(e=>e.actionId==511).elementIdentifierId==9,"runtime applies the same crafting default displayed by the controller editor");
        var rows=ControllerBindingRows.Build<ControllerBindingRow>(player,pad,"游戏",new ControllerMap[]{opener});
        check(rows.Any(r=>r.Action=="Hotkey_CraftingMenu"&&r.Visible&&r.Targets.Any(t=>t.Id==craftId)),"the supplied crafting default has a stable native-action configuration identity");
        check(InputConflicts.Controller(player,pad,consume,chosen,_=>"inherit")!=null,"external-action conflict checks include the supplied native crafting shortcut");
        pad.ButtonElementIdentifiers.Add(new ControllerElementIdentifier{id=8,name="Y"});var personal=new ControllerBinding{Type=ControllerElementType.Button,Element=8,Range=AxisRange.Positive};
        ControllerBindingStore.Set(craftId,personal.Serialize());actual=ControllerBindingStore.Apply(player,opener,"游戏");
        check(actual.GetElementMaps().Single(e=>e.actionId==511).elementIdentifierId==8,"an explicit saved crafting assignment overrides its new default");
        ControllerBindingStore.Set(craftId,"inherit");ControllerBindingStore.Set(profileId,chosen.Serialize());actual=ControllerBindingStore.Apply(player,opener,"游戏");
        check(actual.ContainsAction(510)&&!actual.ContainsAction(511),"a saved profile shortcut is retained and its button is not also assigned by a crafting default");
        ControllerBindingStore.Set(profileId,"inherit");ControllerBindingStore.Set(craftId,ControllerBinding.Empty().Serialize());actual=ControllerBindingStore.Apply(player,opener,"游戏");
        check(!actual.ContainsAction(511),"an explicitly unbound crafting shortcut stays unbound");
        BindingRuntime.RestoreAll();Gamer.Local.Clear();ExternalBindings.All.Clear();InputApi.Reset();ReInput.controllers.Joysticks.Clear();
    }
}
