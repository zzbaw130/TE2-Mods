using System;
using System.IO;
using System.Collections.Generic;
using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using HarmonyLib;

namespace TE2_ModMenu
{
    // Input is a subsystem of the single plugin, not a second BepInEx plugin.
    internal static class KeyboardRuntime
    {
        internal static bool Focused=true;
        internal static ManualLogSource Log;
        internal static ConfigFile Settings;
        private static readonly Dictionary<int,Rewired.Controller> ActiveDevices=new Dictionary<int,Rewired.Controller>();
        internal static void Initialize(MenuConfig menu,Harmony harmony)
        {
            Log=Plugin.Log;Settings=menu.File;
            string bindings=InputMigration.BindingPath(Paths.ConfigPath);
            var bindingFile=new ConfigFile(bindings,false);bindingFile.SaveOnConfigSet=false;
            InputMigration.Upgrade(bindingFile);BindingStore.Initialize(bindingFile);
            Rewired.ReInput.ControllerConnectedEvent+=ControllerChanged;
            Rewired.ReInput.ControllerDisconnectedEvent+=ControllerChanged;
            InputRouting.Enabled=true;
            foreach(var type in new[]{typeof(ContextPatches),typeof(BindingSavePatches),typeof(NativeDataStorePatches),typeof(KeyboardControlsPatches),typeof(ControllerControlsPatches),typeof(ActionPromptPatches),typeof(BindingPromptPatches),typeof(KeyboardFocusPatches),typeof(InputFocusPatches),typeof(PointerFilterPatches),typeof(ClickOffPatches),typeof(RoutedButtonPatches),typeof(RoutedAxisPatches),typeof(RoutedUiPatches)})
            {
                var patched=harmony.CreateClassProcessor(type,true).Patch();
                if(patched==null||patched.Count==0)throw new InvalidOperationException("No input patches registered for "+type.Name);
                Log.LogInfo("[input patch] "+type.Name+": "+patched.Count+" native targets");
            }
        }
        internal static void Tick()
        {
            BindingRuntime.Tick();
            if(Rewired.ReInput.isReady){bool changed=false;foreach(var gamer in Gamer.GetLocalGamers()){
                var player=gamer!=null?gamer.m_RewiredPlayer:null;if(player==null)continue;
                foreach(var pad in player.controllers.Joysticks)ControllerNeutral.Observe(pad);
                var device=player.controllers.GetLastActiveController();Rewired.Controller previous;
                if(!ActiveDevices.TryGetValue(player.id,out previous)||!object.ReferenceEquals(previous,device)){ActiveDevices[player.id]=device;changed=true;}
            }if(changed)BindingRuntime.RefreshPrompts();}
            ExternalBindings.Tick();
        }
        internal static void Focus(bool focused){Focused=focused;BindingRuntime.Tick();}
        private static void ControllerChanged(Rewired.ControllerStatusChangedEventArgs args){BindingStore.Revision++;InputApi.Reset();ControllerNeutral.ForgetDisconnected();}
        internal static void Shutdown(){InputRouting.Enabled=false;Rewired.ReInput.ControllerConnectedEvent-=ControllerChanged;Rewired.ReInput.ControllerDisconnectedEvent-=ControllerChanged;ActiveDevices.Clear();InputApi.Reset();BindingCaptureLock.Reset();ControllerNeutral.ResetHistory();BindingRuntime.RestoreAll();}
    }
    internal sealed class InputMigration
    {
        internal static void Upgrade(ConfigFile file)
        {
            ConfigMigrations.Apply(file,new ConfigMigrationPlan(1).Step(1,delegate(ConfigMigrationContext context){
                context.Remove("兼容","游戏默认键位版本");
                foreach(string prefix in new[]{"制作/","档案/","日志/","MiniGames/","交互/Desk/"}){
                    foreach(var pair in new System.Collections.Generic.List<System.Collections.Generic.KeyValuePair<ConfigDefinition,string>>(context.Values)){
                        if(pair.Key.Section!="界面绑定"||!pair.Key.Key.StartsWith(prefix,System.StringComparison.Ordinal))continue;
                        string target=(prefix=="MiniGames/"?"小游戏/":prefix=="交互/Desk/"?"交互/":"随身/")+pair.Key.Key.Substring(prefix.Length),current;
                        if(!context.TryGet("界面绑定",target,out current)||current=="inherit")context.Set("界面绑定",target,pair.Value);
                        context.Remove(pair.Key.Section,pair.Key.Key);
                    }
                }
            }));
        }
        internal static string BindingPath(string directory)
        {
            string target=Path.Combine(directory,"TE2_ModMenu.bindings.cfg");
            string previous=Path.Combine(directory,"te2_keyboardbindings.cfg");
            if(!File.Exists(target)&&File.Exists(previous))File.Copy(previous,target);
            return target;
        }
    }
}
