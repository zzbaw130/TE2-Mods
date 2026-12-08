using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using Rewired;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

namespace TE2_ModMenu
{
    internal static class InputRouting
    {
        private sealed class NativeGesture
        {
            internal int Epoch,Frame=-1,ReleaseFrame=-1;
            internal bool Held,Blocked,Armed;
        }
        private struct PhysicalState {internal bool Held,Down;internal float Value;}
        private sealed class NativeInput {internal string Key;internal bool JoystickAxis;internal Func<PhysicalState> Read,Navigation;}
        private sealed class NavigationState
        {
            internal int Frame=-1,Epoch;
            internal readonly InputTransition Positive=new InputTransition(),Negative=new InputTransition();
            internal InputActionState PositiveState,NegativeState;
            internal float Value {get{return PositiveState.Value-NegativeState.Value;}}
        }
        private sealed class NativeLease
        {
            internal NativeInput Input;internal string Family;internal InputArea Consumer;
            internal int Epoch,Frame,ReleaseFrame=-1;internal bool Down;
        }
        private sealed class State
        {
            internal Rewired.Player Player;
            internal int Frame=-1,Revision=-1,Epoch;
            internal string Context,Device;
            internal InputArea Area;
            internal bool Common;
            internal readonly InputRouteCore Routes=new InputRouteCore();
            internal readonly List<InputRouteCore.Candidate> Candidates=new List<InputRouteCore.Candidate>();
            internal readonly Dictionary<string,InputTransition> Transitions=new Dictionary<string,InputTransition>();
            internal readonly Dictionary<string,InputActionState> Output=new Dictionary<string,InputActionState>();
            internal readonly Dictionary<string,Func<bool>> Probes=new Dictionary<string,Func<bool>>();
            internal readonly Dictionary<string,NativeGesture> Native=new Dictionary<string,NativeGesture>();
            internal readonly Dictionary<string,List<NativeInput>> Mapped=new Dictionary<string,List<NativeInput>>();
            internal readonly Dictionary<string,NativeLease> Leases=new Dictionary<string,NativeLease>();
            internal readonly List<string> RetiredLeases=new List<string>();
            internal readonly HashSet<string> MovementKeys=new HashSet<string>();
            internal bool MovementReady;
            internal readonly Dictionary<string,NavigationState> Navigation=new Dictionary<string,NavigationState>();
        }
        private static readonly Dictionary<int,State> States=new Dictionary<int,State>();
        [ThreadStatic] private static int rawDepth;
        internal static bool Enabled;
        internal static bool Raw {get{return rawDepth>0;}}
        internal static InputArea Current(Rewired.Player player){return player==null?InputArea.None:InputAreas.Current(player);}
        internal static bool IsArea(Rewired.Player player,InputArea area){return player!=null&&InputAreas.Matches(area,Current(player));}
        internal static bool Common(Rewired.Player player)
        {
            if(!KeyboardRuntime.Focused)return false;
            var start=GlobalStart.GetInstance();var gamer=InputApi.GamerFor(player);
            if(start==null||gamer==null)return false;
            var area=Current(player);
            if((area&InputArea.Menus)==0&&(start.GetMode()!=GlobalStart.GLOBALSTART_MODE.IN_LEVEL
                ||gamer.m_eCharacterSelectionStage!=Gamer.CharacterSelectionStage.EnabledInGame||T17DialogBoxManager.HasDialogsForGamer(gamer)))return false;
            var target=InputApi.GetUiTarget(player);var field=target!=null?target.GetComponent<InputField>():null;
            return field==null||!field.isFocused;
        }
        private static State Prepare(Rewired.Player player)
        {
            State s;if(!States.TryGetValue(player.id,out s)||s.Player!=player){s=new State{Player=player};States[player.id]=s;}
            var area=Current(player);string context=BindingRuntime.Context(player);
            var device=ControllerDevices.Current(player);string deviceId=device!=null?"j"+device.id:"desktop";
            bool common=Common(player);
            RefreshLeases(s);
            if(s.Frame==Time.frameCount&&s.Area==area&&s.Revision==BindingStore.Revision&&s.Common==common&&s.Device==deviceId&&s.Context==context)return s;
            if(s.Area!=area||s.Revision!=BindingStore.Revision||s.Device!=deviceId||s.Context!=context){s.Mapped.Clear();s.MovementKeys.Clear();s.MovementReady=false;}
            if(s.Area!=area||s.Revision!=BindingStore.Revision||s.Common!=common||s.Device!=deviceId||s.Context!=context)s.Epoch++;
            s.Area=area;s.Common=common;s.Context=context;s.Device=deviceId;s.Revision=BindingStore.Revision;s.Frame=Time.frameCount;
            s.Candidates.Clear();s.Output.Clear();
            foreach(var action in ExternalBindings.All)
            {
                bool eligible=common&&LifecycleControl.Enabled(action.OwnerId)&&(InputAreas.Declared(action)&area)!=0
                    &&(!action.ControllerOnly||InputApi.IsController(player));
                int priority=InputAreas.Specificity(InputAreas.Declared(action));
                var key=action.Binding;
                if(!action.ControllerOnly&&key.Key!=KeyCode.None)
                {
                    bool mouse=key.Key>=KeyCode.Mouse0&&key.Key<=KeyCode.Mouse6;
                    bool assigned=mouse?player.controllers.hasMouse:player.controllers.ContainsController(ControllerType.Keyboard,0);
                    bool held=assigned&&Input.GetKey(key.Key),down=assigned&&Input.GetKeyDown(key.Key),modifiers=key.ModifiersHeld();
                    s.Probes["k:"+(int)key.Key]=delegate{return (mouse?player.controllers.hasMouse:player.controllers.ContainsController(ControllerType.Keyboard,0))&&Input.GetKey(key.Key);};
                    int specificity=0;for(int bits=(int)key.Modifiers;bits!=0;bits&=bits-1)specificity++;
                    s.Candidates.Add(new InputRouteCore.Candidate{Key="k:"+(int)key.Key,Action=action.Id,
                        PhysicalHeld=held,Down=down,Value=held&&modifiers?1:0,Eligible=eligible&&assigned&&modifiers&&!s.Leases.ContainsKey("k:"+(int)key.Key),Priority=specificity*1024+priority});
                }
                foreach(var pad in player.controllers.Joysticks)
                {
                    var binding=InputApi.ControllerBinding(player,pad,action);if(!binding.Bound)continue;
                    s.Probes[ControllerKey(pad.id,binding)]=delegate{
                        float probe;bool edge;InputApi.ReadController(pad,binding,InputValueKind.Button,out probe,out edge);return Math.Abs(probe)>=.35f;
                    };
                    float value;bool down;InputApi.ReadController(pad,binding,action.Kind,out value,out down);
                    string physical=ControllerKey(pad.id,binding);
                    s.Candidates.Add(new InputRouteCore.Candidate{Key=physical,Action=action.Id,
                        PhysicalHeld=Math.Abs(value)>=(s.Routes.Held(physical)?.35f:.5f),Down=down,Value=value,
                        Analog=binding.Type==ControllerElementType.Axis,Eligible=eligible&&!s.Leases.ContainsKey(physical),Priority=priority});
                }
            }
            // Keep tracking a remapped or removed key until it returns to neutral.
            // Otherwise its later pointer/native release could escape consumption.
            var currentKeys=new HashSet<string>();foreach(var candidate in s.Candidates)currentKeys.Add(candidate.Key);
            foreach(var probe in s.Probes)if(!currentKeys.Contains(probe.Key))s.Candidates.Add(new InputRouteCore.Candidate{Key=probe.Key,PhysicalHeld=probe.Value()});
            s.Routes.Prepare(Time.frameCount,s.Epoch,s.Candidates);return s;
        }
        internal static InputActionState Read(Rewired.Player player,ExternalBinding action)
        {
            if(player==null||action==null||!ReInput.isReady)return new InputActionState();
            var s=Prepare(player);InputActionState output;if(s.Output.TryGetValue(action.Id,out output))return output;
            bool available=s.Common&&LifecycleControl.Enabled(action.OwnerId)&&(InputAreas.Declared(action)&s.Area)!=0
                &&(!action.ControllerOnly||InputApi.IsController(player));
            float value=0;bool down=false,blocked=false,owned=false;
            foreach(var c in s.Candidates)if(c.Action==action.Id)
            {
                if(s.Leases.ContainsKey(c.Key)){blocked=true;continue;}
                if(s.Routes.AllowsValue(c.Key,action.Id)){if(Math.Abs(c.Value)>Math.Abs(value))value=c.Value;down|=c.Down;owned=true;}
                else if(s.Routes.Cancelled(c.Key))blocked=true;
            }
            InputTransition transition;if(!s.Transitions.TryGetValue(action.Id,out transition)){transition=new InputTransition();s.Transitions.Add(action.Id,transition);}
            output=transition.Sample(value,down,available&&(!blocked||owned),s.Revision);s.Output[action.Id]=output;return output;
        }
        private static string ControllerKey(int id,ControllerBinding binding){return "j:"+id+":"+(int)binding.Type+":"+binding.Element;}
        private static List<NativeInput> Mapped(State s,string name)
        {
            List<NativeInput> result;if(s.Mapped.TryGetValue(name,out result))return result;
            result=new List<NativeInput>();s.Mapped.Add(name,result);
            var action=ReInput.mapping.GetAction(name);if(action==null)return result;
            foreach(var map in s.Player.controllers.maps.GetAllMaps())if(map.enabled)foreach(var element in map.GetElementMaps()){
                if(element.actionId!=action.id)continue;
                if(map.controllerType==ControllerType.Joystick){
                    var binding=ControllerBinding.From(element);
                    foreach(var pad in s.Player.controllers.Joysticks)if(pad.id==map.controllerId){
                        var source=pad;
                        float contribution=binding.Type==ControllerElementType.Axis&&binding.Range==AxisRange.Full?1:element.axisContribution==Pole.Negative?-1:1;
                        result.Add(new NativeInput{Key=ControllerKey(pad.id,binding),JoystickAxis=binding.Type==ControllerElementType.Axis,Navigation=delegate{
                            if(!s.Player.controllers.Joysticks.Contains(source)||!binding.Available(source))return new PhysicalState();
                            float value;bool down;InputApi.ReadController(source,binding,InputValueKind.Axis,out value,out down);
                            return new PhysicalState{Value=value*contribution,Down=down};
                        },Read=delegate{
                            if(!s.Player.controllers.Joysticks.Contains(source)||!binding.Available(source))return new PhysicalState();
                            float value;bool down;InputApi.ReadController(source,binding,InputValueKind.Button,out value,out down);
                            return new PhysicalState{Held=Math.Abs(value)>=.35f,Down=down};
                        }});
                    }
                }else{
                    var key=BindingRuntime.From(element,map.controllerType);if(key.Key==KeyCode.None)continue;
                    bool mouse=map.controllerType==ControllerType.Mouse;
                    float contribution=element.axisContribution==Pole.Negative?-1:1;
                    result.Add(new NativeInput{Key="k:"+(int)key.Key,Navigation=delegate{
                        bool assigned=mouse?s.Player.controllers.hasMouse:s.Player.controllers.ContainsController(ControllerType.Keyboard,0);
                        bool modifiers=key.ModifiersHeld();
                        return new PhysicalState{Value=assigned&&modifiers&&Input.GetKey(key.Key)?contribution:0,Down=assigned&&modifiers&&Input.GetKeyDown(key.Key)};
                    },Read=delegate{
                        bool assigned=mouse?s.Player.controllers.hasMouse:s.Player.controllers.ContainsController(ControllerType.Keyboard,0);
                        return new PhysicalState{Held=assigned&&Input.GetKey(key.Key),Down=assigned&&Input.GetKeyDown(key.Key)};
                    }});
                }
            }
            return result;
        }
        private static bool HudDirection(State s,string action)
        {return s.Area==InputArea.InventoryHud&&(action=="UIHorizontal"||action=="UIVertical"||action=="UI_Horizontal"||action=="UI_Vertical");}
        private static bool ReservedForMovement(State s,string action,string key)
        {
            if(!HudDirection(s,action))return false;
            if(!s.MovementReady){
                foreach(string move in new[]{"Move_Horizontal","Move_Vertical"})foreach(var input in Mapped(s,move))
                    if(input.JoystickAxis)s.MovementKeys.Add(input.Key);
                s.MovementReady=true;
            }
            return s.MovementKeys.Contains(key);
        }
        private static NavigationState HudNavigation(State s,string action)
        {
            if(!HudDirection(s,action))return null;
            var inputs=Mapped(s,action);bool affected=false;
            foreach(var input in inputs)if(ReservedForMovement(s,action,input.Key)){affected=true;break;}
            if(!affected)return null;
            NavigationState state;if(!s.Navigation.TryGetValue(action,out state)){state=new NavigationState();s.Navigation.Add(action,state);}
            if(state.Frame==Time.frameCount&&state.Epoch==s.Epoch)return state;
            float positive=0,negative=0;bool positiveDown=false,negativeDown=false;
            foreach(var input in inputs){
                if(ReservedForMovement(s,action,input.Key))continue;
                var value=input.Navigation();
                if(value.Value>0){positive=Math.Max(positive,value.Value);positiveDown|=value.Down;}
                if(value.Value<0){negative=Math.Min(negative,value.Value);negativeDown|=value.Down;}
            }
            float axis=Math.Max(-1,Math.Min(1,positive+negative));
            state.PositiveState=state.Positive.Sample(Math.Max(0,axis),positiveDown,true,s.Epoch);
            state.NegativeState=state.Negative.Sample(Math.Max(0,-axis),negativeDown,true,s.Epoch);
            state.Frame=Time.frameCount;state.Epoch=s.Epoch;return state;
        }
        private static void RefreshLeases(State s)
        {
            s.RetiredLeases.Clear();
            foreach(var pair in s.Leases){
                var lease=pair.Value;if(lease.Frame==Time.frameCount)continue;var input=lease.Input.Read();
                bool fresh=input.Down&&(!lease.Down||Time.frameCount>lease.Frame+1);
                if(fresh||lease.ReleaseFrame>=0&&Time.frameCount>lease.ReleaseFrame)s.RetiredLeases.Add(pair.Key);
                else if(!input.Held)lease.ReleaseFrame=Time.frameCount;
                lease.Frame=Time.frameCount;lease.Down=input.Down;
            }
            foreach(string key in s.RetiredLeases)s.Leases.Remove(key);
        }
        private static bool NativeClaims(State s,string action,InputArea consumer)
        {
            if(s.Leases.Count==0)return false;
            foreach(var input in Mapped(s,action)){
                if(ReservedForMovement(s,action,input.Key))continue;
                NativeLease lease;if(!s.Leases.TryGetValue(input.Key,out lease))continue;
                if(consumer==InputArea.None||lease.Epoch!=s.Epoch||lease.Family!=Family(action)
                    ||(lease.Consumer&InputAreas.Expand(consumer)&s.Area)==0)return true;
            }
            return false;
        }
        private static void ClaimNative(State s,string action,InputArea consumer)
        {
            foreach(var input in Mapped(s,action)){
                if(ReservedForMovement(s,action,input.Key))continue;
                // A native tap/hold companion uses the custom action's existing
                // ownership and must not cancel that owning custom action.
                if(s.Routes.Blocks(input.Key))continue;
                var physical=input.Read();if(!physical.Held&&!physical.Down)continue;
                NativeLease lease;if(s.Leases.TryGetValue(input.Key,out lease))continue;
                s.Leases.Add(input.Key,new NativeLease{Input=input,Family=Family(action),Consumer=InputAreas.Expand(consumer),Epoch=s.Epoch,Frame=Time.frameCount,Down=physical.Down});
            }
        }
        private static bool CustomClaims(State state,string nativeAction,bool allowTap)
        {
            var action=ReInput.mapping.GetAction(nativeAction);if(action==null)return false;
            foreach(var map in state.Player.controllers.maps.GetAllMaps())
            {
                if(!map.enabled)continue;
                foreach(var element in map.GetElementMaps())
                {
                    if(element.actionId!=action.id)continue;string key;
                    if(map.controllerType==ControllerType.Joystick)key=ControllerKey(map.controllerId,ControllerBinding.From(element));
                    else{var desktop=BindingRuntime.From(element,map.controllerType);if(desktop.Key==KeyCode.None)continue;key="k:"+(int)desktop.Key;}
                    if(ReservedForMovement(state,nativeAction,key))continue;
                    if(!state.Routes.Blocks(key))continue;
                    bool companion=false;
                    if(allowTap)foreach(var candidate in state.Candidates)if(candidate.Key==key&&state.Routes.Allows(key,candidate.Action))
                    {var owner=InputApi.Find(candidate.Action);if(owner!=null&&owner.Kind==InputValueKind.Tap)companion=true;}
                    if(!companion)return true;
                }
            }
            return false;
        }
        private static bool FreshPhysicalPress(State s,string nativeAction)
        {
            var action=ReInput.mapping.GetAction(nativeAction);if(action==null)return false;
            foreach(var map in s.Player.controllers.maps.GetAllMaps())if(map.enabled)foreach(var element in map.GetElementMaps()){
                if(element.actionId!=action.id)continue;
                if(map.controllerType==ControllerType.Joystick){
                    foreach(var pad in s.Player.controllers.Joysticks)if(pad.id==map.controllerId){float value;bool down;InputApi.ReadController(pad,ControllerBinding.From(element),InputValueKind.Button,out value,out down);if(down)return true;}
                }else{
                    var key=BindingRuntime.From(element,map.controllerType);
                    bool mouse=key.Key>=KeyCode.Mouse0&&key.Key<=KeyCode.Mouse6;
                    if((mouse?s.Player.controllers.hasMouse:s.Player.controllers.ContainsController(ControllerType.Keyboard,0))&&key.Key!=KeyCode.None&&Input.GetKeyDown(key.Key)&&key.ModifiersHeld())return true;
                }
            }
            return false;
        }
        private static bool WorldAction(string action)
        {switch(action){case "PrimaryInteraction":case "Pickup":case "Open":case "SecondaryInteraction":case "TertiaryInteraction":case "Use":case "Attack":case "Block":case "StopInteraction":case "CombatTargetting":case "Tag":case "ShowNamePlates":return true;default:return false;}}
        private static bool Shortcut(string action)
        {return action=="Open Ingame Menu"||action=="Hotkey_CraftingMenu"||action=="Hotkey_Journal"||action=="OpenMainMap"||action=="Pause";}
        private static bool ShortcutHeld(Rewired.Player player)
        {
            if(!InputApi.IsController(player))return false;
            foreach(string action in new[]{"Open Ingame Menu","Hotkey_CraftingMenu","Hotkey_Journal","OpenMainMap","Pause"})
                if(RawButton(player,action,0)||RawButton(player,action,1)||RawButton(player,action,2))return true;
            return false;
        }
        private static bool UiAction(string action){return action.StartsWith("UI",StringComparison.Ordinal)||BindingPolicy.Navigation(action)||action=="Cancel"||action=="Close";}
        private static bool NativeAllowed(State s,string action,InputArea consumer)
        {
            if(!KeyboardRuntime.Focused||s.Area==InputArea.BindingCapture)return false;
            var target=InputApi.GetUiTarget(s.Player);var field=target!=null?target.GetComponent<InputField>():null;
            if(field!=null&&field.isFocused)return UiAction(action);
            var area=s.Area;
            if(consumer!=InputArea.None){
                if(consumer==InputArea.InventoryHud&&area==InputArea.World&&(action=="HUD_CycleLeft"||action=="HUD_CycleRight"||action=="CombatTargetting"))return true;
                return InputAreas.Matches(consumer,area);
            }
            // Frontend has native actions beyond UI_*; preserve its native
            // fallback while still consuming an explicitly routed custom key.
            if(area==InputArea.Frontend)return true;
            if(area==InputArea.Dialog||area==InputArea.Pause)return UiAction(action)||action=="Pause";
            // Movement maps are independently enabled by the native game or an
            // existing mapping inheritance feature. UI focus does not freeze them.
            if(action=="Move_Horizontal"||action=="Move_Vertical"||action=="Walk")return true;
            if(!InputApi.IsController(s.Player)&&Shortcut(action))return true;
            if((area&InputArea.ItemTooltip)!=0)return false;
            if(area==InputArea.InventoryHud)return !WorldAction(action)&&!action.StartsWith("CombatTarget_",StringComparison.Ordinal);
            if((area&InputArea.Panels)!=0)return !WorldAction(action)&&!action.StartsWith("CombatTarget_",StringComparison.Ordinal);
            if(area==InputArea.Map)return BindingPolicy.MapAction(action)||BindingPolicy.MapCommon(action)||action=="Tag"||UiAction(action);
            if(area==InputArea.Minigame)return BindingPolicy.MiniAction(action)||action=="Pause"||UiAction(action);
            if(WorldAction(action)&&ShortcutHeld(s.Player))return false;
            return true;
        }
        private static string Family(string action)
        {return action=="UI_Cancel"||action=="UI_Close"||action=="Cancel"||action=="Close"?"close":action=="UI_Drop"||action=="UI_PutIntoHidden"?"secondary":action;}
        internal static InputActionState ReadNative(Rewired.Player player,string action,InputArea consumer,bool negative=false)
        {
            if(player==null||!ReInput.isReady)return new InputActionState();
            var s=Prepare(player);bool down=RawButton(player,action,0,negative),held=RawButton(player,action,1,negative),up=RawButton(player,action,2,negative);
            var navigation=HudNavigation(s,action);
            if(navigation!=null){var value=negative?navigation.NegativeState:navigation.PositiveState;down=value.Down;held=value.Held;up=value.Up;}
            bool gestureDown=down,gestureHeld=held,gestureUp=up;
            // Aliases share release protection. Reading an idle alias must not
            // reset another alias while its physical return key is still held.
            string[] aliases=Family(action)=="close"?new[]{"UI_Cancel","UI_Close","Cancel","Close"}:Family(action)=="secondary"?new[]{"UI_Drop","UI_PutIntoHidden"}:null;
            if(!negative&&aliases!=null)foreach(var alias in aliases){if(ReInput.mapping.GetAction(alias)==null)continue;gestureDown|=RawButton(player,alias,0);gestureHeld|=RawButton(player,alias,1);gestureUp|=RawButton(player,alias,2);}
            string family=(negative?"negative:":"")+Family(action);NativeGesture gesture;
            if(!s.Native.TryGetValue(family,out gesture)){gesture=new NativeGesture{Epoch=s.Epoch};s.Native.Add(family,gesture);if(gestureHeld&&!gestureDown)gesture.Blocked=true;}
            // Consumers can stop polling while hidden. A real new hardware edge
            // after that gap ends the old gesture; enabling a map over a held
            // button does not count as a physical press.
            if(gestureDown&&gesture.Frame!=Time.frameCount){
                bool fresh=FreshPhysicalPress(s,action);
                if(!fresh&&!negative&&aliases!=null)foreach(var alias in aliases)fresh|=FreshPhysicalPress(s,alias);
                if(fresh){gesture.Blocked=false;gesture.Held=false;gesture.Armed=false;gesture.Epoch=s.Epoch;}
            }
            if(gesture.Epoch!=s.Epoch&&(gesture.Held||gestureHeld||gestureUp))gesture.Blocked=true;
            if(!gestureHeld&&!gestureDown&&!gestureUp)gesture.Blocked=false;
            if(gestureDown||gestureHeld)gesture.Armed=true;
            bool validUp=gesture.Armed||gesture.ReleaseFrame==Time.frameCount;
            if(gestureUp&&gesture.Armed){gesture.ReleaseFrame=Time.frameCount;gesture.Armed=false;}
            gesture.Epoch=s.Epoch;gesture.Held=gestureHeld;gesture.Frame=Time.frameCount;
            bool allowTap=consumer!=InputArea.None&&action=="UI_Drop";
            if(consumer!=InputArea.None&&!s.Common||gesture.Blocked||!NativeAllowed(s,action,consumer)||CustomClaims(s,action,allowTap)||NativeClaims(s,action,consumer))return new InputActionState();
            if(consumer!=InputArea.None&&(down||held))ClaimNative(s,action,consumer);
            return new InputActionState{Down=down,Held=held,Up=up&&validUp,Value=held?1:0};
        }
        internal static bool FilterButton(Rewired.Player player,string action,int phase,bool original,bool negative=false)
        {
            if(!Enabled||Raw||!ReInput.isReady||player==null)return original;
            // Recording is modal in frontend settings too, including system UI
            // players that do not belong to an enabled in-level Gamer.
            if(InputAreas.Exclusive!=InputArea.None)return false;
            if(InputApi.GamerFor(player)==null)return original;
            var start=GlobalStart.GetInstance();if(start==null||start.GetMode()!=GlobalStart.GLOBALSTART_MODE.IN_LEVEL&&(Current(player)&InputArea.Menus)==0)return original;
            var state=ReadNative(player,action,InputArea.None,negative);
            return (original||HudNavigation(Prepare(player),action)!=null)&&(phase==0?state.Down:phase==1?state.Held:state.Up);
        }
        internal static float FilterAxis(Rewired.Player player,string action,float original)
        {
            if(!Enabled||Raw||!ReInput.isReady||player==null)return original;
            if(InputAreas.Exclusive!=InputArea.None)return 0;
            if(InputApi.GamerFor(player)==null)return original;
            var start=GlobalStart.GetInstance();if(start==null||start.GetMode()!=GlobalStart.GLOBALSTART_MODE.IN_LEVEL&&(Current(player)&InputArea.Menus)==0)return original;
            var s=Prepare(player);if(!NativeAllowed(s,action,InputArea.None)||CustomClaims(s,action,false)||NativeClaims(s,action,InputArea.None))return 0;
            var navigation=HudNavigation(s,action);return navigation!=null?navigation.Value:original;
        }
        internal static Vector2 RightStick(Rewired.Player player,InputArea consumer)
        {
            if(player==null||!Common(player))return Vector2.zero;
            var area=Current(player);
            if(!InputAreas.Matches(consumer,area)&&!(consumer==InputArea.InventoryHud&&area==InputArea.World))return Vector2.zero;
            return GamepadStick.Read(player);
        }
        internal static bool PointerAllowed(T17Button button,PointerEventData data)
        {
            if(!Enabled)return true;
            if(InputAreas.Exclusive!=InputArea.None)return false;
            if(data==null)return true;
            var key=data.button==PointerEventData.InputButton.Left?KeyCode.Mouse0:data.button==PointerEventData.InputButton.Right?KeyCode.Mouse1:KeyCode.Mouse2;
            foreach(var gamer in Gamer.GetLocalGamers())
            {
                var player=gamer!=null?gamer.m_RewiredPlayer:null;if(player==null||!player.controllers.hasMouse)continue;
                var target=InputApi.GetUiTarget(player);if(target==null||target.GetComponentInParent<T17Button>()!=button)continue;
                var state=Prepare(player);string physical="k:"+(int)key;
                if(state.Routes.Blocks(physical)||state.Leases.ContainsKey(physical))return false;
            }
            return true;
        }
        private static bool RawButton(Rewired.Player player,string action,int phase,bool negative=false)
        {
            rawDepth++;
            try{if(negative)return phase==0?player.GetNegativeButtonDown(action):phase==1?player.GetNegativeButton(action):player.GetNegativeButtonUp(action);return phase==0?player.GetButtonDown(action):phase==1?player.GetButton(action):player.GetButtonUp(action);}
            finally{rawDepth--;}
        }
        internal static void Reset(){States.Clear();}
    }
    [HarmonyPatch]
    internal static class RoutedButtonPatches
    {
        private static IEnumerable<MethodBase> TargetMethods()
        {foreach(string name in new[]{"GetButtonDown","GetButton","GetButtonUp","GetNegativeButtonDown","GetNegativeButton","GetNegativeButtonUp"})foreach(var argument in new[]{typeof(string),typeof(int)}){var method=AccessTools.Method(typeof(Rewired.Player),name,new[]{argument});if(method==null)throw new MissingMethodException(name);yield return method;}}
        private static void Postfix(Rewired.Player __instance,object __0,MethodBase __originalMethod,ref bool __result)
        {string action=__0 as string;if(action==null){var mapped=ReInput.mapping.GetAction((int)__0);if(mapped==null)return;action=mapped.name;}__result=InputRouting.FilterButton(__instance,action,__originalMethod.Name.EndsWith("Down",StringComparison.Ordinal)?0:__originalMethod.Name.EndsWith("Up",StringComparison.Ordinal)?2:1,__result,__originalMethod.Name.StartsWith("GetNegative",StringComparison.Ordinal));}
    }
    [HarmonyPatch]
    internal static class RoutedAxisPatches
    {
        private static IEnumerable<MethodBase> TargetMethods()
        {foreach(string name in new[]{"GetAxis","GetAxisRaw"})foreach(var argument in new[]{typeof(string),typeof(int)}){var method=AccessTools.Method(typeof(Rewired.Player),name,new[]{argument});if(method==null)throw new MissingMethodException(name);yield return method;}}
        private static void Postfix(Rewired.Player __instance,object __0,ref float __result)
        {string action=__0 as string;if(action==null){var mapped=ReInput.mapping.GetAction((int)__0);if(mapped==null)return;action=mapped.name;}__result=InputRouting.FilterAxis(__instance,action,__result);}
    }
    internal static class RoutedUiPatches
    {
        [HarmonyPrefix,HarmonyPatch(typeof(CraftingMenu),"Update")]
        private static bool Craft(CraftingMenu __instance)
        {
            if(!InputRouting.IsArea(__instance.CurrentGamePlayer!=null&&__instance.CurrentGamePlayer.m_Gamer!=null?__instance.CurrentGamePlayer.m_Gamer.m_RewiredPlayer:null,InputArea.ItemTooltip))return true;
            var native=Traverse.Create(__instance);native.Field("m_CurrentClickedRecipeID").SetValue(-1);native.Field("m_HoldToCraftTime").SetValue(0f);
            var tooltip=native.Field("m_TooltipToShow").GetValue<CraftingTooltip>();if(tooltip!=null&&tooltip.m_HoldToCraftBar!=null)tooltip.m_HoldToCraftBar.value=0;
            return false;
        }
    }
}
