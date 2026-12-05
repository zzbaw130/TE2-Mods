using System;
using System.Collections.Generic;
using System.Reflection.Emit;
using HarmonyLib;
using Rewired;
using TE2_ModMenu;
using UnityEngine;
namespace TE2_Qol
{
    internal sealed class MapZoomState:MonoBehaviour
    {
        internal readonly MapZoomRepeat Repeat=new MapZoomRepeat();
        private void OnDisable(){Repeat.Reset();}
    }
    // QoL changes zoom behavior. ModMenu alone resolves its current input sources.
    internal static class MapControls
    {
        internal static void BeforeUpdate(MainMap map)
        {
            var gamer=Traverse.Create(map).Field("m_Gamer").GetValue<Gamer>();
            if(gamer==null||gamer.m_RewiredPlayer==null||map.m_ActiveRawImage==null)return;
            var state=map.GetComponent<MapZoomState>();if(state==null)state=map.gameObject.AddComponent<MapZoomState>();
            if(!Plugin.Focused||!InputApi.IsContext(gamer.m_RewiredPlayer,InputPage.Map)||T17DialogBoxManager.HasDialogsForGamer(gamer)){state.Repeat.Reset();return;}
            float pulse=0;var mouse=gamer.m_RewiredPlayer.controllers.Mouse;
            var canvas=map.GetComponentInParent<Canvas>();
            var camera=canvas!=null&&canvas.renderMode!=RenderMode.ScreenSpaceOverlay?canvas.worldCamera:null;
            if(mouse!=null&&gamer.m_RewiredPlayer.controllers.hasMouse&&RectTransformUtility.RectangleContainsScreenPoint(map.m_ActiveRawImage.rectTransform,mouse.screenPosition,camera))
                pulse=KeyboardApi.GetActionInput(gamer.m_RewiredPlayer,"ZoomIn",ControllerType.Mouse).Pulse-KeyboardApi.GetActionInput(gamer.m_RewiredPlayer,"ZoomOut",ControllerType.Mouse).Pulse;
            float stick=KeyboardApi.GetActionInput(gamer.m_RewiredPlayer,"ZoomIn",ControllerType.Joystick).Pulse-KeyboardApi.GetActionInput(gamer.m_RewiredPlayer,"ZoomOut",ControllerType.Joystick).Pulse;
            pulse+=state.Repeat.Step(stick,Time.realtimeSinceStartup);
            if(pulse!=0)map.m_MapZoom=MapZoomMath.Apply(map.m_MapZoom,map.m_MinMapZoom,map.m_MaxMapZoom,pulse,Plugin.MapZoomStep.Value);
        }
        internal static bool NativeButton(Rewired.Player input,string action)
        {
            // Mouse/stick zoom share the step path above. Keyboard keeps its
            // native held zoom; dragging uses its unchanged native input.
            return action=="ZoomIn"||action=="ZoomOut"
                ?KeyboardApi.GetActionInput(input,action,ControllerType.Keyboard).Held:input.GetButton(action);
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
