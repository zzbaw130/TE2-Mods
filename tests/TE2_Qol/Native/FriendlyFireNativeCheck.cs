using System;
using System.IO;
using System.Reflection;
using HarmonyLib;
class FriendlyFireNativeCheck
{
 static string repo,game;
 static Assembly Resolve(object sender,ResolveEventArgs e)
 {
  string name=new AssemblyName(e.Name).Name+".dll";
  foreach(string dir in new[]{Path.Combine(game,"TheEscapists2_Data","Managed"),Path.Combine(game,"BepInEx","core"),Path.Combine(repo,"src","TE2_ModMenu","bin","Release"),Path.Combine(repo,"src","TE2_Qol","bin","Release")})
  {string path=Path.Combine(dir,name);if(File.Exists(path))return Assembly.LoadFrom(path);}
  return null;
 }
 static int Main(string[] args)
 {
  repo=args[0];game=args[1];AppDomain.CurrentDomain.AssemblyResolve+=Resolve;
  try
  {
   var asm=Assembly.LoadFrom(Path.Combine(repo,"src","TE2_Qol","bin","Release","TE2_Qol.dll"));
   var type=asm.GetType("TE2_Qol.FriendlyFirePatches",true);
   var harmony=new Harmony("TE2_Qol.offline-friendly-fire-check");
   var processor=harmony.CreateClassProcessor(type,true);
   var patches=(System.Collections.ICollection)processor.GetType().GetField("patchMethods",BindingFlags.NonPublic|BindingFlags.Instance).GetValue(processor);
   if(patches.Count!=7)throw new Exception("Expected 7 discovered patches, got "+patches.Count);
   var native=Assembly.LoadFrom(Path.Combine(game,"TheEscapists2_Data","Managed","Assembly-CSharp.dll"));
   foreach(var pair in new[]{new[]{"Player","OwnerFixedUpdate","TargetCandidates","4"},new[]{"Character","AttackAnimationDoDamageEvent","HitCandidates","1"}})
   {
    var method=native.GetType(pair[0],true).GetMethod(pair[1],BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Instance);
    var instructions=PatchProcessor.GetOriginalInstructions(method);
    var output=(System.Collections.Generic.IEnumerable<CodeInstruction>)type.GetMethod(pair[2],BindingFlags.NonPublic|BindingFlags.Static).Invoke(null,new object[]{instructions});
    int count=0;foreach(var instruction in output)count++;
    if(count!=instructions.Count+int.Parse(pair[3]))throw new Exception("Native transpiler instruction count mismatch");
    Console.WriteLine(pair[0]+"."+pair[1]+": "+instructions.Count+" -> "+count+" instructions");
   }
   Console.WriteLine("PASS actual game/Harmony discovery: 7 patches, both production transpilers accepted native IL. No Unity detours or gameplay executed.");return 0;
  }
  catch(Exception e){Console.Error.WriteLine(e);return 1;}
 }
}
