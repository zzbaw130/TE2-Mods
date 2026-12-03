using System;
using System.Collections.Generic;
using System.Net;
using ExitGames.Client.Photon;

namespace TES2.LanMod
{
    public static partial class PhotonLiteServer
    {
        // Existing Authenticate[221] tokens carry identity across native server switches.
        // These are transient server records, not a friend list or a new wire protocol.
        sealed class AuthIdentity
        {
            public string UserId, Name, AppId, AppVersion;
            public DateTime LastUsedUtc;
        }
        static readonly Dictionary<string, AuthIdentity> _identities = new Dictionary<string, AuthIdentity>(StringComparer.Ordinal);
        static long _joinOrder;

        static void PurgeIdentitiesLocked(bool makeSpace = false)
        {
            var active = new HashSet<string>(StringComparer.Ordinal);
            foreach (var peer in _peers.Values) if (peer.AuthCount > 0 && peer.Token != null) active.Add(peer.Token);
            var expired = new List<string>();
            string oldest = null; DateTime oldestTime = DateTime.MaxValue;
            foreach (var pair in _identities)
            {
                if (active.Contains(pair.Key)) continue;
                if ((DateTime.UtcNow - pair.Value.LastUsedUtc).TotalMilliseconds >= RoomGrantTtlMs) expired.Add(pair.Key);
                if (pair.Value.LastUsedUtc < oldestTime) { oldest = pair.Key; oldestTime = pair.Value.LastUsedUtc; }
            }
            foreach (var token in expired) _identities.Remove(token);
            if (makeSpace && _identities.Count >= MaxPeers * 4 && oldest != null) _identities.Remove(oldest);
        }
        static void RestoreIdentityLocked(PeerCtx peer, string token)
        {
            PurgeIdentitiesLocked();
            AuthIdentity identity;
            if (string.IsNullOrEmpty(token) || !_identities.TryGetValue(token, out identity)) return;
            peer.Token = token; peer.UserId = identity.UserId; peer.Name = identity.Name;
            peer.AppId = identity.AppId; peer.AppVersion = identity.AppVersion;
            identity.LastUsedUtc = DateTime.UtcNow;
        }
        static void RememberIdentityLocked(PeerCtx peer)
        {
            PurgeIdentitiesLocked(!_identities.ContainsKey(peer.Token));
            _identities[peer.Token] = new AuthIdentity { UserId = peer.UserId, Name = peer.Name,
                AppId = peer.AppId, AppVersion = peer.AppVersion, LastUsedUtc = DateTime.UtcNow };
        }
        static void FindFriends(IPEndPoint to, short peerId, int challenge, OperationRequest req)
        {
            var requester = GetPeer(to, peerId, challenge);
            if (!requester.Authenticated || requester.RoomGranted || requester.InRoom)
            { SendOperationResponse(to, peerId, challenge, req.OperationCode, -3, null); return; }
            object value;
            var users = req.Parameters != null && req.Parameters.TryGetValue((byte)1, out value) ? value as string[] : null;
            if (users == null)
            { SendOperationResponse(to, peerId, challenge, req.OperationCode, -2, null, "FindFriends requires a UserId string array in parameter 1."); return; }
            var online = new bool[users.Length];
            var rooms = new string[users.Length];
            lock (_sync)
                for (int i = 0; i < users.Length; i++)
                {
                    rooms[i] = string.Empty;
                    PeerCtx latest = null;
                    foreach (var candidate in _peers.Values)
                    {
                        if (!candidate.Authenticated ||
                            !string.Equals(candidate.UserId, users[i], StringComparison.Ordinal) ||
                            candidate.AppId != requester.AppId || candidate.AppVersion != requester.AppVersion) continue;
                        online[i] = true;
                        if (candidate.InRoom && (latest == null || candidate.JoinOrder > latest.JoinOrder)) latest = candidate;
                    }
                    // Visibility controls the lobby, not lookup by a known UserId.
                    if (latest != null) rooms[i] = WireRoomName(latest.RoomName);
                }
            SendOperationResponse(to, peerId, challenge, req.OperationCode, 0,
                new Dictionary<byte, object> { { (byte)1, online }, { (byte)2, rooms } });
        }
    }
}
