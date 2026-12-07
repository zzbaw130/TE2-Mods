using System;
using System.Collections.Generic;
using BepInEx;
using BepInEx.Configuration;
using HarmonyLib;
using TE2_ModMenu;
using TE2_Lan.Diagnostics;

namespace TE2_Lan
{
    [BepInPlugin(Id, "TE2_Lan", Version)]
    [BepInDependency(MenuApi.PluginId, "1.8.0")]
    [BepInDependency("TE2_Network", BepInDependency.DependencyFlags.SoftDependency)]
    public sealed class Plugin : BaseUnityPlugin, IModLifecycle
    {
        public const string Id = "TE2_Lan", Version = "1.4.0";
        internal static Plugin Instance;
        internal MenuConfig Menu;
        internal ConfigEntry<string> Address;
        internal ConfigEntry<int> Port;
        internal ConfigEntry<string> AdvertiseAddress;
        internal ConfigEntry<int> AdvertisePort;
        internal ConfigEntry<bool> LanMode, Verbose, FailurePopups;
        internal LanRuntime Runtime;
        private Harmony harmony;
        private bool settingsPending, running, roomLocked;
        internal bool Running { get { return running; } }
        // Native inRoom also reports true for an offline room, and may be true
        // during GameServer authentication before a room has actually been entered.
        internal static bool InOnlineRoom
        {
            get { return !PhotonNetwork.offlineMode && PhotonNetwork.inRoom && PhotonNetwork.room != null
                && PhotonNetwork.connectionState == ConnectionState.Connected; }
        }
        internal static string Text(string key) { return LocalizationApi.GetText(Id, key); }

