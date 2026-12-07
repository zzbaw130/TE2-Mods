using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;
using TE2_Lan;
using TE2_ModMenu;

static class SteamSessionChecks
{
 internal static void Run(string root,Action<bool,string> check)
 {
  var plugin=new Plugin();Invoke(plugin,"Awake");var lifecycle=(IModLifecycle)plugin;
  var steam=new SteamPlatform();var other=new Platform();
  int callbacks=0;bool? allowed=null;var code=Platform.OnlineAccessErrorCode.OnlineAccessOK;bool show=false;
  Platform.OnlineAreaEntryResponderCallback access=(value,display)=>{callbacks++;code=value;show=display;};
  Platform.OnlineAreaEntryCheckCallback entry=(value,result,handled)=>{callbacks++;allowed=value;code=result;};
  void CheckOfficial(string phase)
  {
   bool ready=false;int before=steam.AccessCalls;
   SteamSessionPatches.GetSessionAccessCode(steam,access,true);
   check(steam.AccessCalls==before+1&&code==Platform.OnlineAccessErrorCode.NotConnectedToNet&&show,
    phase+": native Steam access failure is preserved");
   check(SteamSessionPatches.AreaEntry(false,entry)&&SteamSessionPatches.ReadyForPhoton(ref ready)&&!ready
    &&SteamSessionPatches.NetworkStatus(steam)&&SteamSessionPatches.SteamDisconnected()&&SteamSessionPatches.SteamConnectFailed(),
    phase+": native entry, ticket readiness and Steam disconnect handling remain enabled");
  }
  CheckOfficial("before Start");lifecycle.Start();CheckOfficial("official region");
  // A saved preference or a UI draft alone must not enable the bypass.
  plugin.LanMode.Value=true;
  check(!SteamSessionPatches.CustomSession&&!SteamSessionPatches.SessionOnlineCheck(steam),"saved mode without an active runtime does not bypass Steam");
  plugin.SelectMode(true);
  try
  {
   int before=steam.AccessCalls;callbacks=0;
   SteamSessionPatches.GetSessionAccessCode(steam,access,false);
   check(callbacks==1&&code==Platform.OnlineAccessErrorCode.OnlineAccessOK&&!show&&steam.AccessCalls==before,
    "custom multiplayer entry completes exactly once without calling Steam access services");
   callbacks=0;
   check(!SteamSessionPatches.AreaEntry(false,entry)&&callbacks==1&&allowed==true&&code==Platform.OnlineAccessErrorCode.OnlineAccessOK,
    "custom room and additional local-player access checks succeed synchronously");
   check(!SteamSessionPatches.AreaEntry(false,null),"custom access check retains native null-callback behavior");
   callbacks=0;
   check(SteamSessionPatches.AreaEntry(true,entry)&&callbacks==0,"leaderboard access continues through native Steam checks");
   bool ready=false;
   check(!SteamSessionPatches.ReadyForPhoton(ref ready)&&ready,"custom connection no longer waits for a Steam application ticket");
   int onlineBefore=steam.OnlineCalls;
   check(SteamSessionPatches.SessionOnlineCheck(steam)&&steam.OnlineCalls==onlineBefore,
    "changing room visibility in custom mode does not require Steam online status");
   check(!steam.OnlineCheck(),"Steam's global online state stays offline for friends and other services");
   check(!SteamSessionPatches.NetworkStatus(steam)&&!SteamSessionPatches.SteamDisconnected()&&!SteamSessionPatches.SteamConnectFailed(),
    "Steam login failures do not disconnect a custom Photon session");
   SteamSessionPatches.GetSessionAccessCode(other,access,true);
   check(other.AccessCalls==1&&code==Platform.OnlineAccessErrorCode.NotConnectedToNet&&!SteamSessionPatches.SessionOnlineCheck(other)
    &&SteamSessionPatches.NetworkStatus(other),"non-Steam platform access and disconnection behavior stays native");
   // The bypass must never turn a failed network request into success.
   PhotonNetwork.SubmitResult=false;int calls=PhotonNetwork.Calls;
   check(!plugin.Runtime.Connect("native-version")&&PhotonNetwork.Calls==calls+1,"custom server connection submission failure remains a failure");
   PhotonNetwork.SubmitResult=true;
   plugin.SelectMode(false);CheckOfficial("after switching back to official");
   plugin.SelectMode(true);lifecycle.Stop();CheckOfficial("after Stop");
   lifecycle.Start();Invoke(plugin,"Update");
   check(SteamSessionPatches.CustomSession,"restarting the plugin restores the saved custom mode");
  }
  finally{PhotonNetwork.SubmitResult=true;lifecycle.Stop();}
  CheckOfficial("after cleanup");
  using var dll=Mono.Cecil.AssemblyDefinition.ReadAssembly(Path.Combine(root,"src/TE2_Lan/bin/Release/TE2_Lan.dll"));
  var start=dll.MainModule.Types.Single(t=>t.Name=="Plugin").Methods.Single(m=>m.Name=="TE2_ModMenu.IModLifecycle.Start");
  check(start.Body.Instructions.Any(i=>i.Operand is Mono.Cecil.TypeReference t&&t.Name=="SteamSessionPatches"),
   "release lifecycle registers custom Steam session hooks alongside existing LAN hooks");
 }
 static void Invoke(Plugin plugin,string method)=>typeof(Plugin).GetMethod(method,BindingFlags.Instance|BindingFlags.NonPublic).Invoke(plugin,null);
}
