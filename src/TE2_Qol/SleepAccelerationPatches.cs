using System;
using System.Collections.Generic;
using System.Reflection.Emit;
using HarmonyLib;

namespace TE2_Qol
{
    internal static class SleepAccelerationPatches
    {
        [HarmonyPrefix,HarmonyPatch(typeof(RoutineManager),"ProcessTime")]
        internal static void BeforeTime(RoutineManager __instance,out float __state)
        {SleepAccelerationRuntime.Tick(__instance);__state=SleepAccelerationRuntime.Active?__instance.GetElapsedSeconds():-1f;}

        [HarmonyPostfix,HarmonyPatch(typeof(RoutineManager),"ProcessTime")]
        internal static void AfterTime(RoutineManager __instance,float __state)
        {SleepAccelerationRuntime.AfterTime(__instance,__state);}

        [HarmonyPostfix,HarmonyPatch(typeof(RoutineManager),"GetCurrentGameSecondsPerRealSecond")]
        internal static void Rate(RoutineManager __instance,ref float __result)
        {__result=SleepAccelerationRuntime.LimitRate(__instance,__result);}

        [HarmonyPostfix,HarmonyPatch(typeof(RoutineManager),"ShouldSpeedUpForSleeping")]
        internal static void NativeSleep(ref bool __result)
        {
            // While the mod owns a daytime session, use the native synchronized
            // fast-forward flag. This avoids the night-only end+1 minute jump.
            if(SleepAccelerationRuntime.Active||SleepAccelerationRuntime.MorningBlocked)__result=false;
        }

        [HarmonyPostfix,HarmonyPatch(typeof(RoutineManager),"OnPlayerSleepingInOwnBed")]
        internal static void BedChanged(RoutineManager __instance)
        {SleepAccelerationRuntime.Tick(__instance);}

        [HarmonyPrefix,HarmonyPatch(typeof(Player),"ProcessStopInteraction")]
        internal static bool StopInteraction(Player __instance,ref float ___m_StopInteractionTimePressed,ref bool __result)
        {
            if(!SoloSleepConfirmation.BlocksStopInteraction(__instance))return true;
            ___m_StopInteractionTimePressed=0f;__result=false;return false;
        }

        [HarmonyPrefix,HarmonyPatch(typeof(RoutineManager),"RPC_SyncTime")]
        internal static void Sync(RoutineManager __instance,float elapsedIngameSeconds)
        {SleepAccelerationRuntime.BeforeSync(__instance,elapsedIngameSeconds);}

        [HarmonyPostfix,HarmonyPatch(typeof(RoutineManager),"OnDestroy")]
        internal static void Destroyed(RoutineManager __instance)
        {SleepAccelerationRuntime.Destroyed(__instance);}

        [HarmonyPrefix,HarmonyPatch(typeof(Character),"SetIsTardy")]
        internal static bool Tardy(Character __instance,bool value)
        {return !value||!SleepAccelerationRuntime.AttendanceProtected(__instance);}

        [HarmonyPrefix,HarmonyPatch(typeof(Character),"SetIsMissing")]
        internal static bool Missing(Character __instance,bool value)
        {return !value||!SleepAccelerationRuntime.AttendanceProtected(__instance);}

        [HarmonyPrefix,HarmonyPatch(typeof(JobsManager),"HandleJobTimeEnded")]
        internal static void JobEnded(RoutinesData.Routine oldRoutine,ref bool shouldQuotaBeForgiven)
        {
            // Use the native forgiveness branch. Earned rewards and job cleanup
            // run, but failure counters and dismissal do not, including NPC jobs.
            if(SleepAccelerationRuntime.Protected(oldRoutine))shouldQuotaBeForgiven=true;
        }

        [HarmonyPrefix,HarmonyPatch(typeof(AICharacter_Guard),"SearchDesks")]
        internal static bool SearchDesks(RoutinesData.Routine routine,List<DeskInteraction> ___m_DesksToSearchThisRoutine)
        {
            if(!SleepAccelerationRuntime.Protected(routine))return true;
            if(___m_DesksToSearchThisRoutine!=null)___m_DesksToSearchThisRoutine.Clear();return false;
        }

