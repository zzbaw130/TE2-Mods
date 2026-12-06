using HarmonyLib;
using UnityEngine;

namespace TE2_Qol
{
    internal static class SwagBagPatches
    {
        [HarmonyPostfix,HarmonyPatch(typeof(SwagBagInteraction),"RPC_SetBagPosition")]
        internal static void Placed(ref bool ___m_bIsHidden)
        {
            // Native SetSwagBag clears this only on its caller. Guests receive
            // the position RPC, which otherwise leaves the initial hidden flag set.
            ___m_bIsHidden=false;
        }

        [HarmonyPrefix,HarmonyPatch(typeof(SwagBagInteraction),"TryOpenSwagBag")]
        internal static void Opening(SwagBagInteraction __instance,Vector3 ___HidePosition,ref bool ___m_bIsHidden)
        {
            // Reconcile an already restored/late-joined bag too. Native HideBag
            // moves it to this exact sentinel; visible bags must not stay hidden.
            if(___m_bIsHidden&&__instance.transform.position!=___HidePosition)___m_bIsHidden=false;
        }

        [HarmonyPostfix,HarmonyPatch(typeof(SwagBagInteraction),"TryOpenSwagBag")]
        internal static void Opened(SwagBagInteraction __instance)
        {
            var player=__instance.GetLocalInteractingCharacter() as Player;
            var flow=InGameMenuFlow.Instance;
            if(player==null||player.m_Gamer==null||!player.m_Gamer.IsLocal()||flow==null
                ||flow.AnyMenusOpen(player.m_PlayerCameraManagerBindingID))return;
            InGameMenuFlow.PlayerIGMData data;flow.GetCorrectIGMData(player.m_PlayerCameraManagerBindingID,out data);
            var root=data!=null?data.m_PlayerRootMenu:null;
            var container=__instance.m_LinkedItemContainer;
            Plugin.Log.LogInfo("[swag bag] open not completed: player="+player.m_PlayerNumber
                +" binding="+player.m_PlayerCameraManagerBindingID+" items="+(container!=null?container.GetItemCount():-1)
                +" hidden="+__instance.IsHidden+" menuReady="+(root!=null&&root.HasPanelsToShow(InGameRootMenu.InGameMenuTypeToOpen.SwagBag))
                +" openContainer="+(player.m_OpenContainer==container));
        }
    }
}
