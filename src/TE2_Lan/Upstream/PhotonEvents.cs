using System;
using System.Collections.Generic;
using System.Net;
using ExitGames.Client.Photon;
using PhotonHashtable = ExitGames.Client.Photon.Hashtable;

namespace TES2.LanMod
{
    public static partial class PhotonLiteServer
    {
        // Only the receive thread dispatches operations. Preserve ENet delivery flags for events.
        static byte _requestChannel;
        static bool _requestReliable = true;
        static bool CacheDataMatches(object actual, object filter)
        {
            var a = actual as PhotonHashtable; var f = filter as PhotonHashtable;
            return a != null && f != null ? MatchesProperties(a, f) : ValueEquals(actual, filter);
        }
        static void ChangeGroups(IPEndPoint to, short peerId, int challenge, OperationRequest req)
        {
            var peer = GetPeer(to, peerId, challenge);
            if (!peer.InRoom) { SendOperationResponse(to, peerId, challenge, req.OperationCode, -3, null); return; }
            object v;
            byte[] remove = req.Parameters != null && req.Parameters.TryGetValue((byte)239, out v) ? v as byte[] : null;
            byte[] add = req.Parameters != null && req.Parameters.TryGetValue((byte)238, out v) ? v as byte[] : null;
            if (remove != null)
            {
                if (remove.Length == 0) { peer.AllGroups = false; peer.Groups.Clear(); peer.ExcludedGroups.Clear(); }
                else foreach (byte group in remove) { peer.Groups.Remove(group); peer.ExcludedGroups.Add(group); }
            }
            if (add != null)
            {
                if (add.Length == 0) { peer.AllGroups = true; peer.ExcludedGroups.Clear(); }
                else foreach (byte group in add) { peer.Groups.Add(group); peer.ExcludedGroups.Remove(group); }
            }
            SendOperationResponse(to, peerId, challenge, req.OperationCode, 0, null);
        }
        static void RaiseEvent(IPEndPoint to, short peerId, int challenge, OperationRequest req)
        {
            var sender = GetPeer(to, peerId, challenge);
            if (!sender.InRoom) { SendOperationResponse(to, peerId, challenge, req.OperationCode, -3, null); return; }
            object v;
            var args = req.Parameters ?? new Dictionary<byte, object>();
            if (!args.TryGetValue(PEventCode, out v) || !(v is byte)) { SendOperationResponse(to, peerId, challenge, req.OperationCode, -2, null); return; }
            byte code = (byte)v;
            object data = args.TryGetValue(PEventData, out v) ? v : null;
            byte group = args.TryGetValue(PGroupId, out v) ? Convert.ToByte(v) : (byte)0;
            byte receivers = args.TryGetValue(PReceiverGroup, out v) ? Convert.ToByte(v) : (byte)0;
            byte cache = args.TryGetValue(PCache, out v) ? Convert.ToByte(v) : (byte)0;
            int[] actors = args.TryGetValue(PActorList, out v) ? v as int[] : null;
            if (receivers > 2 || (cache != 0 && (cache < 4 || cache > 7)) ||
                ((cache == 4 || cache == 5) && (actors != null || group != 0 || receivers == 2)))
            { SendOperationResponse(to, peerId, challenge, req.OperationCode, -2, null); return; }
            var targets = new List<PeerCtx>();
            lock (_sync)
            {
                var room = FindRoomLocked(sender.RoomName);
                if (room == null) return;
                if (cache == 6)
                {
                    if (actors == null) RemoveCachedEventsLocked(room, code, data, null);
                    else foreach (int actor in actors) RemoveCachedEventsLocked(room, code, data, actor);
                    return; // Cache removal is a server operation, never a fabricated live RPC.
                }
                if (cache == 7) { RemoveCachedEventsForActorsLeftLocked(room); return; }
                if (cache == 4 || cache == 5)
                {
                    if (room.EventCache.Count >= MaxCachedEventPerRoom)
                    { SendOperationResponse(to, peerId, challenge, req.OperationCode, -2, null); return; }
                    CacheEventLocked(room, new CachedEvent { ActorNr = cache == 5 ? 0 : sender.ActorNr,
                        Code = code, Data = data, Group = group, Global = cache == 5, Channel = _requestChannel });
                }
                foreach (var peer in SnapshotRoomLocked(sender.RoomName, null))
                {
                    if (actors != null) { if (Array.IndexOf(actors, peer.ActorNr) < 0) continue; }
                    else if (receivers == 0 && peer == sender) continue;
                    else if (receivers == 2 && peer.ActorNr != room.MasterClientId) continue;
                    if (group != 0 && !peer.Groups.Contains(group) && (!peer.AllGroups || peer.ExcludedGroups.Contains(group))) continue;
                    targets.Add(peer);
                }
            }
            var parameters = new Dictionary<byte, object> { { PActorNr, sender.ActorNr } };
            if (data != null) parameters[PEventData] = data;
            if (group != 0) parameters[PGroupId] = group;
            SendEventTo(targets, code, parameters, null, _requestChannel, _requestReliable);
        }
    }
}
