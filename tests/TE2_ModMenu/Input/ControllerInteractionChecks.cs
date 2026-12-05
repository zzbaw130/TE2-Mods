using TE2_ModMenu;
using Rewired;
using UnityEngine;
using UnityEngine.EventSystems;

internal static class ControllerInteractionChecks
{
    internal static void Run(Action<bool,string> check)
    {
        var memory=new MenuFocusMemory();var events=new T17EventSystem();var row=new GameObject("hovered row");row.AddComponent<T17Button>();
        var focus=row.AddComponent<MenuFocusTarget>();focus.Configure(memory,(RectTransform)row.transform,events,true);
        focus.OnPointerEnter(new PointerEventData(events){pointerEnter=row});check(memory.Last==row,"mouse hover remembers the exact row before controller input");
        var highlight=row.transform.Children.Single().gameObject;check(highlight.activeInHierarchy,"hover has a visible row highlight");
        bool selected=false;focus.Selected=value=>selected=value;events.SetSelectedGameObject(row);focus.OnSelect(new BaseEventData());focus.OnPointerExit(new PointerEventData(events));check(highlight.activeInHierarchy&&selected,"pointer exit does not erase the controller's selected highlight");
        focus.OnDeselect(new BaseEventData());check(!highlight.activeInHierarchy,"moving away clears the previous highlight");
        int adjustments=0;focus.Adjust=d=>adjustments+=d;var left=new AxisEventData{moveDir=MoveDirection.Left};focus.OnMove(left);check(adjustments==-1&&left.Used,"left changes the focused value directly");
        var right=new AxisEventData{moveDir=MoveDirection.Right};focus.OnMove(right);check(adjustments==0&&right.Used,"right changes the focused value directly");
        var down=new AxisEventData{moveDir=MoveDirection.Down};focus.OnMove(down);check(adjustments==0&&!down.Used,"vertical navigation remains available to the native button");
        var module=new T17RewiredStandaloneInputModule{Events=events};MenuFocusMemory.Handoff(module,events,row);
        check(events.currentSelectedGameObject==row&&module.m_LastControllerSelected==row&&module.m_LastMouseHoveredObject==row&&module.ConfigUpdates==1,"device handoff updates native mouse/controller restoration references before the first submit/move");
        var pointer=new GameObject("row controls").AddComponent<MenuFocusPointer>();pointer.Target=focus;memory.Last=null;pointer.OnPointerEnter(new PointerEventData(events));check(memory.Last==row,"hovering a row's value controls remembers the same row focus");
        var rows=new List<T17Button>();foreach(var action in new[]{"category","ZoomOut","ZoomIn","Tag"}){var go=new GameObject(action);rows.Add(go.AddComponent<T17Button>());var marker=go.AddComponent<KeyboardBindingRow>();marker.Action=action;marker.Pole=Pole.Positive;marker.Minimum=50;marker.Padding=4;marker.Analog=action=="ZoomIn";}
        check(BindingListNavigation.FindFocus(rows,"ZoomIn",Pole.Positive,0)==2,"switching devices matches the action instead of jumping to the first row");
        check(BindingListNavigation.FindFocus(rows,"Removed",Pole.Positive,2)==2,"an unavailable action retains a nearby row index");
        check(BindingListNavigation.FindFocus(rows,"ZoomIn",Pole.Negative,0)==2,"a controller full axis can receive focus from either keyboard direction");
        CheckMovement(check);CheckInheritance(check);
    }
    private static void CheckMovement(Action<bool,string> check)
    {
        BindingRuntime.RestoreAll();Gamer.Local.Clear();
        ReInput.mapping.Actions.RemoveAll(a=>new[]{"Move_Horizontal","Move_Vertical","MoveMap_Horizontal","MoveMap_Vertical","Tag"}.Contains(a.name));
        foreach(var pair in new[]{(410,"Move_Horizontal"),(411,"Move_Vertical"),(412,"MoveMap_Horizontal"),(413,"MoveMap_Vertical"),(414,"Tag")})ReInput.mapping.Actions.Add(new InputAction{id=pair.Item1,name=pair.Item2,type=pair.Item1==414?InputActionType.Button:InputActionType.Axis});
        var player=new Rewired.Player{id=940,name="Movement"};var pad=new Joystick{id=94,hardwareIdentifier="native left stick",hardwareTypeGuid=Guid.NewGuid(),AxisElementIdentifiers=new List<ControllerElementIdentifier>{new(){id=10},new(){id=11}},ButtonElementIdentifiers=new List<ControllerElementIdentifier>{new(){id=1},new(){id=3}}};
        player.controllers.Joysticks.Add(pad);ReInput.controllers.Joysticks.Add(pad);
        var factory=new JoystickMap{controllerId=pad.id,categoryId=2};factory.AxisMaps.Add(new ActionElementMap{actionId=410,elementType=ControllerElementType.Axis,elementIdentifierId=10,axisRange=AxisRange.Full});factory.AxisMaps.Add(new ActionElementMap{actionId=411,elementType=ControllerElementType.Axis,elementIdentifierId=11,axisRange=AxisRange.Full,invert=true});ReInput.mapping.Factories[pad.id+"/2/0"]=factory;
        var game=new JoystickMap{controllerId=pad.id,categoryId=2};game.Elements.Add(new ActionElementMap{actionId=410,elementType=ControllerElementType.Button,elementIdentifierId=3});game.Elements.Add(new ActionElementMap{actionId=411,elementType=ControllerElementType.Button,elementIdentifierId=3});
        var map=new JoystickMap{controllerId=pad.id,categoryId=6};map.Elements.Add(new ActionElementMap{actionId=412,elementType=ControllerElementType.Button,elementIdentifierId=3});map.Elements.Add(new ActionElementMap{actionId=413,elementType=ControllerElementType.Button,elementIdentifierId=3});player.controllers.maps.All.AddRange(new[]{game,map});
        var rows=ControllerBindingRows.Build<ControllerBindingRow>(player,pad,"地图",new[]{map});var movement=rows.Where(r=>r.Visible).ToArray();
        check(movement.Length==1&&movement[0].Action=="MoveMap"&&movement[0].Locked&&movement[0].Targets.Count==2,"map movement axes form one locked setting");
        ControllerBindingStore.Set(ControllerBindingStore.Id(player,pad,"地图",map,map.Elements[0],0),new ControllerBinding{Type=ControllerElementType.Button,Element=1}.Serialize());
        var applied=ControllerBindingStore.Apply(player,map,"地图");var horizontal=applied.GetElementMaps().Single(e=>e.actionId==412);var vertical=applied.GetElementMaps().Single(e=>e.actionId==413);
        check(horizontal.elementIdentifierId==10&&vertical.elementIdentifierId==11&&vertical.invert&&horizontal.axisRange==AxisRange.Full,"map movement ignores stale overrides and uses this hardware's native left-stick axes and polarity");
        check(map.Elements[0].elementIdentifierId==3,"fixed runtime movement never mutates the user's original saved map");
        var gameRows=ControllerBindingRows.Build<ControllerBindingRow>(player,pad,"游戏",new[]{game});check(gameRows.Count(r=>r.Visible&&r.Locked)==1,"character movement is also one locked row");
        var pristine=ControllerBindingStore.Apply(player,factory,"游戏");check(pristine==null,"already-native left stick does not create an unnecessary runtime map");
    }
    private static void CheckInheritance(Action<bool,string> check)
    {
        BindingRuntime.RestoreAll();Gamer.Local.Clear();var player=new Rewired.Player{id=941,name="Map tag"};var gamer=new Gamer{m_RewiredPlayer=player};Gamer.Local.Add(gamer);
        var pad=new Joystick{id=95,hardwareIdentifier="tag pad",hardwareTypeGuid=Guid.NewGuid(),ButtonElementIdentifiers=new List<ControllerElementIdentifier>{new(){id=1},new(){id=3}}};player.controllers.Joysticks.Add(pad);ReInput.controllers.Joysticks.Add(pad);
        var game=new JoystickMap{controllerId=pad.id,categoryId=2,enabled=false};game.Elements.Add(new ActionElementMap{actionId=414,elementType=ControllerElementType.Button,elementIdentifierId=3});game.Elements.Add(new ActionElementMap{actionId=7,elementType=ControllerElementType.Button,elementIdentifierId=1});player.controllers.maps.All.Add(game);
        var keyboard=new KeyboardMap{categoryId=2,enabled=false};keyboard.Elements.Add(new ActionElementMap{actionId=414,keyCode=KeyCode.R});keyboard.Elements.Add(new ActionElementMap{actionId=7,keyCode=KeyCode.E});player.controllers.maps.All.Add(keyboard);
        T17EventSystem.State=T17EventSystem.InputCateogryStates.InGameMainMap;
        using(var legacy=InputInheritance.Register("test/legacy","地图","游戏",new[]{"Tag"},()=>true,root=>true)){BindingRuntime.Tick();check(player.controllers.maps.All.Contains(game)&&!game.enabled,"legacy keyboard inheritance does not enable controller gameplay maps");}
        ControllerBindingStore.Set(ControllerBindingStore.Id(player,pad,"游戏",game,game.Elements[0],0),new ControllerBinding{Type=ControllerElementType.Button,Element=1}.Serialize());
        using(var unified=InputApi.RegisterInputInheritance(new BepInEx.BaseUnityPlugin(),"native-map-tag",InputPage.Map,InputPage.Game,new[]{"Tag"},()=>true,root=>true)){
            BindingRuntime.Tick();var active=player.controllers.maps.All.Single(m=>m.controllerType==ControllerType.Joystick&&m.enabled);
            check(active.GetElementMaps().Length==1&&active.GetElementMaps()[0].actionId==414&&active.GetElementMaps()[0].elementIdentifierId==1,"unified map inheritance enables only Tag using the player's saved controller binding");
            check(player.controllers.maps.All.Any(m=>m.controllerType==ControllerType.Keyboard&&m.enabled&&m.GetElementMaps().Any(e=>e.actionId==414)) ,"unified inheritance retains the existing keyboard path");
        }
        BindingRuntime.Tick();check(player.controllers.maps.All.Contains(game)&&!game.enabled&&player.controllers.maps.All.Contains(keyboard)&&!keyboard.enabled,"disposing map inheritance restores both original device maps");BindingRuntime.RestoreAll();Gamer.Local.Clear();
    }
}
