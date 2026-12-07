using System.Text.Json;
using Mono.Cecil;
using TE2_Lan;
using ExitGames.Client.Photon;
using TES2.LanMod;
using TE2_ModMenu;
using TE2_Lan.Diagnostics;
class Program
{
 static int checks;
 static void Check(bool result,string name){if(!result)throw new Exception(name);checks++;Console.WriteLine("PASS "+name);}
 static void Main(string[] args)
 {
  var root=args[0];
  if(args.Contains("--steam-session")){SteamSessionChecks.Run(root,Check);Console.WriteLine(checks+" Steam session checks passed. No game or Steam API was launched.");return;}
  if(args.Contains("--advertise")){CheckAdvertise(root);Console.WriteLine(checks+" advertise checks passed. No game was launched.");return;}
  if(args.Contains("--room-lock")){CheckRoomLock(root);Console.WriteLine(checks+" room-lock checks passed. No game was launched.");return;}
  var plugin=new Plugin();Invoke(plugin,"Awake");
  plugin.FailurePopups.Value=true;
  var runtime=plugin.Runtime;
  Check(plugin.Menu.Lifecycle==plugin&&!HarmonyLib.Harmony.Patched&&!runtime.Active,"Awake registers lifecycle without installing hooks or starting LAN");
  var lifecycle=(IModLifecycle)plugin;lifecycle.Start();lifecycle.Start();
  Check(plugin.Address.Subscribers==1&&plugin.Port.Subscribers==1&&plugin.Verbose.Subscribers==1,"repeated Start installs configuration subscriptions once");
  ConnectionDiagnostics.Capture(FailureSource.Operation,32757,230,"Max CCU reached");
  Check(ConnectionDiagnostics.Active&&!runtime.Active&&ConnectionDiagnostics.History.Last.Code==32757&&ConnectionDiagnostics.History.Last.Region=="auto","merged diagnostics capture official-mode failures without enabling LAN");
  ConnectionDiagnostics.Reset();
  var settings=PhotonNetwork.PhotonServerSettings;
  settings.HostType=ServerSettings.HostingOption.BestRegion;settings.ServerAddress="";settings.ServerPort=5058;settings.AppID="game-app";settings.Protocol=ConnectionProtocol.Tcp;
  PhotonNetwork.networkingPeer.TransportProtocol=ConnectionProtocol.Tcp;PhotonNetwork.networkingPeer.EncryptionMode=EncryptionMode.DatagramEncryption;
  runtime.RestorePeerProtocol();
  Check(PhotonNetwork.networkingPeer.TransportProtocol==ConnectionProtocol.Tcp,"official protocol untouched before first LAN use");
  RegionIntegration.Install();
  var selector=new PhotonRegionOptionSelector();var item=new PhotonRegionOptionItem(selector);
  selector.SelectPrevious();RegionIntegration.Label(selector);item.Changed();
  Check(selector.GetCurrent().m_OptionValue==7&&selector.m_UIObject.Value=="Region.Lan"&&!runtime.Active,"LAN appears in native cycle; selection alone does not enable");
  item.ResetToInitialValue();Check(selector.GetCurrent().m_OptionValue==1&&!item.IsDirty&&!runtime.Active,"cancel restores official selection without connection changes");
  selector.SelectPrevious();item.Changed();bool native=RegionIntegration.Apply(item);
  Check(!native&&runtime.Active&&Plugin.Instance.LanMode.Value&&!item.IsDirty&&NetConnectAndJoinRoom.PhotonRegion==CloudRegionCode.none,"LAN apply handled without native save or virtual Photon region");
  Check(settings.HostType==ServerSettings.HostingOption.SelfHosted&&settings.Protocol==ConnectionProtocol.Udp&&PhotonLiteServer.Running,"embedded server and native self-hosted settings enabled");
  ConnectionDiagnostics.Capture(FailureSource.Transport,1040,0,"");
  Check(ConnectionDiagnostics.Active&&ConnectionDiagnostics.History.Last.Region=="custom","same diagnostics capture LAN failures with LAN region context");
  plugin.FailurePopups.Value=false;
  Check(!ConnectionDiagnostics.Active&&ConnectionDiagnostics.History.Last==null&&runtime.Active,"diagnostics toggle clears history without stopping LAN transport");plugin.FailurePopups.Value=true;
  var provider=new LanSettingsProvider(plugin);SetOnlineRoom(true);
  var diagnosticChange=new Dictionary<BepInEx.Configuration.ConfigEntryBase,object>{{plugin.FailurePopups,false}};
  provider.Validate(diagnosticChange);
  Check(!provider.ReadOnly(plugin.FailurePopups)&&provider.ReadOnly(plugin.Port)&&provider.Confirm(diagnosticChange)==null,"diagnostic-only changes are allowed in a room without reconnection confirmation");SetOnlineRoom(false);
  runtime.Connect("actual-game-version");Check(PhotonNetwork.LastAddress=="127.0.0.1"&&PhotonNetwork.LastPort==5055&&PhotonNetwork.LastAppId=="game-app"&&PhotonNetwork.LastVersion=="actual-game-version","connect preserves game AppId/version and configured endpoint");
  PhotonNetwork.SubmitResult=false;Check(!runtime.Connect("actual-game-version"),"failed connection submission remains failure");PhotonNetwork.SubmitResult=true;
  var reopened=new PhotonRegionOptionItem(selector);RegionIntegration.Initialise(reopened);selector.SelectNext();reopened.Changed();reopened.ResetToInitialValue();Check(selector.GetCurrent().m_OptionValue==7&&!reopened.IsDirty,"reopen/cancel retains applied LAN selection");
  selector.SelectNext();reopened.Changed();SetOnlineRoom(true);int dialogs=T17DialogBoxManager.Dialogs;
  Check(!RegionIntegration.Apply(reopened)&&runtime.Active&&selector.GetCurrent().m_OptionValue==7&&T17DialogBoxManager.Dialogs==dialogs+1,"mode switch inside online room rejected with native dialog");SetOnlineRoom(false);
  selector.SelectNext();reopened.Changed();Check(RegionIntegration.Apply(reopened)&&!runtime.Active&&!Plugin.Instance.LanMode.Value,"official selection returns to native apply path");
  runtime.RestorePeerProtocol();Check(settings.ServerAddress==""&&settings.ServerPort==5058&&settings.HostType==ServerSettings.HostingOption.BestRegion&&settings.Protocol==ConnectionProtocol.Tcp&&PhotonNetwork.networkingPeer.TransportProtocol==ConnectionProtocol.Tcp&&PhotonNetwork.networkingPeer.EncryptionMode==EncryptionMode.DatagramEncryption&&!PhotonLiteServer.Running,"official empty cloud address, port, protocol and encryption restored");
  PhotonLiteServer.BindResult=false;runtime.Enable("friend.example",5059,false);runtime.Connect("v");Check(runtime.Active&&!runtime.ServerRunning&&PhotonNetwork.LastAddress=="friend.example"&&PhotonNetwork.LastPort==5059,"occupied local listener does not block joining remote host");runtime.Disable();
  Check(new[]{"127.0.0.1","192.168.1.23","friend.example","localhost"}.All(EndpointValidation.ValidAddress)&&new[]{""," ","https://friend.example","friend.example:5055","host/path","::1"}.All(s=>!EndpointValidation.ValidAddress(s)),"only bare IPv4/domain endpoint accepted");
  Check(lifecycle.Stop().Success,"Stop succeeds outside online room");selector.m_CurrentIndex=0;selector.SelectPrevious();Check(selector.GetCurrent().m_OptionValue==6,"region table restored on unload");
  CheckLifecycle(plugin,selector);
  CheckManifestAndHooks(root);
  MergedDiagnosticsChecks.Run(root,Check);
  CheckRealListener(root);
  Console.WriteLine(checks+" core checks passed. No game was launched.");
 }
 static void CheckManifestAndHooks(string root)
 {
  using var json=JsonDocument.Parse(File.ReadAllText(Path.Combine(root,"src/TE2_Lan/TE2_Lan.modmenu.json")));
  var fields=json.RootElement.GetProperty("settings").EnumerateArray().ToArray();
  Check(fields.Length==7&&fields.All(x=>x.GetProperty("scope").GetString()=="local")&&fields.Single(x=>x.GetProperty("key").GetString()=="LanMode").GetProperty("visible").GetBoolean()==false&&fields.Single(x=>x.GetProperty("key").GetString()=="FailurePopups").GetProperty("default").GetBoolean(),"manifest uses local custom settings, hidden saved mode and default-on diagnostics");
  using var game=AssemblyDefinition.ReadAssembly(Path.Combine(argsGame,"TheEscapists2_Data/Managed/Assembly-CSharp.dll"));
  using var mod=AssemblyDefinition.ReadAssembly(Path.Combine(root,"src/TE2_Lan/bin/Release/TE2_Lan.dll"));
  var plugin=mod.MainModule.Types.Single(t=>t.FullName=="TE2_Lan.Plugin");
  Check(plugin.Interfaces.Any(i=>i.InterfaceType.FullName=="TE2_ModMenu.IModLifecycle")&&plugin.Methods.Any(m=>m.Name=="TE2_ModMenu.IModLifecycle.Start"&&m.IsPrivate)&&!plugin.Methods.Any(m=>m.Name=="Start"),"release DLL implements explicit lifecycle Start without Unity Start message");
  int targets=0;
  foreach(var type in mod.MainModule.Types.Where(t=>t.Name=="RegionPatches"||t.Name=="ConnectionPatches"))
   foreach(var method in type.Methods)
    foreach(var attr in method.CustomAttributes.Where(a=>a.AttributeType.FullName=="HarmonyLib.HarmonyPatch"))
    {
     var target=(TypeReference)attr.ConstructorArguments[0].Value;var name=(string)attr.ConstructorArguments[1].Value;
     var gameType=game.MainModule.Types.Single(t=>t.FullName==target.FullName);
     if(gameType.Methods.Count(m=>m.Name==name)!=1)throw new Exception("Ambiguous or missing target "+target+"."+name);
     targets++;
    }
  Check(targets==11,"all 11 Harmony prefix/postfix/finalizer declarations resolve to unique real game targets");
 }
 const string argsGame=@"D:\SteamLibrary\steamapps\common\The Escapists 2";
 static void Invoke(Plugin plugin,string method)=>typeof(Plugin).GetMethod(method,System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic).Invoke(plugin,null);
 static void CheckLifecycle(Plugin plugin,PhotonRegionOptionSelector selector)
 {
  var lifecycle=(IModLifecycle)plugin;
  plugin.LanMode.Value=true;
  Invoke(plugin,"Update");
  Check(lifecycle.Stop().Success&&!plugin.Runtime.Active&&!HarmonyLib.Harmony.Patched&&plugin.Address.Subscribers==0&&plugin.FailurePopups.Subscribers==0&&!ConnectionDiagnostics.Active&&plugin.LanMode.Value,"repeated Stop retains saved mode, removes all diagnostic/transport events and never restarts from Update");
  var legacy=new LegacyNetworkFixture();BepInEx.Bootstrap.Chainloader.PluginInfos["TE2_Network"]=new BepInEx.PluginInfo{Instance=legacy};
  PhotonLiteServer.BindResult=true;lifecycle.Start();Invoke(plugin,"Update");
  Check(legacy.Cleaned,"merged diagnostics retire old Network callbacks before installing their own timeout patch");BepInEx.Bootstrap.Chainloader.PluginInfos.Clear();
  Check(plugin.Runtime.Active&&selector.GetCurrent().m_OptionValue==7&&plugin.Address.Subscribers==1,"Start restores saved LAN mode and already-existing region UI");
  SetOnlineRoom(true);
  var rejected=lifecycle.Stop();
  Check(!rejected.Success&&rejected.Reason=="Lifecycle.InRoom"&&plugin.Runtime.Active&&HarmonyLib.Harmony.Patched&&plugin.Address.Subscribers==1,"online Stop refusal leaves running resources untouched");
  SetOnlineRoom(false);
  Check(lifecycle.Stop().Success&&!plugin.Runtime.Active&&!PhotonLiteServer.Running&&!HarmonyLib.Harmony.Patched&&selector.m_TheOption.Initial!=7&&selector.m_TheOption.Current!=7,"Stop removes listener and clears virtual pending/initial values on existing region UI");
  SetOnlineRoom(true);
  bool refused=false;try{lifecycle.Start();}catch(InvalidOperationException){refused=true;}
  Check(refused&&!HarmonyLib.Harmony.Patched&&!plugin.Runtime.Active&&lifecycle.Stop().Success,"online Start rejection and partial startup cleanup are safe");SetOnlineRoom(false);
 }
 static void SetOnlineRoom(bool entered)
 {
  PhotonNetwork.offlineMode=false;PhotonNetwork.inRoom=entered;PhotonNetwork.room=entered?new object():null;
  PhotonNetwork.networkingPeer.PeerState=entered?PeerStateValue.Connected:PeerStateValue.Disconnected;
 }
 static void CheckRoomLock(string root)
 {
  var plugin=new Plugin();Invoke(plugin,"Awake");plugin.FailurePopups.Value=true;
  var lifecycle=(IModLifecycle)plugin;lifecycle.Start();
  var provider=new LanSettingsProvider(plugin);
  var change=new Dictionary<BepInEx.Configuration.ConfigEntryBase,object>{{plugin.Address,"game.example.com"},{plugin.Port,25055}};
  try
  {
   SetOnlineRoom(false);provider.Validate(change);
   Check(!provider.ReadOnly(plugin.Address)&&provider.Hint(plugin.Address)=="","main-menu connection settings remain editable");
   SetOnlineRoom(true);Invoke(plugin,"Update");
   Check(provider.ReadOnly(plugin.Port)&&provider.Hint(plugin.Port)=="Error.InRoom"&&!provider.ReadOnly(plugin.FailurePopups),"only an actual connected online room locks transport settings; diagnostics stays editable");
   bool rejected=false;try{provider.Validate(change);}catch(InvalidOperationException){rejected=true;}
   Check(rejected&&!lifecycle.Stop().Success,"online configuration commits and lifecycle Stop retain their protection");
   int notifications=MenuApi.Notifications;
   PhotonNetwork.offlineMode=true;
   foreach(int code in new[]{1040,32758,-10001})
   {
    ConnectionDiagnostics.Capture(FailureSource.Transport,code,0,"");provider.Validate(change);
    Check(!provider.ReadOnly(plugin.Address)&&provider.Hint(plugin.Address)=="","offline fallback after failure "+code+" does not retain the online-room lock");
   }
   Invoke(plugin,"Update");
   Check(MenuApi.Notifications==notifications+1,"leaving online state refreshes already-open ModMenu controls once");
   var selector=new PhotonRegionOptionSelector();var item=new PhotonRegionOptionItem(selector);selector.SelectPrevious();item.Changed();
   Check(!RegionIntegration.Apply(item)&&plugin.LanMode.Value&&plugin.Runtime.Active,"offline fallback allows selecting the custom region after an error");
   SetOnlineRoom(true);PhotonNetwork.room=null;provider.Validate(change);
   Check(!Plugin.InOnlineRoom&&!provider.ReadOnly(plugin.Port),"pre-join Joined state without an actual Room does not lock settings");
   SetOnlineRoom(true);PhotonNetwork.networkingPeer.PeerState=PeerStateValue.Disconnected;provider.Validate(change);
   Check(!provider.ReadOnly(plugin.Port),"disconnected transport with a residual room cannot keep settings read-only");
   SetOnlineRoom(true);PhotonNetwork.offlineMode=true;
   Check(lifecycle.Stop().Success,"offline room does not prevent stopping the plugin");
   lifecycle.Start();Check(plugin.Running,"offline room does not prevent starting the plugin");
   using var json=JsonDocument.Parse(File.ReadAllText(Path.Combine(root,"src/TE2_Lan/TE2_Lan.modmenu.json")));
   var manifest=json.RootElement;var strings=manifest.GetProperty("localization").GetProperty("strings");
   Check(strings.GetProperty("Region.Lan").GetProperty("zh-CN").GetString()=="自定义"&&strings.GetProperty("Region.Lan").GetProperty("en").GetString()=="Custom"
    &&strings.GetProperty("Mod.Name").GetProperty("zh-CN").GetString()=="自定义联机"&&manifest.GetProperty("pluginId").GetString()=="TE2_Lan"
    &&manifest.GetProperty("configFile").GetString()=="TE2_Lan.cfg","Custom region/menu labels preserve the existing plugin and config identity");
   var connection=manifest.GetProperty("settings").EnumerateArray().Where(x=>x.GetProperty("section").GetString()=="Connection").Select(x=>x.GetProperty("key").GetString()).ToArray();
   Check(connection.Length==4&&connection.Contains("ServerAddress")&&connection.Contains("ServerPort")&&connection.Contains("AdvertiseAddress")&&connection.Contains("AdvertisePort"),"client target and embedded server advertised endpoint have distinct settings");
  }
  finally{SetOnlineRoom(false);lifecycle.Stop();}
 }
 static void CheckAdvertise(string root)
 {
  var plugin=new Plugin();Invoke(plugin,"Awake");var lifecycle=(IModLifecycle)plugin;lifecycle.Start();lifecycle.Start();
  var provider=new LanSettingsProvider(plugin);
  var peer=PhotonNetwork.networkingPeer;peer.TransportProtocol=ConnectionProtocol.Tcp;peer.EncryptionMode=EncryptionMode.DatagramEncryption;
  var settings=PhotonNetwork.PhotonServerSettings;settings.HostType=ServerSettings.HostingOption.BestRegion;settings.ServerAddress="";settings.Protocol=ConnectionProtocol.Tcp;
  try
  {
   Check(plugin.AdvertiseAddress.Value==""&&plugin.AdvertisePort.Value==0,"default advertised endpoint is automatic address plus listening port");
   Check(plugin.AdvertiseAddress.Subscribers==1&&plugin.AdvertisePort.Subscribers==1,"repeated Start subscribes new settings exactly once");
   Check(!plugin.Runtime.Active&&!PhotonLiteServer.Running,"official mode does not start an embedded server for advertised settings");
   plugin.SelectMode(true);
   Check(string.IsNullOrEmpty(PhotonLiteServer.AdvertisedHost)&&PhotonLiteServer.AdvertisedPort==0&&PhotonLiteServer.ListenPort==5055,"blank and zero reach the backend's existing automatic-selection path");
   int starts=PhotonLiteServer.Starts;
   plugin.AdvertiseAddress.Value=" tunnel.example.com ";plugin.AdvertisePort.Value=25055;
   var changes=new Dictionary<BepInEx.Configuration.ConfigEntryBase,object>{{plugin.AdvertiseAddress,plugin.AdvertiseAddress.Value},{plugin.AdvertisePort,25055}};
   provider.Validate(changes);
   Check(provider.Confirm(changes)!=null,"FRP endpoint edits use existing reconnect confirmation");
   Invoke(plugin,"Update");
   Check(PhotonLiteServer.Starts==starts+1&&PhotonLiteServer.AdvertisedHost=="tunnel.example.com"&&PhotonLiteServer.AdvertisedPort==25055&&PhotonLiteServer.ListenPort==5055,"one commit applies trimmed FRP address and remote port without changing listen port");
   plugin.Runtime.Connect("game-version");
   Check(PhotonNetwork.LastAddress=="127.0.0.1"&&PhotonNetwork.LastPort==5055,"game's initial target stays local while the server advertises the FRP endpoint");
   foreach(string invalid in new[]{"https://tunnel.example.com","tunnel.example.com:25055","host/path","::1"})
   {
    bool rejected=false;try{provider.Validate(new Dictionary<BepInEx.Configuration.ConfigEntryBase,object>{{plugin.AdvertiseAddress,invalid}});}catch(ArgumentException){rejected=true;}
    Check(rejected,"reject invalid advertised address "+invalid);
   }
   foreach(int invalid in new[]{-1,65536})
   {
    bool rejected=false;try{provider.Validate(new Dictionary<BepInEx.Configuration.ConfigEntryBase,object>{{plugin.AdvertisePort,invalid}});}catch(ArgumentException){rejected=true;}
    Check(rejected,"reject advertised port "+invalid);
   }
   SetOnlineRoom(true);
   bool locked=false;try{provider.Validate(changes);}catch(InvalidOperationException){locked=true;}
   Check(locked&&provider.ReadOnly(plugin.AdvertiseAddress)&&provider.ReadOnly(plugin.AdvertisePort),"online room locks both advertised settings");
   PhotonNetwork.offlineMode=true;provider.Validate(changes);
   Check(!provider.ReadOnly(plugin.AdvertiseAddress)&&!provider.ReadOnly(plugin.AdvertisePort),"offline fallback unlocks advertised settings after a connection failure");
   SetOnlineRoom(false);plugin.AdvertiseAddress.Value=" ";plugin.AdvertisePort.Value=0;Invoke(plugin,"Update");
   Check(string.IsNullOrEmpty(PhotonLiteServer.AdvertisedHost)&&PhotonLiteServer.AdvertisedPort==0,"clearing manual endpoint restores automatic mode");
   plugin.SelectMode(false);plugin.Runtime.RestorePeerProtocol();
   Check(!PhotonLiteServer.Running&&settings.ServerAddress==""&&settings.HostType==ServerSettings.HostingOption.BestRegion&&settings.Protocol==ConnectionProtocol.Tcp&&peer.TransportProtocol==ConnectionProtocol.Tcp&&peer.EncryptionMode==EncryptionMode.DatagramEncryption,"switching to official mode restores captured settings and transport");
   lifecycle.Stop();Check(plugin.AdvertiseAddress.Subscribers==0&&plugin.AdvertisePort.Subscribers==0,"Stop cleans up both advertised-setting subscriptions");
   using var json=JsonDocument.Parse(File.ReadAllText(Path.Combine(root,"src/TE2_Lan/TE2_Lan.modmenu.json")));
   var manifest=json.RootElement;var fields=manifest.GetProperty("settings").EnumerateArray().ToArray();
   var outward=fields.Single(x=>x.GetProperty("key").GetString()=="AdvertiseAddress");var port=fields.Single(x=>x.GetProperty("key").GetString()=="AdvertisePort");
   Check(fields.Length==7&&outward.GetProperty("default").GetString()==""&&port.GetProperty("default").GetInt32()==0&&port.GetProperty("min").GetInt32()==0&&port.GetProperty("max").GetInt32()==65535,"manifest declares local optional address and automatic-port defaults");
   var strings=manifest.GetProperty("localization").GetProperty("strings");
   Check(new[]{"AdvertiseAddress.Label","AdvertiseAddress.Description","AdvertisePort.Label","AdvertisePort.Description","Error.Advertise"}.All(k=>strings.GetProperty(k).TryGetProperty("en",out _)&&strings.GetProperty(k).TryGetProperty("zh-CN",out _)),"both menu languages explain advertised fields and validation");
   using var dll=AssemblyDefinition.ReadAssembly(Path.Combine(root,"src/TE2_Lan/bin/Release/TE2_Lan.dll"));
   var enable=dll.MainModule.Types.Single(t=>t.Name=="LanRuntime").Methods.Single(m=>m.Name=="Enable"&&m.Parameters.Count==5);
   Check(enable.Body.Instructions.Any(i=>i.Operand is MethodReference m&&m.DeclaringType.Name=="PhotonLiteServer"&&m.Name=="Start"&&m.Parameters.Count==5),"release DLL calls the existing five-parameter backend entry point");
  }
  finally{SetOnlineRoom(false);lifecycle.Stop();}
 }
 static void CheckRealListener(string root)
 {
  System.Reflection.Assembly.LoadFrom(Path.Combine(argsGame,"TheEscapists2_Data/Managed/Photon3Unity3D.dll"));
  var assembly=System.Reflection.Assembly.LoadFrom(Path.Combine(root,"src/TE2_Lan/bin/Release/TE2_Lan.dll"));
  var type=assembly.GetType("TES2.LanMod.PhotonLiteServer",true);
  var start=type.GetMethods().Single(m=>m.Name=="Start"&&m.GetParameters().Length==3);
  var stop=type.GetMethod("Stop");
  using var occupied=new System.Net.Sockets.UdpClient(0);
  int busy=((System.Net.IPEndPoint)occupied.Client.LocalEndPoint).Port;
  Check(!(bool)start.Invoke(null,new object[]{busy,null,false}),"real embedded server reports occupied UDP port");
  int available;
  using(var reservation=new System.Net.Sockets.UdpClient(0))available=((System.Net.IPEndPoint)reservation.Client.LocalEndPoint).Port;
  try
  {
   Check((bool)start.Invoke(null,new object[]{available,null,false}),"real embedded server starts from release DLL");
   stop.Invoke(null,null);
   Check((bool)start.Invoke(null,new object[]{available,null,false}),"real listener releases its port and supports immediate restart");
  }
  finally{stop.Invoke(null,null);}
 }
}
