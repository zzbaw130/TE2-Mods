using System;
using BepInEx;
using BepInEx.Logging;
using HarmonyLib;
namespace TE2_ModMenu
{
 [BepInPlugin(MenuApi.PluginId,"TE2_ModMenu","1.16.0")]
 [BepInIncompatibility("te2_KeyboardTweak")]
 public sealed class Plugin:BaseUnityPlugin
 {
 internal static ManualLogSource Log;private Harmony _harmony;private bool _guest;private IDisposable _network;
 private void Awake(){Log=Logger;NetworkApi.Initialize();_network=NetworkApi.Register(this,"settings-v1",HostSettingsSync.Receive);_harmony=new Harmony(MenuApi.PluginId);var menu=MenuApi.Load(this,"TE2_ModMenu.modmenu.json");KeyboardRuntime.Initialize(menu,_harmony);var result=_harmony.CreateClassProcessor(typeof(ModTabPatches),true).Patch();if(result==null||result.Count==0)throw new InvalidOperationException("No menu hooks registered");var configHooks=_harmony.CreateClassProcessor(typeof(ConfigSavePatches),true).Patch();if(configHooks==null||configHooks.Count!=1)throw new InvalidOperationException("Config save hook missing");Logger.LogInfo(Info.Metadata.Name+" "+Info.Metadata.Version+" loaded; "+result.Count+" native menu hooks");}
 private void Start(){ExternalBindings.Discover();}
 private void OnApplicationFocus(bool focused){KeyboardRuntime.Focus(focused);}
 private void Update(){KeyboardRuntime.Tick();NetworkApi.Tick();HostSettingsSync.Tick();bool guest=Authority.Guest;if(guest!=_guest){_guest=guest;ModMenuPage.RefreshProvider(null);}}
 private void OnDestroy(){KeyboardRuntime.Shutdown();HostSettingsSync.Shutdown();if(_network!=null)_network.Dispose();NetworkApi.Shutdown();if(_harmony!=null)_harmony.UnpatchSelf();}
 }
    internal static class ModTabPatches
    {
        [HarmonyPostfix,HarmonyPatch(typeof(T17DialogBox),"Hide")]
        private static void DialogHide(T17DialogBox __instance){ShrinkDialogText.Restore(__instance);}

        [HarmonyPostfix]
        [HarmonyPatch(typeof(SettingsFrontendMenu), "Show")]
        private static void SettingsShow_Postfix(SettingsFrontendMenu __instance, bool __result)
        {
            if (__result) ModTab.Ensure(__instance.m_OptionsTabPanel);
        }

        [HarmonyPrefix]
        [HarmonyPatch(typeof(OptionsSettingsMenu), "Show")]
        private static void OptionsShow_Prefix(OptionsSettingsMenu __instance)
        {
            ModTab.EnsureForOptions(__instance);
        }

        [HarmonyPostfix]
        [HarmonyPatch(typeof(T17TabPanel), "Awake")]
        private static void Awake_Postfix(T17TabPanel __instance)
        {
            ModTab.Ensure(__instance);
        }

        [HarmonyPostfix]
        [HarmonyPatch(typeof(T17TabPanel), "SetMenuBodies")]
        private static void SetMenuBodies_Postfix(T17TabPanel __instance)
        {
            ModTab.Ensure(__instance);
        }

        [HarmonyPrefix]
        [HarmonyPatch(typeof(T17TabPanel), "SingleTimeInitialize")]
        private static void Initialize_Prefix(T17TabPanel __instance)
        {
            ModTab.Ensure(__instance);
        }

        [HarmonyPostfix]
        [HarmonyPatch(typeof(T17TabPanel), "SwitchToTab")]
        private static void Switch_Postfix(T17TabPanel __instance)
        {
            ModTab.AfterSwitch(__instance);
        }
    }

}
