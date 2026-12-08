using System;
using System.Collections.Generic;
using BepInEx;
using BepInEx.Configuration;
using Rewired;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using HarmonyLib;

namespace TE2_ModMenu
{
    public sealed class InputActionOptions
    {
        public string Id {get;set;}
        public string Name {get;set;}
        public InputPage Page {get;set;}
        public InputPage[] Contexts {get;set;}
        public InputArea ActiveIn {get;set;}
        public KeyboardShortcut KeyboardDefault {get;set;}
        /// <summary>Optional native action or gamepad: semantic default; null means unbound.</summary>
        public string ControllerDefault {get;set;}
        public InputValueKind Kind {get;set;}
        public string[] SharedInputWith {get;set;}
        public InputUseScope Scopes {get;set;}
        public bool ControllerOnly {get;set;}
    }
    public sealed class InputActionEvent
    {
        public Gamer Gamer {get;internal set;}
        public Rewired.Player Player {get;internal set;}
        public InputActionState State {get;internal set;}
    }
    /// <summary>One logical action, independent keyboard/mouse and per-player controller bindings.</summary>
    public static class InputApi
    {
        private sealed class Target {internal T17EventSystem Events;internal PointerEventData Pointer;internal readonly List<RaycastResult> Hits=new List<RaycastResult>();}
        private static readonly Dictionary<int,Target> Targets=new Dictionary<int,Target>();
        private sealed class Physical {internal string Id,Raw,Context;internal int Revision=-1;internal ControllerBinding Value;}
        private sealed class PlayerBindings {internal Rewired.Player Player;internal readonly Dictionary<Joystick,Dictionary<string,Physical>> Controllers=new Dictionary<Joystick,Dictionary<string,Physical>>();}
        private static readonly Dictionary<int,PlayerBindings> PhysicalBindings=new Dictionary<int,PlayerBindings>();
        public static void Register(BaseUnityPlugin owner,InputActionOptions options,Action<InputActionEvent> pressed=null)
        {
            if(owner==null||options==null)throw new ArgumentNullException("owner/options");
            if(!Enum.IsDefined(typeof(InputValueKind),options.Kind))throw new ArgumentException("Unknown input value kind.");
            ControllerDefaults.Validate(options.ControllerDefault);
            ActionScopes.Validate(options.Scopes);
            var contexts=new List<KeyboardPage>();if(options.Contexts!=null)foreach(var page in options.Contexts)contexts.Add((KeyboardPage)page);
            var pageType=(KeyboardPage)options.Page;
            ExternalBindings.Add(new ExternalBinding{Id=owner.Info.Metadata.GUID+"/"+ExternalBindings.Identifier(options.Id),Name=options.Name??options.Id,OwnerName=owner.Info.Metadata.Name,
                Page=ExternalBindings.Context(pageType),Contexts=options.ActiveIn!=InputArea.None?InputAreas.Contexts(options.ActiveIn):ExternalBindings.Contexts(pageType,contexts.ToArray()),Default=ExternalBindings.From(options.KeyboardDefault),
                ControllerDefault=options.ControllerDefault,Kind=options.Kind,Scopes=options.Scopes,ActiveIn=options.ActiveIn,ControllerOnly=options.ControllerOnly,SharedInputWith=options.SharedInputWith,PlayerPressed=pressed,PollOnly=pressed==null});
        }
        internal static ExternalBinding Find(string fullId){foreach(var action in ExternalBindings.All)if(action.Id==fullId)return action;return null;}
        private static ExternalBinding Find(string pluginId,string actionId)
        {
            if(pluginId==null||actionId==null)return Find((pluginId??string.Empty)+"/"+(actionId??string.Empty));
            foreach(var action in ExternalBindings.All)if(action.OwnerId==pluginId&&action.Id.Length==pluginId.Length+1+actionId.Length
                &&string.CompareOrdinal(action.Id,pluginId.Length+1,actionId,0,actionId.Length)==0)return action;
            return null;
        }
        public static bool IsContext(Rewired.Player player,InputPage page){return KeyboardApi.IsContext(player,(KeyboardPage)page);}
        public static bool IsController(Rewired.Player player){return ControllerDevices.Current(player)!=null;}
        /// <summary>Current UI use scope, shared with declared-action polling. Raw native polling must check this too.</summary>
        public static bool IsScope(Rewired.Player player,InputUseScope scope)
        {return player!=null&&ReInput.isReady&&GamerFor(player)!=null&&ActionScopes.Overlap(scope,ActionScopes.Current(player));}
        /// <summary>Calibrated, hardware-resolved right stick of this player's active gamepad; up is positive Y.</summary>
        public static Vector2 ReadRightStick(Rewired.Player player){return InputRouting.RightStick(player,InputArea.All);}
        public static string[] GetNativeInputIds(){return NativeInputRules.Ids();}
        public static InputArea GetNativeInputAreas(string id){return NativeInputRules.Areas(id);}
        public static Vector2 ReadRightStick(Rewired.Player player,InputArea area){return InputRouting.RightStick(player,area);}
        public static bool IsArea(Rewired.Player player,InputArea area){return player!=null&&ReInput.isReady&&InputRouting.IsArea(player,area);}
        public static bool IsArea(Player player,InputArea area){return player!=null&&player.m_Gamer!=null&&IsArea(player.m_Gamer.m_RewiredPlayer,area);}
        public static InputArea CurrentArea(Rewired.Player player){return InputRouting.Current(player);}
        public static InputActionState ReadNative(Rewired.Player player,string action,InputArea area){return InputRouting.ReadNative(player,action,area);}
        public static bool Button(Rewired.Player player,string action,InputArea area){return ReadNative(player,action,area).Held;}
        public static bool ButtonDown(Rewired.Player player,string action,InputArea area){return ReadNative(player,action,area).Down;}
        public static bool ButtonUp(Rewired.Player player,string action,InputArea area){return ReadNative(player,action,area).Up;}
        /// <summary>Synchronize the owning event system and native device-switch focus caches.</summary>
        public static void FocusUi(Rewired.Player player,GameObject target)
        {
            if(player==null)return;
            var gamer=GamerFor(player);var manager=T17EventSystemsManager.Instance;var events=manager!=null&&gamer!=null?manager.GetEventSystemForGamer(gamer):null;if(events==null)return;
            var module=events.m_RewiredInputModule as T17RewiredStandaloneInputModule;
            if(target!=null){if(!target.activeInHierarchy)return;if(module!=null)MenuFocusMemory.Handoff(module,events,target);events.SetSelectedGameObject(target,true);}
            else{
                if(module!=null){AccessTools.Field(typeof(T17RewiredStandaloneInputModule),"m_LastMouseHoveredObject").SetValue(module,null);AccessTools.Field(typeof(T17RewiredStandaloneInputModule),"m_LastControllerSelected").SetValue(module,null);}
                events.ForceDeselectSelectionObject();
            }
        }
        /// <summary>Inherit native actions and saved mappings on keyboard/mouse and controllers. Dispose when the feature stops.</summary>
        public static IDisposable RegisterInputInheritance(BaseUnityPlugin owner,string id,InputPage target,InputPage source,string[] actions,Func<bool> enabled,Func<InGameRootMenu,bool> available)
        {
            if(owner==null||enabled==null)throw new ArgumentNullException("owner/enabled");
            return InputInheritance.Register(owner.Info.Metadata.GUID+"/"+ExternalBindings.Identifier(id),ExternalBindings.Context((KeyboardPage)target),ExternalBindings.Context((KeyboardPage)source),actions,
                delegate{return owner!=null&&owner.isActiveAndEnabled&&LifecycleControl.Enabled(owner.Info.Metadata.GUID)&&enabled();},available,true);
        }
        /// <summary>Topmost mouse UI hit or the owning controller player's selected object. Business code resolves its own component/ownership.</summary>
        public static GameObject GetUiTarget(Rewired.Player player)
        {
            if(player==null||!ReInput.isReady)return null;var gamer=GamerFor(player);var manager=T17EventSystemsManager.Instance;var events=manager!=null&&gamer!=null?manager.GetEventSystemForGamer(gamer):null;if(events==null)return null;
            if(IsController(player)||!player.controllers.hasMouse||player.controllers.Mouse==null)return events.currentSelectedGameObject;
            Target target;if(!Targets.TryGetValue(player.id,out target)){target=new Target();Targets.Add(player.id,target);}
            if(target.Events!=events){target.Events=events;target.Pointer=new PointerEventData(events);}target.Pointer.position=player.controllers.Mouse.screenPosition;target.Hits.Clear();events.RaycastAll(target.Pointer,target.Hits);
            return target.Hits.Count>0?target.Hits[0].gameObject:null;
        }
        public static InputActionState Read(Rewired.Player player,string pluginId,string actionId)
        {return InputRouting.Read(player,Find(pluginId,actionId));}
        internal static bool Available(Rewired.Player player,ExternalBinding action)
        {return player!=null&&action!=null&&ReInput.isReady&&InputRouting.Common(player)&&LifecycleControl.Enabled(action.OwnerId)&&(!action.ControllerOnly||IsController(player))&&(InputAreas.Declared(action)&InputRouting.Current(player))!=0;}
        internal static Gamer GamerFor(Rewired.Player player)
        {var gamers=Gamer.GetAllGamers();for(int i=gamers.Length-1;i>=0;i--){var gamer=gamers[i];if(gamer!=null&&gamer.IsLocal()&&gamer.m_RewiredPlayer==player)return gamer;}return null;}
        internal static string ControllerId(Rewired.Player player,Joystick joystick,ExternalBinding action)
        {return PhysicalFor(player,joystick,action).Id;}
        private static Physical PhysicalFor(Rewired.Player player,Joystick joystick,ExternalBinding action)
        {
            PlayerBindings owner;if(!PhysicalBindings.TryGetValue(player.id,out owner)||owner.Player!=player){owner=new PlayerBindings{Player=player};PhysicalBindings[player.id]=owner;}
            Dictionary<string,Physical> actions;if(!owner.Controllers.TryGetValue(joystick,out actions)){actions=new Dictionary<string,Physical>();owner.Controllers.Add(joystick,actions);}
            Physical result;if(!actions.TryGetValue(action.Id,out result)){result=new Physical{Id=ControllerBindingStore.Profile(player,joystick)+"/"+action.Page+"/mods/"+action.Id};actions.Add(action.Id,result);}return result;
        }
        internal static ControllerBinding ControllerDefault(Rewired.Player player,Joystick joystick,ExternalBinding action)
        {
            if(string.IsNullOrEmpty(action.ControllerDefault)||action.ControllerDefault=="None")return TE2_ModMenu.ControllerBinding.Empty();
            if(action.ControllerDefault.StartsWith(ControllerDefaults.Prefix,StringComparison.Ordinal))return ControllerDefaults.Resolve(player,joystick,action.ControllerDefault.Substring(ControllerDefaults.Prefix.Length));
            var native=ReInput.mapping.GetAction(action.ControllerDefault);if(native==null)return TE2_ModMenu.ControllerBinding.Empty();
            ActionElementMap fallback=null;
            foreach(var map in player.controllers.maps.GetAllMaps())if(map.controllerType==ControllerType.Joystick&&map.controllerId==joystick.id)
                foreach(var element in map.GetElementMaps())if(element.actionId==native.id){if(map.enabled)return TE2_ModMenu.ControllerBinding.From(element);if(fallback==null)fallback=element;}
            return fallback!=null?TE2_ModMenu.ControllerBinding.From(fallback):TE2_ModMenu.ControllerBinding.Empty();
        }
        internal static ControllerBinding ControllerBinding(Rewired.Player player,Joystick joystick,ExternalBinding action)
        {
            var cache=PhysicalFor(player,joystick,action);string raw=ControllerBindingStore.Raw(cache.Id),context=BindingRuntime.Context(player);
            if(cache.Value!=null&&cache.Raw==raw&&cache.Context==context&&cache.Revision==BindingStore.Revision)return cache.Value;
            ControllerBinding result;cache.Value=raw!="native"&&raw!="inherit"&&TE2_ModMenu.ControllerBinding.TryParse(raw,out result)?result:ControllerDefault(player,joystick,action);
            cache.Raw=raw;cache.Context=context;cache.Revision=BindingStore.Revision;return cache.Value;
        }
        internal static void ReadController(Joystick joystick,ControllerBinding binding,InputValueKind kind,out float value,out bool down)
        {
            value=0;down=false;if(!binding.Bound||!binding.Available(joystick))return;
            if(binding.Type==ControllerElementType.Button){value=joystick.GetButtonById(binding.Element)?1:0;down=joystick.GetButtonDownById(binding.Element);return;}
            value=joystick.GetAxisById(binding.Element);float previous=joystick.GetAxisPrevById(binding.Element);if(binding.Invert){value=-value;previous=-previous;}
            if(binding.Range==AxisRange.Positive){value=Math.Max(0,value);previous=Math.Max(0,previous);}else if(binding.Range==AxisRange.Negative){value=Math.Max(0,-value);previous=Math.Max(0,-previous);}
            down=Math.Abs(value)>=0.5f&&Math.Abs(previous)<0.5f;
            if(kind==InputValueKind.Button)value=Math.Abs(value);
        }
        internal static void RefreshBindings(){Targets.Clear();PhysicalBindings.Clear();GamepadStick.Reset();}
        internal static void Reset(){RefreshBindings();InputRouting.Reset();}
    }
}
