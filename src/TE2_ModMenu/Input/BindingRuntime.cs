using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using Rewired;
using UnityEngine;
namespace TE2_ModMenu
{
    internal static class BindingRuntime
    {
        private sealed class Applied {internal ControllerMap Original,Copy;internal bool Enabled;internal int ControllerId;internal Joystick Joystick;}
        private sealed class Assignment {internal ControllerMap Source;internal InputAction Action;internal Pole Pole;internal KeyBinding Key;}
        private sealed class State {internal Rewired.Player Input;internal InGameRootMenu Root;internal string Context,FailedContext;internal bool ReuseCategory;internal int Revision=-1,FailedRevision=-1;internal readonly InputInheritance.Selection Inheritance=new InputInheritance.Selection();internal readonly List<Applied> Maps=new List<Applied>();}
        private static readonly Dictionary<int,State> States=new Dictionary<int,State>();
        private static readonly HashSet<ControllerMap> Temporary=new HashSet<ControllerMap>();
        private static int _suspended;
        internal static string Context(Rewired.Player input)
        {
            var state=T17EventSystem.GetStateForRewiredPlayer(input);
            if(state==T17EventSystem.InputCateogryStates.InGame||state==T17EventSystem.InputCateogryStates.InGameMouseOnHUD)return "游戏";
            if(state==T17EventSystem.InputCateogryStates.InGameMainMap)return "地图";
            State s;
            if(state==T17EventSystem.InputCateogryStates.InGameMenu&&States.TryGetValue(input.id,out s)&&s.Root!=null&&s.Root.gameObject.activeInHierarchy)
            {
                if(s.Root.m_CurrentInGameMenuType==InGameRootMenu.InGameMenuTypeToOpen.MainSelf)
                return BindingPolicy.SelfContext;
                return BindingPolicy.InteractionContext;
            }
            switch(state){case T17EventSystem.InputCateogryStates.MainFrontend:case T17EventSystem.InputCateogryStates.Frontend:return "主菜单";case T17EventSystem.InputCateogryStates.InGamePaused:return "暂停设置";case T17EventSystem.InputCateogryStates.Dialogbox:return "对话框";case T17EventSystem.InputCateogryStates.InGameMenu:return BindingPolicy.InteractionContext;default:return BindingPolicy.Normalize(state.ToString());}
        }
        internal static void Root(InGameRootMenu root,Gamer gamer)
        {if(gamer==null||!gamer.IsLocal()||gamer.m_RewiredPlayer==null)return;var state=Get(gamer.m_RewiredPlayer);state.Root=root;Refresh(state.Input,true);}
        internal static InGameRootMenu OpenRoot(Rewired.Player input)
        {
            State state;
            return input!=null&&States.TryGetValue(input.id,out state)&&state.Root!=null&&state.Root.gameObject.activeInHierarchy?state.Root:null;
        }
        private static State Get(Rewired.Player input)
        {State state;if(!States.TryGetValue(input.id,out state)){state=new State{Input=input};States.Add(input.id,state);}return state;}
        internal static List<ControllerMap> Originals(Rewired.Player input)
        {
            var list=new List<ControllerMap>();var state=Get(input);
            foreach(var map in input.controllers.maps.GetAllMaps())if(!Temporary.Contains(map))list.Add(map);
            foreach(var map in state.Maps)if(map.Original!=null&&(map.Joystick==null||ReInput.controllers.GetJoystick(map.ControllerId)==map.Joystick))list.Add(map.Original);return list;
        }
        internal static bool IsTemporary(ControllerMap map){return map!=null&&Temporary.Contains(map);}
        private static int Revision(State state,string context)
        {state.Inheritance.Refresh(state.Root,context);return BindingStore.Revision+state.Inheritance.Revision;}
        internal static void CategoryChanging(Rewired.Player input,T17EventSystem.InputCateogryStates requested)
        {
            State state;
            if(input!=null&&States.TryGetValue(input.id,out state)&&state.Maps.Count>0&&T17EventSystem.GetStateForRewiredPlayer(input)==requested)
            {string context=Context(input);if(state.Context==context&&state.Revision==Revision(state,context)){state.ReuseCategory=true;return;}}
            Restore(input);
        }
        internal static void CategoryApplied(Rewired.Player input)
        {
            InputRouting.InvalidateNative(input);
            State state;
            if(input!=null&&States.TryGetValue(input.id,out state)&&state.ReuseCategory)
            {state.ReuseCategory=false;foreach(var map in state.Maps)map.Copy.enabled=true;return;}
            Refresh(input,true);
        }
        internal static void Tick()
        {if(!ReInput.isReady)return;BindingStore.ApplyGameDefaults();foreach(var gamer in Gamer.GetLocalGamers())if(gamer!=null&&gamer.m_RewiredPlayer!=null)Refresh(gamer.m_RewiredPlayer,false);}
        internal static void Refresh(Rewired.Player input,bool force)
        {
            if(_suspended>0||input==null)return;
            var state=Get(input);string context=Context(input);
            int revision=Revision(state,context);
            if(state.FailedContext==context&&state.FailedRevision==revision)return;
            if(!force&&state.Context==context&&state.Revision==revision)return;
            InputRouting.InvalidateNative(input);
            Restore(state);state.Context=context;state.Revision=revision;
            if(!BindingPolicy.Play(context))return;
            var maps=new List<ControllerMap>(input.controllers.maps.GetAllMaps());
            if(BindingCatalog.CommonCloseContext(context))BindingCatalog.ImportClose(maps);
            var assignments=new List<Assignment>();
            var desktopActions=new HashSet<int>();foreach(var map in maps)if(map.controllerType==ControllerType.Keyboard||map.controllerType==ControllerType.Mouse)foreach(var element in map.GetElementMaps())desktopActions.Add(element.actionId);
            try
            {
                foreach(var original in maps)
                {
                    if(original.controllerType==ControllerType.Joystick){
                        var nativeCategory=ReInput.mapping.GetMapCategory(original.categoryId);if(nativeCategory==null)continue;
                        bool controllerInherited=state.Inheritance.ContainsMap(original,nativeCategory.name,true);
                        if(!original.enabled&&!controllerInherited)continue;
                        var controllerCopy=ControllerBindingStore.Apply(input,original,context);
                        if(controllerInherited&&!original.enabled){
                            if(controllerCopy==null)controllerCopy=NativeMapFactory.Clone(original);
                            foreach(var element in new List<ActionElementMap>(controllerCopy.GetElementMaps())){var action=ReInput.mapping.GetAction(element.actionId);string source;
                                if(action==null||!state.Inheritance.Source(nativeCategory.name,action.name,out source,true))controllerCopy.DeleteElementMap(element.id);
                            }
                        }
                        if(controllerCopy!=null){Temporary.Add(controllerCopy);state.Maps.Add(new Applied{Original=original,Copy=controllerCopy,Enabled=original.enabled,ControllerId=original.controllerId,Joystick=ReInput.controllers.GetJoystick(original.controllerId)});}
                        continue;
                    }
                    if(original.controllerType!=ControllerType.Keyboard&&original.controllerType!=ControllerType.Mouse)continue;
                    var category=ReInput.mapping.GetMapCategory(original.categoryId);if(category==null)continue;
                    bool inherited=state.Inheritance.ContainsMap(original,category.name);
                    // Do not activate unrelated native categories merely because
                    // they appear in the settings page.
                    if(!original.enabled&&!inherited)continue;
                    ControllerMap copy=NativeMapFactory.Clone(original);
                    var slots=new Dictionary<string,int>();var copied=new List<ActionElementMap>(copy.GetElementMaps());int originalIndex=0;
                    foreach(var element in original.GetElementMaps())
                    {
                        var copyElement=copied[originalIndex++];
                        var action=ReInput.mapping.GetAction(element.actionId);if(action==null)continue;
                        string inheritedSource;bool inheritedAction=state.Inheritance.Source(category.name,action.name,out inheritedSource);
                        if(!original.enabled&&!inheritedAction)
                        {copy.DeleteElementMap(copyElement.id);continue;}
                        string group=action.id+"/"+element.axisContribution;int index;slots.TryGetValue(group,out index);slots[group]=index+1;
                        // Editable close is injected once into an enabled UI map.
                        // Keep immutable Escape aliases, remove stale Backspace copies.
                        if(action.name=="UI_Close"&&BindingCatalog.CommonCloseContext(context)&&!BindingGroups.Locked(action.name,From(element,original.controllerType))){copy.DeleteElementMap(copyElement.id);continue;}
                        string bindingContext=BindingPolicy.Scope(inheritedAction?inheritedSource:context,category.name,action.name);
                        string id=BindingStore.Id(bindingContext,original,action.id,element.axisContribution,index);
                        if(element.elementType==ControllerElementType.Axis&&original.controllerType==ControllerType.Mouse&&!BindingGroups.Locked(action.name,From(element,original.controllerType))&&(BindingStore.Raw(id)=="inherit"||BindingStore.Raw(id)=="native"))continue;
                        var key=action.name=="UI_Close"&&context=="地图"?new KeyBinding(KeyCode.Escape):BindingStore.Get(id,From(element,original.controllerType),bindingContext,action.name);
                        copy.DeleteElementMap(copyElement.id);assignments.Add(new Assignment{Source=original,Action=action,Pole=element.axisContribution,Key=key});
                    }
                    // Extra actions with no native element remain bindable.
                    foreach(var action in ReInput.mapping.Actions)
                    {
                        if(original.ContainsAction(action.id)||!BindingEditor.ApplicableUnbound(context,category.name,action.name)||BindingGroups.Collapsed(action.name)&&desktopActions.Contains(action.id))continue;
                        foreach(var pole in action.type==InputActionType.Axis&&!BindingGroups.Collapsed(action.name)?new[]{Pole.Positive,Pole.Negative}:new[]{Pole.Positive})
                        {string scope=BindingPolicy.Scope(context,category.name,action.name);string id=BindingStore.Id(scope,original,action.id,pole,0);var key=BindingStore.Get(id,BindingGroups.MissingDefault(action.name),scope,action.name);assignments.Add(new Assignment{Source=original,Action=action,Pole=pole,Key=key});}
                    }
                    Temporary.Add(copy);state.Maps.Add(new Applied{Original=original,Copy=copy,Enabled=original.enabled,ControllerId=original.controllerId});
                }
                if(context=="地图")
                {
                    foreach(var action in BindingCatalog.MissingMapButtons(maps))foreach(var source in BindingCatalog.MapSources(maps,action))
                    {
                        if(!source.enabled)continue;
                        string id=BindingStore.Id(context,source,action.id,Pole.Positive,BindingCatalog.Slot(source,action.id,Pole.Positive));
                        var key=BindingStore.Get(id,new KeyBinding(KeyCode.None),context,action.name);
                        assignments.Add(new Assignment{Source=source,Action=action,Pole=Pole.Positive,Key=key});
                    }
                }
                if(BindingCatalog.CommonCloseContext(context)){
                    var action=BindingCatalog.CloseAction();var source=BindingCatalog.CloseSource(maps);
                    if(action!=null&&source!=null){var key=BindingStore.Get(BindingCatalog.CloseBindingId,BindingGroups.CloseDefault(),"游戏","UI_Close");assignments.Add(new Assignment{Source=source,Action=action,Pole=Pole.Positive,Key=key});}
                }
                // Resolve after ALL original entries have been removed. A keyboard
                // binding may target a mouse action, and vice versa, without a later
                // row deleting a freshly added element with the same numeric id.
                foreach(var assignment in assignments)
                {
                    if(assignment.Key.Key==KeyCode.None)continue;
                    bool mouse=assignment.Key.Key>=KeyCode.Mouse0&&assignment.Key.Key<=KeyCode.Mouse6;
                    var type=mouse?ControllerType.Mouse:ControllerType.Keyboard;
                    Applied destination=state.Maps.Find(delegate(Applied map){return map.Copy.categoryId==assignment.Source.categoryId&&map.Copy.layoutId==assignment.Source.layoutId&&map.Copy.controllerType==type;});
                    if(destination==null)
                    {
                        if(mouse&&!input.controllers.hasMouse)continue;
                        var original=maps.Find(delegate(ControllerMap map){return map.categoryId==assignment.Source.categoryId&&map.layoutId==assignment.Source.layoutId&&map.controllerType==type;});
                        var copy=original!=null?NativeMapFactory.Clone(original):NativeMapFactory.Create(type,assignment.Source.categoryId,assignment.Source.layoutId);
                        destination=new Applied{Original=original,Copy=copy,Enabled=original!=null&&original.enabled,ControllerId=mouse?input.controllers.Mouse.id:input.controllers.Keyboard.id};Temporary.Add(copy);state.Maps.Add(destination);
                    }
                    Add(destination.Copy,assignment.Action,assignment.Pole,assignment.Key);
                }
                if(BindingPolicy.Self(context)||context==BindingPolicy.InteractionContext){
                    var close=BindingStore.Get(BindingCatalog.CloseBindingId,BindingGroups.CloseDefault(),"游戏","UI_Close");
                    foreach(var map in state.Maps){if(map.Copy.controllerType!=ControllerType.Keyboard)continue;
                        foreach(var element in new List<ActionElementMap>(map.Copy.GetElementMaps())){
                            var action=ReInput.mapping.GetAction(element.actionId);if(action==null||action.name!="UI_Submit")continue;
                            var submit=From(element,map.Copy.controllerType);
                            if(close.Key!=KeyCode.None&&submit.Key==close.Key&&submit.Modifiers==close.Modifiers)map.Copy.DeleteElementMap(element.id);
                        }
                    }
                }
                foreach(var map in state.Maps)input.controllers.maps.AddMap(map.Copy.controllerType,map.ControllerId,map.Copy,true);
                state.Revision=Revision(state,context);state.FailedContext=null;state.FailedRevision=-1;
                RefreshPrompts();
            }
            catch(Exception e){Restore(state);state.Context=context;state.Revision=revision;state.FailedContext=context;state.FailedRevision=revision;KeyboardRuntime.Log.LogError("[context bindings; original maps restored; retry after settings/context change] "+e);}
        }
        private static readonly FieldInfo Action1=AccessTools.Field(typeof(T17RewiredStandaloneInputModule),"m_Action1Keys"),Action2=AccessTools.Field(typeof(T17RewiredStandaloneInputModule),"m_Action2Keys");
        private static readonly FieldInfo MarkupCache=AccessTools.Field(typeof(Localization),"m_LastTranslatedInput");
        internal static void RefreshPrompts()
        {
            foreach(var field in PromptFields){var keys=field!=null?field.GetValue(null) as System.Collections.IList:null;if(keys!=null)keys.Clear();}
            if(MarkupCache!=null)MarkupCache.SetValue(null,null);
            // The native global refresh flag is consumed by the first input
            // module. Refresh the registered texts for all split-screen owners.
            foreach(var text in T17RewiredStandaloneInputModule.m_TextToRefresh.ToArray()){
                if(text==null)continue;if(text.m_bTagFound)text.Convert();else text.CheckMarkup();text.SetVerticesDirty();
            }
            T17RewiredStandaloneInputModule.ForceTextRefresh();
        }
        private static readonly FieldInfo[] PromptFields={Action1,Action2};
        internal static KeyBinding From(ActionElementMap element,ControllerType type)
        {return new KeyBinding(type==ControllerType.Mouse?(element.elementType==ControllerElementType.Button&&element.elementIndex>=0&&element.elementIndex<=6?KeyCode.Mouse0+element.elementIndex:KeyCode.None):element.keyCode,element.modifierKeyFlags);}
        private static void Add(ControllerMap map,InputAction action,Pole pole,KeyBinding key)
        {
            if(key.Key==KeyCode.None)return;
            bool mouse=key.Key>=KeyCode.Mouse0&&key.Key<=KeyCode.Mouse6;
            if(mouse!=(map.controllerType==ControllerType.Mouse))return;
            int identifier=0;
            if(mouse){int index=(int)key.Key-(int)KeyCode.Mouse0;var buttons=ReInput.controllers.Mouse.ButtonElementIdentifiers;if(index>=buttons.Count)return;identifier=buttons[index].id;}
            if(!map.CreateElementMap(new ElementAssignment(map.controllerType,ControllerElementType.Button,identifier,AxisRange.Positive,key.Key,key.Modifiers,action.id,pole,false,-1)))throw new InvalidOperationException("Could not map "+action.name+" to "+key);
        }
        private static void Restore(State state)
        {
            foreach(var map in state.Maps)
            {if(map.Original==null)state.Input.controllers.maps.RemoveMap(map.Copy.controllerType,map.ControllerId,map.Copy.id);else if(state.Input.controllers.ContainsController(map.Original.controllerType,map.ControllerId)&&(map.Joystick==null||ReInput.controllers.GetJoystick(map.ControllerId)==map.Joystick))state.Input.controllers.maps.AddMap(map.Original.controllerType,map.ControllerId,map.Original,map.Enabled);Temporary.Remove(map.Copy);}
            state.Maps.Clear();state.Context=null;
            state.ReuseCategory=false;
        }
        internal static void Restore(Rewired.Player input){State state;if(input!=null&&States.TryGetValue(input.id,out state))Restore(state);}
        internal static void RestoreAll(){foreach(var state in States.Values)Restore(state);}
        internal static void Suspend(){_suspended++;RestoreAll();}
        internal static void Resume(){_suspended=Math.Max(0,_suspended-1);if(_suspended==0)Tick();}
    }
    [HarmonyPatch]
    internal static class NativeDataStorePatches
    {
        [HarmonyTargetMethods]
        private static IEnumerable<MethodBase> Targets()
        {
            var type=typeof(T17EventSystem).Assembly.GetType("T17UserDataStore",true);
            foreach(var method in type.GetMethods(BindingFlags.Instance|BindingFlags.Public|BindingFlags.DeclaredOnly))
                if(method.Name=="Save"||method.Name=="Load"||method.Name=="SaveControllerData"||method.Name=="LoadControllerData"||method.Name=="SavePlayerData"||method.Name=="LoadPlayerData")yield return method;
        }
        [HarmonyPrefix]
        private static void Before(){BindingRuntime.Suspend();}
        [HarmonyFinalizer]
        private static void After(){InputApi.Reset();BindingRuntime.Resume();}
    }
    internal static class ContextPatches
    {
        [HarmonyPrefix,HarmonyPatch(typeof(T17EventSystem),"InternalApply")]
        private static void Before(Rewired.Player player,T17EventSystem.InputCateogryStates state){BindingRuntime.CategoryChanging(player,state);}
        [HarmonyPostfix,HarmonyPatch(typeof(T17EventSystem),"InternalApply")]
        private static void After(Rewired.Player player){BindingRuntime.CategoryApplied(player);}
        [HarmonyPostfix,HarmonyPatch(typeof(InGameRootMenu),"Show")]
        private static void Show(InGameRootMenu __instance,Gamer currentGamer,bool __result){if(__result)BindingRuntime.Root(__instance,currentGamer);}
        [HarmonyPostfix,HarmonyPatch(typeof(T17TabPanel),"SwitchToTab")]
        private static void Tab(T17TabPanel __instance){var gamer=__instance.CurrentGamer;if(gamer!=null)BindingRuntime.Refresh(gamer.m_RewiredPlayer,false);}
        [HarmonyPrefix,HarmonyPatch(typeof(Player),"ProcessInput")]
        private static void Input(Player __instance){if(__instance.m_Gamer!=null&&__instance.m_Gamer.IsLocal())BindingRuntime.Refresh(__instance.m_Gamer.m_RewiredPlayer,false);}
        [HarmonyPrefix,HarmonyPatch(typeof(T17RewiredStandaloneInputModule),"Process")]
        private static void UI(T17RewiredStandaloneInputModule __instance){var events=__instance.GetComponent<T17EventSystem>();if(events!=null&&events.AssignedGamer!=null)BindingRuntime.Refresh(events.AssignedGamer.m_RewiredPlayer,false);}
    }
    [HarmonyPatch]
    internal static class BindingSavePatches
    {
        [HarmonyTargetMethod]
        private static MethodBase Target(){return typeof(T17EventSystem).Assembly.GetType("T17UserDataStore",true).GetMethod("SaveControllerMap",BindingFlags.Instance|BindingFlags.NonPublic,null,new[]{typeof(Rewired.Player),typeof(ControllerMapSaveData)},null);}
        [HarmonyPrefix]
        private static bool Save(Rewired.Player player,ControllerMapSaveData saveData){return NativeBindingPersistence.CanSave(player,saveData);}
    }
}
