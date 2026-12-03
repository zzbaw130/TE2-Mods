using System.Net;
using System.Net.Sockets;
using System.Diagnostics;
using ExitGames.Client.Photon;
using TES2.LanMod;
using Hash=ExitGames.Client.Photon.Hashtable;

class Client:IPhotonPeerListener,IDisposable
{
 public PhotonPeer Peer;public List<EventData> Events=new();public List<OperationResponse> Replies=new();public bool Connected,Encrypted;
 public string Token,User;public int Actor;bool disposed;
 public Client(string address,string user,string token=null,bool tokenOnly=false,string appId="test-app",string appVersion="test-version")
 {
  User=user;Token=token;Peer=new PhotonPeer(this,ConnectionProtocol.Udp);Peer.ChannelCount=2;Peer.DisconnectTimeout=60000;
  Program.Clients.Add(this);
  if(!Peer.Connect(address,"TheEscapists2"))throw new Exception("Connect rejected");
  Program.Until(()=>Connected,"native connect "+user);
  var p=new Dictionary<byte,object>{{224,appId},{220,appVersion}};if(user!=null)p[225]=user;if(token!=null)p[221]=token;
  if(tokenOnly&&token!=null)p=new(){{221,token}}; // Native LoadBalancingPeer authenticates GameServer with the token alone.
  var r=Op(230,p);if(r.ReturnCode!=0)throw new Exception("Authentication failed");Token=(string)r.Parameters[221];
 }
 public OperationResponse Op(byte code,Dictionary<byte,object> args=null)
 {
  int index=Replies.Count;Peer.OpCustom(code,args??new(),true,0,false);
  Program.Until(()=>Replies.Skip(index).Any(r=>r.OperationCode==code),"operation "+code);
  return Replies.Skip(index).First(r=>r.OperationCode==code);
 }
 public void Raise(byte code,object data,int[] actors=null,byte cache=0,byte channel=0,bool reliable=true,byte group=0)
 {
  var p=new Dictionary<byte,object>{{244,code},{245,data},{247,cache}};if(actors!=null)p[252]=actors;if(group!=0)p[240]=group;
  Peer.OpCustom(253,p,reliable,channel,false);
 }
 public void DebugReturn(DebugLevel level,string message){if(level==DebugLevel.ERROR)Console.WriteLine("Photon: "+message);}
 public void OnEvent(EventData e){Events.Add(e);}
 public void OnOperationResponse(OperationResponse r){Replies.Add(r);}
 public void OnStatusChanged(StatusCode s){if(s==StatusCode.Connect)Connected=true;if(s==StatusCode.EncryptionEstablished)Encrypted=true;}
 public void Dispose(){if(disposed)return;disposed=true;Peer.Disconnect();Program.Pump(100);Program.Clients.Remove(this);}
}
class TestLog:ILog
{
 public static Queue<string> Recent=new();
 public void Info(string s){lock(Recent){Recent.Enqueue(s);while(Recent.Count>12)Recent.Dequeue();}}
 public void Warn(string s)=>Info(s);public void Error(string s){Console.WriteLine(s);Info(s);}public void Debug(string s){}
}
partial class Program
{
 internal static List<Client> Clients=new();static int count;static string address;
 internal static void Pump(int ms)
 {
  var time=Stopwatch.StartNew();do{foreach(var client in Clients.ToArray())client.Peer.Service();Thread.Sleep(2);}while(time.ElapsedMilliseconds<ms);
 }
 internal static void Until(Func<bool> ready,string action)
 {
  var time=Stopwatch.StartNew();while(!ready()&&time.ElapsedMilliseconds<5000)Pump(5);
  if(!ready()){lock(TestLog.Recent)foreach(var line in TestLog.Recent)Console.WriteLine(line);throw new Exception("Timed out: "+action);}
 }
 static void Check(bool ok,string name){if(!ok)throw new Exception(name);count++;Console.WriteLine("PASS "+name);}
 static Dictionary<byte,object> RoomArgs(string room,Hash props=null,Hash player=null)=>new(){{255,room},{248,props??new Hash()},{249,player??new Hash()},{213,"game-lobby"},{212,(byte)2}};
 static Client Enter(string room,string user,bool create,Hash props=null,Hash player=null,string gameAddress=null,bool publishUserId=false,bool? cleanupCache=null)
 {
  string token;
  using(var master=new Client(address,user))
  {var response=master.Op(create?(byte)227:(byte)226,RoomArgs(room,props,player));if(response.ReturnCode!=0)throw new Exception("Master room: "+response.ReturnCode);token=master.Token;}
  var game=new Client(gameAddress??address,user,token,tokenOnly:true);var args=RoomArgs(room,props,player);if(create)args[239]=publishUserId;
  if(create&&cleanupCache.HasValue)args[241]=cleanupCache.Value;
  var joined=game.Op(create?(byte)227:(byte)226,args);
  if(joined.ReturnCode!=0)throw new Exception("Game room: "+joined.ReturnCode);game.Actor=(int)joined.Parameters[254];return game;
 }
 static void Main(string[] args)
 {
  int port;using(var reservation=new UdpClient(0))port=((IPEndPoint)reservation.Client.LocalEndPoint).Port;
  address="127.0.0.1:"+port;
  if(!PhotonLiteServer.Start(port,new TestLog(),false))throw new Exception("Server start failed");
  try
  {
   if(args.Contains("--friends-cache"))CheckFriendsAndCache();
   else if(args.Contains("--oversize-join"))CheckOversizeJoin();
   else{if(!args.Contains("--compatibility"))Run();CheckOversizeJoin();CheckFriendsAndCache();CheckCompatibilityFixes();}
   Console.WriteLine(count+" native Photon protocol checks passed; no game launched.");
  }
  finally{foreach(var client in Clients.ToArray())client.Dispose();PhotonLiteServer.Stop();}
 }
 static void CheckOversizeJoin()
 {
  using var host=Enter("oversize-join","oversize-host",true);
  var block=new byte[1024*1024];
  for(int i=0;i<9;i++)host.Op(252,new(){{251,new Hash{{"large-"+i,block}}},{250,false}});
  string token;
  using(var master=new Client(address,"rejected-guest"))
  {Check(master.Op(226,RoomArgs("oversize-join")).ReturnCode==0,"Master can grant a room whose complete snapshot exceeds the supported size");token=master.Token;}
  using var proxy=new FaultProxy(int.Parse(address.Split(':')[1]));
  using var game=new Client(proxy.Address,"rejected-guest",token,tokenOnly:true);
  proxy.DropServerOperation=226;
  var response=game.Op(226,RoomArgs("oversize-join"));
  var players=(Hash)host.Op(251,new(){{251,2}})[249];
  Check(response.ReturnCode==-2&&response.DebugMessage.Contains("8 MiB")&&!proxy.DropServerOperation.HasValue&&players.Count==1
   &&!game.Events.Any(e=>e.Code==255),"oversize join retransmits a lost native rejection and rolls back the actor without announcing success");
 }
 static void Run()
 {
  var initial=new Hash{{(byte)255,"host"},{"initial",7}};
  using var host=Enter("alpha","host",true,new Hash{{(byte)255,(byte)4},{"C1","DesktopCrossplay"},{"C3",1},{"C5","Host Alice"},{"C7","version"}},initial);
  Check(host.Actor==1,"real Photon peer connects, authenticates and creates a room across two sockets");
  var announce=new Hash{{"TE2_ModMenu.network","TE2_ModMenu.network.v1|0123456789abcdef0123456789abcdef"},{"remove-me",1}};
  Check(host.Op(252,new(){{254,host.Actor},{251,announce},{250,true}}).ReturnCode==0,"host publishes arbitrary actor properties");
  using var guest=Enter("alpha","guest",false,player:new Hash{{"client-initial",42}});
  var snapshot=guest.Replies.Last(r=>r.OperationCode==226);
  var actors=(Hash)snapshot.Parameters[249];
  Check(guest.Actor==2&&((Hash)actors[host.Actor])["TE2_ModMenu.network"] is string&&Equals(((Hash)actors[host.Actor])["initial"],7)&&Equals(((Hash)actors[guest.Actor])["client-initial"],42),"late join snapshots preserve host capability announcement and both initial player property sets");
  string hostNonce="0123456789abcdef0123456789abcdef",guestNonce="fedcba9876543210fedcba9876543210";
  guest.Op(252,new(){{254,guest.Actor},{251,new Hash{{"TE2_ModMenu.network","TE2_ModMenu.network.v1|"+guestNonce}}}});
  guest.Raise(177,new object[]{"TE2_ModMenu.network.v1",0,guestNonce,hostNonce,null,null,0,"[{\"Id\":\"com.trisoil.esc2tweaks\",\"Version\":\"1.33.1\",\"Protocol\":\"qol-gameplay-v3\"}]"},new[]{host.Actor});Until(()=>host.Events.Any(e=>e.Code==177),"directed Hello");
  host.Raise(177,new object[]{"TE2_ModMenu.network.v1",1,hostNonce,guestNonce,null,null,0,"[]"},new[]{guest.Actor});Until(()=>guest.Events.Any(e=>e.Code==177),"directed Ack");
  var hello=(object[])host.Events.Last(e=>e.Code==177).Parameters[245];var ack=(object[])guest.Events.Last(e=>e.Code==177).Parameters[245];
  Check((int)host.Events.Last(e=>e.Code==177).Parameters[254]==guest.Actor&&hello.Length==8&&Equals(hello[2],guestNonce)&&Equals(ack[3],guestNonce),"capability property and exact ModMenu event177 envelope preserve Hello/Ack nonces and inventory");
  using var other=Enter("beta","other-host",true,new Hash{{(byte)255,(byte)4}},new Hash{{(byte)255,"other"}});
  int before=other.Events.Count;
  guest.Raise(78,"alpha only",new[]{1});Until(()=>host.Events.Any(e=>e.Code==78),"room-isolated target");Pump(80);
  Check(other.Actor==1&&!other.Events.Skip(before).Any(e=>e.Code==78),"TargetActors with identical actor numbers cannot cross rooms");
  var invalid=other.Op(252,new(){{254,2},{251,new Hash{{(byte)255,"wrong-room"}}}});
  Check(invalid.ReturnCode!=0,"actor property updates cannot address another room's actor");
  var cas=host.Op(252,new(){{254,1},{251,new Hash{{"initial",8}}},{231,new Hash{{"initial",999}}}});
  var get=host.Op(251);Check(cas.ReturnCode!=0&&Equals(((Hash)((Hash)get.Parameters[249])[1])["initial"],7),"failed property compare-and-swap is atomic and reports failure");
  host.Op(252,new(){{254,1},{251,new Hash{{"initial",8},{"remove-me",null}}},{231,new Hash{{"initial",7}}}});
  get=guest.Op(251);var hostProps=(Hash)((Hash)get.Parameters[249])[1];
  Check(Equals(hostProps["initial"],8)&&!hostProps.ContainsKey("remove-me"),"successful property update and null deletion are retained for retrieval");
  host.Raise(79,new Hash{{(byte)0,900},{"payload","cached"}},cache:4);Pump(50);
  using(var late=Enter("alpha","late",false))
  {Until(()=>late.Events.Any(e=>e.Code==79),"cached RPC replay");Check(Equals(((Hash)late.Events.Last(e=>e.Code==79).Parameters[245])["payload"],"cached"),"cached events replay to late joiners after room properties");}
  host.Raise(79,new Hash{{(byte)0,900}},cache:6);Pump(50);
  using(var later=Enter("alpha","later",false)){Pump(80);Check(!later.Events.Any(e=>e.Code==79),"cache deletion uses partial Hashtable matching instead of reference equality");}
  using(var browser=new Client(address,"browser"))
  {
   var listing=browser.Op(217,new(){{213,"game-lobby"},{212,(byte)2},{245,"C1 = \"DesktopCrossplay\" AND C3 != -1 AND C5 LIKE \"%Alice%\""}});
   Check(((Hash)listing.Parameters[222]).Count==1,"native SQL lobby filtering respects platform/map/name predicates and lobby identity");
   Check(browser.Op(226,RoomArgs("missing")).ReturnCode==32758,"joining missing room fails instead of silently creating it");
   Check(browser.Op(227,RoomArgs("alpha")).ReturnCode==32766,"duplicate room creation returns native room-exists error");
   host.Op(252,new(){{251,new Hash{{(byte)253,false}}}});
   Check(browser.Op(226,RoomArgs("alpha")).ReturnCode==32764,"closed room rejects join with native error");host.Op(252,new(){{251,new Hash{{(byte)253,true}}}});
   host.Op(252,new(){{251,new Hash{{(byte)255,(byte)2}}}});
   Check(browser.Op(226,RoomArgs("alpha")).ReturnCode==32765,"full room rejects join with native error");host.Op(252,new(){{251,new Hash{{(byte)255,(byte)4}}}});
  }
  byte[] large=Enumerable.Range(0,6000).Select(i=>(byte)i).ToArray();
  guest.Raise(80,large,new[]{1},channel:1);Until(()=>host.Events.Any(e=>e.Code==80),"fragmented event");
  Check(((byte[])host.Events.Last(e=>e.Code==80).Parameters[245]).SequenceEqual(large),"real client and server preserve fragmented payloads on independent channel1");
  guest.Raise(81,"unreliable",new[]{1},channel:1,reliable:false);Until(()=>host.Events.Any(e=>e.Code==81),"unreliable event");
  Check(Equals(host.Events.Last(e=>e.Code==81).Parameters[245],"unreliable"),"unreliable event delivery coexists with reliable channel sequences");
  guest.Peer.EstablishEncryption();Until(()=>guest.Encrypted,"native encryption negotiation");
  guest.Peer.OpCustom(253,new(){{244,(byte)88},{245,"encrypted RPC payload"},{252,new[]{host.Actor}}},true,0,true);
  Until(()=>host.Events.Any(e=>e.Code==88),"encrypted RaiseEvent");
  Check(Equals(host.Events.Last(e=>e.Code==88).Parameters[245],"encrypted RPC payload"),"native DH negotiation and encrypted operation payload survive server routing");
  CheckFaults(host);
  host.Op(248,new(){{238,new byte[]{7}}});
  guest.Raise(90,"group7",group:7);Until(()=>host.Events.Any(e=>e.Code==90),"subscribed interest group");
  Check(!other.Events.Any(e=>e.Code==90),"interest-group delivery remains inside its room");
  host.Op(248,new(){{239,new byte[]{7}}});int groupCount=host.Events.Count(e=>e.Code==90);
  guest.Raise(90,"unsubscribed",group:7);Pump(100);Check(host.Events.Count(e=>e.Code==90)==groupCount,"interest-group unsubscribe stops delivery");
  host.Raise(91,"actor cache",cache:4);host.Raise(92,"global cache",cache:5);Pump(50);
  int migrationStart=guest.Events.Count;
  host.Dispose();Until(()=>guest.Events.Skip(migrationStart).Any(e=>e.Code==254&&(int)e[254]==host.Actor),"master migration");
  var leave=guest.Events.Last(e=>e.Code==254&&(int)e[254]==host.Actor);
  Check((int)leave[203]==guest.Actor&&!guest.Events.Skip(migrationStart).Any(e=>e.Code==253&&((Hash)e[251]).ContainsKey((byte)248)),"native Leave carries the new master without a duplicate property event or incomplete native fields");
  get=guest.Op(251);Check((int)((Hash)get.Parameters[248])[(byte)248]==guest.Actor,"host departure updates authoritative master property for remaining room members");
  using(var after=Enter("alpha","after-host-left",false))
  {Until(()=>after.Events.Any(e=>e.Code==92),"global cache survives owner departure");Check(!after.Events.Any(e=>e.Code==91)&&(int)after.Events.Last(e=>e.Code==92).Parameters[254]==0,"actor cache is cleaned on leave while global cache retains its correct sender0");}
 }
 static void CheckCompatibilityFixes()
 {
  using(var host=Enter("identity","identity-host",true,publishUserId:true))
  using(var guest=Enter("identity","identity-guest",false))
  {
   var actors=(Hash)guest.Replies.Last(r=>r.OperationCode==226).Parameters[249];
   var joined=host.Events.Last(e=>e.Code==255&&(int)e[254]==guest.Actor);
   Check(Equals(((Hash)actors[host.Actor])[(byte)253],host.User)&&Equals(((Hash)actors[guest.Actor])[(byte)253],guest.User)
    &&Equals(((Hash)joined[249])[(byte)253],guest.User),"PublishUserId on GameServer publishes authenticated identity in snapshots and Join events");
   Check(guest.Op(252,new(){{254,guest.Actor},{251,new Hash{{(byte)253,"spoofed"}}}}).ReturnCode==-2,"published UserId cannot be overwritten through actor properties");
   var small=Enumerable.Range(0,70000).Select(i=>(byte)i).ToArray();
   for(int i=0;i<3;i++)host.Op(252,new(){{251,new Hash{{"snapshot-"+i,small}}}});
   var properties=(Hash)guest.Op(251).Parameters[248];
   Check(Enumerable.Range(0,3).All(i=>((byte[])properties["snapshot-"+i]).SequenceEqual(small)),"210 KB aggregate snapshot no longer disappears at the old 128-fragment limit");
   var large=Enumerable.Range(0,1024*1024).Select(i=>(byte)(i*17)).ToArray();
   host.Op(252,new(){{251,new Hash{{"large-snapshot",large}}}});
   using(var late=Enter("identity","snapshot-late",false))
   {
    var response=late.Replies.Last(r=>r.OperationCode==226);
    Check(((byte[])((Hash)response[248])["large-snapshot"]).SequenceEqual(large),"late join receives a complete room snapshot larger than 1 MiB");
   }
   using(var proxy=new FaultProxy(int.Parse(address.Split(':')[1])))
   using(var receiver=Enter("identity","large-receiver",false,gameAddress:proxy.Address))
   {
    proxy.DropServerFragment=true;host.Raise(93,large,new[]{receiver.Actor},channel:1);
    Until(()=>receiver.Events.Any(e=>e.Code==93),"large event with a missing fragment");
    Check(((byte[])receiver.Events.Last(e=>e.Code==93)[245]).SequenceEqual(large),"1 MiB event survives native fragmentation, windowed sending and a lost fragment");
    Console.WriteLine("Checking native client with ACKs suppressed for 15 seconds...");
    proxy.DropClientAcks=true;host.Raise(94,"delayed ack",new[]{receiver.Actor});
    Until(()=>receiver.Events.Any(e=>e.Code==94),"delayed ACK event");Pump(15000);
    proxy.DropClientAcks=false;
    Check(receiver.Op(251,new(){{251,0}}).ReturnCode==0,"native peer remains connected after more than the former 13.75s ACK timeout");
   }
   for(int i=0;i<8;i++)host.Op(252,new(){{251,new Hash{{"overflow-"+i,large}}},{250,false}});
   var tooLarge=guest.Op(251);
   Check(tooLarge.ReturnCode==-2&&tooLarge.DebugMessage.Contains("8 MiB"),"unsupported aggregate snapshots return a native operation error with details instead of silently dropping");
  }
  using(var privacy=Enter("private-id","unpublished-user",true))
  {
   var actors=(Hash)privacy.Op(251).Parameters[249];
   Check(!((Hash)actors[privacy.Actor]).ContainsKey((byte)253),"rooms without PublishUserId do not expose actor identity");
  }
  CheckTimeoutBoundaries();
  PhotonLiteServer.Stop();
  int port=int.Parse(address.Split(':')[1]);
  try
  {
   PhotonLiteServer.Start(port,new TestLog(),false);
   using(var routeProxy=new FaultProxy(port,"127.0.0.2"))
   using(var route=new Client(routeProxy.Address,"route-test"))
    Check(Equals(route.Op(227,new(){{255,"route-room"}})[230],"127.0.0.2:"+port),"automatic advertisement preserves the actual destination address on a second local interface address");
   PhotonLiteServer.Stop();
   PhotonLiteServer.Start(port,new TestLog(),false,"lan.example",25055);
   using(var advertised=new Client(address,"advertise-test"))
    Check(Equals(advertised.Op(227,new(){{255,"advertise-room"}})[230],"lan.example:25055"),"explicit advertised domain and mapped UDP port are used for GameServer reconnects");
  }
  finally{PhotonLiteServer.Stop();}
 }
 static void CheckTimeoutBoundaries()
 {
  const System.Reflection.BindingFlags flags=System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Static;
  var type=typeof(PhotonLiteServer).GetNestedType("PendingSend",System.Reflection.BindingFlags.NonPublic);
  var pending=Activator.CreateInstance(type,true);type.GetField("Sent").SetValue(pending,true);
  int start=int.MaxValue-20000;type.GetField("FirstSent").SetValue(pending,start);
  var expired=typeof(PhotonLiteServer).GetMethod("ReliableExpired",flags);
  bool At(int elapsed)=>(bool)expired.Invoke(null,new[]{pending,(object)unchecked(start+elapsed)});
  Check(!At(15000)&&!At(59999)&&At(60000),"ACK timeout is 60s from first send and handles TickCount wraparound");
  type.GetField("Sent").SetValue(pending,false);
  Check(!At(120000),"queued fragments do not time out before their first transmission");
 }
 static void CheckFaults(Client host)
 {
  int port=int.Parse(address.Split(':')[1]);using var proxy=new FaultProxy(port);
  using var faulty=Enter("alpha","faulty",false,gameAddress:proxy.Address);
  proxy.DropClientData=true;faulty.Raise(82,"retry request",new[]{host.Actor});
  Until(()=>host.Events.Any(e=>e.Code==82),"client retransmission after loss");
  Check(!proxy.DropClientData,"lost client reliable operation is retransmitted by the real SDK");
  proxy.DuplicateClientData=true;faulty.Raise(83,"once",new[]{host.Actor});Until(()=>host.Events.Any(e=>e.Code==83),"duplicate command");Pump(100);
  Check(host.Events.Count(e=>e.Code==83)==1,"duplicate reliable command is ACKed without replaying its operation");
  proxy.HoldClientData=true;faulty.Raise(84,"first",new[]{host.Actor});Until(()=>proxy.HasHeld,"hold ordered command");
  faulty.Raise(85,"second",new[]{host.Actor});Until(()=>host.Events.Any(e=>e.Code==85),"reordered command delivery");
  Check(host.Events.Where(e=>e.Code==84||e.Code==85).Select(e=>e.Code).SequenceEqual(new byte[]{84,85}),"out-of-order client commands are dispatched in reliable sequence order");
  proxy.DropServerEvent=86;host.Raise(86,"retry response",new[]{faulty.Actor});Until(()=>faulty.Events.Any(e=>e.Code==86),"server retransmission after loss");Pump(100);
  Check(proxy.DropServerEvent==-1&&faulty.Events.Count(e=>e.Code==86)==1,"server resends a lost reliable event until ACK without duplicate delivery");
  byte[] data=Enumerable.Range(0,5000).Select(i=>(byte)(i%251)).ToArray();proxy.DropServerFragment=true;
  host.Raise(87,data,new[]{faulty.Actor},channel:1);Until(()=>faulty.Events.Any(e=>e.Code==87),"lost server fragment retransmission");
  Check(!proxy.DropServerFragment&&((byte[])faulty.Events.Last(e=>e.Code==87).Parameters[245]).SequenceEqual(data),"lost reliable fragment is retransmitted and reassembled by native Photon");
 }
}
