using System;
using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;

namespace TE2_Qol
{
    internal static class PlayerStatRatePatches
    {
        [HarmonyTranspiler,HarmonyPatch(typeof(StudyInteraction),"UpdateInteraction")]
        internal static IEnumerable<CodeInstruction> Reading(IEnumerable<CodeInstruction> instructions)
        {
            return ReplaceAwards(instructions,new Dictionary<MethodInfo,MethodInfo>{
                {AccessTools.Method(typeof(CharacterStats),nameof(CharacterStats.IncreaseIntellectRPC)),
                 AccessTools.Method(typeof(PlayerStatRatePatches),nameof(AwardIntellect))}
            });
        }

        [HarmonyTranspiler,HarmonyPatch(typeof(GymInteraction),"UpdateInteraction")]
        internal static IEnumerable<CodeInstruction> Gym(IEnumerable<CodeInstruction> instructions)
        {
            return ReplaceAwards(instructions,new Dictionary<MethodInfo,MethodInfo>{
                {AccessTools.Method(typeof(CharacterStats),nameof(CharacterStats.IncreaseStrengthRPC)),
                 AccessTools.Method(typeof(PlayerStatRatePatches),nameof(AwardStrength))},
                {AccessTools.Method(typeof(CharacterStats),nameof(CharacterStats.IncreaseCardioRPC)),
                 AccessTools.Method(typeof(PlayerStatRatePatches),nameof(AwardCardio))}
            });
        }

        private static IEnumerable<CodeInstruction> ReplaceAwards(IEnumerable<CodeInstruction> instructions,Dictionary<MethodInfo,MethodInfo> replacements)
        {
            foreach(var instruction in instructions)
            {
                var target=instruction.operand as MethodInfo;
                MethodInfo replacement;
                if(target!=null&&instruction.Calls(target)&&replacements.TryGetValue(target,out replacement))
                {
                    replacements.Remove(target);
                    instruction.opcode=OpCodes.Call;
                    instruction.operand=replacement;
                }
                yield return instruction;
            }
            if(replacements.Count!=0)throw new InvalidOperationException("Expected native training reward calls.");
        }

        internal static void AwardIntellect(CharacterStats stats,float amount){stats.IncreaseIntellectRPC(TrainingAmount(stats,amount));}
        internal static void AwardStrength(CharacterStats stats,float amount){stats.IncreaseStrengthRPC(TrainingAmount(stats,amount));}
        internal static void AwardCardio(CharacterStats stats,float amount){stats.IncreaseCardioRPC(TrainingAmount(stats,amount));}
        private static float TrainingAmount(CharacterStats stats,float nativeAmount)
        {
            return stats.m_bIsPlayer&&MultiplayerSession.PlayerRatesAvailable ? nativeAmount*MultiplayerSession.Settings.Training : nativeAmount;
        }

        [HarmonyTranspiler,HarmonyPatch(typeof(CharacterStats),"ControlledUpdate")]
        internal static IEnumerable<CodeInstruction> Heat(IEnumerable<CodeInstruction> instructions)
        {
            var rate=AccessTools.Field(typeof(CharacterStats),nameof(CharacterStats.m_HeatDecayRate));
            var scale=AccessTools.Method(typeof(PlayerStatRatePatches),nameof(ScaleHeatDecay));
            bool readRate=false;int count=0;
            foreach(var instruction in instructions)
            {
                yield return instruction;
                if(readRate)
                {
                    var converter=instruction.operand as MethodInfo;
                    if(converter==null||converter.DeclaringType!=typeof(HiddenFloat)||converter.Name!="op_Implicit"||converter.ReturnType!=typeof(float))
                        throw new InvalidOperationException("Expected the native heat rate conversion.");
                    yield return new CodeInstruction(OpCodes.Ldarg_0);
                    yield return new CodeInstruction(OpCodes.Call,scale);
                    count++;
                }
                readRate=instruction.opcode==OpCodes.Ldfld&&Equals(instruction.operand,rate);
            }
            if(count!=1)throw new InvalidOperationException("Expected one native passive heat decay rate.");
        }

        internal static float ScaleHeatDecay(float nativeRate,CharacterStats stats)
        {
            return stats.m_bIsPlayer&&MultiplayerSession.PlayerRatesAvailable ? nativeRate*MultiplayerSession.Settings.HeatDecay : nativeRate;
        }
    }
}
