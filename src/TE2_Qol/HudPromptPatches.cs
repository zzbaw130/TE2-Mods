using System;
using System.Collections.Generic;
using System.Reflection.Emit;
using HarmonyLib;
using TE2_ModMenu;

namespace TE2_Qol
{
    internal static class HudPromptPatches
    {
        // Rewrite the functionality label before QoL measures and lays out the tooltip.
        [HarmonyTranspiler,HarmonyPatch(typeof(InventoryItem),"UpdateToolTipInfo")]
        private static IEnumerable<CodeInstruction> Functionality(IEnumerable<CodeInstruction> instructions)
        {
            var native=AccessTools.Method(typeof(T17Text),"SetLocalisedTextCatchAll");
            var replacement=AccessTools.Method(typeof(HudPromptPatches),"SetFunctionality");int count=0;
            foreach(var instruction in instructions)
            {
                if(Equals(instruction.operand,native))
                {
                    var slot=new CodeInstruction(OpCodes.Ldarg_0);slot.labels.AddRange(instruction.labels);instruction.labels.Clear();
                    slot.blocks.AddRange(instruction.blocks);instruction.blocks.Clear();yield return slot;
                    instruction.opcode=OpCodes.Call;instruction.operand=replacement;count++;
                }
                yield return instruction;
            }
            if(count!=1)throw new InvalidOperationException("Native item functionality prompt changed: "+count);
        }
        private static void SetFunctionality(T17Text label,string tag,InventoryItem slot)
        {
            var hud=slot.GetComponentInParent<PlayerInventoryHUD>();
            var item=slot.GetLinkedItem();
            if(hud==null||slot==hud.m_CurrentEquippedItem||hud.CurrentGamer==null
                ||T17RewiredStandaloneInputModule.IsControllerDrivingInput(hud.CurrentGamer))
            {label.SetLocalisedTextCatchAll(tag);return;}
            if(item==null||item.m_ItemData==null||!item.m_ItemData.IsConsumable()||!item.IsImmediateUse())
            {label.transform.parent.gameObject.SetActive(false);return;}
            string text;if(!Localization.Get(tag,out text,Localization.GameSupportedLanguages.Unset))text=tag;
            label.SetNonLocalizedText(text.Replace("[IN=SecondaryInteraction]","<color=#"+T17Text.m_sPCInputTextColorHex+">["+KeyboardApi.GetBindingLabel(Plugin.Id,"UseBackpackConsumable")+"]</color>"),true);
        }
    }
}
