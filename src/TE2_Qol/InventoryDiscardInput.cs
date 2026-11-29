using HarmonyLib;
using UnityEngine;
namespace TE2_Qol { internal static class InventoryDiscardInput {
        private static readonly System.Reflection.FieldInfo NativeHeldTime=AccessTools.Field(typeof(Player),"m_TimeDropButtonHeld");
        private static readonly System.Reflection.FieldInfo NativeProcessed=AccessTools.Field(typeof(Player),"m_bDropitemProcessed");
        internal static void CancelHudHold(Player player)
        {
            if(player==null)return;
            bool held=player.m_Gamer!=null&&player.m_Gamer.m_RewiredPlayer!=null&&player.m_Gamer.m_RewiredPlayer.GetButton("UI_Drop");
            NativeHeldTime.SetValue(player,0f);NativeProcessed.SetValue(player,held);
            var ui=player.GetMyTrackedUIElements();if(ui!=null)ui.HidePressAndHold();
        }
} }
