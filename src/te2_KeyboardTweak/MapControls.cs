using System;
using System.Collections.Generic;
using System.Reflection.Emit;
using HarmonyLib;
using UnityEngine;
namespace TE2_KeyboardTweak
{
    // All map input, including wheel zoom, belongs to KeyboardTweak.
    internal sealed class MapControls:MonoBehaviour
    {
        private int _wheelFrame=-1;
        internal static MapControls For(MainMap map)
        {var controls=map.GetComponent<MapControls>();return controls!=null?controls:map.gameObject.AddComponent<MapControls>();}
        internal void BeforeUpdate(MainMap map)
        {
            var gamer=Traverse.Create(map).Field("m_Gamer").GetValue<Gamer>();
            if(gamer==null||gamer.m_RewiredPlayer==null||gamer.m_RewiredPlayer.controllers.Mouse==null||map.m_ActiveRawImage==null||T17DialogBoxManager.HasDialogsForGamer(gamer))return;
            var canvas=map.GetComponentInParent<Canvas>();
            var camera=canvas!=null&&canvas.renderMode!=RenderMode.ScreenSpaceOverlay?canvas.worldCamera:null;
            float wheel=Input.mouseScrollDelta.y;
            if(wheel==0||!RectTransformUtility.RectangleContainsScreenPoint(map.m_ActiveRawImage.rectTransform,gamer.m_RewiredPlayer.controllers.Mouse.screenPosition,camera))return;
            map.m_MapZoom=MapZoomMath.Apply(map.m_MapZoom,map.m_MinMapZoom,map.m_MaxMapZoom,wheel,Plugin.MapZoomStep.Value);
            _wheelFrame=Time.frameCount;
        }
        internal static float NativeZoomSpeed(MainMap map)
        {var controls=map.GetComponent<MapControls>();return controls!=null&&controls._wheelFrame==Time.frameCount?0f:map.m_mapZoomSpeed;}
        private void OnDisable(){_wheelFrame=-1;}
    }
    internal static class MapControlPatches
    {
        [HarmonyPrefix,HarmonyPatch(typeof(MainMap),"Update")]
        private static void BeforeUpdate(MainMap __instance)
        {try{MapControls.For(__instance).BeforeUpdate(__instance);}catch(Exception e){Plugin.Log.LogError("[map wheel] "+e);}}
        [HarmonyTranspiler,HarmonyPatch(typeof(MainMap),"Update")]
        private static IEnumerable<CodeInstruction> WheelDelta(IEnumerable<CodeInstruction> instructions)
        {
            var field=AccessTools.Field(typeof(MainMap),"m_mapZoomSpeed");var replacement=AccessTools.Method(typeof(MapControls),"NativeZoomSpeed");
            var result=new List<CodeInstruction>();int replaced=0;
            foreach(var instruction in instructions){if(instruction.opcode==OpCodes.Ldfld&&Equals(instruction.operand,field)){instruction.opcode=OpCodes.Call;instruction.operand=replacement;replaced++;}result.Add(instruction);}
            if(replaced!=2)throw new InvalidOperationException("Unexpected native map zoom code: "+replaced+" speed reads.");return result;
        }
    }
}
