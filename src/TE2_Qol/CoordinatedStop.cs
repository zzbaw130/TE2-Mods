using System.Collections.Generic;
using TE2_ModMenu;
using UnityEngine;
namespace TE2_Qol
{
    internal static class CoordinatedStop
    {
        private static StopBarrier _barrier;
        private static Room _room;
        private static float _next;
        private static readonly List<int> Actors=new List<int>();
        internal static bool Active {get{return _barrier!=null;}}
        internal static bool Ready {get;private set;}
        internal static int Dropped {get;private set;}
        private static void ReadActors(){Actors.Clear();foreach(var p in PhotonNetwork.otherPlayers)Actors.Add(p.ID);}
        internal static void Begin(int dropped)
        {
            ReadActors();_room=PhotonNetwork.room;Dropped=dropped;Ready=false;_next=0;
            _barrier=new StopBarrier(Actors,MultiplayerSession.CurrentPayload,Time.realtimeSinceStartup,NetworkApi.Generation,Support);
        }
        internal static StopWait Poll()
        {
            if(!Active)return StopWait.Waiting;
            if(!QolPeers.Online||!PhotonNetwork.isMasterClient||!object.ReferenceEquals(_room,PhotonNetwork.room))return StopWait.ContextChanged;
            if(Time.realtimeSinceStartup<_next)return StopWait.Waiting;_next=Time.realtimeSinceStartup+.25f;
            ReadActors();
            var result=_barrier.Check(Time.realtimeSinceStartup,NetworkApi.Generation,
                QolPeers.Online&&PhotonNetwork.isMasterClient&&object.ReferenceEquals(_room,PhotonNetwork.room),Actors,Support,Ack);
            Ready=result==StopWait.Ready;return result;
        }
        private static PeerSupport Support(int actor)
        {return QolPeers.TransitionSupport(actor);}
        private static string Ack(int actor){string value;return QolPeers.Acknowledged.TryGetValue(actor,out value)?value:null;}
        internal static void Reset(){_barrier=null;_room=null;Actors.Clear();Dropped=0;Ready=false;}
    }
}
