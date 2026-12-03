using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;

namespace TE2_ModMenu
{
    internal static class ClickOffOwnership
    {
        private static readonly FieldInfo Menus=AccessTools.Field(typeof(InGameMenuFlow),"m_PlayersIGMData");
        internal static Player Resolve(InGameMenuFlow.PlayerIGMData data)
        {
            if(data==null||data.m_PlayerBindingID==CameraManager.PlayerBindingID.CM_PBID_UNSET)return null;
            Player result=null;
            foreach(var player in Player.GetAllPlayers())
            {
                if(player==null||player.m_Gamer==null||!player.m_Gamer.IsLocal()
                    ||player.m_PlayerCameraManagerBindingID!=data.m_PlayerBindingID)continue;
                var input=player.m_Gamer.m_RewiredPlayer;
                if(input==null||input.controllers==null||!input.controllers.hasMouse)continue;
                // A binding must identify one local mouse player. Never pick the first remote/stale entry.
                if(result!=null)return null;
                result=player;
            }
            return result;
        }
        internal static void Refresh(InGameMenuFlow.PlayerIGMData data)
        {
            if(data==null)return;
            data.m_MousePlayer=Resolve(data)!=null;
            if(data.m_ClickOffButton!=null)
            {
                bool visible=data.OpenMenuCount>0&&data.m_MousePlayer;
                if(data.m_ClickOffButton.gameObject.activeSelf!=visible)data.m_ClickOffButton.gameObject.SetActive(visible);
            }
        }
        internal static void RefreshAll(InGameMenuFlow flow)
        {
            if(flow==null)return;
            var menus=Menus.GetValue(flow) as IEnumerable<InGameMenuFlow.PlayerIGMData>;
            if(menus!=null)foreach(var data in menus)Refresh(data);
        }
    }
    internal static class ClickOffPatches
    {
        // CheckMenuInstances assigns camera binding IDs near the end; inspect only after it completes.
        [HarmonyPostfix,HarmonyPatch(typeof(InGameMenuFlow),"CheckMenuInstances")]
        private static void MenusReady(InGameMenuFlow __instance){ClickOffOwnership.RefreshAll(__instance);}
        // Ownership is asynchronous for a guest. Repair the cached mouse flag once the local player is bound.
        [HarmonyPostfix,HarmonyPatch(typeof(Player),"SetUpGamer")]
        private static void PlayerReady(Gamer gamer)
        {if(gamer!=null&&gamer.IsLocal())ClickOffOwnership.RefreshAll(InGameMenuFlow.Instance);}
        [HarmonyPrefix,HarmonyPatch(typeof(InGameMenuFlow.PlayerIGMData),"set_OpenMenuCount")]
        private static void Opening(InGameMenuFlow.PlayerIGMData __instance)
        {__instance.m_MousePlayer=ClickOffOwnership.Resolve(__instance)!=null;}
        [HarmonyPrefix,HarmonyPatch(typeof(InGameMenuFlow.PlayerIGMData),"ClickOffCloseContainer")]
        private static bool Close(InGameMenuFlow.PlayerIGMData __instance)
        {
            var player=ClickOffOwnership.Resolve(__instance);
            if(player!=null&&__instance.AnyMenusOpen&&__instance.m_PlayerRootMenu!=null)
            {
                player.RequestCloseContainer();
                player.RequestStopInteraction();
            }
            return false;
        }
    }
}
