using System;
using System.Collections.Generic;
using System.Net;

namespace TES2.LanMod
{
    public static partial class PhotonLiteServer
    {
        sealed class PendingSend
        {
            public byte[] Command;
            public int FirstSent, LastSent, Attempts;
            public bool Sent;
        }
        sealed class ReceivedCommand
        {
            public byte Type, Channel;
            public int Sequence, UnreliableSequence, FragmentStart, FragmentCount, FragmentNumber, FragmentTotal, FragmentOffset;
            public bool Reliable;
            public byte[] Payload;
        }
        sealed class ReceiveChannel
        {
            public int ReliableSequence, UnreliableSequence;
            public int WaitingBytes;
            public SortedDictionary<int, ReceivedCommand> Waiting = new SortedDictionary<int, ReceivedCommand>();
            public SortedDictionary<int, ReceivedCommand> Unreliable = new SortedDictionary<int, ReceivedCommand>();
        }
        static long SequenceKey(byte channel, int sequence) { return ((long)channel << 32) | (uint)sequence; }
        const int ReliableWindow = 128;
        const int MaxPendingBytes = 32 * 1024 * 1024;
        const int MaxTotalPendingBytes = 128 * 1024 * 1024;
        static int _pendingBytes;
        static void DisconnectPeer(PeerCtx peer, string reason)
        {
            if (peer == null) return;
            Log("Disconnect " + peer.Ep + ": " + reason);
            // Native ENet disconnect, including when the reliable queue itself is full.
            SendDatagram(peer.Ep, peer.PeerId, peer.Challenge,
                BuildCommand(CmdDisconnect, 0xFF, 1, NextSeq(peer.Ep, 0xFF), new byte[0]));
            RemovePeer(peer.Ep, reason);
        }
        static ReceiveChannel ChannelFor(PeerCtx peer, byte channel)
        {
            ReceiveChannel state;
            if (!peer.ReceiveChannels.TryGetValue(channel, out state)) peer.ReceiveChannels[channel] = state = new ReceiveChannel();
            return state;
        }
        static void DispatchCommand(PeerCtx peer, ReceivedCommand command)
        {
            if (command.Type == CmdDisconnect) { RemovePeer(peer.Ep, "client disconnect"); return; }
            if (command.Type == CmdPing) return;
            _requestChannel = command.Channel; _requestReliable = command.Reliable;
            if (command.Type == CmdSendFragment)
                HandleFragment(peer.Ep, peer.PeerId, peer.Challenge, command.Channel, command.FragmentStart,
                    command.FragmentCount, command.FragmentNumber, command.FragmentTotal, command.FragmentOffset, command.Payload);
            else if (command.Type == CmdSendReliable || command.Type == CmdSendUnreliable)
                ProcessPayload(peer.Ep, peer.PeerId, peer.Challenge, command.Payload);
        }
        static void ReceiveCommand(IPEndPoint from, int challenge, ReceivedCommand command, int packetTime)
        {
            PeerCtx peer;
            lock (_sync) { _peers.TryGetValue(from, out peer); }
            if (command.Type == CmdConnect)
            {
                if (peer != null && peer.Challenge != challenge) { RemovePeer(from, "new connect challenge"); peer = null; }
                if (peer == null) peer = GetPeer(from, -1, challenge);
                if (peer == null)
                {
                    // Reject at ENet admission; do not evict an authenticated player
                    // or retain rejected endpoints in any server dictionary.
                    SendDatagram(from, -1, challenge, BuildCommand(CmdDisconnect, 0xFF, 1, 1, new byte[0]));
                    int now = Environment.TickCount;
                    if (!_capacityWarning || unchecked(now - _lastCapacityWarning) >= 1000)
                    { _capacityWarning = true; _lastCapacityWarning = now; Log("Server full: rejecting new connection (64 peer limit)."); }
                    return;
                }
                if (UsableLocalAddress(_packetDestination)) peer.LocalAddress = _packetDestination;
                if (peer.ConnectData == null) peer.ConnectData = command.Payload;
                var control = ChannelFor(peer, command.Channel);
                control.ReliableSequence = Math.Max(control.ReliableSequence, command.Sequence);
                SendAck(from, peer.PeerId, challenge, command.Channel, command.Sequence, packetTime);
                SendVerify(from, peer.PeerId, challenge);
                return;
            }
            if (peer == null || peer.Challenge != challenge) return;
            peer.LastSeenUtc = DateTime.UtcNow;
            if (command.Type == CmdAck)
            {
                if (command.Payload.Length != 8) return;
                int p = 0, sequence = ReadI32(command.Payload, ref p);
                lock (_sync)
                {
                    long key = SequenceKey(command.Channel, sequence);
                    PendingSend pending;
                    if (peer.Pending.TryGetValue(key, out pending) && pending.Sent)
                    {
                        peer.Pending.Remove(key); peer.InFlight--;
                        peer.PendingBytes -= pending.Command.Length; _pendingBytes -= pending.Command.Length;
                    }
                }
                return;
            }
            if (command.Type == CmdSendFragment &&
                (!ValidFragment(command.FragmentCount, command.FragmentNumber, command.FragmentTotal, command.FragmentOffset, command.Payload.Length)
                || (long)command.FragmentStart + command.FragmentNumber != command.Sequence))
            { DisconnectPeer(peer, "invalid fragment or message exceeds 8 MiB limit"); return; }
            if (command.Reliable) SendAck(from, peer.PeerId, challenge, command.Channel, command.Sequence, packetTime);
            var state = ChannelFor(peer, command.Channel);
            if (!command.Reliable)
            {
                if (command.Type != CmdSendUnreliable) return;
                if (command.UnreliableSequence <= state.UnreliableSequence) return;
                if (command.Sequence < state.ReliableSequence) return;
                if (command.Sequence > state.ReliableSequence)
                {
                    if (state.Unreliable.Count < 256) state.Unreliable[command.UnreliableSequence] = command;
                    return;
                }
                state.UnreliableSequence = command.UnreliableSequence;
                DispatchCommand(peer, command);
                return;
            }
            if (command.Sequence <= state.ReliableSequence) return; // ACK duplicates without running operations twice.
            if (command.Sequence != state.ReliableSequence + 1)
            {
                if (state.Waiting.ContainsKey(command.Sequence)) return;
                if (state.Waiting.Count >= 32768 || state.WaitingBytes + command.Payload.Length > MaxPeerAssemblyBytes)
                { DisconnectPeer(peer, "incoming reliable queue limit"); return; }
                state.Waiting[command.Sequence] = command; state.WaitingBytes += command.Payload.Length;
                return;
            }
            do
            {
                state.ReliableSequence = command.Sequence;
                DispatchCommand(peer, command);
                if (!HasPeer(peer.Ep)) return;
                if (state.Waiting.Remove(state.ReliableSequence)) state.WaitingBytes -= command.Payload.Length;
            } while (state.Waiting.TryGetValue(state.ReliableSequence + 1, out command));
            var ready = new List<int>();
            foreach (var pair in state.Unreliable)
            {
                if (pair.Value.Sequence > state.ReliableSequence) continue;
                if (pair.Value.Sequence == state.ReliableSequence && pair.Key > state.UnreliableSequence)
                { state.UnreliableSequence = pair.Key; DispatchCommand(peer, pair.Value); }
                ready.Add(pair.Key);
            }
            foreach (int sequence in ready) state.Unreliable.Remove(sequence);
        }
        static bool _capacityWarning;
        static int _lastCapacityWarning;
        static bool ReliableExpired(PendingSend pending, int now)
        { return pending.Sent && unchecked(now - pending.FirstSent) >= DisconnectTimeoutMs; }
        static void ServiceReliable()
        {
            int now = Environment.TickCount;
            var resend = new List<KeyValuePair<PeerCtx, byte[]>>();
            var failed = new List<PeerCtx>();
            lock (_sync)
                foreach (var peer in _peers.Values)
                {
                    foreach (var pending in peer.Pending.Values)
                    {
                        if (!pending.Sent) continue;
                        if (ReliableExpired(pending, now)) { failed.Add(peer); break; }
                        int delay = Math.Min(2000, 250 << Math.Min(pending.Attempts, 3));
                        if (unchecked(now - pending.LastSent) < delay) continue;
                        pending.Attempts++; pending.LastSent = now;
                        resend.Add(new KeyValuePair<PeerCtx, byte[]>(peer, pending.Command));
                    }
                    if (failed.Contains(peer)) continue;
                    while (peer.InFlight < ReliableWindow && peer.Unsent.Count > 0)
                    {
                        PendingSend pending = peer.Unsent.Dequeue();
                        pending.Sent = true; pending.FirstSent = pending.LastSent = now; peer.InFlight++;
                        resend.Add(new KeyValuePair<PeerCtx, byte[]>(peer, pending.Command));
                    }
                }
            foreach (var packet in resend)
                if (!failed.Contains(packet.Key)) SendDatagram(packet.Key.Ep, packet.Key.PeerId, packet.Key.Challenge, packet.Value);
            foreach (var peer in failed) DisconnectPeer(peer, "reliable acknowledgement timeout (60s)");
        }
        static void SendPayloadUnreliable(IPEndPoint to, short peerId, int challenge, byte[] payload, byte channel)
        {
            if (payload.Length > MaxFragmentPayload) { SendPayloadReliable(to, peerId, challenge, payload, channel); return; }
            int reliableSequence = 0, unreliableSequence;
            lock (_sync)
            {
                Dictionary<byte, int> sequence;
                if (_seqByPeer.TryGetValue(to, out sequence)) sequence.TryGetValue(channel, out reliableSequence);
                PeerCtx peer;
                if (!_peers.TryGetValue(to, out peer)) return;
                peer.UnreliableSend.TryGetValue(channel, out unreliableSequence);
                peer.UnreliableSend[channel] = ++unreliableSequence;
            }
            var cmd = BuildCommand(CmdSendUnreliable, channel, 0, reliableSequence, payload);
            int offset = 12; WriteI32(cmd, ref offset, unreliableSequence);
            SendCommand(to, peerId, challenge, cmd);
        }
    }
}
