using System;
using System.Reflection;
using BepInEx.Bootstrap;
using BepInEx.Configuration;
using BepInEx.Logging;
using HarmonyLib;
using UnityEngine;

namespace TE2_Lan.Diagnostics
{
    // Display only. The plugin lifecycle controls diagnostics independently of LAN transport mode.
    internal static class ConnectionDiagnostics
    {
        internal static readonly FailureHistory History = new FailureHistory();
        internal static string Region = "auto";
        private static Plugin owner;
        private static ConfigEntry<bool> enabled;
        private static ManualLogSource log;
        internal static bool Active { get { return owner != null && owner.Running && enabled != null && enabled.Value; } }
        internal static double Now { get { return Time.realtimeSinceStartup; } }
        internal static string Text(string key) { return Plugin.Text("Diagnostics." + key); }

        internal static void Start(Plugin plugin, Harmony harmony, ConfigEntry<bool> setting, ManualLogSource logger)
        {
            owner = plugin; enabled = setting; log = logger;
            RetireLegacyNetwork();
            Reset();
            enabled.SettingChanged += SettingChanged;
            foreach (var type in new[] { typeof(OperationPatch), typeof(StatusPatch), typeof(LifecyclePatches), typeof(TimeoutPatch), typeof(JoinPatches), typeof(DialogPatches) })
            {
                var methods = harmony.CreateClassProcessor(type, true).Patch();
                if (methods == null || methods.Count == 0) throw new InvalidOperationException("Missing diagnostic hooks: " + type.Name);
            }
        }
        private static void RetireLegacyNetwork()
        {
            BepInEx.PluginInfo legacy;
            if (!Chainloader.PluginInfos.TryGetValue("TE2_Network", out legacy) || legacy.Instance == null) return;
            // Soft dependency orders the retired plugin before us. Its existing shutdown removes
            // the timeout transpiler, dialog callbacks and Update activity without changing its cfg.
            var cleanup = legacy.Instance.GetType().GetMethod("OnDestroy", BindingFlags.Instance | BindingFlags.NonPublic);
            if (cleanup == null) throw new InvalidOperationException("Remove the retired TE2_Network plugin before enabling TE2_Lan.");
            cleanup.Invoke(legacy.Instance, null);
            log.LogInfo("Retired TE2_Network diagnostics stopped; TE2_Lan now owns connection diagnostics.");
        }
        private static void SettingChanged(object sender, EventArgs e) { Reset(); }
        internal static void Reset() { DiagnosticDialogs.RestoreAll(); History.Reset(); Region = "auto"; }
        internal static void Stop()
        {
            if (enabled != null) enabled.SettingChanged -= SettingChanged;
            owner = null; enabled = null;
            Reset(); log = null;
        }
        internal static void Guard(Action action)
        {
            if (!Active) return;
            try { action(); }
            catch (Exception error) { if (log != null) log.LogWarning("[diagnostics] " + error.GetType().Name + ": " + error.Message); }
        }
        internal static Failure Snapshot(FailureSource source, int code, int operation, string detail)
        {
            return new Failure { Source = source, Code = code, Operation = operation,
                Detail = FailureText.Clean(detail, 300), Region = owner != null && owner.Runtime.Active ? "custom" : Region,
                Server = PhotonNetwork.ServerAddress, AutoMatchMiss = operation == 225 && code == 32760,
                Phase = PhotonNetwork.Server.ToString(), Protocol = PhotonNetwork.PhotonServerSettings.Protocol.ToString(), At = Now };
        }
        internal static void Capture(FailureSource source, int code, int operation, string detail)
        {
            var value = Snapshot(source, code, operation, detail);
            if (History.Capture(value)) log.LogInfo("[connection-failure] code=" + value.Code + " op=" + value.Operation
                + " source=" + value.Source + " region=" + value.Region + " phase=" + value.Phase + " protocol=" + value.Protocol
                + " endpoint=" + FailureText.Clean(value.Server, 120) + " attempts=" + value.Repeats + " reply=" + value.Detail);
        }
        internal static void Tick()
        {
            if (!Active || !History.ShouldShow(Now)) return;
            Guard(delegate
            {
                if (NetGoOnlineHelper.IsActive || T17DialogBoxManager.HasAnyOpenDialogs() || ErrorDialogHandler.HasErrorsToShow()) return;
                var game = GlobalStart.GetInstance();
                if (game == null) return;
                var mode = game.GetMode();
                if (mode != GlobalStart.GLOBALSTART_MODE.SHOW_FRONTEND && mode != GlobalStart.GLOBALSTART_MODE.IN_LEVEL
                    && mode != GlobalStart.GLOBALSTART_MODE.END_LEVEL_BEHIND_RESULTS) return;
                var dialog = T17DialogBoxManager.GetDialog(false, null, true);
                if (dialog == null) return;
                var failure = History.Last;
                dialog.Initialize(true, false, false, Text("Title"), FailureText.Format(failure, string.Empty, Text),
                    "Text.Dialog.Prompt.Ok", string.Empty, string.Empty, T17DialogBox.Symbols.Error, false, false, ErrorDialogHandler.Type.None);
                DiagnosticDialogs.Attach(dialog, failure);
                dialog.Show();
            });
        }
    }
}
