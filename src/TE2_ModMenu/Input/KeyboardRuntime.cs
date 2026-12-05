using System;
using System.IO;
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
        internal static void Initialize(MenuConfig menu,Harmony harmony)
        {
            Log=Plugin.Log;Settings=menu.File;
            string bindings=InputMigration.BindingPath(Paths.ConfigPath);
            BindingStore.Initialize(new ConfigFile(bindings,true));
            Rewired.ReInput.ControllerConnectedEvent+=ControllerChanged;
            Rewired.ReInput.ControllerDisconnectedEvent+=ControllerChanged;
            foreach(var type in new[]{typeof(ContextPatches),typeof(BindingSavePatches),typeof(NativeDataStorePatches),typeof(KeyboardControlsPatches),typeof(ControllerControlsPatches),typeof(BindingPromptPatches),typeof(KeyboardFocusPatches),typeof(InputFocusPatches),typeof(PointerFilterPatches),typeof(ClickOffPatches)})
            {
                var patched=harmony.CreateClassProcessor(type,true).Patch();
                if(patched==null||patched.Count==0)throw new InvalidOperationException("No input patches registered for "+type.Name);
                Log.LogInfo("[input patch] "+type.Name+": "+patched.Count+" native targets");
            }
        }
        internal static void Tick(){BindingRuntime.Tick();ExternalBindings.Tick();}
        internal static void Focus(bool focused){Focused=focused;BindingRuntime.Tick();}
        private static void ControllerChanged(Rewired.ControllerStatusChangedEventArgs args){BindingStore.Revision++;}
        internal static void Shutdown(){Rewired.ReInput.ControllerConnectedEvent-=ControllerChanged;Rewired.ReInput.ControllerDisconnectedEvent-=ControllerChanged;BindingCaptureLock.Reset();BindingRuntime.RestoreAll();}
    }
    internal sealed class InputMigration
    {
        internal static string BindingPath(string directory)
        {
            string target=Path.Combine(directory,"TE2_ModMenu.bindings.cfg");
            string previous=Path.Combine(directory,"te2_keyboardbindings.cfg");
            if(!File.Exists(target)&&File.Exists(previous))File.Copy(previous,target);
            return target;
        }
    }
}
