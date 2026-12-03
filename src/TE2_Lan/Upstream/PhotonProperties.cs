using System;
using System.Collections;
using System.Collections.Generic;
using System.Net;
using ExitGames.Client.Photon;
using PhotonHashtable = ExitGames.Client.Photon.Hashtable;

namespace TES2.LanMod
{
    public static partial class PhotonLiteServer
    {
        static PeerCtx RoomActorLocked(string room, int actor)
        {
            if (string.IsNullOrEmpty(room) || actor <= 0) return null;
            foreach (var p in _peers.Values)
                if (p.InRoom && p.RoomName == room && p.ActorNr == actor) return p;
            return null;
        }
        static void MergeProperties(PhotonHashtable destination, PhotonHashtable delta)
        {
            if (delta == null) return;
            foreach (DictionaryEntry pair in (IDictionary)delta)
                if (pair.Value == null) destination.Remove(pair.Key); else destination[pair.Key] = pair.Value;
        }
        static bool ValueEquals(object a, object b)
        {
            var aa = a as Array; var ab = b as Array;
            if (aa != null && ab != null)
            {
                if (aa.Rank != 1 || ab.Rank != 1 || aa.Length != ab.Length) return false;
                for (int i = 0; i < aa.Length; i++) if (!ValueEquals(aa.GetValue(i), ab.GetValue(i))) return false;
                return true;
            }
            var ha = a as PhotonHashtable; var hb = b as PhotonHashtable;
            if (ha != null && hb != null) return ha.Count == hb.Count && MatchesProperties(ha, hb);
            return object.Equals(a, b);
        }
        static bool MatchesProperties(PhotonHashtable actual, PhotonHashtable expected)
        {
            if (expected == null) return true;
            foreach (DictionaryEntry pair in (IDictionary)expected)
                if (!actual.ContainsKey(pair.Key) || !ValueEquals(actual[pair.Key], pair.Value)) return false;
            return true;
        }
        static void EnsureActorPropertiesLocked(PeerCtx peer, RoomState room)
        {
            if (peer.ActorNr <= 0) return;
            PhotonHashtable props;
            if (!room.ActorProperties.TryGetValue(peer.ActorNr, out props))
                room.ActorProperties[peer.ActorNr] = props = new PhotonHashtable();
            MergeProperties(props, peer.InitialProperties);
            peer.InitialProperties.Clear();
            // Identity is supplied by Authenticate, never by writable custom actor properties.
            if (room.PublishUserId) props[(byte)253] = peer.UserId ?? string.Empty;
            else props.Remove((byte)253);
            if (!props.ContainsKey((byte)255)) props[(byte)255] = peer.Name;
            if (props[(byte)255] is string) peer.Name = (string)props[(byte)255];
        }
        static PhotonHashtable ActorSnapshotLocked(PeerCtx peer)
        {
            RoomState room = FindRoomLocked(peer.RoomName);
            PhotonHashtable props;
            if (room != null && room.ActorProperties.TryGetValue(peer.ActorNr, out props))
            {
                if (room.PublishUserId) props[(byte)253] = peer.UserId ?? string.Empty;
                else props.Remove((byte)253);
                return CloneHashtable(props);
            }
            return new PhotonHashtable { { (byte)255, peer.Name ?? ("Inmate" + peer.ActorNr) } };
        }
        static void SetProperties(IPEndPoint to, short peerId, int challenge, OperationRequest req)
        {
            var peer = GetPeer(to, peerId, challenge);
            object v;
            var props = req.Parameters != null && req.Parameters.TryGetValue(PProperties, out v) ? v as PhotonHashtable : null;
            var expected = req.Parameters != null && req.Parameters.TryGetValue((byte)231, out v) ? v as PhotonHashtable : null;
            int actor = req.Parameters != null && req.Parameters.TryGetValue(PActorNr, out v) ? Convert.ToInt32(v) : 0;
            bool broadcast = req.Parameters == null || !req.Parameters.TryGetValue(PBroadcast, out v) || !(v is bool) || (bool)v;
            List<PeerCtx> targets = null;
            short error = 0;
            lock (_sync)
            {
                RoomState room = FindRoomLocked(peer.RoomName);
                PeerCtx target = actor > 0 ? RoomActorLocked(peer.RoomName, actor) : null;
                if (!peer.InRoom || room == null || (actor > 0 && target == null)) error = -3;
                else if (props == null || actor < 0 || (actor > 0 && props.ContainsKey((byte)253))) error = -2;
                else
                {
                    PhotonHashtable state;
                    if (actor == 0) state = room.Props;
                    else { EnsureActorPropertiesLocked(target, room); state = room.ActorProperties[actor]; }
                    if (!MatchesProperties(state, expected)) error = -2;
                    else if (actor == 0 && props.ContainsKey((byte)248) &&
                        (!(props[(byte)248] is int) || RoomActorLocked(room.Name, (int)props[(byte)248]) == null)) error = -2;
                    else
                    {
                        MergeProperties(state, props);
                        if (actor > 0 && props.ContainsKey((byte)255)) target.Name = props[(byte)255] as string ?? string.Empty;
                        if (actor == 0 && props.ContainsKey((byte)248)) room.MasterClientId = (int)props[(byte)248];
                        if (broadcast) targets = SnapshotRoomLocked(peer.RoomName, null);
                    }
                }
            }
            SendOperationResponse(to, peerId, challenge, req.OperationCode, error, null);
            if (error != 0 || targets == null) return;
            SendEventTo(targets, EvPropertiesChanged, new Dictionary<byte, object> {
                { PActorNr, peer.ActorNr }, { PTargetActorNr, actor }, { PProperties, CloneHashtable(props) } }, null);
        }
        static void GetProperties(IPEndPoint to, short peerId, int challenge, OperationRequest req)
        {
            var peer = GetPeer(to, peerId, challenge);
            lock (_sync)
            {
                var room = FindRoomLocked(peer.RoomName);
                if (!peer.InRoom || room == null) { SendOperationResponse(to, peerId, challenge, req.OperationCode, -3, null); return; }
                object v;
                int flags = req.Parameters != null && req.Parameters.TryGetValue((byte)251, out v) ? Convert.ToInt32(v) : 3;
                var result = new Dictionary<byte, object>();
                if ((flags & 1) != 0) result[PGameProperties] = CloneHashtable(room.Props);
                if ((flags & 2) != 0) result[PPlayerProperties] = BuildPlayerProperties(peer.RoomName);
                SendOperationResponse(to, peerId, challenge, req.OperationCode, 0, result);
            }
        }
    }
}
