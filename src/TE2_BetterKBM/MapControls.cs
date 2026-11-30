using System;
using System.Collections.Generic;
using System.Reflection.Emit;
using HarmonyLib;
using Rewired;
using TE2_ModMenu;
using UnityEngine;
namespace TE2_BetterKBM
{
    // QoL changes zoom behavior. ModMenu alone resolves its current input sources.
    internal static class MapControls
    {
        internal static void BeforeUpdate(MainMap map)
        {
            var gamer=Traverse.Create(map).Field("m_Gamer").GetValue<Gamer>();
            if(gamer==null||gamer.m_RewiredPlayer==null||gamer.m_RewiredPlayer.controllers.Mouse==null||map.m_ActiveRawImage==null||T17DialogBoxManager.HasDialogsForGamer(gamer))return;
            var canvas=map.GetComponentInParent<Canvas>();
            var camera=canvas!=null&&canvas.renderMode!=RenderMode.ScreenSpaceOverlay?canvas.worldCamera:null;
            if(!RectTransformUtility.RectangleContainsScreenPoint(map.m_ActiveRawImage.rectTransform,gamer.m_RewiredPlayer.controllers.Mouse.screenPosition,camera))return;
            float up=KeyboardApi.GetActionInput(gamer.m_RewiredPlayer,"ZoomIn",ControllerType.Mouse).Pulse;
            float down=KeyboardApi.GetActionInput(gamer.m_RewiredPlayer,"ZoomOut",ControllerType.Mouse).Pulse;
            if(up!=down)map.m_MapZoom=MapZoomMath.Apply(map.m_MapZoom,map.m_MinMapZoom,map.m_MaxMapZoom,up-down,Plugin.MapZoomStep.Value);
        }
        internal static bool NativeButton(Rewired.Player input,string action)
        {
            // Mouse zoom is consumed above, including held rebound buttons.
            // Other devices and map dragging retain their native behavior.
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
