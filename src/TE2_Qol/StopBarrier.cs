using System;
using System.Collections.Generic;
using TE2_ModMenu;
namespace TE2_Qol
{
    internal enum StopWait { Waiting,Ready,ContextChanged,NewPeer,TimedOut }
    // The fresh native-settings payload is the barrier token. Existing capacity
    // acknowledgements cover earlier reliable native transfers and tag/pause messages.
    internal sealed class StopBarrier
    {
        internal static PeerSupport Classify(PeerSupport protocol,bool advertised,bool confirmedInventory)
        {return protocol==PeerSupport.Unsupported&&advertised&&!confirmedInventory?PeerSupport.Pending:protocol;}
        private readonly HashSet<int> _actors;
        private readonly HashSet<int> _requiresAck=new HashSet<int>();
        private readonly string _payload;
        private readonly double _since;
        private readonly int _generation;
        internal StopBarrier(IEnumerable<int> actors,string payload,double now,int generation,Func<int,PeerSupport> support)
        {
            _actors=new HashSet<int>(actors);_payload=payload;_since=now;_generation=generation;
            foreach(int actor in _actors)if(support(actor)==PeerSupport.Supported)_requiresAck.Add(actor);
        }
        internal StopWait Check(double now,int generation,bool host,IEnumerable<int> actors,Func<int,PeerSupport> support,Func<int,string> ack)
        {
            if(!host||generation!=_generation)return StopWait.ContextChanged;
            bool ready=true;
            foreach(int actor in actors)
            {
                if(!_actors.Contains(actor))return StopWait.NewPeer;
                var status=support(actor);
                if(status==PeerSupport.Supported)_requiresAck.Add(actor);
                // A known QoL peer losing its handshake is not an original client.
                // It must acknowledge this barrier or leave the room before we finish.
                if(status==PeerSupport.Pending||(_requiresAck.Contains(actor)&&(status!=PeerSupport.Supported||ack(actor)!=_payload)))ready=false;
            }
            if(ready)return StopWait.Ready;
            return now-_since>=20?StopWait.TimedOut:StopWait.Waiting;
        }
    }
}
