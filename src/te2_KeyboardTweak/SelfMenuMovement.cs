using System;
using System.Collections.Generic;
using System.Reflection.Emit;
using HarmonyLib;
using UnityEngine;
using UnityEngine.UI;
namespace TE2_KeyboardTweak
{
    internal static class SelfMenuMovement
    {
        internal static bool CanMove(InGameRootMenu root)
        {
            if(root==null||root.CurrentGamer==null||!root.gameObject.activeInHierarchy)return false;
            var gamer=root.CurrentGamer;var player=gamer.m_PlayerObject;var input=gamer.m_RewiredPlayer;
            var events=root.CachedEventSystem;var selected=events!=null?events.currentSelectedGameObject:null;
            var field=selected!=null?selected.GetComponent<InputField>():null;
            return Plugin.Focused&&MenuControlPolicy.CanMove(root.m_CurrentInGameMenuType==InGameRootMenu.InGameMenuTypeToOpen.MainSelf,
                true,gamer.IsLocal(),player!=null&&!gamer.m_bIsInPlayerSelectMenu&&gamer.m_eCharacterSelectionStage==Gamer.CharacterSelectionStage.EnabledInGame,
                input!=null&&T17EventSystem.GetStateForRewiredPlayer(input)==T17EventSystem.InputCateogryStates.InGameMenu,
                player!=null&&player.IsBrowsingPauseMenu,player!=null&&player.IsBrowsingMainMap,T17DialogBoxManager.HasDialogsForGamer(gamer),field!=null&&field.isFocused,true);
        }
    }
    internal static class SelfMenuMovementPatches
    {
        internal static bool BlockAutoFocus(T17RewiredStandaloneInputModule module)
        {
            var events=module.GetComponent<T17EventSystem>();var gamer=events!=null?events.AssignedGamer:null;
            if(gamer!=null&&gamer.m_RewiredPlayer!=null&&BindingPolicy.Self(BindingRuntime.Context(gamer.m_RewiredPlayer)))
            {
                var input=gamer.m_RewiredPlayer;
                // Navigation remains entirely native when the user binds it.
                // Unbound keys and movement must not steal mouse focus. A bound
                // UI action is still allowed to switch to keyboard navigation.
                bool navigation=Mathf.Abs(input.GetAxis("UI_Horizontal"))>0.01f||Mathf.Abs(input.GetAxis("UI_Vertical"))>0.01f
                    ||input.GetButton("CycleLeft")||input.GetButton("CycleRight")||input.GetButton("UI_Submit")||input.GetButton("UI_Close")||input.GetButton("UI_PutIntoHidden");
                if(!navigation)return true;
            }
            return T17BlockKeyboardAutoFocus.IsAutoFocusBlocked();
        }
        [HarmonyTranspiler,HarmonyPatch(typeof(T17RewiredStandaloneInputModule),"UpdateActiveConfig")]
        private static IEnumerable<CodeInstruction> KeepMouseFocus(IEnumerable<CodeInstruction> instructions)
        {
            var native=AccessTools.Method(typeof(T17BlockKeyboardAutoFocus),"IsAutoFocusBlocked");var replacement=AccessTools.Method(typeof(SelfMenuMovementPatches),"BlockAutoFocus");int count=0;
            foreach(var instruction in instructions)
            {if(Equals(instruction.operand,native)){var module=new CodeInstruction(OpCodes.Ldarg_0);module.labels.AddRange(instruction.labels);instruction.labels.Clear();module.blocks.AddRange(instruction.blocks);instruction.blocks.Clear();yield return module;instruction.opcode=OpCodes.Call;instruction.operand=replacement;count++;}yield return instruction;}
            if(count!=1)throw new InvalidOperationException("Native keyboard focus check changed: "+count);
        }
    }
}
