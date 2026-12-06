using System;
using System.Collections.Generic;
using System.Reflection.Emit;
using HarmonyLib;
using UnityEngine;

namespace TE2_Qol
{
    internal static class FriendlyFirePatches
    {
        // Use the native player type, never outfit/role or local ownership: remote
        // players and every local split-screen player belong to the same coop team.
        internal static bool Protected(Character attacker,Character target)
        {
            if(!(attacker is Player)||!(target is Player)||attacker==target||!MultiplayerSession.Ready||!MultiplayerSession.Settings.DisableFriendlyFire)return false;
            var config=ConfigManager.GetInstance();
            return config!=null&&config.gameType!=PrisonConfig.ConfigType.Versus;
        }

        private static readonly Action<Player> DisableTarget=(Action<Player>)Delegate.CreateDelegate(
            typeof(Action<Player>),AccessTools.Method(typeof(Player),"DisableTargetElement"));

        [HarmonyPrefix,HarmonyPatch(typeof(Player),"OwnerFixedUpdate")]
        internal static void ClearProtectedTarget(Player __instance)
        {
            // Also removes the native target marker and combat-facing state when
            // the host turns the setting on while a teammate is already locked.
            if(Protected(__instance,__instance.m_CharacterTarget))DisableTarget(__instance);
        }

        [HarmonyPrefix,HarmonyPatch(typeof(Character),"SetCharacterTarget")]
        internal static void SetTarget(Character __instance,ref Character target)
        {if(Protected(__instance,target))target=null;}

        internal static void AddTarget(List<Character> targets,Character target,Player attacker)
        {if(!Protected(attacker,target))targets.Add(target);}

        internal static Character MouseTarget(TrackableUIElementsReporter reporter,Player attacker)
        {
            var target=reporter.CharacterOwner;
            return Protected(attacker,target)?null:target;
        }

        [HarmonyTranspiler,HarmonyPatch(typeof(Player),"OwnerFixedUpdate")]
        internal static IEnumerable<CodeInstruction> TargetCandidates(IEnumerable<CodeInstruction> instructions)
        {
            var add=AccessTools.Method(typeof(List<Character>),"Add");
            var owner=AccessTools.PropertyGetter(typeof(TrackableUIElementsReporter),"CharacterOwner");
            var result=new List<CodeInstruction>();int adds=0,mouse=0;
            foreach(var instruction in instructions)
            {
                bool list=instruction.Calls(add),pointer=instruction.Calls(owner);
                if(list||pointer)
                {
                    // Keep labels/exception boundaries on the original operation
                    // boundary, before the newly required attacker argument.
                    var self=new CodeInstruction(OpCodes.Ldarg_0);
                    self.MoveLabelsFrom(instruction);self.MoveBlocksFrom(instruction);result.Add(self);
                    instruction.opcode=OpCodes.Call;
                    instruction.operand=AccessTools.Method(typeof(FriendlyFirePatches),list?"AddTarget":"MouseTarget");
                    if(list)adds++;else mouse++;
                }
                result.Add(instruction);
            }
            // Both candidate/history lists and the two mouse reads must agree;
            // rejecting only SetCharacterTarget would leave a highlighted ally.
            if(adds!=2||mouse!=2)throw new InvalidOperationException("Unexpected native combat targeting: "+adds+" list adds, "+mouse+" mouse targets.");
            return result;
        }

        internal static Character HitCandidate(GameObject hit,Character attacker)
        {
            var target=hit.GetComponentInParent<Character>();
            return Protected(attacker,target)?null:target;
        }

        [HarmonyTranspiler,HarmonyPatch(typeof(Character),"AttackAnimationDoDamageEvent")]
        internal static IEnumerable<CodeInstruction> HitCandidates(IEnumerable<CodeInstruction> instructions)
        {
            var lookup=AccessTools.Method(typeof(GameObject),"GetComponentInParent",Type.EmptyTypes).MakeGenericMethod(typeof(Character));
            var result=new List<CodeInstruction>();int hits=0;
            foreach(var instruction in instructions)
            {
                if(instruction.Calls(lookup))
                {
                    var self=new CodeInstruction(OpCodes.Ldarg_0);
                    self.MoveLabelsFrom(instruction);self.MoveBlocksFrom(instruction);result.Add(self);
                    instruction.opcode=OpCodes.Call;instruction.operand=AccessTools.Method(typeof(FriendlyFirePatches),"HitCandidate");hits++;
                }
                result.Add(instruction);
            }
            // Exclude allies before the native hit flag/cache so misses do not
            // consume weapon durability or generate hit effects/rumble.
            if(hits!=1)throw new InvalidOperationException("Unexpected native combat hit lookup: "+hits);
            return result;
        }

        [HarmonyPrefix,HarmonyPatch(typeof(Player),"DamageCharacter")]
        internal static bool PlayerDamage(Player __instance,Character target)
        {return !Protected(__instance,target);}

        [HarmonyPrefix,HarmonyPatch(typeof(Character),"DamageCharacter")]
        internal static bool CharacterDamage(Character __instance,Character target)
        {return !Protected(__instance,target);}

        [HarmonyPrefix,HarmonyPatch(typeof(Character),"DamageCharacterEvent")]
        internal static bool ReceivedDamage(Character __instance,Character targetCharacter)
        {
            // Native network events reach this method directly. Reject before
            // block energy, knockback, sound and health changes on every peer.
            return !Protected(__instance,targetCharacter);
        }
    }
}
