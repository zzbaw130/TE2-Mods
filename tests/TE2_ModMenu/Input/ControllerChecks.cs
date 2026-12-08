using TE2_ModMenu;
using Rewired;
using UnityEngine;
using BepInEx.Configuration;
using Mono.Cecil;

internal static class ControllerChecks
{
    internal static void Run(Action<bool,string> check)
    {
        var button=new ControllerBinding{Type=ControllerElementType.Button,Element=3,Range=AxisRange.Positive};
        var axis=new ControllerBinding{Type=ControllerElementType.Axis,Element=10,Range=AxisRange.Negative,Invert=true};
        check(ControllerBinding.TryParse(button.Serialize(),out var roundtrip)&&roundtrip.Element==3&&roundtrip.Type==ControllerElementType.Button,"controller button round trip");
        check(ControllerBinding.TryParse(axis.Serialize(),out roundtrip)&&roundtrip.Range==AxisRange.Negative&&roundtrip.Invert,"controller signed/inverted axis round trip");
        foreach(string bad in new[]{"323:0","inherit","j1:9:1:0:0","j1:0:-2:0:0","j1:0:1:99:0","j1:0:1:0:2","j1:0:1:0"})check(!ControllerBinding.TryParse(bad,out _),"malformed/controller-vs-keyboard binding rejected: "+bad);
        check(!ControllerBinding.Empty().Overlaps(button),"unbound controller input does not conflict");
        check(!axis.Overlaps(new ControllerBinding{Type=ControllerElementType.Axis,Element=10,Range=AxisRange.Positive}),"opposite half axes can coexist");
        check(axis.Overlaps(new ControllerBinding{Type=ControllerElementType.Axis,Element=10,Range=AxisRange.Full}),"full axis conflicts with either half");
        check(!axis.Overlaps(new ControllerBinding{Type=ControllerElementType.Button,Element=10}),"axis and button identifiers remain distinct");
        check(ControllerDevices.DesktopKey(KeyCode.R)&&ControllerDevices.DesktopKey(KeyCode.Mouse6)&&!ControllerDevices.DesktopKey(KeyCode.JoystickButton0)&&!ControllerDevices.DesktopKey(KeyCode.Joystick1Button0),"keyboard capture rejects generic and numbered joystick KeyCodes");

        BindingRuntime.RestoreAll();Gamer.Local.Clear();ReInput.controllers.Joysticks.Clear();
        ReInput.mapping.Actions.AddRange(new[]{new InputAction{id=100,name="Move_Horizontal",type=InputActionType.Axis},new InputAction{id=101,name="UI_Horizontal",type=InputActionType.Axis}});
        var player=new Rewired.Player{id=20,name="Player[1]/="};
        var xbox=Pad(0,"Xbox",Guid.Parse("d74a350e-fe8b-4e9e-bbcd-efff16d34115"));
        var ps=Pad(1,"DualShock",Guid.Parse("cd9718bf-a87a-44bc-8716-60a0def28a9f"));
        var sw=Pad(2,"Switch",Guid.Parse("11111111-1111-1111-1111-111111111111"));
        player.controllers.Joysticks.AddRange(new[]{xbox,ps,sw});ReInput.controllers.Joysticks.AddRange(player.controllers.Joysticks);
        var profile=ControllerBindingStore.Profile(player,xbox);
        check(profile!=ControllerBindingStore.Profile(player,ps)&&profile!=ControllerBindingStore.Profile(player,sw),"Xbox/PS/Switch native profiles remain independent");
        check(profile==ControllerBindingStore.Profile(player,Pad(9,"Xbox",xbox.hardwareTypeGuid)),"reconnect controller id does not change saved hardware profile");
        check(profile!=ControllerBindingStore.Profile(new Rewired.Player{id=21,name=player.name},xbox),"local players have independent controller preferences");
        check(!profile.Contains('[')&&!profile.Contains('=')&&!profile.Contains(']'),"configuration keys encode player and hardware strings safely");
        var unknownA=Pad(8,"unknown A",Guid.Empty);var unknownB=Pad(9,"unknown B",Guid.Empty);
        check(ControllerBindingStore.Profile(player,unknownA)!=ControllerBindingStore.Profile(player,unknownB),"unknown devices use hardware identifier as well as GUID");
        player.controllers.Last=xbox;check(ControllerDevices.Current(player)==xbox,"last active assigned joystick selects controller editor");
        player.controllers.Last=player.controllers.Mouse;check(ControllerDevices.Current(player)==null,"mouse switches back to desktop editor");
        player.controllers.Last=player.controllers.Keyboard;check(ControllerDevices.Current(player)==null,"keyboard switches back to desktop editor");
        player.controllers.Last=unknownA;check(ControllerDevices.Current(player)==null,"unassigned joystick cannot select another player's editor");
        player.controllers.Last=null;player.controllers.hasKeyboard=false;player.controllers.hasMouse=false;
        check(ControllerDevices.Current(player)==xbox,"controller-only player has an initial controller selection");
        player.controllers.hasKeyboard=true;player.controllers.hasMouse=true;

        var map=PadMap(xbox,0);var psMap=PadMap(ps,0);var swMap=PadMap(sw,0);var ui=PadMap(xbox,1);
        var clone=NativeMapFactory.Clone(map);
        check(clone is JoystickMap&&clone.controllerType==ControllerType.Joystick,"native joystick map clone keeps its concrete type");
        check(clone.GetElementMaps().Length==map.GetElementMaps().Length&&clone.GetElementMaps().Single(e=>e.actionId==100).invert,"native joystick clone keeps axes and inversion");
        var first=map.GetElementMaps().First(e=>e.actionId==7);var alternative=map.GetElementMaps().Last(e=>e.actionId==7);
        var firstId=ControllerBindingStore.Id(player,xbox,"游戏",map,first,0);var secondId=ControllerBindingStore.Id(player,xbox,"游戏",map,alternative,1);
        var otherLayout=PadMap(xbox,0);otherLayout.layoutId=1;
        check(firstId!=ControllerBindingStore.Id(player,xbox,"游戏",otherLayout,first,0),"native controller layouts keep independent configuration keys");
        var config=new ConfigFile();ControllerBindingStore.Initialize(config);
        string desktopId="游戏/0/0/Keyboard/7/Positive/0";BindingStore.Set(desktopId,"114:0");
        ControllerBindingStore.Set(firstId,button.Serialize());ControllerBindingStore.Set(secondId,ControllerBinding.Empty().Serialize());ControllerBindingStore.Initialize(config);
        check(BindingStore.Raw(desktopId)=="114:0","controller edits leave keyboard configuration independent");
        check(ControllerBindingStore.Read("native",first,null).Element==first.elementIdentifierId,"missing factory data cannot erase an existing device mapping");
        check(ControllerBindingStore.Raw(firstId)==button.Serialize(),"controller preferences survive store reinitialization");
        check(ControllerBindingStore.Raw(ControllerBindingStore.Id(player,ps,"游戏",psMap,first,0))=="inherit","editing Xbox does not write PS preferences");
        check(ControllerBindingStore.Raw(ControllerBindingStore.Id(player,sw,"游戏",swMap,first,0))=="inherit","editing Xbox does not write Switch preferences");
        player.controllers.maps.All.AddRange(new[]{map,psMap,swMap,ui});Gamer.Local.Add(new Gamer{m_RewiredPlayer=player});T17EventSystem.State=T17EventSystem.InputCateogryStates.InGame;
        BindingRuntime.Tick();var applied=Current(player,xbox,0);
        check(applied!=map&&BindingRuntime.IsTemporary(applied),"runtime applies a temporary joystick map");
        check(applied.GetElementMaps().Count(e=>e.actionId==7)==1&&applied.GetElementMaps().Single(e=>e.actionId==7).elementIdentifierId==3,"rebind/unbind alternatives without shifting slot indices");
        check(map.GetElementMaps().Count(e=>e.actionId==7)==2&&first.elementIdentifierId==0,"runtime leaves original native map untouched");
        check(ReferenceEquals(Current(player,ps,0),psMap)&&ReferenceEquals(Current(player,sw,0),swMap),"other models' native maps are untouched");
        int adds=player.controllers.maps.Adds;BindingRuntime.Tick();check(player.controllers.maps.Adds==adds,"unchanged controller context does not rebuild maps each frame");
        BindingRuntime.Suspend();check(player.controllers.maps.All.Contains(map)&&!player.controllers.maps.All.Any(BindingRuntime.IsTemporary),"native save/load suspension restores original controller maps");
        BindingRuntime.Resume();check(player.controllers.maps.All.Any(BindingRuntime.IsTemporary),"controller customization resumes after native save/load");
        ReInput.mapping.Factories[xbox.id+"/0/0"]=PadMap(xbox,0);ControllerBindingStore.Set(firstId,"native");BindingRuntime.Tick();
        check(Current(player,xbox,0).GetElementMaps().Single(e=>e.actionId==7).elementIdentifierId==0,"restore defaults reads the device's Rewired factory map");
        ControllerBindingStore.Set(firstId,new ControllerBinding{Type=ControllerElementType.Button,Element=999,Range=AxisRange.Positive}.Serialize());BindingRuntime.Tick();
        check(Current(player,xbox,0).GetElementMaps().Single(e=>e.actionId==7).elementIdentifierId==0,"unavailable hardware element cannot erase native input");

        var nav=ui.GetElementMaps().Single();string selfId=ControllerBindingStore.Id(player,xbox,"随身",ui,nav,0),gameId=ControllerBindingStore.Id(player,xbox,"游戏",ui,nav,0);
        check(selfId!=gameId,"controller navigation is independently scoped per interface");
        ControllerBindingStore.Set(selfId,new ControllerBinding{Type=ControllerElementType.Axis,Element=11,Range=AxisRange.Full}.Serialize());
        var root=new InGameRootMenu{m_CurrentInGameMenuType=InGameRootMenu.InGameMenuTypeToOpen.MainSelf};T17EventSystem.State=T17EventSystem.InputCateogryStates.InGameMenu;BindingRuntime.Root(root,Gamer.Local[0]);
        check(Current(player,xbox,1).GetElementMaps().Single().elementIdentifierId==11,"self-menu navigation uses its custom axis");
        root.m_CurrentInGameMenuType=InGameRootMenu.InGameMenuTypeToOpen.Desk;BindingRuntime.Root(root,Gamer.Local[0]);
        check(Current(player,xbox,1).GetElementMaps().Single().elementIdentifierId==10,"interaction-menu navigation keeps its native axis");
        check(!ControllerBindingPolicy.Include("地图","Default","CloseMap")&&!ControllerBindingPolicy.Include("游戏","Default","TertiaryInteraction")&&!ControllerBindingPolicy.Include("游戏","Default","Pause"),"controller list shares the simplified keyboard visibility rules");
        check(ControllerBindingPolicy.Include("随身","UI","UI_NextPage")&&!ControllerBindingPolicy.Include("随身","InGame","Attack"),"controller page-navigation visibility respects interface categories");

        T17EventSystem.State=T17EventSystem.InputCateogryStates.InGame;ControllerBindingStore.Set(firstId,button.Serialize());BindingRuntime.Tick();
        var recycled=Pad(xbox.id,"Switch reused id",sw.hardwareTypeGuid);var recycledMap=PadMap(recycled,0);
        ReInput.controllers.Joysticks.Remove(xbox);ReInput.controllers.Joysticks.Add(recycled);player.controllers.Joysticks.Remove(xbox);player.controllers.Joysticks.Add(recycled);
        player.controllers.maps.All.RemoveAll(m=>m.controllerType==ControllerType.Joystick&&m.controllerId==xbox.id);player.controllers.maps.All.Add(recycledMap);BindingStore.Revision++;BindingRuntime.Tick();
        check(player.controllers.maps.All.Contains(recycledMap)&&!player.controllers.maps.All.Contains(map),"recycled controller id never restores the previous model's maps");
        BindingRuntime.RestoreAll();Gamer.Local.Clear();

        var capture=new ControllerInputCapture(ps,false,false);ps.Held.Add(0);ps.Active=Press(ps,0);ps.Presses.Add(Press(ps,0));
        check(capture.Poll()==null,"held opening button cannot be captured");ps.Active=default;ps.Held.Clear();ps.Presses.Clear();check(capture.Poll()==null,"capture arms after neutral");
        ps.Presses.Add(Press(xbox,1));ps.Presses.Add(new ControllerPollingInfo{success=true,controllerType=ControllerType.Keyboard,controllerId=ps.id});
        check(capture.Poll()==null,"capture rejects keyboard and other controllers");ps.Presses.Add(Press(ps,3));check(capture.Poll().Element==3,"capture accepts selected controller's button");
        capture=new ControllerInputCapture(ps,true,true);ps.Presses.Clear();capture.Poll();ps.Presses.Add(Press(ps,1));check(capture.Poll()==null,"full-axis action rejects buttons");
        ps.Presses.Add(new ControllerPollingInfo{success=true,controllerType=ControllerType.Joystick,controllerId=ps.id,elementType=ControllerElementType.Axis,elementIdentifierId=11,axisPole=Pole.Negative});
        ps.Values[11]=-.8f;var captured=capture.Poll();check(captured.Range==AxisRange.Full&&captured.Element==11&&captured.Invert,"full-axis capture keeps analogue range and inversion");
        capture=new ControllerInputCapture(ps,false,false);ps.Presses.RemoveAt(0);ps.Values[11]=0;capture.Poll();ps.Values[11]=-.8f;captured=capture.Poll();check(captured.Range==AxisRange.Negative&&!captured.Invert,"button action accepts signed axes such as triggers");
        ps.Values[11]=0;Time.frameCount=10;BindingCaptureLock.Begin(ps);check(BindingCaptureLock.Blocked,"UI is blocked during capture");BindingCaptureLock.End();Time.frameCount=13;ps.Held.Add(3);ps.Active=Press(ps,3);
        check(BindingCaptureLock.Blocked,"captured input cannot activate UI before release");ps.Active=default;ps.Held.Clear();check(BindingCaptureLock.Blocked,"controller release frame remains consumed");Time.frameCount++;check(!BindingCaptureLock.Blocked,"controller UI resumes after release");
        BindingCaptureLock.Begin(null);BindingCaptureLock.End();Time.frameCount+=3;Input.Keys.Add(KeyCode.R);check(BindingCaptureLock.Blocked,"keyboard recording consumes key release");Input.Keys.Clear();check(BindingCaptureLock.Blocked,"keyboard release frame remains consumed");Time.frameCount++;check(!BindingCaptureLock.Blocked,"keyboard UI resumes after release");
        check(!ControllerDevices.Connected(player,xbox),"disconnected/replaced joystick reference is rejected");BindingCaptureLock.Reset();
        NativeContracts(check);
    }
    private static ControllerMap Current(Rewired.Player player,Joystick pad,int category)=>player.controllers.maps.All.Single(m=>m.controllerType==ControllerType.Joystick&&m.controllerId==pad.id&&m.categoryId==category);
    private static Joystick Pad(int id,string name,Guid guid)=>new Joystick{id=id,name=name,hardwareIdentifier=name,hardwareTypeGuid=guid,ButtonElementIdentifiers=Enumerable.Range(0,5).Select(i=>new ControllerElementIdentifier{id=i,name="Button "+i}).ToList(),AxisElementIdentifiers=new List<ControllerElementIdentifier>{new ControllerElementIdentifier{id=10,name="Left X"},new ControllerElementIdentifier{id=11,name="Right X"}}};
    private static JoystickMap PadMap(Joystick joystick,int category)
    {
        var map=new JoystickMap{categoryId=category,layoutId=0,controllerId=joystick.id};
        if(category==1)map.AxisMaps.Add(new ActionElementMap{actionId=101,elementType=ControllerElementType.Axis,elementIdentifierId=10,axisRange=AxisRange.Full});
        else {map.Elements.Add(new ActionElementMap{actionId=7,elementType=ControllerElementType.Button,elementIdentifierId=0,axisRange=AxisRange.Positive});map.Elements.Add(new ActionElementMap{actionId=6,elementType=ControllerElementType.Button,elementIdentifierId=1,axisRange=AxisRange.Positive});map.Elements.Add(new ActionElementMap{actionId=7,elementType=ControllerElementType.Button,elementIdentifierId=2,axisRange=AxisRange.Positive});map.AxisMaps.Add(new ActionElementMap{actionId=100,elementType=ControllerElementType.Axis,elementIdentifierId=10,axisRange=AxisRange.Full,invert=true});}
        return map;
    }
    private static ControllerPollingInfo Press(Joystick pad,int id)=>new ControllerPollingInfo{success=true,controllerType=ControllerType.Joystick,controllerId=pad.id,elementType=ControllerElementType.Button,elementIdentifierId=id};
    private static void NativeContracts(Action<bool,string> check)
    {
        using var plugin=AssemblyDefinition.ReadAssembly(Path.Combine(TestPaths.RepoRoot,"src/TE2_ModMenu/bin/Release/TE2_ModMenu.dll"));
        using var game=AssemblyDefinition.ReadAssembly(Path.Combine(TestPaths.GameRoot,"TheEscapists2_Data/Managed/Assembly-CSharp.dll"));
        foreach(var pair in new[]{("OptionsControlsMenu","ShowPCPanel"),("OptionsControlsMenu","ShowDesktopPanel"),("BaseMenuBehaviour","Update"),("T17RewiredStandaloneInputModule","Process")})check(game.MainModule.Types.Single(t=>t.Name==pair.Item1).Methods.Any(m=>m.Name==pair.Item2),"native UI hook exists: "+pair.Item1+"."+pair.Item2);
        var patches=plugin.MainModule.Types.Single(t=>t.Name=="ControllerControlsPatches");
        check(patches.Methods.Count(m=>m.CustomAttributes.Any(a=>a.AttributeType.Name=="HarmonyPrefix"))==3,"built DLL contains unified panel and input capture hooks");
        bool Calls(string type,string method,string called)=>plugin.MainModule.Types.Single(t=>t.Name==type).Methods.Single(m=>m.Name==method).Body.Instructions.Any(i=>i.Operand is MethodReference r&&r.Name==called);
        check(Calls("ControllerBindingEditor","Display","GetIconData"),"glyph lookup uses actual physical element");
        var editor=plugin.MainModule.Types.Single(t=>t.Name=="ControllerBindingEditor");
        check(Convert.ToSingle(editor.Fields.Single(f=>f.Name=="CaptureSeconds").Constant)==3f,"the controller recording session has a three-second upper limit");
        check(!editor.Methods.Single(m=>m.Name=="Conflict").Body.Instructions.Any(i=>i.OpCode.Code==Mono.Cecil.Cil.Code.Stfld&&i.Operand is FieldReference f&&f.Name=="_deadline"),"conflicting input cannot restart or extend the three-second recording deadline");
        check(new[]{"Tick","Poll"}.All(name=>editor.Methods.Single(m=>m.Name==name).Body.Instructions.Any(i=>i.Operand is FieldReference f&&f.Name=="_deadline")),"normal dialog updates and capture polling both enforce that same deadline");
        check(Calls("ControllerBindingEditor","BeginCapture","Show"),"recording dialog reopens after native Confirm hides it");
        check(plugin.MainModule.Types.Single(t=>t.Name=="ControllerBindingEditor").Methods.Single(m=>m.Name=="Poll").Body.Instructions.Any(i=>i.Operand is FieldReference f&&f.Name=="Focused"),"recording honors application focus");
        check(Calls("BindingEditor","Poll","DesktopKey"),"built keyboard editor rejects joystick KeyCodes");
        check(Calls("BindingEditor","Update","Tick"),"capture cleanup and timeout run even if the native dialog is hidden or recycled");
        check(!Calls("ControllerControlsPatches","CaptureUi","FindObjectsOfType"),"input processing does not scan scene every frame");
        check(Calls("BindingEditor","Apply","Apply")&&Calls("BindingEditor","Discard","Discard"),"built page applies/discards controller drafts");
    }
}
