using ExitGames.Client.Photon;
using TES2.LanMod;
using Hash=ExitGames.Client.Photon.Hashtable;

partial class Program
{
 static (bool[] Online,string[] Rooms) Friends(Client requester,params string[] ids)
 {
  var response=requester.Op(222,new(){{1,ids}});
  if(response.ReturnCode!=0)throw new Exception("FindFriends failed: "+response.ReturnCode);
  return ((bool[])response[1],(string[])response[2]);
 }
 static void CheckFriendsAndCache()
 {
  CheckFriends();
  CheckCacheRetention();
 }
 static void CheckFriends()
 {
  using var browser=new Client(address,"lookup-browser");
  using var idle=new Client(address,"idle-friend");
  using var host=Enter("friend-private","CaseSensitiveFriend",true,new Hash{{(byte)254,false}},publishUserId:true);
  var result=Friends(browser,"missing","CaseSensitiveFriend","idle-friend","casesensitivefriend","CaseSensitiveFriend");
  Check(result.Online.SequenceEqual(new[]{false,true,true,false,true})&&result.Rooms.SequenceEqual(new[]{"","friend-private","","","friend-private"}),
   "native FindFriends returns ordered bool/string arrays, exact UserIds, duplicate entries and private rooms");
  using(var differentApp=new Client(address,"lookup-other-app",appId:"other-app"))
  using(var differentVersion=new Client(address,"lookup-other-version",appVersion:"other-version"))
   Check(!Friends(differentApp,host.User).Online[0]&&!Friends(differentVersion,host.User).Online[0],"friend presence is isolated by authenticated AppId and AppVersion across token-only GameServer reconnects");
  Check(host.Op(222,new(){{1,new[]{idle.User}}}).ReturnCode==-3,"FindFriends is rejected on a joined GameServer connection");
  Check(browser.Op(222,new(){{1,"not-an-array"}}).ReturnCode==-2,"malformed friend queries return a native operation error");
  var empty=Friends(browser,Array.Empty<string>());
  Check(empty.Online.Length==0&&empty.Rooms.Length==0,"empty friend queries produce matching empty native arrays");
  using(var duplicate=Enter("friend-latest",host.User,true))
   Check(Friends(browser,host.User).Rooms[0]=="friend-latest","when a UserId has multiple room connections FindFriends reports the latest joined room");
  Check(Friends(browser,host.User).Rooms[0]=="friend-private","disconnecting the latest duplicate falls back to the remaining live room connection");
  string token=host.Token;
  host.Op(254);
  Check(Friends(browser,host.User).Online[0]&&Friends(browser,host.User).Rooms[0]=="","leaving clears the room name without reporting a still-connected user offline");
  host.Dispose();
  Check(!Friends(browser,host.User).Online[0],"disconnected users are offline even while a reconnect identity token is retained");
  using(var reconnected=new Client(address,host.User,token,tokenOnly:true))
   Check(Equals(reconnected.Replies.First(r=>r.OperationCode==230)[225],host.User)&&Friends(browser,host.User).Online[0]
    &&Friends(browser,host.User).Rooms[0]=="","native token-only reconnect to Master retains identity, scope and online-without-room state");
  using(var anonymous=new Client(address,null))
  {
   var id=(string)anonymous.Replies.First(r=>r.OperationCode==230)[225];
   Check(Friends(anonymous,browser.User).Online[0]&&Friends(browser,id).Online[0],"authentication without an explicit UserId can still use and appear in native friend lookup");
  }
 }
 static bool RetainedActorProperties(string room,int actor)
 {
  var rooms=(System.Collections.IDictionary)typeof(PhotonLiteServer).GetField("_rooms",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Static).GetValue(null);
  if(!rooms.Contains(room))return false;
  var state=rooms[room];var properties=(System.Collections.IDictionary)state.GetType().GetField("ActorProperties").GetValue(state);
  return properties.Contains(actor);
 }
 static void CheckCacheRetention()
 {
  using var host=Enter("keep-cache","retained-owner",true,new Hash{{(byte)249,true}},new Hash{{"retired-property","old"}},cleanupCache:false);
  using var member=Enter("keep-cache","remaining-member",false);
  int departed=host.Actor;
  var properties=(Hash)member.Replies.Last(r=>r.OperationCode==226)[248];
  Check(Equals(properties[(byte)249],false),"GameServer CleanupCacheOnLeave=false is returned as native room property249 and overrides conflicting supplied props");
  host.Raise(101,new Hash{{"object",101},{"value","retained"}},cache:4);
  host.Raise(102,"global",cache:5);Pump(70);
  host.Op(254);
  using(var late=Enter("keep-cache","retained-late",false))
  {
   Until(()=>late.Events.Any(e=>e.Code==101),"retained actor cache replay");
   Check((int)late.Events.Last(e=>e.Code==101)[254]==departed&&late.Events.Any(e=>e.Code==102),"normal leave preserves actor and global cache for late joiners when cleanup is disabled");
   Check(RetainedActorProperties("keep-cache",departed)&&!((Hash)late.Replies.Last(r=>r.OperationCode==226)[249]).ContainsKey(departed),
    "departed actor properties remain server-side without creating ghost players in join snapshots");
  }
  string token=host.Token;host.Dispose();
  using(var master=new Client(address,host.User,token,tokenOnly:true))
   Check(master.Op(226,RoomArgs("keep-cache")).ReturnCode==0,"retained-cache owner can request an ordinary native rejoin as a new actor");
  using(var returned=new Client(address,host.User,token,tokenOnly:true))
  {
   var joined=returned.Op(226,RoomArgs("keep-cache"));returned.Actor=(int)joined[254];
   var actors=(Hash)joined[249];
   Check(returned.Actor!=departed&&((Hash)actors[returned.Actor])["retired-property"]==null
    &&(int)((Hash)joined[248])[(byte)248]==member.Actor,"returning creator gets a fresh actor without inherited properties or taking back the migrated master");
  }
  member.Raise(101,new Hash{{"object",101}},new[]{departed},cache:6);Pump(70);
  using(var afterRemove=Enter("keep-cache","after-manual-remove",false))
  {Pump(80);Check(!afterRemove.Events.Any(e=>e.Code==101)&&afterRemove.Events.Any(e=>e.Code==102),"native targeted partial cache removal still deletes retained actor events and preserves global cache");}
  using(var transient=Enter("keep-cache","disconnected-cache-owner",false))
  {transient.Raise(103,"disconnected actor",cache:4);Pump(70);}
  using(var afterDisconnect=Enter("keep-cache","after-disconnect",false))
  {Until(()=>afterDisconnect.Events.Any(e=>e.Code==103),"disconnected actor cache replay");Check(afterDisconnect.Events.Any(e=>e.Code==103),"transport disconnect also preserves cached actor events when cleanup is disabled");}
  member.Raise(0,null,cache:7);Pump(70);
  using(var afterSweep=Enter("keep-cache","after-cache-sweep",false))
  {Pump(80);Check(!afterSweep.Events.Any(e=>e.Code==103)&&afterSweep.Events.Any(e=>e.Code==102),"RemoveFromRoomCacheForActorsLeft explicitly cleans retained departed-actor events while leaving global cache");}
  member.Raise(106,"live actor cache",cache:4);Pump(70);
  member.Raise(0,null,new[]{0},cache:6);Pump(70);
  using(var afterGlobalRemove=Enter("keep-cache","after-global-remove",false))
  {Until(()=>afterGlobalRemove.Events.Any(e=>e.Code==106),"actor cache after global-only removal");Check(!afterGlobalRemove.Events.Any(e=>e.Code==102),"explicit sender0 removal targets only global cache instead of treating actor0 as all actors");}
  member.Dispose();
  using(var recreated=Enter("keep-cache","new-room-owner",true,cleanupCache:true))
  {Pump(80);Check(Equals(((Hash)recreated.Replies.Last(r=>r.OperationCode==227)[248])[(byte)249],true)&&!recreated.Events.Any(e=>e.Code==102),"empty rooms discard retained cache; recreating the same name starts fresh with cleanup enabled");}
  using(var clean=Enter("clean-cache","clean-owner",true,cleanupCache:true))
  using(var staying=Enter("clean-cache","clean-member",false))
  {
   clean.Raise(104,"actor cache",cache:4);clean.Raise(105,"global cache",cache:5);Pump(70);int actor=clean.Actor;clean.Dispose();
   using(var late=Enter("clean-cache","clean-late",false))
   {Until(()=>late.Events.Any(e=>e.Code==105),"global cache with cleanup enabled");Check(!late.Events.Any(e=>e.Code==104)&&!RetainedActorProperties("clean-cache",actor),"cleanup enabled removes departed actor cache and properties while retaining global events");}
  }
  using(var defaultRoom=Enter("default-clean-cache","default-clean-owner",true))
   Check(Equals(((Hash)defaultRoom.Replies.Last(r=>r.OperationCode==227)[248])[(byte)249],true),"omitted cleanup option preserves the native true default");
  using(var invalid=new Client(address,"bad-cleanup"))
   Check(invalid.Op(227,new(){{255,"bad-cleanup-room"},{241,"false"}}).ReturnCode==-2,"non-boolean cleanup options are rejected before room creation");
 }
}
