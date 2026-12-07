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
   if(args.Length>2&&args[2]=="ui-performance")return VerifyUiFields(asm);
   bool sleep=args.Length>2&&args[2]=="sleep";
   bool rates=args.Length>2&&args[2]=="player-rates";
   bool marks=args.Length>2&&args[2]=="desk-marks";
   bool bags=args.Length>2&&args[2]=="swag-bags";
   var type=asm.GetType(bags?"TE2_Qol.SwagBagPatches":marks?"TE2_Qol.DeskSearchMarkPatches":sleep?"TE2_Qol.SleepAccelerationPatches":
    rates?"TE2_Qol.PlayerStatRatePatches":"TE2_Qol.FriendlyFirePatches",true);
   var harmony=new Harmony("TE2_Qol.offline-friendly-fire-check");
   var processor=harmony.CreateClassProcessor(type,true);
   var patches=(System.Collections.ICollection)processor.GetType().GetField("patchMethods",BindingFlags.NonPublic|BindingFlags.Instance).GetValue(processor);
   int expected=bags||rates?3:sleep?17:7;
   if(patches.Count!=expected)throw new Exception("Unexpected discovered patch count: "+patches.Count);
   var native=Assembly.LoadFrom(Path.Combine(game,"TheEscapists2_Data","Managed","Assembly-CSharp.dll"));
   string[][] pairs=marks||bags?new string[0][]:rates?new[]{new[]{"StudyInteraction","UpdateInteraction","Reading","0","1"},new[]{"GymInteraction","UpdateInteraction","Gym","0","2"},new[]{"CharacterStats","ControlledUpdate","Heat","2","1"}}
    :sleep?new[]{new[]{"Character","RoutineChanged","RoutinePenalty","4"},new[]{"Player","OwnerUpdate","JobOfficer","1"},new[]{"RoutineManager","GetFastForwardFactor","FactorFlag","0"},new[]{"RoutineManager","IsTimeSpedUp","SpeedFlag","0"}}
    :new[]{new[]{"Player","OwnerFixedUpdate","TargetCandidates","4"},new[]{"Character","AttackAnimationDoDamageEvent","HitCandidates","1"}};
   foreach(var pair in pairs)
   {
    var method=native.GetType(pair[0],true).GetMethod(pair[1],BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Instance);
    var instructions=PatchProcessor.GetOriginalInstructions(method);
    var output=(System.Collections.Generic.IEnumerable<CodeInstruction>)type.GetMethod(pair[2],BindingFlags.NonPublic|BindingFlags.Static).Invoke(null,new object[]{instructions});
    int count=0,wrappers=0;foreach(var instruction in output)
    {
     count++;
     var replacement=instruction.operand as MethodInfo;
     if(rates&&replacement!=null&&replacement.DeclaringType==type)wrappers++;
    }
    if(count!=instructions.Count+int.Parse(pair[3]))throw new Exception("Native transpiler instruction count mismatch");
    if(rates&&wrappers!=int.Parse(pair[4]))throw new Exception("Native stat rate call count mismatch");
    Console.WriteLine(pair[0]+"."+pair[1]+": "+instructions.Count+" -> "+count+" instructions");
   }
   Console.WriteLine("PASS actual game/Harmony discovery: "+expected+" patches"+(marks||bags?".":", "+pairs.Length+" production transpilers accepted native IL.")+" No Unity detours or gameplay executed.");return 0;
  }
  catch(Exception e){Console.Error.WriteLine(e);return 1;}
 }
 static int VerifyUiFields(Assembly asm)
 {
  var harmony=new Harmony("TE2_Qol.offline-ui-check");
  var hud=asm.GetType("TE2_Qol.HudVisibilityPatches",true);
  var map=asm.GetType("TE2_Qol.MapNameControls",true);
  var navigation=asm.GetType("TE2_Qol.StorageNavigation",true);
  // Force the production delegates to bind against the actual private Unity game fields.
  System.Runtime.CompilerServices.RuntimeHelpers.RunClassConstructor(hud.TypeHandle);
  System.Runtime.CompilerServices.RuntimeHelpers.RunClassConstructor(map.TypeHandle);
  System.Runtime.CompilerServices.RuntimeHelpers.RunClassConstructor(navigation.TypeHandle);
  foreach(var entry in new[]{new { Type=hud, Count=4 },new { Type=asm.GetType("TE2_Qol.UiPatches",true), Count=12 },
    new { Type=asm.GetType("TE2_Qol.PagingPatches",true), Count=8 },new { Type=asm.GetType("TE2_Qol.NpcInspectionPatches",true), Count=16 },
    new { Type=asm.GetType("TE2_Qol.InventorySlotNavigation",true), Count=5 },
    new { Type=asm.GetType("TE2_Qol.ItemTooltipPatches",true), Count=20 },
    new { Type=asm.GetType("TE2_Qol.TrackingTopologyPatches",true), Count=6 },
    new { Type=asm.GetType("TE2_Qol.HudControllerPatches",true), Count=4 },
    new { Type=asm.GetType("TE2_Qol.StorageSubmitPatches",true), Count=1 }})
  {
   var processor=harmony.CreateClassProcessor(entry.Type,true);
   var patches=(System.Collections.ICollection)processor.GetType().GetField("patchMethods",BindingFlags.NonPublic|BindingFlags.Instance).GetValue(processor);
   if(patches.Count!=entry.Count)throw new Exception("Unexpected "+entry.Type.Name+" patch count: "+patches.Count);
  }
  var native=Assembly.LoadFrom(Path.Combine(game,"TheEscapists2_Data","Managed","Assembly-CSharp.dll"));
  foreach(var entry in new[]{new[]{"ItemContainerManager","AddItemContainer","itemContainer"},
    new[]{"ItemContainerManager","RemoveItemContainer","itemContainer"},new[]{"InteractiveObjectManager","AddInteracteractiveObject","interactiveObject"}})
  {
   var method=native.GetType(entry[0],true).GetMethod(entry[1]);
   if(method==null||method.GetParameters()[0].Name!=entry[2])
    throw new Exception("Unexpected tooltip hook signature for "+entry[0]+"."+entry[1]);
  }
  Console.WriteLine("PASS actual game/Harmony HUD, map, navigation and tooltip UI patch discovery. No Unity detours or gameplay executed.");
  return 0;
 }
}
