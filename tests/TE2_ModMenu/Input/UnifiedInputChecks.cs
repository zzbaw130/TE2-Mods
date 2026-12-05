using TE2_ModMenu;
using Rewired;
using UnityEngine;
using BepInEx.Configuration;

internal static class UnifiedInputChecks
{
    internal static void Run(Action<bool,string> check)
    {
        var transition=new InputTransition();
        check(!transition.Sample(1,false,true,0).Down&&!transition.Sample(1,false,true,0).Held,"already held input cannot fire when a context opens");
        transition.Sample(0,false,true,0);check(transition.Sample(1,true,true,0).Down,"fresh press fires after neutral");
        check(!transition.Sample(1,false,true,0).Down&&transition.Sample(1,false,true,0).Held,"held input is stable without repeated presses");
        check(transition.Sample(0,false,true,0).Up,"release is exposed exactly once");
        check(!transition.Sample(0,false,true,0).Up,"release is not repeated");
        transition.Sample(1,true,true,0);check(!transition.Sample(1,false,true,1).Down&&!transition.Sample(1,false,true,1).Held,"rebinding while held suppresses synthetic activation");
        transition.Sample(0,false,true,1);transition.Sample(0.6f,true,true,1);check(transition.Sample(0.4f,false,true,1).Held&&!transition.Sample(0.3f,false,true,1).Held,"axis hysteresis prevents threshold chatter");

        BindingRuntime.RestoreAll();Gamer.Local.Clear();ExternalBindings.All.Clear();InputApi.Reset();Input.Keys.Clear();BindingCaptureLock.Reset();ReInput.controllers.Joysticks.Clear();
        ControllerBindingStore.Initialize(new ConfigFile());T17EventSystem.State=T17EventSystem.InputCateogryStates.InGame;
        var a=new Rewired.Player{id=700,name="Player A"};var b=new Rewired.Player{id=701,name="Player B"};var ga=new Gamer{m_RewiredPlayer=a};var gb=new Gamer{m_RewiredPlayer=b};Gamer.Local.AddRange(new[]{ga,gb});
        var pa=Pad(70);var pb=Pad(71);a.controllers.Joysticks.Add(pa);b.controllers.Joysticks.Add(pb);ReInput.controllers.Joysticks.AddRange(new[]{pa,pb});a.controllers.Last=pa;b.controllers.Last=pb;
        var owner=new BepInEx.BaseUnityPlugin();InputApi.Register(owner,new InputActionOptions{Id="Toggle",Page=InputPage.Game,KeyboardDefault=new KeyboardShortcut(KeyCode.R)});
        var action=InputApi.Find("fixture/Toggle");
        check(action!=null&&InputApi.ControllerBinding(a,pa,action).Bound==false,"a keyboard-only declaration still has an independent unbound controller binding");
        string aid=InputApi.ControllerId(a,pa,action),bid=InputApi.ControllerId(b,pb,action);check(aid!=bid,"custom controller action identity includes player and hardware profile");
        ControllerBindingStore.Set(aid,new ControllerBinding{Type=ControllerElementType.Button,Element=3,Range=AxisRange.Positive}.Serialize());
        Time.frameCount++;pa.Held.Add(3);pa.Down.Add(3);var state=InputApi.Read(a,"fixture","Toggle");
        check(state.Down&&state.Held&&state.Value==1,"unified action reads the configured Rewired controller element");
        check(InputApi.Read(a,"fixture","Toggle").Down,"multiple readers observe the same cached press in one frame");
        check(!InputApi.Read(b,"fixture","Toggle").Held,"another player's action is not triggered by this controller");
        Time.frameCount++;pa.Down.Clear();check(!InputApi.Read(a,"fixture","Toggle").Down&&InputApi.Read(a,"fixture","Toggle").Held,"unified state does not repeat a held press");
        BindingCaptureLock.Begin(pa);check(!InputApi.Read(a,"fixture","Toggle").Held,"a capture dialog opened in the same frame invalidates the action cache");BindingCaptureLock.Reset();
        Time.frameCount++;KeyboardRuntime.Focused=false;check(!InputApi.Read(a,"fixture","Toggle").Held,"focus loss disables action input");
        Time.frameCount++;KeyboardRuntime.Focused=true;check(!InputApi.Read(a,"fixture","Toggle").Held,"returning focus while held waits for release");
        Time.frameCount++;pa.Held.Clear();InputApi.Read(a,"fixture","Toggle");Time.frameCount++;pa.Held.Add(3);pa.Down.Add(3);check(InputApi.Read(a,"fixture","Toggle").Down,"action recovers after focus-neutral-press");
        Time.frameCount++;pa.Down.Clear();pa.Held.Clear();check(InputApi.Read(a,"fixture","Toggle").Up,"unified action reports controller release");
        Time.frameCount++;Input.Keys.Add(KeyCode.R);check(InputApi.Read(a,"fixture","Toggle").Down,"same logical action reads its preserved keyboard binding");
        b.controllers.hasKeyboard=false;check(!InputApi.Read(b,"fixture","Toggle").Held,"global Unity keyboard state does not leak to an unassigned local player");Input.Keys.Clear();
        var eventsA=new T17EventSystem();var eventsB=new T17EventSystem();T17EventSystemsManager.Instance.Systems[ga]=eventsA;T17EventSystemsManager.Instance.Systems[gb]=eventsB;
        var field=new GameObject("typing").AddComponent<UnityEngine.UI.InputField>();field.isFocused=true;eventsA.currentSelectedGameObject=field.gameObject;
        Time.frameCount++;pa.Held.Add(3);pa.Down.Add(3);check(!InputApi.Read(a,"fixture","Toggle").Down,"text focus blocks custom controller actions");field.isFocused=false;eventsA.currentSelectedGameObject=null;pa.Held.Clear();pa.Down.Clear();Time.frameCount++;InputApi.Read(a,"fixture","Toggle");
        T17DialogBoxManager.Blocked.Add(ga);Time.frameCount++;check(!InputApi.Read(a,"fixture","Toggle").Held,"the owning player's dialog blocks unified input");T17DialogBoxManager.Blocked.Clear();

        var nativeA=new JoystickMap{categoryId=0,controllerId=pa.id};nativeA.Elements.Add(new ActionElementMap{actionId=7,elementIdentifierId=0,elementType=ControllerElementType.Button,axisRange=AxisRange.Positive});a.controllers.maps.All.Add(nativeA);
        var nativeB=new JoystickMap{categoryId=0,controllerId=pb.id};nativeB.Elements.Add(new ActionElementMap{actionId=7,elementIdentifierId=2,elementType=ControllerElementType.Button,axisRange=AxisRange.Positive});b.controllers.maps.All.Add(nativeB);
        InputApi.Register(owner,new InputActionOptions{Id="PortableDefault",Page=InputPage.Game,ControllerDefault="PrimaryInteraction",KeyboardDefault=new KeyboardShortcut(KeyCode.None)});var portable=InputApi.Find("fixture/PortableDefault");
        check(InputApi.ControllerBinding(a,pa,portable).Element==0&&InputApi.ControllerBinding(b,pb,portable).Element==2,"portable default resolves each device's native action mapping rather than hardcoded ABXY ids");
        InputApi.Register(owner,new InputActionOptions{Id="Axis",Page=InputPage.Game,Kind=InputValueKind.Axis,KeyboardDefault=new KeyboardShortcut(KeyCode.None)});var axis=InputApi.Find("fixture/Axis");
        ControllerBindingStore.Set(InputApi.ControllerId(a,pa,axis),new ControllerBinding{Type=ControllerElementType.Axis,Element=10,Range=AxisRange.Full}.Serialize());
        Time.frameCount++;pa.Values[10]=0.8f;pa.Previous[10]=0;state=InputApi.Read(a,"fixture","Axis");check(state.Down&&Math.Abs(state.Value-0.8f)<0.001f,"custom axis exposes continuous positive values");
        Time.frameCount++;pa.Values[10]=-0.8f;pa.Previous[10]=0.8f;check(InputApi.Read(a,"fixture","Axis").Value<0,"custom full axis retains its negative direction");
        InputApi.ReadController(pa,new ControllerBinding{Type=ControllerElementType.Axis,Element=10,Range=AxisRange.Negative},InputValueKind.Button,out float value,out bool down);check(value>0.7f,"signed axis/trigger can drive a button action");
        var selectedA=new GameObject("A selected");var selectedB=new GameObject("B selected");var hover=new GameObject("top mouse hit");eventsA.currentSelectedGameObject=selectedA;eventsB.currentSelectedGameObject=selectedB;eventsA.Hits.Add(new UnityEngine.EventSystems.RaycastResult{gameObject=hover});
        check(InputApi.GetUiTarget(a)==selectedA&&InputApi.GetUiTarget(b)==selectedB,"controller UI target belongs to its own player's focus");a.controllers.Last=a.controllers.Mouse;check(InputApi.GetUiTarget(a)==hover,"mouse UI target is the topmost raycast result");
        a.controllers.Last=pa;selectedA.AddComponent<PlayerInventoryHUD>();
        check(InputApi.IsScope(a,InputUseScope.InventoryHud)&&!InputApi.IsScope(a,InputUseScope.World),"public scope queries gate native controller polling with the same HUD scene as declared actions");
        a.controllers.Last=a.controllers.Mouse;check(InputApi.IsScope(a,InputUseScope.World),"mouse scope follows its topmost hit rather than old controller selection");hover.AddComponent<PlayerInventoryHUD>();
        check(InputApi.IsScope(a,InputUseScope.InventoryHud)&&!InputApi.IsScope(a,InputUseScope.World),"mouse HUD hits also suppress raw world polling");
        check(!InputApi.IsScope(null,InputUseScope.World),"a scope query cannot manufacture an unowned player context");
        check(!InputApi.IsScope(new Rewired.Player{id=99999},InputUseScope.World),"unregistered input players have no gameplay use scope");
        Time.frameCount++;T17EventSystem.State=T17EventSystem.InputCateogryStates.InGameMainMap;check(!InputApi.Read(a,"fixture","Toggle").Held,"actions respect their declared interface contexts");
        GlobalStart.Instance.Mode=GlobalStart.GLOBALSTART_MODE.FRONTEND;Time.frameCount++;check(!InputApi.Read(a,"fixture","Axis").Held,"game actions do not run in the frontend");GlobalStart.Instance.Mode=GlobalStart.GLOBALSTART_MODE.IN_LEVEL;
        var localized=new GameObject("localized owner A").AddComponent<T17Text>();localized.m_bTagFound=true;
        var template=new GameObject("template owner B").AddComponent<T17Text>();T17RewiredStandaloneInputModule.m_TextToRefresh.AddRange(new[]{localized,template});Localization.SetCache("old binding");BindingRuntime.RefreshPrompts();
        check(localized.Converted==1&&template.Marked==1&&localized.Dirty==1&&template.Dirty==1&&Localization.Cache()==null,"binding/device refresh updates every registered owner's native/localized prompt and invalidates markup cache");T17RewiredStandaloneInputModule.m_TextToRefresh.Clear();
        InputApi.Reset();ExternalBindings.All.Clear();Gamer.Local.Clear();Input.Keys.Clear();KeyboardRuntime.Focused=true;
    }
    private static Joystick Pad(int id)=>new Joystick{id=id,name="Pad "+id,hardwareIdentifier="pad-"+id,hardwareTypeGuid=Guid.NewGuid(),ButtonElementIdentifiers=Enumerable.Range(0,5).Select(i=>new ControllerElementIdentifier{id=i}).ToList(),AxisElementIdentifiers=new List<ControllerElementIdentifier>{new ControllerElementIdentifier{id=10}}};
}
