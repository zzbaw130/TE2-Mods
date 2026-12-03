using System;
using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;
using ExitGames.Client.Photon;
using HarmonyLib;
namespace TE2_Lan.Diagnostics
{
    [HarmonyPatch]
    internal static class OperationPatch
    {
        private static MethodBase TargetMethod()
        {
            return typeof(PhotonNetwork).Assembly.GetType("NetworkingPeer", true).GetMethod("OnOperationResponse", new[] { typeof(OperationResponse) });
        }
        private static void Prefix(OperationResponse __0)
        {
            if (!ConnectionDiagnostics.Active || __0 == null || __0.ReturnCode == 0 || !FailureText.IsConnectionOperation(__0.OperationCode)) return;
            if (PhotonNetwork.connectionStateDetailed == ClientState.Disconnecting) return;
            // A normal empty random search is retained for a terminal dialog, but never creates its own popup.
            var response = __0;
            ConnectionDiagnostics.Guard(delegate { ConnectionDiagnostics.Capture(FailureSource.Operation, response.ReturnCode, response.OperationCode, response.DebugMessage); });
        }
    }
    [HarmonyPatch]
    internal static class StatusPatch
    {
        private static MethodBase TargetMethod()
        {
            return typeof(PhotonNetwork).Assembly.GetType("NetworkingPeer", true).GetMethod("OnStatusChanged", new[] { typeof(StatusCode) });
        }
        private static void Prefix(StatusCode __0)
        {
            int code = (int)__0;
            if (FailureText.IsTransportFailure(code)) ConnectionDiagnostics.Guard(delegate { ConnectionDiagnostics.Capture(FailureSource.Transport, code, 0, string.Empty); });
        }
    }
    [HarmonyPatch]
    internal static class LifecyclePatches
    {
        [HarmonyPrefix, HarmonyPatch(typeof(T17NetConnectAndJoinRoom), "RequestConnectionState")]
        private static void Request(T17NetConnectAndJoinRoom __instance, NetConnectionState state, bool silentErrorDialogMode)
        {
            ConnectionDiagnostics.Guard(delegate
            {
                if (state != NetConnectionState.OfflineMode && (!silentErrorDialogMode || __instance.GetRequestedConnectionState() == NetConnectionState.OfflineMode))
                    ConnectionDiagnostics.History.Reset();
            });
        }
        [HarmonyPrefix, HarmonyPriority(Priority.First), HarmonyPatch(typeof(T17NetConnectAgent), "ConnectToRegion")]
        private static void Attempt(CloudRegionCode region)
        {
            ConnectionDiagnostics.Guard(delegate { ConnectionDiagnostics.Region = region == CloudRegionCode.none ? "auto" : region.ToString(); ConnectionDiagnostics.History.BeginAttempt(); });
        }
        [HarmonyPrefix, HarmonyPatch(typeof(NetGoOnlineHelper), "GoOnline", new Type[0])]
        private static void UserConnect() { ConnectionDiagnostics.Guard(ConnectionDiagnostics.History.Reset); }
        [HarmonyPrefix, HarmonyPatch(typeof(NetGoOnlineHelper), "Cancel", new[] { typeof(T17DialogBox) })]
        private static void UserCancel(T17DialogBox __0) { if (__0 != null) ConnectionDiagnostics.Guard(ConnectionDiagnostics.History.Reset); }
        [HarmonyPostfix, HarmonyPatch(typeof(T17NetConnectAndJoinRoom), "OnConnectedToMaster")]
        private static void Master() { ConnectionDiagnostics.Guard(delegate { if (!PhotonNetwork.offlineMode) ConnectionDiagnostics.History.Succeed(false); }); }
        [HarmonyPostfix, HarmonyPatch(typeof(T17NetConnectAndJoinRoom), "OnJoinedRoom")]
        private static void Joined() { ConnectionDiagnostics.Guard(delegate { if (!PhotonNetwork.offlineMode) ConnectionDiagnostics.History.Succeed(true); }); }
        [HarmonyPrefix, HarmonyPatch(typeof(T17NetManager), "OnFailedToConnectToPhoton")]
        private static void ConnectCause(DisconnectCause cause) { Cause(cause); }
        [HarmonyPrefix, HarmonyPatch(typeof(T17NetManager), "OnConnectionFail")]
        private static void ConnectionCause(DisconnectCause cause) { Cause(cause); }
        private static void Cause(DisconnectCause cause)
        {
            ConnectionDiagnostics.Guard(delegate { ConnectionDiagnostics.Capture(FailureSource.Transport, (int)cause, 0, string.Empty); });
        }
    }
    [HarmonyPatch(typeof(T17NetConnectAgent), "Update")]
    internal static class TimeoutPatch
    {
        private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
        {
            var original = typeof(PhotonNetwork).GetMethod("Disconnect");
            var replacement = typeof(TimeoutPatch).GetMethod("DisconnectAfterDeadline", BindingFlags.Static | BindingFlags.NonPublic);
            int count = 0;
            foreach (var instruction in instructions)
            {
                if ((instruction.opcode == OpCodes.Call || instruction.opcode == OpCodes.Callvirt) && Equals(instruction.operand, original)) { instruction.opcode = OpCodes.Call; instruction.operand = replacement; count++; }
                yield return instruction;
            }
            if (count != 1) throw new InvalidOperationException("Expected one native ten-second connection timeout, found " + count);
        }
        internal static void DisconnectAfterDeadline()
        {
            ConnectionDiagnostics.Guard(delegate { ConnectionDiagnostics.Capture(FailureSource.Client, FailureText.ConnectDeadline, 0, string.Empty); });
            PhotonNetwork.Disconnect();
        }
    }
    [HarmonyPatch]
    internal static class DialogPatches
    {
        [HarmonyPrefix, HarmonyPatch(typeof(T17DialogBox), "Initialize")]
        private static void Initialize(T17DialogBox __instance, ref string message, ref bool bLocalizeMessage, ErrorDialogHandler.Type errorCode, out Failure __state)
        {
            DiagnosticDialogs.Restore(__instance);
            __state = null;
            if (!ConnectionDiagnostics.Active || !DiagnosticDialogs.IsNetwork(errorCode, message)) return;
            string replacement = null;
            Failure failure = null;
            string originalMessage = message;
            bool localized = bLocalizeMessage;
            ConnectionDiagnostics.Guard(delegate
            {
                failure = DiagnosticDialogs.Select(errorCode, originalMessage);
                string original = originalMessage;
                if (localized && !Localization.Get(originalMessage, out original)) original = string.Empty;
                replacement = FailureText.Format(failure, original, ConnectionDiagnostics.Text);
            });
            if (replacement == null) return;
            message = replacement; bLocalizeMessage = false; __state = failure;
        }
        [HarmonyPostfix, HarmonyPatch(typeof(T17DialogBox), "Initialize")]
        private static void Initialized(T17DialogBox __instance, Failure __state)
        {
            if (__state != null) ConnectionDiagnostics.Guard(delegate { DiagnosticDialogs.Attach(__instance, __state); });
        }
        [HarmonyPostfix, HarmonyPatch(typeof(T17DialogBox), "Show")]
        private static void Shown(T17DialogBox __instance) { ConnectionDiagnostics.Guard(delegate { DiagnosticDialogs.MarkShown(__instance); }); }
        [HarmonyPrefix, HarmonyPatch(typeof(T17DialogBox), "Hide")]
        private static void Hidden(T17DialogBox __instance) { DiagnosticDialogs.Restore(__instance); }
    }
}
