using Mono.Cecil;
using Mono.Cecil.Cil;
using System.Text.Json;
using TE2_Lan.Diagnostics;

static class MergedDiagnosticsChecks
{
 internal static void Run(string root,Action<bool,string> check)
 {
  var history=new FailureHistory();history.BeginAttempt();
  history.Capture(new Failure{Source=FailureSource.Operation,Code=32757,Detail="Max CCU",At=10});
  check(!history.Capture(new Failure{Source=FailureSource.Transport,Code=1040,At=10})&&history.Last.Code==32757,"specific server rejection survives subsequent generic transport failure");
  history.Reset();history.Capture(new Failure{Source=FailureSource.Operation,Code=32760,Operation=225,AutoMatchMiss=true,At=10});
  check(!history.ShouldShow(12)&&JoinFailurePolicy.TerminalCode(0,false,false)==FailureText.JoinValidation&&JoinFailurePolicy.IsFailureMessage("Text.Menu.WrongPasswordBody"),"normal empty matchmaking stays quiet; terminal join/password errors remain diagnostic");
  using var json=JsonDocument.Parse(File.ReadAllText(Path.Combine(root,"src/TE2_Lan/TE2_Lan.modmenu.json")));
  var strings=json.RootElement.GetProperty("localization").GetProperty("strings");
  bool localized=true;
  foreach(var language in new[]{"en","zh-CN"})
  {
   string Text(string key)=>strings.GetProperty("Diagnostics."+key).GetProperty(language).GetString();
   foreach(var code in new[]{32757,1040,FailureText.WrongPassword,12345})
   {
    var text=FailureText.Format(new Failure{Source=FailureSource.Operation,Code=code,Detail="RAW SERVER REPLY",Region="lan",Phase="MasterServer"},"NATIVE MESSAGE",Text);
    localized&=text.Contains("NATIVE MESSAGE")&&!text.Contains("Reason.")&&!text.Contains("Hint.");
   }
  }
  check(localized,"merged manifest formats official/LAN diagnostic reasons in Chinese and English");
  using var mod=ModuleDefinition.ReadModule(Path.Combine(root,"src/TE2_Lan/bin/Release/TE2_Lan.dll"));
  using var game=ModuleDefinition.ReadModule(@"D:\SteamLibrary\steamapps\common\The Escapists 2\TheEscapists2_Data\Managed\Assembly-CSharp.dll");
  int fixedHooks=0;
  foreach(var type in mod.Types.Where(t=>t.Namespace=="TE2_Lan.Diagnostics"))
  {
   var attrs=type.CustomAttributes.Concat(type.Methods.SelectMany(m=>m.CustomAttributes));
   foreach(var attr in attrs.Where(a=>a.AttributeType.Name=="HarmonyPatch"&&a.ConstructorArguments.Count>=2))
   {
    var name=((TypeReference)attr.ConstructorArguments[0].Value).FullName;var methodName=(string)attr.ConstructorArguments[1].Value;
    var methods=game.Types.Single(t=>t.FullName==name).Methods.Where(m=>m.Name==methodName);
    if(attr.ConstructorArguments.Count>2)
    {
     var ps=((CustomAttributeArgument[])attr.ConstructorArguments[2].Value).Select(a=>((TypeReference)a.Value).FullName);
     methods=methods.Where(m=>m.Parameters.Select(p=>p.ParameterType.FullName).SequenceEqual(ps));
    }
    if(methods.Count()!=1)throw new Exception("Bad diagnostic target "+name+"."+methodName);
    fixedHooks++;
   }
  }
  var peer=game.Types.Single(t=>t.Name=="NetworkingPeer");
  check(fixedHooks==15&&peer.Methods.Any(m=>m.Name=="OnOperationResponse")&&peer.Methods.Any(m=>m.Name=="OnStatusChanged")&&!mod.AssemblyReferences.Any(a=>a.Name=="TE2_Network"),"all merged diagnostic targets exist in real game; DLL has no Network dependency");
  var attempt=mod.Types.Single(t=>t.FullName=="TE2_Lan.Diagnostics.LifecyclePatches").Methods.Single(m=>m.Name=="Attempt");
  check(attempt.CustomAttributes.Any(a=>a.AttributeType.Name=="HarmonyPriority"&&(int)a.ConstructorArguments[0].Value==800),"attempt capture runs before the LAN connection prefix skips the native region method");
  var timeout=mod.Types.Single(t=>t.FullName=="TE2_Lan.Diagnostics.TimeoutPatch").Methods.Single(m=>m.Name=="DisconnectAfterDeadline");
  check(timeout.Body.Instructions.Count(i=>i.Operand is MethodReference r&&r.DeclaringType.Name=="PhotonNetwork"&&r.Name=="Disconnect")==1,"merged diagnostic timeout preserves the native disconnect action");
 }
}
