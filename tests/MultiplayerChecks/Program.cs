using System;
using System.Globalization;
using System.Reflection;
using BepInEx.Configuration;
using UnityEngine;
using TE2_Qol;
using PhotonHash=ExitGames.Client.Photon.Hashtable;
class Program
{
    static int passed;
    static readonly string Epoch=Guid.NewGuid().ToString("N");
    static readonly SessionSettings Native=new SessionSettings(6,12,6,10,1f,1f),Expanded=new SessionSettings(18,24,24,60,.2f,1.25f);
    static void Check(bool ok,string name){if(!ok)throw new Exception(name);passed++;Console.WriteLine("PASS "+name);}
    static void Reset(SessionSettings local=null)
    {
        foreach(var f in typeof(MultiplayerSession).GetFields(BindingFlags.Static|BindingFlags.NonPublic))
        {if(!f.IsInitOnly&&!f.IsLiteral)f.SetValue(null,f.FieldType.IsValueType?Activator.CreateInstance(f.FieldType):null);}
        ((SessionReplica)typeof(MultiplayerSession).GetField("Replica",BindingFlags.Static|BindingFlags.NonPublic).GetValue(null)).Reset();
        foreach(var name in new[]{"NativeSizes","NativeHiddenSizes","Restoring"})
        {var c=typeof(ContainerCapacity).GetField(name,BindingFlags.NonPublic|BindingFlags.Static).GetValue(null);c.GetType().GetMethod("Clear").Invoke(c,null);}
        typeof(ContainerCapacity).GetField("_restoreDepth",BindingFlags.NonPublic|BindingFlags.Static).SetValue(null,0);
        Resources.All.Clear();Resources.Scans=0;Resources.ComponentLookups=0;Time.realtimeSinceStartup=0;
        PhotonPlayer.All.Clear();PhotonNetwork.room=null;PhotonNetwork.offlineMode=true;PhotonNetwork.isMasterClient=true;
        PhotonNetwork.player=new PhotonPlayer{ID=1,IsLocal=true};PhotonNetwork.masterClient=PhotonNetwork.player;
        PhotonPlayer.All.Add(PhotonNetwork.player);PhotonNetwork.Kicks=0;NetConnectAndJoinRoom.Disconnects=0;
        var s=local??Native;
        Plugin.BackpackSlots=new ConfigEntry<int>(s.Backpack);Plugin.DeskDrawerSlots=new ConfigEntry<int>(s.Drawer);Plugin.DeskHiddenSlots=new ConfigEntry<int>(s.Hidden);
        Plugin.PotatoReductionSeconds=new ConfigEntry<int>(s.Potato);Plugin.DeskSearchRate=new ConfigEntry<float>(s.Search);Plugin.MovementRate=new ConfigEntry<float>(s.Movement);
        Plugin.SharePlayerDesks=new ConfigEntry<bool>(s.SharedDesks);
        Plugin.Cfg=new ConfigFile();Plugin.Log=new TestLog();QoLMenuPage.Refreshes=0;MultiplayerSession.Initialize();
    }
    static ItemContainer Bag(bool player=true,bool guard=false)
    {
        var c=new ItemContainer{m_ContainerType=guard?ItemContainer.ItemContainerType.Guard:ItemContainer.ItemContainerType.Inmate,Owner=player?(Character)new Player():new Character()};
        Resources.All.Add(c);ContainerCapacity.Remember(c);return c;
    }
    static ItemContainer Desk(bool player=true)
    {
        var c=new ItemContainer{m_ContainerType=ItemContainer.ItemContainerType.Desk,m_MaxSize=12,Owner=player?(Character)new Player():new Character()};
        c.Desk=new DeskInteraction{Owner=c.Owner};Resources.All.Add(c);ContainerCapacity.Remember(c);return c;
    }
    static Room Host(){PhotonNetwork.offlineMode=false;PhotonNetwork.isMasterClient=true;PhotonNetwork.room=new Room();MultiplayerSession.Ensure();return PhotonNetwork.room;}
    static Room Guest(string payload=null)
    {
        PhotonNetwork.offlineMode=false;PhotonNetwork.isMasterClient=false;
        PhotonNetwork.player=new PhotonPlayer{ID=2,IsLocal=true};PhotonNetwork.masterClient=new PhotonPlayer{ID=1};
        PhotonPlayer.All.Clear();PhotonPlayer.All.Add(PhotonNetwork.player);PhotonPlayer.All.Add(PhotonNetwork.masterClient);
        var room=new Room();if(payload!=null)room.CustomProperties[SessionFrame.Property]=payload;
        PhotonNetwork.room=room;MultiplayerSession.Ensure();return room;
    }
    static void Main()
    {Codec();Scopes();Joining();EnvelopeOrdering();SaveAndRestore();Sharing();AuthorityChanges();Timeouts();Performance();Console.WriteLine("TOTAL "+passed+" checks passed");}
    static void Sharing()
    {
        Reset();var room=Host();MultiplayerSession.Tick();int before=QoLMenuPage.Refreshes;
        Plugin.SharePlayerDesks.Value=true;MultiplayerSession.HostCommitted();MultiplayerSession.Tick();SessionFrame frame;
        Check(SessionFrame.TryDecode((string)room.CustomProperties[SessionFrame.Property],out frame)&&frame.Settings.SharedDesks,"host sharing change publishes in the room settings");
        Check(QoLMenuPage.Refreshes==before+1,"host sharing edit refreshes the menu");
        string payload=frame.Encode();Reset();Guest(payload);MultiplayerSession.Tick();
        Check(MultiplayerSession.Settings.SharedDesks&&!Plugin.SharePlayerDesks.Value,"guest uses host sharing without changing its personal config");
        Check(MultiplayerSession.IsHostControlled(Plugin.SharePlayerDesks)&&(bool)MultiplayerSession.SettingValue(Plugin.SharePlayerDesks),"guest sharing control is read-only and displays the effective value");
        Plugin.SharePlayerDesks.Value=false;MultiplayerSession.HostCommitted();
        Check(MultiplayerSession.Settings.SharedDesks,"guest cannot disable host sharing locally");
        var off=new SessionFrame(1,frame.Epoch,frame.Revision+1,new SessionSettings(6,12,6,10,1,1,false));
        MultiplayerSession.ReceiveRpc(new PhotonHash{{MultiplayerSession.RpcKey,off.Encode()}},PhotonNetwork.masterClient);MultiplayerSession.Tick();
        Check(!MultiplayerSession.Settings.SharedDesks,"host disabling sharing updates existing guests");
    }
    static void Codec()
    {
        var frame=new SessionFrame(1,Epoch,7,Expanded);SessionFrame decoded;var culture=CultureInfo.CurrentCulture;
        try {CultureInfo.CurrentCulture=new CultureInfo("fr-FR");Check(SessionFrame.TryDecode(frame.Encode(),out decoded)&&decoded.Settings.Same(Expanded),"wire values survive comma-decimal cultures");}finally {CultureInfo.CurrentCulture=culture;}
        Check(!SessionFrame.TryDecode(frame.Encode().Replace(SessionFrame.Version,"0.0.0"),out decoded),"network versions must match");
        Check(SessionFrame.TryDecode(frame.Encode().Replace(SessionFrame.Version,"0.0.0"),out decoded,true),"saved settings survive compatible version upgrades");
        var shared=new SessionFrame(1,Epoch,8,new SessionSettings(12,6,12,60,.2f,1.25f,true));
        Check(SessionFrame.TryDecode(shared.Encode(),out decoded)&&decoded.Settings.SharedDesks,"shared hidden storage flag survives room and RPC encoding");
        string legacy="1|1.15.2|1|"+Epoch+"|1|12|6|12|60|0.2|1.25";
        Check(SessionFrame.TryDecode(legacy,out decoded,true)&&!decoded.Settings.SharedDesks,"old saved gameplay settings migrate with private desks");
        Check(!SessionFrame.TryDecode(legacy,out decoded),"old network protocol is rejected while old saves remain readable");
        Check(!SessionFrame.TryDecode("malformed",out decoded),"truncated payload is rejected");
        Check(!new SessionSettings(7,12,6,10,1,1).Valid,"fractional capacity rows are rejected");
        Check(!new SessionSettings(24,12,6,10,1,1).Valid,"oversized backpack is rejected");
        Check(new SessionSettings(6,0,0,10,0,3).Valid,"zero desk capacities and instant search are supported");
        Check(!new SessionSettings(6,12,6,10,float.NaN,1).Valid,"NaN is rejected");
        Check(!new SessionSettings(6,12,6,10,1,float.PositiveInfinity).Valid,"infinity is rejected");
        var replica=new SessionReplica();Check(!replica.Accept(frame,2,true),"another peer cannot declare authority");
        Check(replica.Accept(frame,1,true),"current host establishes settings");
        Check(!replica.Accept(new SessionFrame(1,Epoch,6,Native),1,false),"old RPC cannot roll back settings");
        Check(!replica.Accept(new SessionFrame(1,Guid.NewGuid().ToString("N"),1,Native),1,false),"old level RPC cannot replace the session");
    }
    static void Scopes()
    {
        Reset(Expanded);var bag=Bag();var remote=Bag();var inmate=Bag(false);var guard=Bag(false,true);var desk=Desk();var teammate=Desk();var npcDesk=Desk(false);
        MultiplayerSession.Ensure();MultiplayerSession.ApplyContainers();
        Check(bag.m_MaxSize==18&&remote.m_MaxSize==18,"local and remote player backpacks share capacity");
        Check(inmate.m_MaxSize==6&&guard.m_MaxSize==6,"NPC pockets retain native capacity");
        Check(desk.m_MaxSize==24&&teammate.m_MaxHiddenSize==24,"all player desk replicas share limits");
        Check(npcDesk.m_MaxSize==12&&npcDesk.m_MaxHiddenSize==6,"NPC desks retain native capacity");
        var early=new ItemContainer{m_ContainerType=ItemContainer.ItemContainerType.Inmate};early.gameObject.Components[typeof(Player)]=new Player();ContainerCapacity.Remember(early);ContainerCapacity.Apply(early);
        Check(early.m_MaxSize==18,"player inventory is recognized before owner assignment");
        var notAwake=new ItemContainer{m_ContainerType=ItemContainer.ItemContainerType.Inmate,Owner=new Player()};Resources.All.Add(notAwake);
        MultiplayerSession.ApplyContainers();ContainerCapacity.Remember(notAwake);
        string message;Check(LiveCapacity.TryApply(12,18,0,out message),"host changes capacity live");
        Check(bag.m_MaxSize==12&&desk.m_MaxSize==18&&desk.m_MaxHiddenSize==0,"live edits update player replicas");
        Check(inmate.m_MaxSize==6&&guard.m_MaxSize==6&&npcDesk.m_MaxSize==12,"live editing does not change NPC containers");
        LiveCapacity.TryApply(6,12,6,out message);Check(notAwake.m_MaxSize==6,"early scene scans do not capture expanded values as native defaults");
    }
    static void Joining()
    {
        Reset(Expanded);var room=Host();string payload=(string)room.CustomProperties[SessionFrame.Property];
        Check(payload!=null,"host publishes room configuration");
        var peer=new PhotonPlayer{ID=2};PhotonPlayer.All.Add(peer);var manager=new ItemManager();
        Check(!MultiplayerSession.CanSendItems(manager,peer)&&manager.Sent==0,"late-join inventory waits for acknowledgement");
        peer.CustomProperties[SessionFrame.Acknowledgement]=payload;MultiplayerSession.Tick();Check(manager.Sent==1,"acknowledged peer receives the snapshot");
        Reset();var bag=Bag();var desk=Desk();Guest(payload);
        Check(MultiplayerSession.Ready&&bag.m_MaxSize==18&&desk.m_MaxHiddenSize==24,"guest applies capacity before accepting inventory");
        Check(Plugin.BackpackSlots.Value==6&&Plugin.MovementRate.Value==1&&Plugin.Cfg.Saves==0,"guest personal file is not overwritten");
        Check(object.Equals(PhotonNetwork.player.CustomProperties[SessionFrame.Acknowledgement],payload),"guest acknowledges exact revision");
        string message;Check(!LiveCapacity.TryApply(6,12,6,out message)&&bag.m_MaxSize==18,"guest apply cannot change capacity");
        Check(LiveCapacity.TryApply(18,24,24,out message)&&Plugin.Cfg.Saves==0,"local preferences can apply without saving host capacity");
        Plugin.MovementRate.Value=3;MultiplayerSession.Ensure();Check(MultiplayerSession.Settings.Movement==1.25f,"guest file cannot bypass host movement rules");
        Reset();Guest();manager=new ItemManager();int atRestore=0;bag=Bag();manager.OnReceive=()=>atRestore=bag.m_MaxSize;
        Check(!MultiplayerSession.CanReceiveItems(manager,new long[0],new int[0],default(PhotonMessageInfo)),"early snapshot is deferred");
        PhotonNetwork.room.CustomProperties[SessionFrame.Property]=payload;MultiplayerSession.Tick();
        Check(manager.Received==1&&atRestore==18,"deferred snapshot resumes after capacity preparation");
    }
    static void EnvelopeOrdering()
    {
        Reset(Expanded);var room=Host();string original=(string)room.CustomProperties[SessionFrame.Property];
        Plugin.BackpackSlots.Value=12;Plugin.DeskDrawerSlots.Value=18;Plugin.MovementRate.Value=2;MultiplayerSession.HostCommitted();
        var packet=new PhotonHash{{0,123},{3,"RPC_MoveItemToAnotherContainer"},{4,new object[]{1,2,false}}};object args=packet[4];MultiplayerSession.AttachRpc(200,packet);
        string latest=(string)packet[MultiplayerSession.RpcKey];Check(latest!=null&&latest!=original&&object.ReferenceEquals(args,packet[4]),"envelope preserves native RPC arguments");
        var position=new PhotonHash();MultiplayerSession.AttachRpc(18,position);Check(position.Count==0,"movement packets are not expanded");
        Reset();var bag=Bag();Guest(original);
        Check(MultiplayerSession.ReceiveRpc(packet,PhotonNetwork.masterClient)&&bag.m_MaxSize==12&&MultiplayerSession.Settings.Movement==2,"RPC configuration takes effect before a delayed room update");
        MultiplayerSession.Ensure();Check(bag.m_MaxSize==12,"old room property cannot roll back a newer RPC");
        MultiplayerSession.ReceiveRpc(new PhotonHash{{MultiplayerSession.RpcKey,original}},PhotonNetwork.masterClient);Check(bag.m_MaxSize==12,"older RPC is ignored");
        MultiplayerSession.ReceiveRpc(new PhotonHash{{MultiplayerSession.RpcKey,new SessionFrame(2,Epoch,500,Native).Encode()}},new PhotonPlayer{ID=2});Check(bag.m_MaxSize==12,"client payload cannot replace host rules");
    }
    static void SaveAndRestore()
    {
        Reset(Expanded);MultiplayerSession.Ensure();string saved=MultiplayerSession.SavePayload();
        Reset();var room=Host();SessionFrame before,after;SessionFrame.TryDecode((string)room.CustomProperties[SessionFrame.Property],out before);
        MultiplayerSession.RestorePayload(saved);SessionFrame.TryDecode((string)room.CustomProperties[SessionFrame.Property],out after);
        Check(before.Epoch==after.Epoch&&after.Revision>before.Revision,"save loading advances the current room revision without creating an RPC ordering gap");
        Reset();var bag=Bag();var desk=Desk();MultiplayerSession.RestorePayload(saved);
        Check(bag.m_MaxSize==18&&desk.m_MaxSize==24&&MultiplayerSession.Settings.Movement==1.25f,"save settings restore before inventory");
        Check(Plugin.BackpackSlots.Value==6,"save restoration keeps personal presets");
        var sharedSave=new SessionFrame(0,Epoch,1,new SessionSettings(12,6,12,60,.2f,1.25f,true)).Encode();
        MultiplayerSession.RestorePayload(sharedSave);
        Check(MultiplayerSession.Settings.SharedDesks&&!Plugin.SharePlayerDesks.Value,"saved sharing policy restores independently of personal preset");
        MultiplayerSession.RestorePayload(saved);
        ContainerCapacity.BeginRestore();try {for(int i=0;i<18;i++)Check(bag.RestoreItem(i),"expanded saved item "+i+" is retained");}finally{ContainerCapacity.EndRestore();}
        Reset();bag=Bag();desk=Desk();var npc=Bag(false);MultiplayerSession.Ensure();ContainerCapacity.BeginRestore();
        try
        {
            for(int i=0;i<24;i++)Check(bag.RestoreItem(i),"legacy overflow item "+i+" is retained");
            for(int i=0;i<24;i++)Check(desk.RestoreItem(i,true),"legacy hidden item "+i+" is retained");
            for(int i=0;i<6;i++)npc.RestoreItem(i);Check(!npc.RestoreItem(7),"restore never expands NPC pockets");
        }
        finally {ContainerCapacity.EndRestore();}
        Check(bag.Items.Count==24&&bag.m_MaxSize==6&&desk.Hidden.Count==24&&desk.m_MaxHiddenSize==6,"overflow survives while configured limits are restored");
        var unassigned=Desk();unassigned.Owner=null;unassigned.Desk.Owner=null;
        ContainerCapacity.BeginRestore();
        for(int i=0;i<24;i++)Check(unassigned.RestoreItem(i,true),"unassigned desk retains snapshot item until ownership is restored");
        ContainerCapacity.EndRestore();
        Check(unassigned.Hidden.Count==24&&unassigned.m_MaxHiddenSize==6,"unassigned desk preserves data without permanent capacity expansion");
        unassigned.Owner=new Player();unassigned.Desk.Owner=unassigned.Owner;ContainerCapacity.Apply(unassigned);
        Check(unassigned.Hidden.Count==24,"late player ownership preserves the complete restored list");
        for(int i=0;i<6;i++)bag.Hidden.Add(i);
        ContainerCapacity.BeginReplicated(bag,1);
        Check(bag.m_MaxSize>bag.Items.Count,"accepted hand-to-container replay passes its native precheck after shrink");
        Check(bag.RestoreItem(99,true),"accepted hidden item replay is retained");ContainerCapacity.EndRestore();
        Check(bag.m_MaxHiddenSize==6&&bag.m_MaxSize==6,"replicated replay restores both player backpack limits");
        Check(!bag.RestoreItem(100),"fresh additions still obey the current capacity after replay");
        ContainerCapacity.BeginRestore();ContainerCapacity.BeginRestore();bag.RestoreItem(25);ContainerCapacity.EndRestore();
        Check(bag.m_MaxSize==25,"nested restore keeps its parent scope");ContainerCapacity.EndRestore();Check(bag.m_MaxSize==6,"outer cleanup restores configured capacity");
    }
    static void AuthorityChanges()
    {
        Reset();var bag=Bag();var room=Guest(new SessionFrame(1,Epoch,3,Expanded).Encode());
        PhotonNetwork.masterClient=PhotonNetwork.player;PhotonNetwork.isMasterClient=true;MultiplayerSession.Ensure();SessionFrame moved;
        SessionFrame.TryDecode((string)room.CustomProperties[SessionFrame.Property],out moved);
        Check(!MultiplayerSession.IsGuest&&moved.Host==2&&moved.Settings.Same(Expanded),"host migration preserves room settings");
        Reset();bag=Bag();Guest(new SessionFrame(1,Epoch,3,Expanded).Encode());Plugin.MovementRate.Value=3;
        PhotonNetwork.masterClient=PhotonNetwork.player;PhotonNetwork.isMasterClient=true;MultiplayerSession.Ensure();
        Check(MultiplayerSession.Settings.Same(Expanded),"pending personal edits cannot replace inherited rules on host migration");
        PhotonNetwork.room=null;PhotonNetwork.offlineMode=true;MultiplayerSession.Ensure();Check(bag.m_MaxSize==6&&MultiplayerSession.Settings.Movement==3,"leaving restores personal single-player settings");
    }
    static void Timeouts()
    {
        Reset();Guest();Time.realtimeSinceStartup=21;MultiplayerSession.Tick();MultiplayerSession.Tick();Check(NetConnectAndJoinRoom.Disconnects==1,"missing host mod leaves once instead of hanging");
        Reset();Guest(new SessionFrame(1,Epoch,1,Expanded).Encode().Replace(SessionFrame.Version,"0.0.0"));MultiplayerSession.Tick();
        Check(NetConnectAndJoinRoom.Disconnects==1&&!MultiplayerSession.Ready,"incompatible host cannot hydrate inventory");
        Reset(Expanded);Host();var peer=new PhotonPlayer{ID=2};PhotonPlayer.All.Add(peer);var manager=new ItemManager();MultiplayerSession.CanSendItems(manager,peer);
        Time.realtimeSinceStartup=21;MultiplayerSession.Tick();Check(PhotonNetwork.Kicks==1&&manager.Sent==0,"incompatible peer receives no inventory snapshot");
    }
    static void Performance()
    {
        Reset();string payload=new SessionFrame(1,Epoch,1,Expanded).Encode();Guest(payload);MultiplayerSession.Tick();int scans=Resources.Scans,refreshes=QoLMenuPage.Refreshes;
        var packet=new PhotonHash{{MultiplayerSession.RpcKey,payload}};for(int i=0;i<10000;i++){MultiplayerSession.ReceiveRpc(packet,PhotonNetwork.masterClient);MultiplayerSession.Tick();}
        Check(Resources.Scans==scans&&QoLMenuPage.Refreshes==refreshes,"10000 unchanged packets cause no scene scans or UI rebuilds");
        Reset();Host();MultiplayerSession.Tick();scans=Resources.Scans;refreshes=QoLMenuPage.Refreshes;
        for(int i=0;i<100;i++){MultiplayerSession.HostCommitted();MultiplayerSession.Tick();}
        Check(Resources.Scans==scans&&QoLMenuPage.Refreshes==refreshes,"unchanged host apply causes no scene scan or UI rebuild");
        Plugin.MovementRate.Value=1.25f;MultiplayerSession.HostCommitted();MultiplayerSession.Tick();
        Check(Resources.Scans==scans&&QoLMenuPage.Refreshes==refreshes+1,"timing-only host edit updates settings without scanning inventory or refreshing its UI");
        scans=Resources.Scans;Plugin.BackpackSlots.Value=12;MultiplayerSession.HostCommitted();
        Check(Resources.Scans==scans+1,"capacity change applies containers once synchronously");
        Plugin.BackpackSlots.Value=18;MultiplayerSession.HostCommitted();MultiplayerSession.Tick();
        Check(Resources.Scans==scans+5,"two capacity changes coalesce to one three-panel UI refresh");
        Reset();string original=new SessionFrame(1,Epoch,1,Native).Encode();Guest(original);MultiplayerSession.Tick();scans=Resources.Scans;
        var timing=new PhotonHash{{MultiplayerSession.RpcKey,new SessionFrame(1,Epoch,2,new SessionSettings(6,12,6,60,.2f,1.25f)).Encode()}};
        MultiplayerSession.ReceiveRpc(timing,PhotonNetwork.masterClient);MultiplayerSession.Tick();
        Check(Resources.Scans==scans&&MultiplayerSession.Settings.Potato==60,"guest timing update leaves inventory untouched");
        var npc=Bag(false);var npcDesk=Desk(false);int lookups=Resources.ComponentLookups;
        for(int i=0;i<1000;i++){ContainerCapacity.BeforeAdd(npc,false);ContainerCapacity.BeforeAdd(npcDesk,false);}
        Check(Resources.ComponentLookups==lookups,"known NPC containers require no Unity component lookups");
    }
}
