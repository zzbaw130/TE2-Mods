using System;
using System.Collections.Generic;
using System.Reflection.Emit;
using HarmonyLib;
namespace TE2_KeyboardTweak
{
    // All [IN=Action] prompts share this formatter. Use the same enabled maps
    // that native GetButton/GetAxis read; do not keep per-screen key-name tables.
    internal static class BindingPromptPatches
    {
        [HarmonyPrefix,HarmonyPatch(typeof(Localization),"CheckForInputActionMarkup")]
        private static void CustomNames(ref string trans,string PCInputTextColour)
        {
            if(trans==null||trans.IndexOf("[KT=",StringComparison.Ordinal)<0)return;
            trans=MapTextPolicy.CustomNames(trans,BindingStore.Synthetic("地图","MapNpcNames",UnityEngine.KeyCode.R).ToString(),BindingStore.Synthetic("地图","MapPlaceNames",UnityEngine.KeyCode.G).ToString(),PCInputTextColour);
        }
        [HarmonyPrefix,HarmonyPatch(typeof(Localization),"ProcessMatchedKBMString")]
        private static bool PairedWheel(Rewired.Player player,string matchValue,ref string trans)
        {
            if(player==null||matchValue!="[IN=ZoomOut]"||BindingRuntime.Context(player)!="地图")return true;
            foreach(var button in player.controllers.maps.ButtonMapsWithAction(Rewired.ControllerType.Mouse,"ZoomIn",true))return true;
            foreach(var button in player.controllers.maps.ButtonMapsWithAction(Rewired.ControllerType.Mouse,"ZoomOut",true))return true;
            foreach(var plus in player.controllers.maps.AxisMapsWithAction(Rewired.ControllerType.Mouse,"ZoomIn",true))
                foreach(var minus in player.controllers.maps.AxisMapsWithAction(Rewired.ControllerType.Mouse,"ZoomOut",true))
                    if(WheelHintPolicy.Shared(plus.elementIdentifierId,plus.elementIdentifierName,minus.elementIdentifierId,minus.elementIdentifierName))
                    {trans=trans.Replace(matchValue,string.Empty);return false;}
            return true;
        }
        [HarmonyTranspiler,HarmonyPatch(typeof(Localization),"ProcessMatchedKBMString")]
        private static IEnumerable<CodeInstruction> ActiveBindings(IEnumerable<CodeInstruction> instructions)
        {
            var code=new List<CodeInstruction>(instructions);int changed=0;
            for(int i=1;i<code.Count;i++)
            {
                var method=code[i].operand as System.Reflection.MethodInfo;
                if(method==null||method.DeclaringType!=typeof(Rewired.Player.ControllerHelper.MapHelper)
                    ||(method.Name!="ButtonMapsWithAction"&&method.Name!="AxisMapsWithAction"))continue;
                var parameters=method.GetParameters();
                if(parameters.Length!=3||parameters[2].ParameterType!=typeof(bool))continue;
                if(code[i-1].opcode!=OpCodes.Ldc_I4_0)throw new InvalidOperationException("Native prompt enabled-map flag changed");
                code[i-1].opcode=OpCodes.Ldc_I4_1;changed++;
            }
            if(changed!=4)throw new InvalidOperationException("Native prompt mapping queries changed: "+changed);
            return code;
        }
    }
    internal static class WheelHintPolicy
    {
        internal static bool Shared(int plusId,string plus,int minusId,string minus)
        {return plusId==minusId&&plus!=null&&minus!=null&&plus.IndexOf("Wheel",StringComparison.OrdinalIgnoreCase)>=0&&minus.IndexOf("Wheel",StringComparison.OrdinalIgnoreCase)>=0;}
    }
}
