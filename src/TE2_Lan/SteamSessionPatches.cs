using System;
using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;

namespace TE2_Lan
{
    // Keep Steam's account/service state truthful. Only the game's multiplayer
    // entry and session checks use the custom server instead of Steam services.
    internal static class SteamSessionPatches
    {
        internal static bool CustomSession
        {
            get
            {
                var plugin = Plugin.Instance;
                return plugin != null && plugin.Running && plugin.Runtime != null && plugin.Runtime.Active;
            }
        }

        internal static void GetSessionAccessCode(Platform platform,
            Platform.OnlineAreaEntryResponderCallback callback, bool showSystemDialogues)
        {
            if (CustomSession && platform is SteamPlatform)
                callback(Platform.OnlineAccessErrorCode.OnlineAccessOK, showSystemDialogues);
            else platform.GetOnlineAccessCode(callback, showSystemDialogues);
        }

        internal static bool SessionOnlineCheck(Platform platform)
        {
            return (CustomSession && platform is SteamPlatform) || platform.OnlineCheck();
        }

        [HarmonyTranspiler, HarmonyPatch(typeof(NetGoOnlineHelper), "GoOnline", new Type[0])]
        private static IEnumerable<CodeInstruction> MultiplayerEntry(IEnumerable<CodeInstruction> instructions)
        {
            return Replace(instructions, "GetOnlineAccessCode", "GetSessionAccessCode", 1);
        }

        [HarmonyTranspiler, HarmonyPatch(typeof(PauseMenu), "OnPlaymodeContextItemClicked")]
        private static IEnumerable<CodeInstruction> ChangePlaymode(IEnumerable<CodeInstruction> instructions)
        {
            return Replace(instructions, "OnlineCheck", "SessionOnlineCheck", 2);
        }

        private static IEnumerable<CodeInstruction> Replace(IEnumerable<CodeInstruction> instructions,
            string originalName, string replacementName, int expected)
        {
            var original = typeof(Platform).GetMethod(originalName);
            var replacement = typeof(SteamSessionPatches).GetMethod(replacementName, BindingFlags.Static | BindingFlags.NonPublic);
            int count = 0;
            foreach (var instruction in instructions)
            {
                if ((instruction.opcode == OpCodes.Call || instruction.opcode == OpCodes.Callvirt)
                    && Equals(instruction.operand, original))
                {
                    instruction.opcode = OpCodes.Call;
                    instruction.operand = replacement;
                    count++;
                }
                yield return instruction;
            }
            if (count != expected)
                throw new InvalidOperationException("Expected " + expected + " multiplayer " + originalName + " calls, found " + count);
        }

        [HarmonyPrefix, HarmonyPatch(typeof(SteamPlatform), "OnlineAreaEntryCheckRequest")]
        internal static bool AreaEntry(bool isLeaderboard, Platform.OnlineAreaEntryCheckCallback callback)
        {
            if (!CustomSession || isLeaderboard) return true;
            if (callback != null) callback(true, Platform.OnlineAccessErrorCode.OnlineAccessOK, false);
            return false;
        }

        [HarmonyPrefix, HarmonyPatch(typeof(SteamPlatform), "IsReadyForPhoton")]
        internal static bool ReadyForPhoton(ref bool __result)
        {
            if (!CustomSession) return true;
            // A custom Photon server needs no Steam application ticket. Do not
            // write the native ticket flags: official mode must still obtain one.
            __result = true;
            return false;
        }

        [HarmonyPrefix, HarmonyPatch(typeof(Platform), "OnNetworkStatusChanged")]
        internal static bool NetworkStatus(Platform __instance)
        {
            return !CustomSession || !(__instance is SteamPlatform);
        }

        [HarmonyPrefix, HarmonyPatch(typeof(SteamPlatform), "OnCB2")]
        internal static bool SteamConnectFailed() { return SteamDisconnected(); }

        [HarmonyPrefix, HarmonyPatch(typeof(SteamPlatform), "OnCB4")]
        internal static bool SteamDisconnected()
        {
            // These callbacks only report Steam login failures. Actual custom
            // server disconnects still follow the native Photon error path.
            return !CustomSession;
        }
    }
}