        private void Awake()
        {
            Menu = MenuApi.Load(this, "TE2_Lan.modmenu.json");
            Address = Menu.Get<string>("Connection", "ServerAddress");
            Port = Menu.Get<int>("Connection", "ServerPort");
            AdvertiseAddress = Menu.Get<string>("Connection", "AdvertiseAddress");
            AdvertisePort = Menu.Get<int>("Connection", "AdvertisePort");
            Verbose = Menu.Get<bool>("Diagnostics", "VerboseLog");
            LanMode = Menu.File.Bind("State", "LanMode", false);
            FailurePopups = Menu.Get<bool>("Diagnostics", "FailurePopups");
            Runtime = new LanRuntime(Logger);
            Menu.SetProvider(new LanSettingsProvider(this));
            Menu.SetLifecycle(this);
        }
        void IModLifecycle.Start()
        {
            if (running) return;
            if (InOnlineRoom)
                throw new InvalidOperationException(Text("Lifecycle.InRoom"));
            Instance = this;
            try
            {
                harmony = new Harmony(Id);
                RegionIntegration.Install();
                int count = 0;
                foreach (var type in new[] { typeof(RegionPatches), typeof(ConnectionPatches), typeof(SteamSessionPatches) })
                {
                    var methods = harmony.CreateClassProcessor(type, true).Patch();
                    if (methods == null || methods.Count == 0) throw new InvalidOperationException("Missing hooks: " + type.Name);
                    count += methods.Count;
                }
                Address.SettingChanged += SettingChanged;
                Port.SettingChanged += SettingChanged;
                AdvertiseAddress.SettingChanged += SettingChanged;
                AdvertisePort.SettingChanged += SettingChanged;
                Verbose.SettingChanged += SettingChanged;
                ConnectionDiagnostics.Start(this, harmony, FailurePopups, Logger);
                RegionIntegration.RefreshExisting();
                running = true;
                roomLocked = InOnlineRoom;
                Logger.LogInfo("TE2_Lan " + Version + " loaded; " + count + " native hooks; no cloud redirection until LAN is selected.");
            }
            catch
            {
                Cleanup();
                throw;
            }
        }
        StopResult IModLifecycle.Stop()
        {
            if ((running || (Runtime != null && Runtime.Active)) && InOnlineRoom)
                return StopResult.Failed(Text("Lifecycle.InRoom"));
            Cleanup();
            return StopResult.Ok();
        }
        private void SettingChanged(object sender, EventArgs e) { settingsPending = true; ConnectionDiagnostics.Reset(); }
        private void Update()
        {
            // Native Disconnect completes asynchronously. Finish only its pending transport
            // restoration after Stop; stopped plugins never resume LAN from the saved preference.
            if (Runtime != null) Runtime.RestorePeerProtocol();
            if (!running) return;
            bool locked = InOnlineRoom;
            if (locked != roomLocked)
            {
                roomLocked = locked;
                MenuApi.NotifyChanged(Id); // Refresh existing inputs as well as their live read-only policy.
            }
            ConnectionDiagnostics.Tick();
            if (Runtime == null || T17NetConnectAndJoinRoom.Instance == null) return;
            if (!LanMode.Value && Runtime.Active) Runtime.Disable();
            if (settingsPending)
            {
                settingsPending = false;
                // Consume a complete ModMenu commit on the Unity thread, not one restart per field.
                if (Runtime.Active) Runtime.Disable();
            }
            if (LanMode.Value && !Runtime.Active)
            {
                try { EnableRuntime(); }
                catch (Exception e)
                {
                    LanMode.Value = false;
                    Runtime.Disable();
                    Logger.LogError("LAN could not start: " + e);
                    ShowMessage(Text("Error.Start") + "\n" + e.Message);
                }
            }
        }
        internal void SelectMode(bool lan)
        {
            if (!running) throw new InvalidOperationException(Text("Lifecycle.Disabled"));
            if (LanMode.Value != lan) ConnectionDiagnostics.Reset();
            if (!lan && Runtime.Active) Runtime.Disable();
            LanMode.Value = lan;
            if (lan && !Runtime.Active) EnableRuntime();
            MenuApi.NotifyChanged(Id);
        }
        private void EnableRuntime()
        { Runtime.Enable(Address.Value, Port.Value, Verbose.Value, AdvertiseAddress.Value, AdvertisePort.Value); }
        internal static void ShowMessage(string message)
        {
            var dialog = T17DialogBoxManager.GetDialog(false, null, true);
            if (dialog == null) return;
            dialog.Initialize(true, false, false, Text("Mod.Name"), message,
                "Text.Dialog.Prompt.Ok", string.Empty, string.Empty, T17DialogBox.Symbols.Error, false, false, ErrorDialogHandler.Type.None);
            dialog.Show();
        }
        private void OnDestroy()
        {
            Cleanup();
        }
        private void Cleanup()
        {
            running = false;
            settingsPending = false;
            if (Address != null) Address.SettingChanged -= SettingChanged;
            if (Port != null) Port.SettingChanged -= SettingChanged;
            if (AdvertiseAddress != null) AdvertiseAddress.SettingChanged -= SettingChanged;
            if (AdvertisePort != null) AdvertisePort.SettingChanged -= SettingChanged;
            if (Verbose != null) Verbose.SettingChanged -= SettingChanged;
            ConnectionDiagnostics.Stop();
            if (Runtime != null) Runtime.Disable();
            if (Runtime != null) Runtime.RestorePeerProtocol();
            if (harmony != null) { harmony.UnpatchSelf(); harmony = null; }
            RegionIntegration.Uninstall();
            if (Instance == this) Instance = null;
        }
    }
    internal sealed class LanSettingsProvider : SettingsProvider
    {
        private readonly Plugin plugin;
        internal LanSettingsProvider(Plugin owner) { plugin = owner; }
        public override bool ReadOnly(ConfigEntryBase entry) { return Plugin.InOnlineRoom && !object.ReferenceEquals(entry, plugin.FailurePopups); }
        public override string Hint(ConfigEntryBase entry) { return ReadOnly(entry) ? Plugin.Text("Error.InRoom") : string.Empty; }
        public override string Status
        {
            get
            {
                if (!plugin.Runtime.Active) return Plugin.Text("Status.Official");
                return plugin.Menu.FormatText("Status.Lan", plugin.Runtime.Address, plugin.Runtime.Port,
                    plugin.Runtime.ServerRunning ? Plugin.Text("Status.Listening") : Plugin.Text("Status.BindFailed"));
            }
        }
        public override void Validate(IDictionary<ConfigEntryBase, object> changes)
        {
            if (!HasConnectionChanges(changes)) return;
            if (Plugin.InOnlineRoom) throw new InvalidOperationException(Plugin.Text("Error.InRoom"));
            object address;
            string target = changes.TryGetValue(plugin.Address, out address) ? (string)address : plugin.Address.Value;
            if (!EndpointValidation.ValidAddress(target)) throw new ArgumentException(Plugin.Text("Error.Address"));
            object advertised;
            string outward = changes.TryGetValue(plugin.AdvertiseAddress, out advertised) ? (string)advertised : plugin.AdvertiseAddress.Value;
            int outwardPort = changes.TryGetValue(plugin.AdvertisePort, out advertised) ? (int)advertised : plugin.AdvertisePort.Value;
            if (!EndpointValidation.ValidAdvertiseAddress(outward) || outwardPort < 0 || outwardPort > 65535)
                throw new ArgumentException(Plugin.Text("Error.Advertise"));
        }
        public override Confirmation Confirm(IDictionary<ConfigEntryBase, object> changes)
        {
            return plugin.Runtime.Active && HasConnectionChanges(changes)
                ? new Confirmation(Plugin.Text("Mod.Name"), Plugin.Text("Confirm.Reconnect")) : null;
        }
        private bool HasConnectionChanges(IDictionary<ConfigEntryBase, object> changes)
        {
            foreach (var entry in changes.Keys) if (!object.ReferenceEquals(entry, plugin.FailurePopups)) return true;
            return false;
        }
    }
}
