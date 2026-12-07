using TE2_ModMenu;
using HarmonyLib;
using UnityEngine.UI;
namespace TE2_Qol
{
    internal static class ProfileHotkeyPatches
    {
        [HarmonyPostfix,HarmonyPatch(typeof(Player),"ProcessShowSelfMenu")]
        private static void Updated(Player __instance,ref bool __result)
        {
            if(InputApi.IsArea(__instance,InputArea.InventoryHud|InputArea.ItemTooltip))return;
            // Run after the native opener: it clears inventory requests and
            // handles C/J. A newly requested Q open must not close itself.
            if(__result||!Plugin.Focused||!__instance.CheckInputEnabled(Player.PlayerInputs.ShowSelfMenu))return;
            var gamer=__instance.m_Gamer;var flow=InGameMenuFlow.Instance;
            if(gamer==null||!gamer.IsLocal()||gamer.m_RewiredPlayer==null||flow==null||__instance.m_bPendingRequest
                ||__instance.IsBrowsingHudMenu||__instance.IsBrowsingPauseMenu||__instance.IsBrowsingMainMap
                ||T17DialogBoxManager.HasDialogsForGamer(gamer))return;
            var input=gamer.m_RewiredPlayer;
            if(T17EventSystem.GetStateForRewiredPlayer(input)!=T17EventSystem.InputCateogryStates.InGameMenu
                ||!input.GetButtonDown("Open Ingame Menu"))return;
            InGameMenuFlow.PlayerIGMData data;
            flow.GetCorrectIGMData(__instance.m_PlayerCameraManagerBindingID,out data);
            var root=data!=null?data.m_PlayerRootMenu:null;
            if(root==null||!root.gameObject.activeInHierarchy||root.m_CurrentInGameMenuType!=InGameRootMenu.InGameMenuTypeToOpen.MainSelf||root.m_MainTabPanel==null)return;
            var events=root.CachedEventSystem;var selected=events!=null?events.currentSelectedGameObject:null;
            var field=selected!=null?selected.GetComponent<InputField>():null;if(field!=null&&field.isFocused)return;
            if(root.m_MainTabPanel.CurrentTabIndex==0)__result=__instance.RequestCloseContainer();
            else
            {
                root.m_MainTabPanel.AttemptToSetTabIndex(0,null);
                __result=true;
            }
        }
    }
}
