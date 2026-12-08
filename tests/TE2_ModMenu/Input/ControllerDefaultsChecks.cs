using TE2_ModMenu;
using Rewired;
using UnityEngine;

internal static class ControllerDefaultsChecks
{
    internal static void Run(Action<bool,string> check)
    {
        var events=new T17EventSystem();var row=new GameObject("return row");var dialog=new T17DialogBox{IsActive=true,Events=events,Previous=row};dialog.Hide();BindingDialogLifetime.Release(dialog);
        check(dialog.Hides==1&&events.currentSelectedGameObject==row,"native Cancel/Decline followed by framework Close never hides twice or clears the restored row");
        dialog=new T17DialogBox{IsActive=true,Events=events,Previous=row};BindingDialogLifetime.Release(dialog);check(dialog.Hides==1&&events.currentSelectedGameObject==row,"framework capture completion hides once and restores the original row");
        int releases=T17DialogBoxManager.Releases;BindingDialogLifetime.Release(new T17DialogBox());check(T17DialogBoxManager.Releases==releases+1,"closing a queued/inactive dialog only releases ownership");
        BindingCaptureLock.Reset();Time.frameCount=200;BindingCaptureLock.SuppressCancel();check(BindingCaptureLock.Blocked,"B return suppresses the same cancel release on the underlying page");Time.frameCount=202;check(!BindingCaptureLock.Blocked,"B return does not wait for unrelated stick axes to become neutral");BindingCaptureLock.Reset();

        check(ControllerDefaults.MapRole("游戏","HUD_CycleLeft")=="LeftShoulder"&&ControllerDefaults.MapRole("游戏","HUD_CycleRight")=="RightShoulder","backpack previous/next inherit physical LB/RB defaults");
        foreach(var model in new[]{("Xbox","Left Shoulder","Right Shoulder","Right Stick Button",10),("PS","L1","R1","R3",100),("Switch","L","R","Right Stick Click",200)}){
            var player=new Rewired.Player{id=2000+model.Item5,name=model.Item1};var pad=new Joystick{id=model.Item5,hardwareTypeGuid=Guid.NewGuid(),hardwareIdentifier=model.Item1};player.controllers.Joysticks.Add(pad);ReInput.controllers.Joysticks.Add(pad);
            int id=model.Item5;pad.ButtonElementIdentifiers=new List<ControllerElementIdentifier>{new(){id=id+1,name=model.Item2},new(){id=id+2,name=model.Item3},new(){id=id+3,name=model.Item4},new(){id=id+4,name="D-Pad Left"},new(){id=id+5,name="D-Pad Right"}};
            pad.AxisElementIdentifiers=new List<ControllerElementIdentifier>{new(){id=id+20,name="Left Stick Y"},new(){id=id+21,name="Right Stick Y"}};
            var vertical=ReInput.mapping.GetAction("Move_Vertical");var native=new JoystickMap{controllerId=pad.id,categoryId=2};native.AxisMaps.Add(new ActionElementMap{actionId=vertical.id,elementType=ControllerElementType.Axis,elementIdentifierId=id+20,axisRange=AxisRange.Full,invert=true});player.controllers.maps.All.Add(native);ReInput.mapping.Factories[pad.id+"/2/0"]=native;
            check(ControllerDefaults.Resolve(player,pad,"LeftShoulder").Element==id+1&&ControllerDefaults.Resolve(player,pad,"RightShoulder").Element==id+2,model.Item1+" shoulders resolve this device's identifiers rather than Xbox button numbers");
            check(ControllerDefaults.Resolve(player,pad,"RightStickPress").Element==id+3,model.Item1+" selected NPC default resolves right-stick press");
            check(ControllerDefaults.Resolve(player,pad,"DPadLeft").Element==id+4&&ControllerDefaults.Resolve(player,pad,"DPadRight").Element==id+5,model.Item1+" legend defaults resolve left/right D-pad");
            var up=ControllerDefaults.Resolve(player,pad,"RightStickUp");var down=ControllerDefaults.Resolve(player,pad,"RightStickDown");
            check(up.Element==id+21&&up.Range==AxisRange.Negative&&down.Range==AxisRange.Positive,model.Item1+" right-stick zoom keeps the native vertical orientation");
            pad.Values[id+21]=-.8f;pad.Previous[id+21]=0;InputApi.ReadController(pad,up,InputValueKind.Button,out float value,out bool pressed);check(value>.7f&&pressed,model.Item1+" pushing up drives the zoom-in half axis");
            var custom=new ExternalBinding{Id="fixture/semantic",ControllerDefault="gamepad:LeftShoulder",Page="地图"};check(InputApi.ControllerDefault(player,pad,custom).Element==id+1,"declarative gamepad default uses the same hardware resolver");
            ControllerBindingStore.Set(InputApi.ControllerId(player,pad,custom),ControllerBinding.Empty().Serialize());check(!InputApi.ControllerBinding(player,pad,custom).Bound,"explicitly cleared mod bindings are not overwritten by a new default");
            var map=new JoystickMap{controllerId=pad.id,categoryId=6};
            foreach(string name in new[]{"CycleFilter2","CycleFilter1","ZoomIn","ZoomOut"}){
                var action=ReInput.mapping.GetAction(name);if(action==null){action=new InputAction{id=600+ReInput.mapping.Actions.Count,name=name};ReInput.mapping.Actions.Add(action);}
                map.Elements.Add(new ActionElementMap{actionId=action.id,elementType=ControllerElementType.Button,elementIdentifierId=id+1});
            }
            map.Elements.Add(new ActionElementMap{actionId=ReInput.mapping.GetAction("ZoomIn").id,elementType=ControllerElementType.Button,elementIdentifierId=id+2});player.controllers.maps.All.Add(map);
            var applied=ControllerBindingStore.Apply(player,map,"地图");var all=applied.GetElementMaps();
            check(all.Length==4&&all.Single(e=>e.actionId==ReInput.mapping.GetAction("ZoomIn").id).elementIdentifierId==id+21,"native shoulder zoom alternatives are removed rather than left active alongside stick zoom");
            var zoomSource=new InputActionSourceData{controllerType=ControllerType.Joystick,controller=pad,controllerMap=applied,actionElementMap=all.Single(e=>e.actionId==ReInput.mapping.GetAction("ZoomIn").id)};player.Sources["ZoomIn"]=new List<InputActionSourceData>{zoomSource,zoomSource};pad.Axis=-1;
            var sample=ActionInputReader.Read(player,"ZoomIn",ControllerType.Joystick);check(sample.Held&&Math.Abs(sample.Pulse-.8f)<.001f,"zoom reads the calibrated half axis and does not double-count duplicate sources");
            applied.enabled=false;check(ActionInputReader.Read(player,"ZoomIn",ControllerType.Joystick).Pulse==0,"disabled zoom maps cannot continue changing the map");applied.enabled=true;
            check(all.Single(e=>e.actionId==ReInput.mapping.GetAction("CycleFilter2").id).elementIdentifierId==id+4,"runtime legend default matches the settings default");
            var saved=new ControllerBinding{Type=ControllerElementType.Button,Element=id+3};ControllerBindingStore.Set(ControllerBindingStore.Id(player,pad,"地图",map,map.Elements[0],0),saved.Serialize());applied=ControllerBindingStore.Apply(player,map,"地图");
            check(applied.GetElementMaps().Single(e=>e.actionId==map.Elements[0].actionId).elementIdentifierId==saved.Element,"explicit native custom bindings survive changes to the defaults");
            var trigger=map.Elements.First(e=>e.actionId==ReInput.mapping.GetAction("ZoomIn").id);trigger.elementType=ControllerElementType.Axis;trigger.axisRange=AxisRange.Full;
            var rows=ControllerBindingRows.Build<ControllerBindingRow>(player,pad,"地图",new[]{map});check(rows.Count(r=>r.Action=="ZoomIn")==1,"alternate native zoom slots share one editable row");
            check(!rows.Single(r=>r.Action=="ZoomIn").FullAxis,"a native trigger/full-axis source does not stop zoom from accepting buttons or one stick direction");
        }
        var unknown=new Joystick{ButtonElementIdentifiers=new List<ControllerElementIdentifier>{new(){id=99,name="Button 1"}}};check(!ControllerDefaults.Resolve(new Rewired.Player(),unknown,"LeftShoulder").Bound,"unknown hardware remains unbound instead of guessing a button number");
        unknown.AxisElementIdentifiers=new List<ControllerElementIdentifier>{new(){id=50,name="D-Pad X"}};check(ControllerDefaults.Resolve(new Rewired.Player(),unknown,"DPadLeft").Range==AxisRange.Negative,"axis-based D-pads are supported without fixed ids");
        ItemDefaults(check);KeyboardModifierSupport(check);
        InputApi.Reset();
    }
    private static void ItemDefaults(Action<bool,string> check)
    {
        using var manifest=System.Text.Json.JsonDocument.Parse(File.ReadAllText(Path.Combine(TestPaths.RepoRoot,"src/TE2_Qol/TE2_Qol.modmenu.json")));
        var actions=manifest.RootElement.GetProperty("actions").EnumerateArray().ToArray();
        string trackRole=actions.Single(a=>a.GetProperty("id").GetString()=="TrackItem").GetProperty("controllerDefault").GetString();
        string useRole=actions.Single(a=>a.GetProperty("id").GetString()=="UseBackpackConsumable").GetProperty("controllerDefault").GetString();
        check(trackRole=="gamepad:LeftStickPress"&&useRole=="gamepad:FaceWest","QoL declares device-independent left-stick tracking and west-face consumable defaults");
        foreach(var model in new[]{("Xbox","Xbox","Left Stick Button","X","Y"),("PS","Wireless Controller","L3","Square","Triangle"),("Switch","Nintendo Switch Pro Controller","Left Stick Click","Y","X")}){
            int id=3000+model.Item1.Length*100;var player=new Rewired.Player{id=id,name=model.Item1};
            var pad=new Joystick{id=id+1,hardwareIdentifier=model.Item2,hardwareTypeGuid=Guid.NewGuid()};player.controllers.Joysticks.Add(pad);ReInput.controllers.Joysticks.Add(pad);
            pad.ButtonElementIdentifiers=new List<ControllerElementIdentifier>{new(){id=id+11,name=model.Item3},new(){id=id+22,name=model.Item4},new(){id=id+33,name=model.Item5}};
            var tracking=new ExternalBinding{Id="fixture/itemTracking",Page="游戏",ControllerDefault=trackRole};
            var use=new ExternalBinding{Id="fixture/itemUse",Page="游戏",ControllerDefault=useRole};
            check(InputApi.ControllerBinding(player,pad,tracking).Element==id+11,model.Item1+" tracking resolves its left-stick press by element name");
            check(InputApi.ControllerBinding(player,pad,use).Element==id+22,model.Item1+" consumable use resolves the left face position rather than the same printed letter");
            string trackId=InputApi.ControllerId(player,pad,tracking),useId=InputApi.ControllerId(player,pad,use);
            ControllerBindingStore.Set(useId,new ControllerBinding{Type=ControllerElementType.Button,Element=id+33,Range=AxisRange.Positive}.Serialize());
            check(InputApi.ControllerBinding(player,pad,use).Element==id+33,model.Item1+" explicit use bindings override the updated default");
            ControllerBindingStore.Set(trackId,ControllerBinding.Empty().Serialize());check(!InputApi.ControllerBinding(player,pad,tracking).Bound,model.Item1+" explicitly unbound tracking remains unbound");
            ControllerBindingStore.Set(trackId,"native");ControllerBindingStore.Set(useId,"inherit");
            check(InputApi.ControllerBinding(player,pad,tracking).Element==id+11&&InputApi.ControllerBinding(player,pad,use).Element==id+22,model.Item1+" restoring defaults resolves the new semantic positions");
        }
        var generic=new Joystick();generic.ButtonElementIdentifiers=new List<ControllerElementIdentifier>{new(){id=91,name="Action Left"},new(){id=92,name="Left Thumbstick Button"}};
        check(ControllerDefaults.Resolve(new Rewired.Player(),generic,"FaceWest").Element==91&&ControllerDefaults.Resolve(new Rewired.Player(),generic,"LeftStickPress").Element==92,"generic Rewired semantic element names also resolve the same positions");
        var unknown=new Joystick();check(!ControllerDefaults.Resolve(new Rewired.Player(),unknown,"FaceWest").Bound&&!ControllerDefaults.Resolve(new Rewired.Player(),unknown,"LeftStickPress").Bound,"unrecognized hardware never receives guessed button indices");
    }
    private static void KeyboardModifierSupport(Action<bool,string> check)
    {
        Input.Keys.Clear();Input.Keys.Add(KeyCode.LeftControl);Input.Keys.Add(KeyCode.LeftShift);
        var combo=BindingStore.Capture(KeyCode.X);
        check(combo.Key==KeyCode.X&&combo.Modifiers==(ModifierKeyFlags.LeftControl|ModifierKeyFlags.LeftShift),"existing keyboard capture retains multiple modifier keys plus one main key");
        check(KeyBinding.Parse(combo.Serialize()).Serialize()==combo.Serialize(),"existing keyboard modifier combinations round-trip through stored configuration");
        Input.Keys.Add(KeyCode.X);check(combo.Down&&combo.Held,"existing keyboard combination polling requires the main key and modifiers");
        Input.Keys.Remove(KeyCode.LeftControl);check(!combo.Held,"releasing a required modifier ends the existing keyboard combination");
        Input.Keys.Clear();
    }
}
