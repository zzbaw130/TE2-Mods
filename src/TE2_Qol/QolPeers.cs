using System;
using System.Collections.Generic;
using TE2_ModMenu;
using UnityEngine;
namespace TE2_Qol
{
    // Gameplay adapter only; ModMenu owns discovery, version/protocol inventory and transport.
    internal static class QolPeers
    {
        internal const string Id="com.trisoil.esc2tweaks",Protocol="qol-gameplay-v5";
        private static IDisposable _channel;
        private static int _generation=-1;
        private static float _next;
        private static readonly Dictionary<int,string> Tokens=new Dictionary<int,string>();
        internal static readonly Dictionary<int,string> Acknowledged=new Dictionary<int,string>();
        internal static bool Online{get{return NetworkApi.Online;}}
        internal static PeerSupport Status(PhotonPlayer peer)
        {return peer==null?PeerSupport.Unsupported:NetworkApi.GetSupport(peer.ID,Id,Protocol);}
        internal static bool Supports(PhotonPlayer peer){return Status(peer)==PeerSupport.Supported;}
        internal static PeerSupport TransitionSupport(int actor)
        {
            var status=NetworkApi.GetSupport(actor,Id,Protocol);
            if(status!=PeerSupport.Unsupported)return status;
            bool advertised=NetworkApi.HasFrameworkAdvertisement(actor);
            return StopBarrier.Classify(status,advertised,!advertised||NetworkApi.GetMods(actor).Length>0);
        }
        internal static bool HostSupported{get{return !Online||PhotonNetwork.isMasterClient||Supports(PhotonNetwork.masterClient);}}
        internal static bool AllSupported{get{if(!Online)return true;foreach(var peer in PhotonNetwork.otherPlayers)if(!Supports(peer))return false;return true;}}
        internal static bool AllSupportPlayerRates()
        {
            foreach(var peer in PhotonNetwork.otherPlayers)
                if(!Array.Exists(NetworkApi.GetMods(peer.ID),mod=>mod.Id==Id&&mod.Protocol==Protocol&&SessionFrame.SupportsPlayerRates(mod.Version)))
                    return false;
            return true;
        }
        internal static bool HasUnsupported{get{if(!Online)return false;foreach(var peer in PhotonNetwork.otherPlayers)if(Status(peer)==PeerSupport.Unsupported)return true;return false;}}
        internal static void Initialize(Plugin owner){_channel=NetworkApi.Register(owner,Protocol,Receive);}
        internal static void Shutdown(){if(_channel!=null){_channel.Dispose();_channel=null;}_generation=-1;_next=0;Tokens.Clear();Acknowledged.Clear();}
        internal static void Tick()
        {
            if(_generation!=NetworkApi.Generation){_generation=NetworkApi.Generation;Tokens.Clear();Acknowledged.Clear();MultiTagStore.ResetNetwork();_next=0;}
            if(!Online)return;
            if(Time.realtimeSinceStartup<_next)return;_next=Time.realtimeSinceStartup+.5f;
            foreach(var p in PhotonNetwork.otherPlayers)
            {
                string previous,token=Supports(p)?NetworkApi.GetSessionToken(p.ID):null;
                if(Tokens.TryGetValue(p.ID,out previous)&&previous!=token){Acknowledged.Remove(p.ID);MultiTagStore.InvalidatePeer(p.ID);}
                Tokens[p.ID]=token;
            }
            if(CoordinatedStop.Active){MultiTagStore.SendSnapshots();MultiplayerSession.SendSettings();}
            else{MultiplayerSession.SendSettings();MultiTagStore.SendSnapshots();}
            if(PhotonNetwork.isMasterClient)foreach(var peer in PhotonNetwork.otherPlayers)GamePause.SendState(peer);
        }
        internal static bool Send(PhotonPlayer peer,int kind,object payload)
        {return peer!=null&&NetworkApi.Send(peer.ID,Id,kind,payload);}
        private static void Receive(int actor,int kind,object payload)
        {
            var p=PhotonPlayer.Find(actor);if(p==null)return;
            if(kind==2&&p.IsMasterClient)MultiplayerSession.ReceiveSettings(payload as string);
            else if(kind==3&&PhotonNetwork.isMasterClient&&!CoordinatedStop.Active)MultiTagStore.Command(p,payload as int[]);
            else if(kind==4&&p.IsMasterClient)MultiTagStore.ReceiveSnapshot(payload as string);
            else if(kind==5&&PhotonNetwork.isMasterClient&&payload is string)Acknowledged[actor]=(string)payload;
            else if(kind==6&&p.IsMasterClient)GamePause.ReceiveState(payload as string);
        }
    }
}
