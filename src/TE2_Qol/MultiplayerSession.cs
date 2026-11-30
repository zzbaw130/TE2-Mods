using System;
using System.Collections.Generic;
using BepInEx.Configuration;
using UnityEngine;
using PhotonHash=ExitGames.Client.Photon.Hashtable;

namespace TE2_Qol
{
    internal static class MultiplayerSession
    {
        internal const int RpcKey=240;
        private static readonly SessionReplica Replica=new SessionReplica();
        private static SessionSettings _local,_active;
        private static Room _room;
        private static bool _context,_online,_guest,_ensuring,_localDirty,_refreshUi,_refreshInventory,_disconnectRequested;
        private static int _host;
        private static string _payload,_observedRoom,_failure;
        private static float _waitingSince;
        private sealed class PendingSend {internal ItemManager Manager;internal PhotonPlayer Player;internal float Since;}
        private sealed class PendingReceive {internal ItemManager Manager;internal long[] Items;internal int[] Tracked;internal PhotonMessageInfo Info;}
        private static readonly List<PendingSend> Sends=new List<PendingSend>();
        private static PendingReceive _receive;

        internal static SessionSettings Settings {get {return _active??(_local??(_local=ReadLocal()));}}
        internal static bool IsGuest {get {return _guest;}}
        internal static bool Ready {get {return !_guest||Replica.Frame!=null;}}
        internal static string Status {get {return _failure??(!Ready?"正在等待房主同步联机配置。":"联机参数由房主统一设置，其他项目可自行修改。");}}
        internal static void Initialize()
        {
            _local=ReadLocal();
            Plugin.BackpackSlots.SettingChanged+=LocalChanged;
            Plugin.DeskDrawerSlots.SettingChanged+=LocalChanged;
            Plugin.DeskHiddenSlots.SettingChanged+=LocalChanged;
            Plugin.PotatoReductionSeconds.SettingChanged+=LocalChanged;
            Plugin.DeskSearchRate.SettingChanged+=LocalChanged;
            Plugin.MovementRate.SettingChanged+=LocalChanged;
            Plugin.SharePlayerDesks.SettingChanged+=LocalChanged;
        }
        private static void LocalChanged(object sender,EventArgs args){_localDirty=true;}
        internal static bool IsHostControlled(ConfigEntryBase entry)
        {
            return object.ReferenceEquals(entry,Plugin.BackpackSlots)||object.ReferenceEquals(entry,Plugin.DeskDrawerSlots)
                ||object.ReferenceEquals(entry,Plugin.DeskHiddenSlots)||object.ReferenceEquals(entry,Plugin.PotatoReductionSeconds)
                ||object.ReferenceEquals(entry,Plugin.DeskSearchRate)||object.ReferenceEquals(entry,Plugin.MovementRate)||object.ReferenceEquals(entry,Plugin.SharePlayerDesks);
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
            if(object.ReferenceEquals(entry,Plugin.SharePlayerDesks))return s.SharedDesks;
            return entry.BoxedValue;
        }
        private static SessionSettings ReadLocal()
        {
            return new SessionSettings(CapacityPolicy.Normalize(Plugin.BackpackSlots.Value,6,18),
                CapacityPolicy.Normalize(Plugin.DeskDrawerSlots.Value,0,24),CapacityPolicy.Normalize(Plugin.DeskHiddenSlots.Value,0,24),
                InteractionTimingPolicy.PotatoSeconds(Plugin.PotatoReductionSeconds.Value),
                InteractionTimingPolicy.NormalizeDeskRate(Plugin.DeskSearchRate.Value),
                InteractionTimingPolicy.NormalizeMovementRate(Plugin.MovementRate.Value),Plugin.SharePlayerDesks.Value);
        }
        internal static void Ensure()
        {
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
                    Replica.Reset();_observedRoom=null;_payload=null;_failure=null;_disconnectRequested=false;_waitingSince=Time.realtimeSinceStartup;
                    Sends.Clear();_receive=null;
                    if(leaving)_active=_local;
                    if(guest)_active=null;
                    else
                    {
                        _active=_active??_local;
                        SetHostFrame(true);
                    }
                    _refreshUi=true;_refreshInventory=true;
                }
                if(localChanged&&!wasGuest)
                {
                    if(!_guest){_active=_local;SetHostFrame(false);}
                }
                if(_online)
                {
                    if(!_guest)Publish();
                    else
                    {
                        string text=_room.CustomProperties[SessionFrame.Property] as string;
                        if(text!=_observedRoom)
                        {
                            _observedRoom=text;SessionFrame frame;
                            if(SessionFrame.TryDecode(text,out frame))Accept(frame,text,true);
                            else if(!string.IsNullOrEmpty(text))Fail("TE2_Qol 联机配置不兼容，请所有玩家使用相同版本。");
                        }
                    }
                }
            }
            finally{_ensuring=false;}
        }
        private static void SetHostFrame(bool newEpoch)
        {
            var previous=Replica.Frame;
            if(!newEpoch&&previous!=null&&previous.Settings.Same(Settings))return;
            string epoch=newEpoch||previous==null?Guid.NewGuid().ToString("N"):previous.Epoch;
            int revision=newEpoch||previous==null?1:previous.Revision+1;
            var frame=new SessionFrame(_host,epoch,revision,Settings);
            Replica.Reset();Replica.Accept(frame,_host,true);_payload=frame.Encode();
            if(previous==null||!previous.Settings.SameCapacity(Settings))
            {ApplyContainers();_refreshInventory=true;}
            _refreshUi=true;
        }
        private static void Publish()
        {
            if(!_online||_guest||_room==null||_payload==null)return;
            if(!object.Equals(_room.CustomProperties[SessionFrame.Property],_payload))
                _room.SetCustomProperties(new PhotonHash{{SessionFrame.Property,_payload}},null,false);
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
        {
            var player=PhotonNetwork.player;
            if(!_online||player==null||_payload==null)return;
            if(!object.Equals(player.CustomProperties[SessionFrame.Acknowledgement],_payload))
                player.SetCustomProperties(new PhotonHash{{SessionFrame.Acknowledgement,_payload}},null,false);
        }
        internal static void HostCommitted()
        {
            Ensure();if(_guest)return;
            _active=_local;
            SetHostFrame(false);Publish();
        }
        internal static void ApplyContainers()
        {foreach(var c in LiveCapacity.SceneObjects<ItemContainer>())ContainerCapacity.Apply(c);}
        internal static void AttachRpc(byte code,object content)
        {
            if(code!=200)return;
            Ensure();var data=content as PhotonHash;
            if(_online&&!_guest&&data!=null&&_payload!=null)data[RpcKey]=_payload;
        }
        internal static bool ReceiveRpc(PhotonHash data,PhotonPlayer sender)
        {
            Ensure();
            if(!_guest||sender==null||sender.ID!=_host||data==null)return true;
            var text=data[RpcKey] as string;if(text==null)return true;
            if(text==_payload)return _failure==null;
            SessionFrame frame;
            if(!SessionFrame.TryDecode(text,out frame))
            {Fail("TE2_Qol 联机版本不一致，已停止恢复物品。请与房主安装相同版本。");return false;}
            Accept(frame,text,false);return _failure==null;
        }
        internal static bool CanSendItems(ItemManager manager,PhotonPlayer player)
        {
            Ensure();if(!_online||_guest||player==null||player.IsLocal)return true;
            if(object.Equals(player.CustomProperties[SessionFrame.Acknowledgement],_payload))return true;
            foreach(var pending in Sends)if(pending.Manager==manager&&pending.Player.ID==player.ID)return false;
            Sends.Add(new PendingSend{Manager=manager,Player=player,Since=Time.realtimeSinceStartup});return false;
        }
        internal static bool CanReceiveItems(ItemManager manager,long[] items,int[] tracked,PhotonMessageInfo info)
        {
            Ensure();if(Ready)return true;
            _receive=new PendingReceive{Manager=manager,Items=items,Tracked=tracked,Info=info};return false;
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
            if(!SessionFrame.TryDecode(payload,out saved,true))throw new InvalidOperationException("无法读取此存档的 TE2_Qol 容量配置。");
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
        {if(_failure!=null)return;_failure=message;Plugin.Log.LogError("[net] "+message);_refreshUi=true;}
        internal static void Tick()
        {
            Ensure();
            if(_guest&&_failure==null&&!Ready&&Time.realtimeSinceStartup-_waitingSince>20f)
                Fail("房主未提供兼容的 TE2_Qol 联机配置，请确认房主安装了相同版本。");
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
                if(object.Equals(pending.Player.CustomProperties[SessionFrame.Acknowledgement],_payload))
                {Sends.RemoveAt(i);pending.Manager.SendLoadDataToClientRPC(pending.Player);}
                else if(Time.realtimeSinceStartup-pending.Since>20f)
                {
                    Sends.RemoveAt(i);Plugin.Log.LogWarning("[net] Refused inventory snapshot for incompatible/unready peer "+pending.Player.ID);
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
