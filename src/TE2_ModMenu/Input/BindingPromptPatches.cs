using System;
using System.Collections.Generic;
using System.Reflection.Emit;
using HarmonyLib;
namespace TE2_ModMenu
{
    // All [IN=Action] prompts share this formatter. Use the same enabled maps
    // that native GetButton/GetAxis read; do not keep per-screen key-name tables.
    internal static class BindingPromptPatches
    {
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
}