        [HarmonyPrefix,HarmonyPatch(typeof(ObjectiveManager),"Update")]
        internal static bool Quests(){return !SleepAccelerationRuntime.Active;}

        [HarmonyTranspiler,HarmonyPatch(typeof(RoutineManager),"GetFastForwardFactor")]
        internal static IEnumerable<CodeInstruction> FactorFlag(IEnumerable<CodeInstruction> instructions)
        {return NativeFlag(instructions);}

        [HarmonyTranspiler,HarmonyPatch(typeof(RoutineManager),"IsTimeSpedUp")]
        internal static IEnumerable<CodeInstruction> SpeedFlag(IEnumerable<CodeInstruction> instructions)
        {return NativeFlag(instructions);}

        internal static IEnumerable<CodeInstruction> NativeFlag(IEnumerable<CodeInstruction> instructions)
        {
            var field=AccessTools.Field(typeof(RoutineManager),"m_bFastForward");
            var replacement=AccessTools.Method(typeof(SleepAccelerationRuntime),"FastForwardEnabled");int found=0;
            var result=new List<CodeInstruction>();
            foreach(var code in instructions)
            {
                if(code.opcode==OpCodes.Ldfld&&Equals(code.operand,field))
                {code.opcode=OpCodes.Call;code.operand=replacement;found++;}
                result.Add(code);
            }
            if(found!=1)throw new InvalidOperationException("Unexpected native fast-forward flag reads: "+found);
            return result;
        }

        internal static bool JobOfficerOnTime(Player player)
        {return SleepAccelerationRuntime.AttendanceProtected(player)||AICharacter_JobOfficer.CharacterOnTime();}

        [HarmonyTranspiler,HarmonyPatch(typeof(Player),"OwnerUpdate")]
        internal static IEnumerable<CodeInstruction> JobOfficer(IEnumerable<CodeInstruction> instructions)
        {
            var native=AccessTools.Method(typeof(AICharacter_JobOfficer),"CharacterOnTime");
            var replacement=AccessTools.Method(typeof(SleepAccelerationPatches),"JobOfficerOnTime");
            var result=new List<CodeInstruction>();int found=0;
            foreach(var code in instructions)
            {
                if(code.Calls(native))
                {
                    var self=new CodeInstruction(OpCodes.Ldarg_0);self.MoveLabelsFrom(code);self.MoveBlocksFrom(code);result.Add(self);
                    code.opcode=OpCodes.Call;code.operand=replacement;found++;
                }
                result.Add(code);
            }
            if(found!=1)throw new InvalidOperationException("Unexpected native job-officer attendance checks: "+found);
            return result;
        }

        [HarmonyTranspiler,HarmonyPatch(typeof(Character),"RoutineChanged")]
        internal static IEnumerable<CodeInstruction> RoutinePenalty(IEnumerable<CodeInstruction> instructions)
        {
            var codes=new List<CodeInstruction>(instructions);int found=0;
            var result=new List<CodeInstruction>();
            for(int i=0;i<codes.Count;i++)
            {
                var code=codes[i];
                // Original flag calculation ends with stloc.0, followed by the
                // oldRoutine null guard. Reuse its exit label to bypass ONLY the
                // old-routine penalty block, preserving destination/grace setup.
                if(i>0&&i+1<codes.Count&&codes[i-1].opcode==OpCodes.Stloc_0&&code.opcode==OpCodes.Ldarg_1
                    &&(codes[i+1].opcode==OpCodes.Brfalse||codes[i+1].opcode==OpCodes.Brfalse_S))
                {
                    var self=new CodeInstruction(OpCodes.Ldarg_0);self.MoveLabelsFrom(code);self.MoveBlocksFrom(code);result.Add(self);
                    result.Add(new CodeInstruction(OpCodes.Ldarg_1));
                    result.Add(new CodeInstruction(OpCodes.Call,AccessTools.Method(typeof(SleepAccelerationRuntime),"SkipRoutinePenalty")));
                    result.Add(new CodeInstruction(OpCodes.Brtrue,codes[i+1].operand));found++;
                }
                result.Add(code);
            }
            if(found!=1)throw new InvalidOperationException("Unexpected native routine penalty guards: "+found);
            return result;
        }
    }
}
