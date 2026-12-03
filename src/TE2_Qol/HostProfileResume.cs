using System.Collections.Generic;
using TE2_ModMenu;
using UnityEngine;
namespace TE2_Qol
{
    internal static class HostProfileResume
    {
        private static Room _room;
        private static int _generation;
        private static float _since,_next;
        private static readonly List<PeerSupport> States=new List<PeerSupport>();
        internal static bool Active {get;private set;}
        internal static void Begin()
        {_room=PhotonNetwork.room;_generation=NetworkApi.Generation;_since=Time.realtimeSinceStartup;_next=0;Active=true;}
        internal static void Reset(){Active=false;_room=null;States.Clear();}
        internal static void Tick()
        {
            if(!Active||Time.realtimeSinceStartup<_next)return;_next=Time.realtimeSinceStartup+.25f;
            if(!QolPeers.Online||!PhotonNetwork.isMasterClient||!object.ReferenceEquals(_room,PhotonNetwork.room))
            {Finish("Lifecycle.ResumeChanged");return;}
            States.Clear();foreach(var peer in PhotonNetwork.otherPlayers)States.Add(QolPeers.TransitionSupport(peer.ID));
            // Registration changes the advertised protocol inventory. Wait for that
            // new nonce before trusting confirmations from the previously disabled state.
            if(!HostProfilePolicy.CanRestore(NetworkApi.Generation!=_generation,States))
            {if(Time.realtimeSinceStartup-_since>=20f)Finish("Lifecycle.ResumeTimeout");return;}
            var start=GlobalStart.GetInstance();var manager=ItemManager.GetInstance();
            if(start!=null&&start.GetMode()==GlobalStart.GLOBALSTART_MODE.IN_LEVEL&&
                (manager==null||!manager.DataInitialised||ContainerCapacity.RestoringItems||MultiplayerSession.Transferring))
            {if(Time.realtimeSinceStartup-_since>=20f)Finish("Lifecycle.ResumeTimeout");return;}
            string reason;
            if(!MultiplayerSession.CanResumeHostProfile(out reason)){Finish(reason);return;}
            Active=false;_room=null;States.Clear();
            MultiplayerSession.ResumeHostProfile();
            GamePause.Notify(QolText.T(QolPeers.HasUnsupported?"Lifecycle.ResumedMixed":"Lifecycle.Resumed"));
            MenuApi.NotifyChanged(Plugin.Id);
        }
        private static void Finish(string key)
        {
            Reset();GamePause.Notify(QolText.T(key));MenuApi.NotifyChanged(Plugin.Id);
            // Keep native room values on refusal. Local QoL remains enabled and
            // the user may correct/apply their saved profile through normal settings.
        }
    }
}
