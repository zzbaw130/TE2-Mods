using BepInEx.Configuration;
using Mono.Cecil;
using TE2_ModMenu;
using TE2_Qol;

class Handler:IModLifecycle
{
 public int Starts,Stops;public bool FailStart,Refuse,ThrowStop;public LifecycleState State;public StopResult Reentrant;
 public void Start(){Starts++;if(State!=null)Reentrant=State.Change(false,true);if(FailStart)throw new Exception("start failed");}
 public StopResult Stop(){Stops++;if(ThrowStop)throw new Exception("stop failed");return Refuse?StopResult.Failed("not ready"):StopResult.Ok("stopped");}
}
class Program
{
 static int checks;
 static void Check(bool ok,string reason){if(!ok)throw new Exception(reason);checks++;}
 static ItemContainer Container(bool pack,int visible,int hidden=0)
 {
  var c=new ItemContainer{Pack=pack,Desk=!pack};
  for(int i=0;i<visible;i++)c.AddItemRPC(new Item(),false,RPC_CallContexts.All);
  for(int i=0;i<hidden;i++)c.AddItemRPC(new Item(),true,RPC_CallContexts.All);
  return c;
 }
 static void Reset()
 {
  LiveCapacity.Objects.Clear();GlobalStart.InLevel=true;QolPeers.Online=false;T17NetManager.IsMasterClient=true;PhotonNetwork.isMasterClient=true;
  ContainerCapacity.RestoringItems=false;MultiplayerSession.Transferring=false;NavMeshUtil.Found=true;
  Item.FailDrop=false;ItemContainer.Removed=0;LevelScript.Instance=new();ItemManager.Instance=new();
 }
 static void Main(string[] args)
 {
  var file=new ConfigFile();var pref=file.Bind("ModMenu","Enabled",true,"");var handler=new Handler();var state=new LifecycleState(handler,pref);
  Check(state.Change(true,false).Success&&handler.Starts==1&&state.Running,"initial startup");
  Check(state.Change(true,true).Success&&handler.Starts==1,"duplicate start is idempotent");
  handler.Refuse=true;var refused=state.Change(false,true);
  Check(!refused.Success&&refused.Reason=="not ready"&&state.Running&&pref.Value&&file.Saves==0,"refused stop preserves running state and preference");
  handler.Refuse=false;Check(state.Change(false,true).Success&&!state.Running&&!pref.Value&&file.Saves==1,"successful stop commits preference");
  Check(state.Change(false,true).Success&&handler.Stops==2,"duplicate stop does not run cleanup twice");
  handler.State=state;Check(state.Change(true,true).Success&&!handler.Reentrant.Success&&handler.Starts==2,"restart and reentrant guard");
  handler.ThrowStop=true;Check(!state.Change(false,true).Success&&state.Faulted&&pref.Value,"exception is reported, not falsely disabled");
  handler.ThrowStop=false;Check(state.Change(false,true).Success&&!state.Faulted,"failed cleanup can be retried");
  var failedHandler=new Handler{FailStart=true};var failed=new LifecycleState(failedHandler,pref);
  Check(!failed.Change(true,true).Success&&failedHandler.Stops==1&&!failed.Running&&!failed.Faulted,"failed start invokes partial cleanup");
  var registered=new Registration{Id="test"};Catalog.Owners[registered.Id]=registered;LifecycleControl.Attach(registered,new Handler(),pref=new ConfigEntry<bool>{ConfigFile=registered.File,Value=false});
  Check(!LifecycleControl.Enabled("test")&&!registered.Lifecycle.Running,"saved disabled preference skips startup");
  Check(LifecycleControl.Change(registered,true).Success&&LifecycleControl.Enabled("test"),"registry can enable the mod");
  Check(QolStopCapacity.FitsFloor(95,100,5)&&!QolStopCapacity.FitsFloor(96,100,5)&&QolStopCapacity.FitsFloor(100,100,0),"floor budget and exact-capacity boundary");
  Reset();var pack=Container(true,8);var desk=Container(false,14,8);desk.DeskObject.transform.position=new(40,30,2);desk.Owner.transform.position=new(900,900,9);
  LiveCapacity.Objects.AddRange(new object[]{pack,desk});var retained=pack.Visible.Take(6).ToArray();
  var result=QolStopCapacity.Prepare(out int moved);
  Check(result.Success&&moved==6&&pack.Visible.Count==6&&desk.Visible.Count==12&&desk.Hidden.Count==6,"all excess backpack/desk/hidden items moved");
  Check(retained.SequenceEqual(pack.Visible)&&LevelScript.Instance.m_LevelItemContainer.GetItemCount()==6,"native slots retained without duplicating or destroying items");
  Check(LevelScript.Instance.m_LevelItemContainer.Visible.Any(i=>i.DroppedAt.x>39&&i.DroppedAt.x<41&&i.DroppedAt.z==2),"desk overflow drops beside desk on its floor, not beside owner");
  Reset();pack=Container(true,18);LiveCapacity.Objects.Add(pack);for(int i=0;i<90;i++)LevelScript.Instance.m_LevelItemContainer.Visible.Add(new Item());
  result=QolStopCapacity.Prepare(out moved);Check(!result.Success&&result.Reason.StartsWith("Lifecycle.GroundFull")&&ItemContainer.Removed==0&&pack.Visible.Count==18,"full-floor preflight performs no transfers");
  Reset();QolPeers.Online=true;PhotonNetwork.isMasterClient=false;T17NetManager.IsMasterClient=false;LiveCapacity.Objects.Add(Container(true,18));Check(!QolStopCapacity.Prepare(out moved).Success&&ItemContainer.Removed==0,"client cannot drop another player's overflow");
  Reset();QolPeers.Online=true;LiveCapacity.Objects.AddRange(new[]{Container(true,8),Container(true,9),Container(false,14,8)});
  Check(QolStopCapacity.Prepare(out moved).Success&&moved==9,"online host spills overflow across all player backpacks and desks");
  Reset();NavMeshUtil.Found=false;LiveCapacity.Objects.Add(Container(true,7));Check(!QolStopCapacity.Prepare(out moved).Success&&ItemContainer.Removed==0,"unreachable ground rejected before transfers");
  Reset();MultiplayerSession.Transferring=true;Check(!QolStopCapacity.Prepare(out moved).Success,"loading/transfer guard");
  Reset();pack=Container(true,7);LiveCapacity.Objects.Add(pack);Item.FailDrop=true;
  Check(!QolStopCapacity.Prepare(out moved).Success&&pack.Visible.Count==7&&pack.Visible.All(i=>i.m_ItemContainer==pack)&&pack.m_MaxSize==24,"native drop failure restores detached item and keeps capacity");
  CheckBarrier();CheckHostResume();Inspect(args[0],args[1]);
  Console.WriteLine("PASS "+checks+" lifecycle/overflow core checks (production source with isolated adapters; native DLL entry checks).");
 }
 static void CheckBarrier()
 {
  Check(StopBarrier.Classify(PeerSupport.Unsupported,true,false)==PeerSupport.Pending,"advertised but unconfirmed framework peer is not mistaken for an original client");
  Check(StopBarrier.Classify(PeerSupport.Unsupported,false,false)==PeerSupport.Unsupported&&StopBarrier.Classify(PeerSupport.Unsupported,true,true)==PeerSupport.Unsupported,"genuine original and confirmed unsupported peers can use native state");
  var acks=new Dictionary<int,string>{{2,"old-frame"},{3,"fresh-native-frame"}};
  var support=new Dictionary<int,PeerSupport>{{2,PeerSupport.Supported},{3,PeerSupport.Supported}};
  var barrier=new StopBarrier(new[]{2,3},"fresh-native-frame",10,7,id=>support[id]);
  StopWait Poll(double now=11,int generation=7,bool host=true,int[] roster=null)=>barrier.Check(now,generation,host,roster??new[]{2,3},id=>support[id],id=>acks.TryGetValue(id,out var s)?s:null);
  Check(Poll()==StopWait.Waiting,"stale native-capacity ack cannot finish shutdown");
  acks[2]="fresh-native-frame";Check(Poll()==StopWait.Ready,"all current peers acknowledge fresh barrier");
  support[2]=PeerSupport.Pending;Check(Poll()==StopWait.Waiting,"unconfirmed peer cannot count as native yet");
  support[2]=PeerSupport.Unsupported;Check(Poll()==StopWait.Waiting,"a confirmed QoL peer losing its handshake still requires acknowledgement");
  var mixed=new StopBarrier(new[]{2,3},"fresh-native-frame",10,7,id=>support[id]);
  Check(mixed.Check(11,7,true,new[]{2,3},id=>support[id],id=>acks[id])==StopWait.Ready,"original peer needs no custom protocol acknowledgement");
  support[2]=PeerSupport.Supported;acks.Remove(2);Check(Poll(31)==StopWait.TimedOut,"timeout keeps lifecycle running");
  Check(Poll(generation:8)==StopWait.ContextChanged&&Poll(host:false)==StopWait.ContextChanged,"room epoch/host changes reject stale completion");
  Check(Poll(roster:new[]{2,3,4})==StopWait.NewPeer,"new joining peer interrupts finalization");
  Check(Poll(roster:new[]{3})==StopWait.Ready,"departed peer no longer blocks shutdown");
  Check(!NetworkClockLifetime.CanRelease(false,true,true,0),"disabled gameplay retains clocks during a live room");
  Check(!NetworkClockLifetime.CanRelease(false,false,true,0)&&!NetworkClockLifetime.CanRelease(false,false,false,1),"serializer deadlines and pending questions retain clocks");
  Check(NetworkClockLifetime.CanRelease(false,false,false,0)&&!NetworkClockLifetime.CanRelease(true,false,false,0),"clocks release only after all consumers are gone");
 }
 static void Inspect(string repo,string game)
 {
  foreach(string mod in new[]{"TE2_Qol","TE2_ChatCheat"})
   using(var assembly=AssemblyDefinition.ReadAssembly(Path.Combine(repo,"src",mod,"bin/Release",mod+".dll")))
   {
    var plugin=assembly.MainModule.Types.Single(t=>t.Name=="Plugin");
    Check(plugin.Interfaces.Any(i=>i.InterfaceType.Name=="IModLifecycle")&&!plugin.Methods.Any(m=>m.Name=="Start")&&plugin.Methods.Any(m=>m.Name.EndsWith("IModLifecycle.Start")),mod+" uses explicit interface Start, avoiding Unity auto-Start");
   }
  using(var native=AssemblyDefinition.ReadAssembly(Path.Combine(game,"TheEscapists2_Data/Managed/Assembly-CSharp.dll")))
  {
   var level=native.MainModule.Types.Single(t=>t.Name=="LevelScript");
   var drop=level.Methods.Single(m=>m.Name=="DropItemInLevel_AllRPC");
   Check(drop.Body.Instructions.Any(i=>i.Operand is MethodReference m&&m.Name=="CyclicalAdd_AllRPC"),"real native floor path uses cyclic global container");
   var container=native.MainModule.Types.Single(t=>t.Name=="ItemContainer");
   Check(container.Methods.Single(m=>m.Name=="AllRPC_CyclicalAdd").Body.Instructions.Any(i=>i.Operand is MethodReference m&&m.Name=="Local_ReleaseItem"),"real floor full-path can recycle items, so preflight is necessary");
  }
 }
 static void CheckHostResume()
 {
  Check(HostProfilePolicy.CanToggle(true,true)&&HostProfilePolicy.CanToggle(false,false)&&!HostProfilePolicy.CanToggle(true,false),"only the host may toggle QoL in a room");
  var saved=new SessionSettings(18,24,18,30,.3f,1.75f,true,true);
  var native=HostProfilePolicy.Effective(saved,true,false,true);
  Check(native.Backpack==6&&native.Drawer==12&&native.Hidden==6&&native.Potato==10&&native.Search==1&&native.Movement==1&&!native.SharedDesks&&!native.DisableFriendlyFire,"host-disabled and resuming profiles use fully native shared values");
  Check(ReferenceEquals(HostProfilePolicy.Effective(saved,true,false,false),saved),"confirmed capable peers restore the host's saved profile");
  var mixed=HostProfilePolicy.Effective(saved,false,true,false);
  Check(mixed.Backpack==6&&mixed.Drawer==12&&mixed.Hidden==6&&mixed.Search==saved.Search&&mixed.DisableFriendlyFire&&saved.Backpack==18&&saved.Drawer==24,"mixed-room projection never overwrites saved capacity or combat preferences");
  Check(!HostProfilePolicy.CanRestore(false,new[]{PeerSupport.Supported})&&!HostProfilePolicy.CanRestore(true,new[]{PeerSupport.Pending})&&HostProfilePolicy.CanRestore(true,new[]{PeerSupport.Supported,PeerSupport.Unsupported}),"restoration waits for the new advertisement and resolved capabilities");
  Check(!HostProfilePolicy.Fits(new SessionSettings(6,6,0,10,1,1),6,8,0)&&HostProfilePolicy.Fits(saved,6,12,6),"a smaller saved target is rejected before hiding existing items");
  float offset=NetworkClockLifetime.InitialOffset(200,900);
  Check(900+offset==200&&905+offset==205,"cold online clock installation matches native deadlines and then advances monotonically");
  NetworkClockLifetime.Shutdown();PausedNetwork.AlignCalls=0;UnityEngine.Time.time=200;UnityEngine.Time.unscaledTime=900;
  NetworkClockLifetime.Acquire();NetworkApi.Online=true;NetworkClockLifetime.Release();
  UnityEngine.Time.unscaledTime=950;NetworkClockLifetime.Acquire();
  Check(PausedNetwork.AlignCalls==1&&PausedNetwork.Offset==offset,"reenabling in the same room reuses the retained clock without resetting its offset");
  NetworkApi.Online=false;NetworkClockLifetime.Shutdown();
 }
}
