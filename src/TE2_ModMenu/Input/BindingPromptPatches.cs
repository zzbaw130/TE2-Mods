using System;
using System.Collections.Generic;
using System.Reflection.Emit;
using HarmonyLib;
namespace TE2_ModMenu
{
    // Native pointer clicks remain available while their mouse action maps are
    // disabled for polling. Preserve those mouse queries; filter keyboard maps.
    internal static class BindingPromptPatches
    {
        // Pointer clicks work even when the native mouse has no UI_Submit action map.
        [HarmonyPrefix,HarmonyPatch(typeof(Localization),"ProcessMatchedKBMString")]
        private static bool PointerSubmit(Rewired.Player player,string matchValue,ref string trans,string textColour,string prefix,string suffix)
        {
            if(player==null||matchValue!="[IN=UI_Submit]"||player.controllers==null||!player.controllers.hasMouse
                ||T17DialogBoxManager.HasAnyOpenDialogs()
                ||(!KeyboardApi.IsContext(player,KeyboardPage.Self)&&!KeyboardApi.IsContext(player,KeyboardPage.Interaction)))return true;
            foreach(var map in player.controllers.maps.ButtonMapsWithAction(Rewired.ControllerType.Mouse,"UI_Submit",false))return true;
            foreach(var map in player.controllers.maps.AxisMapsWithAction(Rewired.ControllerType.Mouse,"UI_Submit",false))return true;
            trans=trans.Replace(matchValue,"<color=#"+textColour+">"+prefix+Localization.GetPCInputTranslation("LeftMouseButton")+suffix+"</color>");
            return false;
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
                if(i<3)throw new InvalidOperationException("Native prompt controller argument missing");
                var device=code[i-3];int controller;
                if(device.opcode==OpCodes.Ldc_I4)controller=(int)device.operand;
                else if(device.opcode==OpCodes.Ldc_I4_0)controller=0;
                else if(device.opcode==OpCodes.Ldc_I4_1)controller=1;
                else throw new InvalidOperationException("Native prompt controller argument changed");
                if(controller!=(int)Rewired.ControllerType.Mouse&&controller!=(int)Rewired.ControllerType.Keyboard)
                    throw new InvalidOperationException("Unexpected native prompt device: "+controller);
                code[i-1].opcode=controller==(int)Rewired.ControllerType.Mouse?OpCodes.Ldc_I4_0:OpCodes.Ldc_I4_1;changed++;
            }
            if(changed!=4)throw new InvalidOperationException("Native prompt mapping queries changed: "+changed);
            return code;
        }
    }
}
