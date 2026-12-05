using System;
using System.Text;
using HarmonyLib;
using Rewired;

namespace TE2_ModMenu
{
    // Observe native device assignment without consuming input, moving pads or
    // suppressing legitimate local co-op. No polling or per-frame scene scans.
    internal static class InputOwnershipPatches
    {
        [HarmonyPrefix,HarmonyPatch(typeof(T17RewiredStandaloneInputModule),"SetPCKeyboardMode")]
        private static void BeforeMode(ControlSetting setting){Record("before mode="+setting,null);}
        [HarmonyPostfix,HarmonyPatch(typeof(T17RewiredStandaloneInputModule),"SetPCKeyboardMode")]
        private static void AfterMode(ControlSetting setting){Record("after mode="+setting,null);}
        [HarmonyPostfix,HarmonyPatch(typeof(Platform),"CheckForAPress")]
        private static void StartPressed(Rewired.Player __result)
        {if(__result!=null)Record("native Start player="+__result.id,__result);}
        private static void Record(string reason,Rewired.Player pressed)
        {
            try
            {
                if(!ReInput.isReady||KeyboardRuntime.Log==null)return;
                var primary=Gamer.GetPrimaryGamer();
                var line=new StringBuilder("[input ownership] ").Append(reason)
                    .Append("; mode=").Append(T17RewiredStandaloneInputModule.GetCurrentPCKeyboardMode())
                    .Append("; primary=").Append(primary!=null&&primary.m_RewiredPlayer!=null?primary.m_RewiredPlayer.id:-1)
                    .Append("; local=");
                foreach(var gamer in Gamer.GetLocalGamers())if(gamer!=null&&gamer.m_RewiredPlayer!=null)line.Append(gamer.m_RewiredPlayer.id).Append(',');
                var start=ReInput.mapping.GetAction("Start");
                foreach(var player in ReInput.players.Players)
                {
                    line.Append("; player=").Append(player.id).Append(" mouse=").Append(player.controllers.hasMouse).Append(" pads=");
                    foreach(var pad in player.controllers.Joysticks)line.Append(pad.id).Append(':').Append(pad.hardwareIdentifier).Append(',');
                    line.Append(" startMaps=");
                    if(start!=null)foreach(var map in player.controllers.maps.GetAllMaps())
                        if(map.enabled&&map.ContainsAction(start.id)){
                            var category=ReInput.mapping.GetMapCategory(map.categoryId);
                            line.Append(map.controllerType).Append(':').Append(map.controllerId).Append(':')
                                .Append(category!=null?category.name:map.categoryId.ToString()).Append(BindingRuntime.IsTemporary(map)?"(mod)":"(native)").Append(',');
                        }
                }
                if(pressed!=null){
                    line.Append("; Start sources=");
                    foreach(var source in pressed.GetCurrentInputSources("Start"))
                        line.Append(source.controllerType).Append(':').Append(source.controller!=null?source.controller.id:-1)
                            .Append(':').Append(source.elementIdentifierName).Append(',');
                }
                KeyboardRuntime.Log.LogInfo(line.ToString());
            }
            catch(Exception e){if(KeyboardRuntime.Log!=null)KeyboardRuntime.Log.LogWarning("[input ownership] diagnostic unavailable: "+e.Message);}
        }
    }
}
