using System;
using System.Collections.Generic;
using BepInEx.Configuration;
using UnityEngine;
using PhotonHash=ExitGames.Client.Photon.Hashtable;

namespace TE2_Qol
{
    internal static class MultiplayerSession
    {
        private static readonly SessionReplica Replica=new SessionReplica();
        private static bool _stopping,_resumeHold;
        internal static bool Transferring {get{return _receive!=null||Sends.Count>0;}}
        internal static string CurrentPayload {get{return _payload;}}
        private static SessionSettings _local,_active;
        private static Room _room;
        private static bool _supportedHost,_sharePlayerRates,_frameHasPlayerRates;
        private static bool _context,_online,_guest,_ensuring,_localDirty,_refreshUi,_refreshInventory,_disconnectRequested;
        private static int _host;
        private static string _payload,_failure;
        private static float _waitingSince;
        private sealed class PendingSend {internal ItemManager Manager;internal PhotonPlayer Player;internal float Since,NextCheck;}
        private sealed class PendingReceive {internal ItemManager Manager;internal long[] Items;internal int[] Tracked;internal PhotonMessageInfo Info;}
        private static readonly List<PendingSend> Sends=new List<PendingSend>();
        private static PendingReceive _receive;

        internal static SessionSettings Settings {get {return _active??(_local??(_local=ReadLocal()));}}
        internal static bool PlayerRatesAvailable {get{return !_online||(_guest?Replica.Frame!=null:_sharePlayerRates);}}
        internal static bool IsGuest {get {return _guest;}}
        internal static bool Ready {get {return !_guest||!QolPeers.HostSupported||Replica.Frame!=null;}}
        internal static string Status {get {return _failure!=null?QolText.T(_failure):(_guest&&!QolPeers.HostSupported?QolText.T("Network.NativeHost"):(!Ready?QolText.T("Network.Waiting"):QolText.T("Network.HostControls")));}}
        internal static void Initialize(bool holdNative=false)
        {
            _resumeHold=holdNative;_stopping=false;_context=false;_active=holdNative?HostProfilePolicy.Native:null;Replica.Reset();_payload=null;_failure=null;_localDirty=false;
            _local=ReadLocal();
            Plugin.BackpackSlots.SettingChanged+=LocalChanged;
            Plugin.DeskDrawerSlots.SettingChanged+=LocalChanged;
            Plugin.DeskHiddenSlots.SettingChanged+=LocalChanged;
            Plugin.PotatoReductionSeconds.SettingChanged+=LocalChanged;
            Plugin.DeskSearchRate.SettingChanged+=LocalChanged;
            Plugin.MovementRate.SettingChanged+=LocalChanged;
            Plugin.TrainingMultiplier.SettingChanged+=LocalChanged;
            Plugin.HeatDecayMultiplier.SettingChanged+=LocalChanged;
            Plugin.SharePlayerDesks.SettingChanged+=LocalChanged;
            Plugin.DisableFriendlyFire.SettingChanged+=LocalChanged;
            Plugin.SleepAcceleration.SettingChanged+=LocalChanged;
        }
        private static void LocalChanged(object sender,EventArgs args){_localDirty=true;}
        internal static bool IsHostControlled(ConfigEntryBase entry)
        {
            return object.ReferenceEquals(entry,Plugin.BackpackSlots)||object.ReferenceEquals(entry,Plugin.DeskDrawerSlots)
                ||object.ReferenceEquals(entry,Plugin.DeskHiddenSlots)||object.ReferenceEquals(entry,Plugin.PotatoReductionSeconds)
                ||object.ReferenceEquals(entry,Plugin.DeskSearchRate)||object.ReferenceEquals(entry,Plugin.MovementRate)||object.ReferenceEquals(entry,Plugin.SharePlayerDesks)
                ||object.ReferenceEquals(entry,Plugin.DisableFriendlyFire)||object.ReferenceEquals(entry,Plugin.SleepAcceleration)
                ||object.ReferenceEquals(entry,Plugin.TrainingMultiplier)||object.ReferenceEquals(entry,Plugin.HeatDecayMultiplier);
        }
        internal static object SettingValue(ConfigEntryBase entry)
        {
            var s=Settings;
            if(object.ReferenceEquals(entry,Plugin.BackpackSlots))return s.Backpack;
            if(object.ReferenceEquals(entry,Plugin.DeskDrawerSlots))return s.Drawer;
            if(object.ReferenceEquals(entry,Plugin.DeskHiddenSlots))return s.Hidden;
            if(object.ReferenceEquals(entry,Plugin.PotatoReductionSeconds))return s.Potato;
            if(object.ReferenceEquals(entry,Plugin.DeskSearchRate))return s.Search;
            if(object.ReferenceEquals(entry,Plugin.MovementRate))return s.Movement;
            if(object.ReferenceEquals(entry,Plugin.TrainingMultiplier))return s.Training;
            if(object.ReferenceEquals(entry,Plugin.HeatDecayMultiplier))return s.HeatDecay;
            if(object.ReferenceEquals(entry,Plugin.SharePlayerDesks))return s.SharedDesks;
            if(object.ReferenceEquals(entry,Plugin.DisableFriendlyFire))return s.DisableFriendlyFire;
            if(object.ReferenceEquals(entry,Plugin.SleepAcceleration))return s.SleepAcceleration;
            return entry.BoxedValue;
        }
        private static SessionSettings ReadLocal()
        {
            return new SessionSettings(CapacityPolicy.Normalize(Plugin.BackpackSlots.Value,6,18),
                CapacityPolicy.Normalize(Plugin.DeskDrawerSlots.Value,0,24),CapacityPolicy.Normalize(Plugin.DeskHiddenSlots.Value,0,24),
                InteractionTimingPolicy.PotatoSeconds(Plugin.PotatoReductionSeconds.Value),
                InteractionTimingPolicy.NormalizeDeskRate(Plugin.DeskSearchRate.Value),
                InteractionTimingPolicy.NormalizeMovementRate(Plugin.MovementRate.Value),Plugin.SharePlayerDesks.Value,Plugin.DisableFriendlyFire.Value,Plugin.SleepAcceleration.Value,
                SessionSettings.NormalizePlayerRate(Plugin.TrainingMultiplier.Value),SessionSettings.NormalizePlayerRate(Plugin.HeatDecayMultiplier.Value));
        }
        private static SessionSettings ProjectHost(SessionSettings desired)
        {return !QolPeers.Online?desired:HostProfilePolicy.Effective(desired,QolPeers.AllSupported,QolPeers.HasUnsupported,_resumeHold);}
        internal static bool CanResumeHostProfile(out string reason)
        {
            reason=null;
            var desired=HostProfilePolicy.Effective(ReadLocal(),QolPeers.AllSupported,QolPeers.HasUnsupported,false);
            foreach(var c in LiveCapacity.SceneObjects<ItemContainer>())
            {
                bool pack=ContainerCapacity.IsPlayerBackpack(c),desk=ContainerCapacity.IsPlayerDesk(c);
                if(!pack&&!desk)continue;
                if(!HostProfilePolicy.Fits(desired,pack?c.GetItemCount():0,desk?c.GetItemCount():0,desk?c.GetHiddenItemCount():0))
                {reason="Lifecycle.ResumeCapacityConflict";return false;}
            }
            return true;
        }
        internal static void ResumeHostProfile()
        {
            _resumeHold=false;_local=ReadLocal();_localDirty=false;
            Ensure();if(_guest)return;
            _active=ProjectHost(_local);SetHostFrame(true);SendSettings();
        }
        internal static void Ensure()
        {
            if(_stopping)return;
            if(_ensuring)return;_ensuring=true;
            try
            {
                if(_local==null)_local=ReadLocal();
                bool localChanged=_localDirty,wasGuest=_guest;
                if(localChanged){_localDirty=false;_local=ReadLocal();}
                var room=PhotonNetwork.room;
                bool online=room!=null&&!PhotonNetwork.offlineMode;
                int host=online&&PhotonNetwork.masterClient!=null?PhotonNetwork.masterClient.ID:0;
                bool guest=online&&!PhotonNetwork.isMasterClient;
                if(!_context||!object.ReferenceEquals(room,_room)||online!=_online||host!=_host||guest!=_guest)
                {
                    bool leaving=_online&&(!online||!object.ReferenceEquals(room,_room));
                    _context=true;_room=room;_online=online;_host=host;_guest=guest;
                    _sharePlayerRates=false;_frameHasPlayerRates=false;
                    Replica.Reset();_payload=null;_failure=null;_disconnectRequested=false;_waitingSince=Time.realtimeSinceStartup;
                    Sends.Clear();_receive=null;
                    if(leaving)_active=_local;
                    if(guest)_active=null;
                    else
                    {
                        _active=_active??ProjectHost(_local);
                        SetHostFrame(true);
                    }
                    _refreshUi=true;_refreshInventory=true;
                }
                if(localChanged&&!wasGuest)
                {
                    if(!_guest){_active=ProjectHost(_local);SetHostFrame(false);}
                }
                if(_online)
                {
                    if(!_guest)Publish();
                    else
                    {
                        bool supported=QolPeers.HostSupported;
                        if(supported!=_supportedHost)
                        { _supportedHost=supported;_waitingSince=Time.realtimeSinceStartup;Replica.Reset();_payload=null;_active=supported?null:HostProfilePolicy.Native;ApplyContainers();_refreshInventory=true; }
                        if(!supported)_active=HostProfilePolicy.Native;
                    }
                }
            }
            finally{_ensuring=false;}
        }
        private static void SetHostFrame(bool newEpoch)
        {
            var previous=Replica.Frame;
            bool includePlayerRates=_sharePlayerRates&&Settings.HasCustomPlayerRates;
            if(!newEpoch&&previous!=null&&previous.Settings.Same(Settings)&&_frameHasPlayerRates==includePlayerRates)return;
            string epoch=newEpoch||previous==null?Guid.NewGuid().ToString("N"):previous.Epoch;
            int revision=newEpoch||previous==null?1:previous.Revision+1;
            var frame=new SessionFrame(_host,epoch,revision,Settings);
            Replica.Reset();Replica.Accept(frame,_host,true);
            _frameHasPlayerRates=includePlayerRates;_payload=frame.Encode(includePlayerRates);
            if(previous==null||!previous.Settings.SameCapacity(Settings))
            {ApplyContainers();_refreshInventory=true;}
            _refreshUi=true;
        }
        private static void Publish(){}
        internal static void SendSettings()
        {
            if(!_online||_guest||_payload==null)return;
            // Heat is simulated on every client. A mixed room keeps the native rates
            // and receives the existing frame shape, including expanded inventory settings.
            bool sharePlayerRates=Settings.HasCustomPlayerRates&&QolPeers.AllSupportPlayerRates();
            if(_sharePlayerRates!=sharePlayerRates)
            {
                _sharePlayerRates=sharePlayerRates;
                SetHostFrame(false);
            }
            foreach(var peer in PhotonNetwork.otherPlayers)
            {
                string ack;
                if(QolPeers.Acknowledged.TryGetValue(peer.ID,out ack)&&ack==_payload)continue;
                QolPeers.Send(peer,2,_payload);
            }
        }
        internal static void ReceiveSettings(string payload)
        {
            Ensure();SessionFrame frame;
            if(!_guest||!SessionFrame.TryDecode(payload,out frame))return;
            if(payload==_payload){Acknowledge();return;}
            Accept(frame,payload,true);
        }
        private static void Accept(SessionFrame frame,string payload,bool fromRoom)
        {
            var previous=Replica.Frame;
            if(!_guest||!Replica.Accept(frame,_host,fromRoom))return;
            _active=frame.Settings;_payload=payload;_failure=null;
            if(previous==null||!previous.Settings.SameCapacity(frame.Settings))
            {ApplyContainers();_refreshInventory=true;}
            Acknowledge();_refreshUi=true;
            Plugin.Log.LogInfo("[net] Applied host settings revision "+frame.Revision+": "+frame.Settings.Backpack+"/"+frame.Settings.Drawer+"/"+frame.Settings.Hidden);
        }
        private static void Acknowledge()
        {if(_online&&_guest&&_payload!=null)QolPeers.Send(PhotonNetwork.masterClient,5,_payload);}
        internal static void HostCommitted()
        {
            if(!HostProfileResume.Active)_resumeHold=false;
            Ensure();if(_guest)return;
            _active=ProjectHost(_local);
            SetHostFrame(false);Publish();
        }
        internal static void ApplyContainers()
        {foreach(var c in LiveCapacity.SceneObjects<ItemContainer>())ContainerCapacity.Apply(c);}
        internal static void PrepareStop()
        {
            _resumeHold=false;_stopping=true;_active=HostProfilePolicy.Native;
            // A fresh epoch prevents an old acknowledgement of already-native
            // settings from satisfying the stop barrier before pause/tags arrive.
            if(!_guest){SetHostFrame(true);SendSettings();}
            ApplyContainers();
        }
        internal static void CancelStop()
        {_stopping=false;_context=false;_localDirty=false;_local=ReadLocal();}
        internal static void Shutdown()
        {
            if(Plugin.BackpackSlots==null)return;
            Plugin.BackpackSlots.SettingChanged-=LocalChanged;Plugin.DeskDrawerSlots.SettingChanged-=LocalChanged;
            Plugin.DeskHiddenSlots.SettingChanged-=LocalChanged;Plugin.PotatoReductionSeconds.SettingChanged-=LocalChanged;
            Plugin.DeskSearchRate.SettingChanged-=LocalChanged;Plugin.MovementRate.SettingChanged-=LocalChanged;
            Plugin.TrainingMultiplier.SettingChanged-=LocalChanged;Plugin.HeatDecayMultiplier.SettingChanged-=LocalChanged;
            Plugin.SharePlayerDesks.SettingChanged-=LocalChanged;
            Plugin.DisableFriendlyFire.SettingChanged-=LocalChanged;
            Plugin.SleepAcceleration.SettingChanged-=LocalChanged;
            Sends.Clear();_receive=null;Replica.Reset();_context=false;_online=false;_guest=false;_localDirty=false;
            _active=new SessionSettings(6,12,6,10,1f,1f,false);_local=null;_payload=null;_room=null;_failure=null;
            _refreshUi=false;_refreshInventory=false;_stopping=true;_resumeHold=false;
            _sharePlayerRates=false;_frameHasPlayerRates=false;
        }
        internal static bool MixedCapacityAllowed(int backpack,int drawer,int hidden)
        {return !QolPeers.Online||(QolPeers.HasUnsupported?(backpack==6&&drawer==12&&hidden==6):(QolPeers.AllSupported||(backpack<=6&&drawer<=12&&hidden<=6)));}
        internal static void ForceNativeCapacity()
        {
            Ensure();if(_guest)return;
            var before=Settings;
            if(before.Backpack==6&&before.Drawer==12&&before.Hidden==6)return;
            _active=new SessionSettings(6,12,6,before.Potato,before.Search,before.Movement,before.SharedDesks,before.DisableFriendlyFire,before.SleepAcceleration,
                before.Training,before.HeatDecay);
            SetHostFrame(false);
            GamePause.Notify(QolText.T("Network.NativeCapacityApplied"));
            Plugin.Log.LogInfo("[capacity] A peer does not support QoL. Host capacity reset to native 6/12/6.");
        }
        internal static bool CanSendItems(ItemManager manager,PhotonPlayer player)
        {
            Ensure();if(!_online||_guest||player==null||player.IsLocal)return true;
            string ack;
            if(QolPeers.Supports(player)&&QolPeers.Acknowledged.TryGetValue(player.ID,out ack)&&ack==_payload)return true;
            if(QolPeers.Status(player)==TE2_ModMenu.PeerSupport.Unsupported&&NativeCapacityCompatible())return true;
            foreach(var pending in Sends)if(pending.Manager==manager&&pending.Player.ID==player.ID)return false;
            Sends.Add(new PendingSend{Manager=manager,Player=player,Since=Time.realtimeSinceStartup});return false;
        }
        internal static bool CanReceiveItems(ItemManager manager,long[] items,int[] tracked,PhotonMessageInfo info)
        {
            Ensure();if(Ready)return true;
            _receive=new PendingReceive{Manager=manager,Items=items,Tracked=tracked,Info=info};return false;
        }
        private static bool NativeCapacityCompatible()
        {
            var settings=Settings;
            if(settings.Backpack>6||settings.Drawer>12||settings.Hidden>6)return false;
            foreach(var c in LiveCapacity.SceneObjects<ItemContainer>())
            {
                if(ContainerCapacity.IsPlayerBackpack(c)&&(c.GetItemCount()>6))return false;
                if(ContainerCapacity.IsPlayerDesk(c)&&(c.GetItemCount()>12||c.GetHiddenItemCount()>6))return false;
            }
            return true;
        }
        internal static string SavePayload()
        {
            Ensure();
            return new SessionFrame(0,Guid.NewGuid().ToString("N"),1,Settings).Encode();
        }
        internal static void RestorePayload(string payload)
        {
            Ensure();if(_guest||string.IsNullOrEmpty(payload))return;
            SessionFrame saved;
            if(!SessionFrame.TryDecode(payload,out saved,true))throw new InvalidOperationException(QolText.T("Network.InvalidSave"));
            _active=saved.Settings;_localDirty=false;
            SetHostFrame(false);Publish();
            Plugin.Log.LogInfo("[net] Restored saved gameplay settings before inventory deserialization.");
        }
        internal static void ResetSaveProfile()
        {
            Ensure();if(_guest)return;
            _active=_local;SetHostFrame(false);Publish();
        }
        private static void Fail(string message)
        {if(_failure!=null)return;_failure=message;Plugin.Log.LogError("[net] "+QolText.T(message));_refreshUi=true;}
        internal static void Tick()
        {
            Ensure();
            if(_guest&&QolPeers.HostSupported&&_failure==null&&!Ready&&Time.realtimeSinceStartup-_waitingSince>20f)
                Fail("Network.MissingHost");
            if(_failure!=null&&_online)
            {
                // Use the game's normal disconnect flow rather than letting an incompatible inventory load.
                if(!_disconnectRequested){_disconnectRequested=true;NetConnectAndJoinRoom.RequestConnectionState(NetConnectionState.OfflineMode,true);}
                return;
            }
            if(_receive!=null&&Ready)
            {
                var pending=_receive;_receive=null;
                if(pending.Manager!=null)pending.Manager.RPC_RequestStateResponce_Yes(pending.Items,pending.Tracked,pending.Info);
            }
            for(int i=Sends.Count-1;i>=0;i--)
            {
                var pending=Sends[i];
                if(pending.Manager==null||PhotonPlayer.Find(pending.Player.ID)==null){Sends.RemoveAt(i);continue;}
                if(Time.realtimeSinceStartup<pending.NextCheck)continue;
                pending.NextCheck=Time.realtimeSinceStartup+.5f;
                string ack;
                if((QolPeers.Supports(pending.Player)&&QolPeers.Acknowledged.TryGetValue(pending.Player.ID,out ack)&&ack==_payload)||(QolPeers.Status(pending.Player)==TE2_ModMenu.PeerSupport.Unsupported&&NativeCapacityCompatible()))
                {Sends.RemoveAt(i);pending.Manager.SendLoadDataToClientRPC(pending.Player);}
                else if(QolPeers.Supports(pending.Player)&&Time.realtimeSinceStartup-pending.Since>20f)
                {
                    Sends.RemoveAt(i);Plugin.Log.LogWarning("[net] Inventory sync refused: peer has not confirmed capacity support and this room requires expanded capacity. Peer "+pending.Player.ID);
                    PhotonNetwork.CloseConnection(pending.Player);
                }
            }
            // Frame reception updates actual capacities synchronously. Coalesce visual work
            // at the end of the frame and leave inventory UI alone for timing-only changes.
            if(_refreshInventory)
            {_refreshInventory=false;LiveCapacity.RefreshInterfaces();}
            if(_refreshUi)
            {
                _refreshUi=false;TE2_ModMenu.MenuApi.NotifyChanged("com.trisoil.esc2tweaks");
            }
        }
    }
}
