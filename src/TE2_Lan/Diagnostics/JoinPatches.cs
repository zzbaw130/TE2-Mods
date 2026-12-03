using System;
using System.Reflection;
using HarmonyLib;
namespace TE2_Lan.Diagnostics
{
    [HarmonyPatch]
    internal static class JoinPatches
    {
        private static readonly FieldInfo RoomName = typeof(NetJoinRoomHelper).GetField("m_RoomName", BindingFlags.Instance | BindingFlags.NonPublic);
        private static readonly FieldInfo AnswerReceived = typeof(NetJoinRoomHelper).GetField("m_bAnswerReceived", BindingFlags.Instance | BindingFlags.NonPublic);
        [HarmonyPrefix, HarmonyPatch(typeof(NetJoinRoomHelper), "HandleJoinRoomResult")]
        private static void Result(NetJoinRoomHelper __instance, short result)
        {
            ConnectionDiagnostics.Guard(delegate
            {
                var lobby = T17NetLobbyManager.Instance;
                bool nativeSuccess = result == 0 && T17NetManager.IsConnectedOnline() && lobby != null
                    && lobby.RoomName == (string)RoomName.GetValue(__instance);
                bool received = (bool)AnswerReceived.GetValue(__instance);
                int code = JoinFailurePolicy.TerminalCode(result, nativeSuccess, received);
                if (code == 0) return;
                ConnectionDiagnostics.Capture(result > 0 ? FailureSource.Operation : FailureSource.Client, code, result > 0 ? 226 : 0, string.Empty);
            });
        }
        [HarmonyPostfix, HarmonyPatch(typeof(T17NetJoinSpecificRoomAgent), "AttemptJoinRoom")]
        private static void Sent(bool __result)
        {
            if (!__result) ConnectionDiagnostics.Guard(delegate { ConnectionDiagnostics.Capture(FailureSource.Client, FailureText.JoinNotSent, 0, string.Empty); });
        }
    }
}
