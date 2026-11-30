using System;
using System.Collections.Generic;
using System.Reflection.Emit;
using HarmonyLib;
namespace TE2_Qol
{
    internal static class PausedMapPatches
    {
        [HarmonyTranspiler,HarmonyPatch(typeof(MainMap),"Update")]
        private static IEnumerable<CodeInstruction> MapTime(IEnumerable<CodeInstruction> instructions)
        {
            var field=AccessTools.Field(typeof(UpdateManager),"deltaTime");
            var replacement=AccessTools.Method(typeof(GamePause),"MapDeltaTime");int changed=0;
            foreach(var instruction in instructions)
            {
                if(instruction.opcode==OpCodes.Ldsfld&&Equals(instruction.operand,field))
                {instruction.opcode=OpCodes.Call;instruction.operand=replacement;changed++;}
                yield return instruction;
            }
            if(changed!=3)throw new InvalidOperationException("Native map time readers changed: "+changed);
        }
    }
}
