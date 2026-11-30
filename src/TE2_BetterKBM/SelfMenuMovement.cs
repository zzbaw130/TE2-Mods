using System;
using TE2_ModMenu;
using UnityEngine;
using UnityEngine.UI;
namespace TE2_BetterKBM
{
    internal static class SelfMenuMovement
    {
        private static bool Focused=true;
        private static IDisposable Registration;
        internal static void Initialize(Plugin owner)
        {
            Registration=KeyboardApi.RegisterInputInheritance(owner,"SelfMenuMovement",KeyboardPage.Self,KeyboardPage.Game,
                new[]{"Move_Horizontal","Move_Vertical","Walk"},delegate{return Plugin.Walking.Value;},CanMove);
        }
        internal static void Focus(bool focused){Focused=focused;}
        internal static void Shutdown(){if(Registration!=null){Registration.Dispose();Registration=null;}}
        internal static bool CanMove(InGameRootMenu root)
        {
            if(root==null||root.CurrentGamer==null||!root.gameObject.activeInHierarchy)return false;
            var gamer=root.CurrentGamer;var player=gamer.m_PlayerObject;var input=gamer.m_RewiredPlayer;
            var events=root.CachedEventSystem;var selected=events!=null?events.currentSelectedGameObject:null;
            var field=selected!=null?selected.GetComponent<InputField>():null;
            return Focused&&MenuControlPolicy.CanMove(root.m_CurrentInGameMenuType==InGameRootMenu.InGameMenuTypeToOpen.MainSelf,
                true,gamer.IsLocal(),player!=null&&!gamer.m_bIsInPlayerSelectMenu&&gamer.m_eCharacterSelectionStage==Gamer.CharacterSelectionStage.EnabledInGame,
                input!=null&&T17EventSystem.GetStateForRewiredPlayer(input)==T17EventSystem.InputCateogryStates.InGameMenu,
                player!=null&&player.IsBrowsingPauseMenu,player!=null&&player.IsBrowsingMainMap,T17DialogBoxManager.HasDialogsForGamer(gamer),field!=null&&field.isFocused,true);
        }
    }
}
