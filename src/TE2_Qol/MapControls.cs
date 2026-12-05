using System;
using System.Collections.Generic;
using System.Reflection.Emit;
using HarmonyLib;
using Rewired;
using TE2_ModMenu;
using UnityEngine;
namespace TE2_Qol
{
    // QoL changes zoom behavior. ModMenu alone resolves its current input sources.
    internal static class MapControls
    {
        internal static void BeforeUpdate(MainMap map)
        {
            var gamer=Traverse.Create(map).Field("m_Gamer").GetValue<Gamer>();
            if(gamer==null||gamer.m_RewiredPlayer==null||map.m_ActiveRawImage==null)return;
            if(!Plugin.Focused||!InputApi.IsContext(gamer.m_RewiredPlayer,InputPage.Map)||T17DialogBoxManager.HasDialogsForGamer(gamer))return;
            float pulse=0;var mouse=gamer.m_RewiredPlayer.controllers.Mouse;
            var canvas=map.GetComponentInParent<Canvas>();
            var camera=canvas!=null&&canvas.renderMode!=RenderMode.ScreenSpaceOverlay?canvas.worldCamera:null;
            if(mouse!=null&&gamer.m_RewiredPlayer.controllers.hasMouse&&RectTransformUtility.RectangleContainsScreenPoint(map.m_ActiveRawImage.rectTransform,mouse.screenPosition,camera))
                pulse=KeyboardApi.GetActionInput(gamer.m_RewiredPlayer,"ZoomIn",ControllerType.Mouse).Pulse-KeyboardApi.GetActionInput(gamer.m_RewiredPlayer,"ZoomOut",ControllerType.Mouse).Pulse;
            if(pulse!=0)map.m_MapZoom=MapZoomMath.Apply(map.m_MapZoom,map.m_MinMapZoom,map.m_MaxMapZoom,pulse,Plugin.MapZoomStep.Value);
        }
        internal static bool NativeButton(Rewired.Player input,string action)
        {
            // Let the active gamepad use exactly the game's held-button query;
            // current-source enumeration is not part of native controller zoom.
            if(InputApi.IsController(input))return input.GetButton(action);
            // Only mouse zoom is handled in steps. Preserve keyboard held zoom.
            return action=="ZoomIn"||action=="ZoomOut"
                ?KeyboardApi.GetButtonExcept(input,action,ControllerType.Mouse):input.GetButton(action);
        }
    }
    internal static class MapControlPatches
    {
        [HarmonyPrefix,HarmonyPatch(typeof(MainMap),"Update")]
        private static void BeforeUpdate(MainMap __instance)
        {try{MapControls.BeforeUpdate(__instance);}catch(Exception e){Plugin.Log.LogError("[map zoom] "+e);}}
        [HarmonyTranspiler,HarmonyPatch(typeof(MainMap),"Update")]
        private static IEnumerable<CodeInstruction> MouseZoom(IEnumerable<CodeInstruction> instructions)
        {
            var native=AccessTools.Method(typeof(Rewired.Player),"GetButton",new[]{typeof(string)});
            var replacement=AccessTools.Method(typeof(MapControls),"NativeButton");int changed=0;
            foreach(var instruction in instructions)
            {
                if(Equals(instruction.operand,native)){instruction.opcode=OpCodes.Call;instruction.operand=replacement;changed++;}
                yield return instruction;
            }
            if(changed!=3)throw new InvalidOperationException("Native map button readers changed: "+changed);
        }
    }
}
