using System;
using System.Collections.Generic;
using BepInEx;
using BepInEx.Bootstrap;
using Newtonsoft.Json;
using UnityEngine;
using PhotonHash=ExitGames.Client.Photon.Hashtable;
namespace TE2_ModMenu
{
    public enum PeerSupport { Pending, Supported, Unsupported }
    public sealed class PeerModInfo
    {
        public string Id {get;set;}
        public string Version {get;set;}
        public string Protocol {get;set;}
    }
    public static class NetworkApi
    {
        private const byte EventCode=177;
        private const string Magic="TE2_ModMenu.network.v1",Property="TE2_ModMenu.network";
        public const float ConfirmationSeconds=6f;
        private sealed class Channel {internal string Protocol;internal Action<int,int,object> Receive;}
        private sealed class Peer {internal float Since;internal string Nonce;internal bool Confirmed;internal PeerModInfo[] Mods;}
        private sealed class Lease:IDisposable
        {internal string Id;internal Channel Channel;public void Dispose(){Channel c;if(Channels.TryGetValue(Id,out c)&&c==Channel){Channels.Remove(Id);_dirty=true;}}}
        private static readonly Dictionary<string,Channel> Channels=new Dictionary<string,Channel>(StringComparer.Ordinal);
        private static readonly Dictionary<int,Peer> Peers=new Dictionary<int,Peer>();
        private static Room _room;
        private static int _host;
        private static string _nonce,_manifest;
        private static bool _dirty=true;
        private static float _next;
        public static int Generation {get;private set;}
        public static bool Online {get{return PhotonNetwork.room!=null&&!PhotonNetwork.offlineMode;}}
        /// <summary>Declare a wire protocol independently of the mod release version. One channel per plugin.</summary>
        public static IDisposable Register(BaseUnityPlugin owner,string protocol,Action<int,int,object> receive)
        {
            if(owner==null||receive==null||string.IsNullOrEmpty(protocol))throw new ArgumentException("Owner, protocol and receiver are required.");
            string id=owner.Info.Metadata.GUID;if(Channels.ContainsKey(id))throw new InvalidOperationException("Network channel already registered: "+id);
            var channel=new Channel{Protocol=protocol,Receive=receive};Channels.Add(id,channel);_dirty=true;
            return new Lease{Id=id,Channel=channel};
        }
        private static string Advertised(PhotonPlayer p)
        {
            string s=p!=null?p.CustomProperties[Property] as string:null;
            string prefix=Magic+"|";
            return s!=null&&s.StartsWith(prefix,StringComparison.Ordinal)&&s.Length==prefix.Length+32?s.Substring(prefix.Length):null;
        }
        /// <summary>Discovery signal only, not proof of mod/protocol support. An advertised
        /// but unconfirmed peer must not be treated as an original client during shutdown.</summary>
        public static bool HasFrameworkAdvertisement(int actor){return Advertised(PhotonPlayer.Find(actor))!=null;}
        private static Peer Find(int actor)
        {
            Peer peer;if(!Peers.TryGetValue(actor,out peer)){peer=new Peer{Since=Time.realtimeSinceStartup};Peers[actor]=peer;}
            string nonce=Advertised(PhotonPlayer.Find(actor));
            if(peer.Nonce!=nonce){peer.Nonce=nonce;peer.Confirmed=false;peer.Mods=null;peer.Since=Time.realtimeSinceStartup;}
            return peer;
        }
        public static PeerSupport GetSupport(int actor,string pluginId,string protocol)
        {
            if(!Online)return PeerSupport.Unsupported;
            if(PhotonNetwork.player!=null&&actor==PhotonNetwork.player.ID)
            {Channel c;return Channels.TryGetValue(pluginId,out c)&&c.Protocol==protocol?PeerSupport.Supported:PeerSupport.Unsupported;}
            if(PhotonPlayer.Find(actor)==null)return PeerSupport.Unsupported;
            var peer=Find(actor);
            if(!peer.Confirmed)return Time.realtimeSinceStartup-peer.Since<ConfirmationSeconds?PeerSupport.Pending:PeerSupport.Unsupported;
            foreach(var mod in peer.Mods)if(mod.Id==pluginId&&mod.Protocol==protocol)return PeerSupport.Supported;
            return PeerSupport.Unsupported;
        }
        /// <summary>Returns a defensive copy of the confirmed loaded-mod inventory. Empty while unconfirmed.</summary>
        public static PeerModInfo[] GetMods(int actor)
        {
            if(PhotonPlayer.Find(actor)==null)return new PeerModInfo[0];
            var peer=Find(actor);if(!peer.Confirmed||peer.Mods==null)return new PeerModInfo[0];
            var copy=new PeerModInfo[peer.Mods.Length];for(int i=0;i<copy.Length;i++){var m=peer.Mods[i];copy[i]=new PeerModInfo{Id=m.Id,Version=m.Version,Protocol=m.Protocol};}return copy;
        }
        public static string GetSessionToken(int actor)
        {if(PhotonPlayer.Find(actor)==null)return null;var peer=Find(actor);return peer.Confirmed?peer.Nonce:null;}
        public static bool Send(int actor,string pluginId,int message,object payload)
        {
            Channel c;if(!Channels.TryGetValue(pluginId,out c)||GetSupport(actor,pluginId,c.Protocol)!=PeerSupport.Supported)return false;
            var target=PhotonPlayer.Find(actor);if(target==null||target.IsLocal)return false;
            return Raw(target,2,pluginId,c.Protocol,message,payload);
        }
        private static bool Raw(PhotonPlayer peer,int kind,string id,string protocol,int message,object payload)
        {
            string token=Advertised(peer);if(!Online||peer==null||peer.IsLocal||token==null||_nonce==null)return false;
            return PhotonNetwork.RaiseEvent(EventCode,new object[]{Magic,kind,_nonce,token,id,protocol,message,payload},true,
                new RaiseEventOptions{TargetActors=new[]{peer.ID}});
        }
        internal static void Initialize(){PhotonNetwork.OnEventCall+=Receive;}
        internal static void Shutdown()
        {
            PhotonNetwork.OnEventCall-=Receive;
            if(Online&&PhotonNetwork.player!=null)PhotonNetwork.player.SetCustomProperties(new PhotonHash{{Property,null}},null,false);
            Peers.Clear();Channels.Clear();_room=null;_nonce=null;
        }
        private static string Inventory()
        {
            var mods=new List<PeerModInfo>();
            foreach(var pair in Chainloader.PluginInfos)
            {
                var info=pair.Value;if(info.Instance==null)continue;Channel c;
                mods.Add(new PeerModInfo{Id=info.Metadata.GUID,Version=info.Metadata.Version.ToString(),Protocol=Channels.TryGetValue(info.Metadata.GUID,out c)?c.Protocol:null});
            }
            mods.Sort(delegate(PeerModInfo a,PeerModInfo b){return string.CompareOrdinal(a.Id,b.Id);});
            return JsonConvert.SerializeObject(mods);
        }
        internal static void Tick()
        {
            if(!Online){if(_room!=null){_room=null;_nonce=null;Peers.Clear();Generation++;}return;}
            int host=PhotonNetwork.masterClient!=null?PhotonNetwork.masterClient.ID:0;
            bool changed=!object.ReferenceEquals(_room,PhotonNetwork.room)||host!=_host;
            if(!changed&&!_dirty&&Time.realtimeSinceStartup<_next)return;
            _next=Time.realtimeSinceStartup+.5f;
            string manifest=Inventory();
            if(changed||manifest!=_manifest)
            {
                _room=PhotonNetwork.room;_host=host;_manifest=manifest;_nonce=Guid.NewGuid().ToString("N");Peers.Clear();Generation++;
                PhotonNetwork.player.SetCustomProperties(new PhotonHash{{Property,Magic+"|"+_nonce}},null,false);
            }
            _dirty=false;
            var present=new HashSet<int>();
            foreach(var p in PhotonNetwork.otherPlayers)
            {
                present.Add(p.ID);var peer=Find(p.ID);
                if(!peer.Confirmed&&peer.Nonce!=null)Raw(p,0,null,null,0,_manifest);
            }
            foreach(int id in new List<int>(Peers.Keys))if(!present.Contains(id))Peers.Remove(id);
        }
        private static void Receive(byte code,object content,int actor)
        {
            if(code!=EventCode||!Online||_room!=PhotonNetwork.room)return;
            var a=content as object[];var sender=PhotonPlayer.Find(actor);
            if(sender==null||sender.IsLocal||a==null||a.Length!=8||!object.Equals(a[0],Magic)||!(a[1] is int)
                ||Advertised(sender)==null||!object.Equals(a[2],Advertised(sender))||!object.Equals(a[3],_nonce))return;
            var peer=Find(actor);int kind=(int)a[1];
            try
            {
                if(kind==0||kind==1)
                {
                    string json=a[7] as string;if(json==null||json.Length>65536)return;
                    var mods=JsonConvert.DeserializeObject<PeerModInfo[]>(json);if(mods==null||mods.Length>256)return;
                    var ids=new HashSet<string>();foreach(var m in mods)if(m==null||string.IsNullOrEmpty(m.Id)||m.Id.Length>256||!ids.Add(m.Id)||m.Version==null)return;
                    peer.Mods=mods;peer.Confirmed=true;
                    if(kind==0)Raw(sender,1,null,null,0,_manifest);
                    return;
                }
                if(kind!=2||!peer.Confirmed||!(a[4] is string)||!(a[6] is int))return;
                string id=(string)a[4];Channel channel;
                if(!Channels.TryGetValue(id,out channel)||!object.Equals(channel.Protocol,a[5])||GetSupport(actor,id,channel.Protocol)!=PeerSupport.Supported)return;
                channel.Receive(actor,(int)a[6],a[7]);
            }
            catch(Exception e){Plugin.Log.LogWarning("[network] Rejected mod message: "+e.Message);}
        }
    }
}
