using TE2_ModMenu;
using System;
using System.Collections.Generic;
using System.Reflection.Emit;
using HarmonyLib;
namespace TE2_BetterKBM
{
    internal static class MenuDiscardPatches
    {
        [HarmonyPrefix,HarmonyPatch(typeof(PlayerInventoryMenu),"Update")]
        private static void MenuInput(PlayerInventoryMenu __instance){InventoryDiscardInput.BeforeUpdate(__instance);}
        [HarmonyTranspiler,HarmonyPatch(typeof(PlayerInventoryMenu),"Update")]
        private static IEnumerable<CodeInstruction> DeferMouseHide(IEnumerable<CodeInstruction> instructions)
        {
            var native=AccessTools.Method(typeof(Rewired.Player),"GetButtonDown",new[]{typeof(string)});var replacement=AccessTools.Method(typeof(InventoryDiscardInput),"HiddenButtonDown");int count=0;
            foreach(var instruction in instructions)
            {if(Equals(instruction.operand,native)){var menu=new CodeInstruction(OpCodes.Ldarg_0);menu.labels.AddRange(instruction.labels);instruction.labels.Clear();menu.blocks.AddRange(instruction.blocks);instruction.blocks.Clear();yield return menu;instruction.opcode=OpCodes.Call;instruction.operand=replacement;count++;}yield return instruction;}
            if(count!=1)throw new InvalidOperationException("Native inventory input readers changed: "+count);
        }
    }
}
