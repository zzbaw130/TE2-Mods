using System;
using System.Collections.Generic;
using System.Globalization;
using System.Net;
using System.Text.RegularExpressions;
using ExitGames.Client.Photon;
using PhotonHashtable = ExitGames.Client.Photon.Hashtable;

namespace TES2.LanMod
{
    public static partial class PhotonLiteServer
    {
        static bool OperationAllowed(PeerCtx peer, byte op)
        {
            if (peer == null) return false;
            if (op == OpGetRegions) return !peer.InRoom;
            if (op == OpAuthenticate) return !peer.InRoom && !(peer.Stage == AuthStage.MasterServer && peer.RoomGranted);
            if (!peer.Authenticated) return false;
            if (op == OpCreateGame || op == OpJoinGame || op == OpJoinRandomGame)
                return !peer.InRoom && ((peer.Stage == AuthStage.MasterServer && !peer.RoomGranted) ||
                    (peer.Stage == AuthStage.GameServer && peer.RoomGranted && op != OpJoinRandomGame));
            if (op == OpJoinLobby || op == OpLeaveLobby || op == OpGetGameList || op == OpFindFriends)
                return peer.Stage == AuthStage.MasterServer && !peer.RoomGranted && !peer.InRoom;
            return peer.Stage == AuthStage.GameServer && peer.InRoom;
        }
        static string ApplicationKey(PeerCtx peer)
        {
            return peer.AppId.Length + ":" + peer.AppId + peer.AppVersion.Length + ":" + peer.AppVersion;
        }
        static string ScopedRoomName(PeerCtx peer, string name) { return ApplicationKey(peer) + name; }
        static bool SameApplication(RoomState room, PeerCtx peer)
        { return room.AppId == peer.AppId && room.AppVersion == peer.AppVersion; }
        static string WireRoomName(string name)
        { var room = FindRoomLocked(name); return room == null ? string.Empty : room.WireName; }
        static bool DuplicateRoomUser(RoomState room, PeerCtx peer)
        {
            foreach (var other in _peers.Values)
                if (other != peer && other.ActorNr > 0 && other.ActorRoom == room.Name &&
                    !string.IsNullOrEmpty(peer.UserId) && other.UserId == peer.UserId) return true;
            return false;
        }
        static bool RoomOpen(RoomState room) { return !object.Equals(room.Props[(byte)253], false); }
        static bool CleanupCacheOnLeave(RoomState room) { return !object.Equals(room.Props[(byte)249], false); }
        static bool RoomFull(RoomState room)
        {
            object value = room.Props[(byte)255];
            int max = value == null ? 0 : Convert.ToInt32(value);
            return max > 0 && CountRoomMembersLocked(room.Name) >= max;
        }
        static bool SameLobby(RoomState room, Dictionary<byte, object> args)
        {
            object name, type;
            string requested = args != null && args.TryGetValue((byte)213, out name) ? name as string ?? "" : "";
            byte requestedType = args != null && args.TryGetValue((byte)212, out type) ? Convert.ToByte(type) : (byte)0;
            return room.LobbyName == requested && room.LobbyType == requestedType;
        }
        static short PrepareRoomOperation(PeerCtx peer, byte op, OperationRequest req, ref string name)
        {
            lock (_sync)
            {
                if (peer.InRoom) return -3;
                string wireName = name;
                if (!string.IsNullOrEmpty(name)) name = ScopedRoomName(peer, name);
                object value;
                if (op == OpCreateGame && req.Parameters != null && req.Parameters.TryGetValue((byte)241, out value) && !(value is bool)) return -2;
                if (op == OpJoinRandomGame)
                {
                    var expected = req.Parameters != null && req.Parameters.TryGetValue(PGameProperties, out value) ? value as PhotonHashtable : null;
                    string query = req.Parameters != null && req.Parameters.TryGetValue(PEventData, out value) ? value as string : null;
                    bool valid;
                    QueryMatches(new PhotonHashtable(), query, out valid);
                    if (!valid) return -2;
                    name = null;
                    foreach (var candidate in _rooms.Values)
                        if (SameApplication(candidate, peer) && RoomOpen(candidate) && !RoomFull(candidate) && CountRoomMembersLocked(candidate.Name) > 0 &&
                            !object.Equals(candidate.Props[(byte)254], false) && SameLobby(candidate, req.Parameters) &&
                            MatchesProperties(candidate.Props, expected) && QueryMatches(candidate.Props, query, out valid))
                        { name = candidate.Name; break; }
                    if (name == null) return 32760;
                }
                if (string.IsNullOrEmpty(name))
                {
                    if (peer.RoomGranted) name = peer.RoomName;
                    else if (op == OpCreateGame) { wireName = "lan-" + Guid.NewGuid().ToString("N"); name = ScopedRoomName(peer, wireName); }
                }
                if (string.IsNullOrEmpty(name)) return -2;
                if (peer.RoomGranted && peer.RoomName != name) return -3;
                RoomState room = FindRoomLocked(name);
                if (!peer.RoomGranted && op == OpCreateGame)
                {
                    if (room != null) return 32766;
                    room = GetOrCreateRoomLocked(name);
                    room.WireName = wireName; room.AppId = peer.AppId; room.AppVersion = peer.AppVersion;
                    if (req.Parameters != null)
                    {
                        if (req.Parameters.TryGetValue(PGameProperties, out value) && value is PhotonHashtable) MergeProperties(room.Props, (PhotonHashtable)value);
                        if (req.Parameters.TryGetValue((byte)213, out value)) room.LobbyName = value as string ?? "";
                        if (req.Parameters.TryGetValue((byte)212, out value)) room.LobbyType = Convert.ToByte(value);
                    }
                }
                else
                {
                    if (room == null) return 32758;
                    if (DuplicateRoomUser(room, peer)) return 32746;
                    if (op == OpCreateGame && !IsCreatorLocked(room, peer)) return 32766;
                    if (op != OpCreateGame && !RoomOpen(room)) return 32764;
                    if (RoomFull(room)) return 32765;
                }
                return 0;
            }
        }
        static readonly Regex QueryClause = new Regex(@"\G\s*(?:(AND)\s+)?(C\d+)\s*(LIKE|>=|<=|!=|=|>|<)\s*(?:""([^""]*)""|(-?\d+))", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
        // The native browser emits AND clauses over C0..C9, numeric comparisons and LIKE.
        static bool QueryMatches(PhotonHashtable props, string query, out bool valid)
        {
            valid = true;
            if (string.IsNullOrEmpty(query)) return true;
            query = query.Trim();
            int position = 0;
            bool result = true;
            while (position < query.Length)
            {
                var match = QueryClause.Match(query, position);
                if (!match.Success || (position == 0 ? match.Groups[1].Success : !match.Groups[1].Success)) { valid = false; return false; }
                position = match.Index + match.Length;
                object actual = props[match.Groups[2].Value.ToUpperInvariant()];
                string op = match.Groups[3].Value.ToUpperInvariant();
                int compare;
                bool matches = actual != null;
                if (match.Groups[5].Success)
                {
                    double number;
                    matches &= double.TryParse(Convert.ToString(actual, CultureInfo.InvariantCulture), NumberStyles.Float, CultureInfo.InvariantCulture, out number);
                    compare = number.CompareTo(double.Parse(match.Groups[5].Value, CultureInfo.InvariantCulture));
                }
                else compare = string.Compare(Convert.ToString(actual, CultureInfo.InvariantCulture), match.Groups[4].Value, StringComparison.Ordinal);
                if (op == "LIKE") matches &= Regex.IsMatch(Convert.ToString(actual, CultureInfo.InvariantCulture) ?? "", "^" + Regex.Escape(match.Groups[4].Value).Replace("%", ".*").Replace("_", ".") + "$", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
                else matches &= op == "=" ? compare == 0 : op == "!=" ? compare != 0 : op == ">" ? compare > 0 : op == "<" ? compare < 0 : op == ">=" ? compare >= 0 : compare <= 0;
                result &= matches;
            }
            return result;
        }
        static void GetGameList(IPEndPoint to, short peerId, int challenge, OperationRequest req)
        {
            var peer = GetPeer(to, peerId, challenge);
            object value;
            string query = req.Parameters != null && req.Parameters.TryGetValue(PEventData, out value) ? value as string : null;
            bool valid;
            QueryMatches(new PhotonHashtable(), query, out valid);
            if (!valid) { SendOperationResponse(to, peerId, challenge, req.OperationCode, -2, null); return; }
            var games = new PhotonHashtable();
            lock (_sync)
                foreach (var room in _rooms.Values)
                {
                    int count = CountRoomMembersLocked(room.Name);
                    if (!SameApplication(room, peer) || count == 0 || object.Equals(room.Props[(byte)254], false) || !SameLobby(room, req.Parameters) || !QueryMatches(room.Props, query, out valid)) continue;
                    var props = CloneHashtable(room.Props);
                    props[(byte)252] = (byte)Math.Min(count, 255);
                    games[room.WireName] = props;
                }
            SendOperationResponse(to, peerId, challenge, req.OperationCode, 0, new Dictionary<byte, object> { { PGameList, games } });
        }
    }
}
