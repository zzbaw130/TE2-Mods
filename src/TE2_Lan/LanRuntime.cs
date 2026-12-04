using System;
using System.Reflection;
using BepInEx.Logging;
using ExitGames.Client.Photon;
using HarmonyLib;
using TES2.LanMod;

namespace TE2_Lan
{
    // Adapts upstream Entry's enable/restore/ConnectToMaster flow to native game connection hooks.
    // PhotonLiteServer owns the original transport; no mod business messages or new handshake.
    internal sealed class LanRuntime
    {
        private static readonly FieldInfo PeerField = AccessTools.Field(typeof(PhotonNetwork), "networkingPeer");
        private static readonly FieldInfo Encryption = AccessTools.Field(PeerField.FieldType, "EncryptionMode");
        private static readonly PropertyInfo MasterAddress = AccessTools.Property(PeerField.FieldType, "MasterServerAddress");
        private static readonly PropertyInfo CloudRegion = AccessTools.Property(PeerField.FieldType, "CloudRegion");
        private readonly ManualLogSource log;
        private readonly ILog serverLog;
        private ServerSettings settings;
        private ServerSettings.HostingOption originalHost;
        private string originalAddress, originalAppId;
        private int originalPort;
        private ConnectionProtocol originalProtocol, originalPeerProtocol;
        private object originalEncryption;
        private CloudRegionCode originalRegion;
        private bool captured, protocolPending;
        internal bool Active { get; private set; }
        internal string Address { get; private set; }
        internal int Port { get; private set; }
        internal bool ServerRunning { get { return PhotonLiteServer.Running; } }
        internal LanRuntime(ManualLogSource logger)
        {
            log = logger;
            serverLog = new DelegateLog(s => log.LogInfo(s), s => log.LogWarning(s), s => log.LogError(s), s => log.LogDebug(s));
        }
        private static PhotonPeer Peer { get { return (PhotonPeer)PeerField.GetValue(null); } }
        internal void Enable(string address, int port, bool verbose)
        { Enable(address, port, verbose, null, 0); }
        internal void Enable(string address, int port, bool verbose, string advertiseAddress, int advertisePort)
        {
            if (Active) return;
            if (!EndpointValidation.ValidAddress(address) || port < 1 || port > 65535)
                throw new ArgumentException(Plugin.Text("Error.Address"));
            if (!EndpointValidation.ValidAdvertiseAddress(advertiseAddress) || advertisePort < 0 || advertisePort > 65535)
                throw new ArgumentException(Plugin.Text("Error.Advertise"));
            string advertisedHost = string.IsNullOrEmpty(advertiseAddress) ? null : advertiseAddress.Trim();
            settings = PhotonNetwork.PhotonServerSettings;
            if (settings == null || Peer == null) throw new InvalidOperationException("Photon settings are not ready.");
            originalHost = settings.HostType;
            originalAddress = settings.ServerAddress; // Empty is a valid Photon Cloud setting.
            originalPort = settings.ServerPort;
            originalAppId = settings.AppID;
            originalProtocol = settings.Protocol;
            if (!protocolPending) originalPeerProtocol = Peer.TransportProtocol;
            originalEncryption = Encryption.GetValue(Peer);
            originalRegion = NetConnectAndJoinRoom.PhotonRegion;
            captured = true;
            Address = address.Trim();
            Port = port;
            try
            {
                // As upstream: every LAN participant starts an embedded server and may create rooms.
                // A failed local bind must not prevent joining a remote host.
                bool listening = PhotonLiteServer.Start(port, serverLog, verbose, advertisedHost, advertisePort);
                if (!listening)
                {
                    log.LogWarning("Local UDP listener failed on " + port + "; remote connections remain available.");
                    Plugin.ShowMessage(Plugin.Instance.Menu.FormatText("Error.Bind", port));
                }
                Active = true;
                GoOffline();
                settings.UseMyServer(Address, Port, originalAppId);
                settings.Protocol = ConnectionProtocol.Udp;
                Encryption.SetValue(Peer, Enum.ToObject(Encryption.FieldType, 0));
                NetConnectAndJoinRoom.PhotonRegion = CloudRegionCode.none;
                log.LogInfo("LAN enabled: " + Address + ":udp/" + Port + "; local server=" + listening);
            }
            catch { Disable(); throw; }
        }
        internal void Disable()
        {
            if (!captured && !Active) return;
            Active = false; // Stop redirects before the native disconnection callback runs.
            GoOffline();
            PhotonLiteServer.Stop();
            if (captured)
            {
                settings.HostType = originalHost;
                settings.ServerAddress = originalAddress;
                settings.ServerPort = originalPort;
                settings.AppID = originalAppId;
                settings.Protocol = originalProtocol;
                Encryption.SetValue(Peer, originalEncryption);
                MasterAddress.SetValue(Peer, string.Empty, null);
                CloudRegion.SetValue(Peer, CloudRegionCode.none, null);
                NetConnectAndJoinRoom.PhotonRegion = originalRegion;
                captured = false;
                protocolPending = true;
            }
            log.LogInfo("LAN disabled; restored original Photon settings.");
        }
        private static void GoOffline()
        {
            if (T17NetConnectAndJoinRoom.Instance != null)
                NetConnectAndJoinRoom.RequestConnectionState(NetConnectionState.OfflineMode, true);
            else PhotonNetwork.Disconnect();
        }
        internal bool Connect(string gameVersion)
        {
            // Called only at the native connect entry. Native agents retain timeout/retry control.
            if (!Active) throw new InvalidOperationException("LAN is disabled.");
            if (Peer.PeerState != PeerStateValue.Disconnected) return false;
            settings.UseMyServer(Address, Port, originalAppId);
            settings.Protocol = ConnectionProtocol.Udp;
            PhotonNetwork.SwitchToProtocol(ConnectionProtocol.Udp);
            Encryption.SetValue(Peer, Enum.ToObject(Encryption.FieldType, 0));
            CloudRegion.SetValue(Peer, CloudRegionCode.none, null);
            NetConnectAndJoinRoom.PhotonRegion = CloudRegionCode.none;
            bool sent = PhotonNetwork.ConnectToMaster(Address, Port, originalAppId, gameVersion);
            log.LogInfo("LAN ConnectToMaster " + Address + ":" + Port + "; submitted=" + sent);
            return sent;
        }
        internal void RestorePeerProtocol()
        {
            // Region-specific official connect does not switch the transport itself.
            if (!Active && protocolPending && Peer.PeerState == PeerStateValue.Disconnected)
            {
                PhotonNetwork.SwitchToProtocol(originalPeerProtocol);
                protocolPending = false;
            }
        }
    }
    internal static class ConnectionPatches
    {
        [HarmonyPrefix, HarmonyPatch(typeof(T17NetConnectAgent), "Connect")]
        private static void BeforeAgentConnect(ref CloudRegionCode __state)
        {
            __state = T17NetInvites.Region;
            if (Plugin.Instance.Runtime.Active)
            {
                NetConnectAndJoinRoom.PhotonRegion = CloudRegionCode.none;
                T17NetInvites.Region = CloudRegionCode.none;
            }
        }
        [HarmonyFinalizer, HarmonyPatch(typeof(T17NetConnectAgent), "Connect")]
        private static void AfterAgentConnect(CloudRegionCode __state) { T17NetInvites.Region = __state; }

        [HarmonyPrefix, HarmonyPatch(typeof(T17NetConnectAgent), "ConnectToRegion")]
        private static bool Connect(CloudRegionCode region)
        {
            var plugin = Plugin.Instance;
            if (!plugin.Runtime.Active) return true;
            var manager = T17NetConnectAndJoinRoom.Instance;
            plugin.Runtime.Connect(manager.AppVersion);
            return false;
        }
        [HarmonyPrefix, HarmonyPatch(typeof(PhotonNetwork), "ConnectToRegion")]
        private static bool DirectRegion(string gameVersion, ref bool __result)
        {
            var runtime = Plugin.Instance.Runtime;
            if (!runtime.Active) { runtime.RestorePeerProtocol(); return true; }
            __result = runtime.Connect(gameVersion);
            return false;
        }
        [HarmonyPrefix, HarmonyPatch(typeof(PhotonNetwork), "ConnectUsingSettings")]
        private static bool UsingSettings(string gameVersion, ref bool __result)
        {
            var runtime = Plugin.Instance.Runtime;
            if (!runtime.Active) return true;
            __result = runtime.Connect(gameVersion);
            return false;
        }
    }
}
