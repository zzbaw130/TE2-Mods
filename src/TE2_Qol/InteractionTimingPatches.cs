using System;
using System.Collections.Generic;
using System.Reflection.Emit;
using HarmonyLib;

namespace TE2_Qol
{
    internal static class InteractionTimingPatches
    {
        [HarmonyPostfix,HarmonyPatch(typeof(CharacterMovement),"GetTravelDistance")]
        private static void PlayerMovement(CharacterMovement __instance,ref float __result)
        {
            var player=__instance.m_Character as Player;
            // 只在本机玩家最终速度上乘一次；保留NPC与远端玩家的原生移动。
            if(player!=null&&player.m_Gamer!=null&&player.m_Gamer.IsLocal())
                __result=InteractionTimingPolicy.MovementSpeed(__result,MultiplayerSession.Settings.Movement);
        }

        [HarmonyPrefix,HarmonyPatch(typeof(SolitaryManager),"OnTaskCompleted")]
        private static void BeforePotatoSuccess(SolitaryManager __instance,out float __state)
        {
            __state=__instance.m_TaskCompleteReduction;
            // 原版RPC发送器再次读取此字段，单独修改reduction参数不会生效。
            __instance.m_TaskCompleteReduction=InteractionTimingPolicy.PotatoSeconds(MultiplayerSession.Settings.Potato);
        }

        [HarmonyFinalizer,HarmonyPatch(typeof(SolitaryManager),"OnTaskCompleted")]
        private static void AfterPotatoSuccess(SolitaryManager __instance,float __state)
        {
            // 即使原生发送过程抛出异常，也恢复管理器原始值。
            __instance.m_TaskCompleteReduction=__state;
        }

        internal static float DeskSeconds(DeskInteraction desk)
        {
            var settings=MultiplayerSession.Settings;
            if(PlayerDeskPolicy.Instant(desk.m_DeskOwner is Player,settings.SharedDesks))return 0;
            return InteractionTimingPolicy.DeskSeconds(desk.m_DeskOpeningTime,desk.m_DeskOwner!=null,settings.Search);
        }

        [HarmonyTranspiler,HarmonyPatch(typeof(DeskInteraction),"UpdateInteraction")]
        private static IEnumerable<CodeInstruction> SearchDuration(IEnumerable<CodeInstruction> instructions)
        {
            var field=AccessTools.Field(typeof(DeskInteraction),"m_DeskOpeningTime");
            var replacement=AccessTools.Method(typeof(InteractionTimingPatches),"DeskSeconds");
            var result=new List<CodeInstruction>();int replaced=0;
            foreach(var instruction in instructions)
            {
                if(instruction.opcode==OpCodes.Ldfld&&Equals(instruction.operand,field))
                {instruction.opcode=OpCodes.Call;instruction.operand=replacement;replaced++;}
                result.Add(instruction);
            }
            // 完成判定与进度条共用同一个秒数；0在完成分支处理，不会进入除法。
            if(replaced!=2)throw new InvalidOperationException("Unexpected native desk search code: "+replaced+" duration reads.");
            return result;
        }
    }
}
