using System;
using System.IO;
using System.Reflection;
using System.Collections;
using System.Collections.Generic;
using HarmonyLib;
class RoutingNativeCheck
{
 static string repo,game;
 static Assembly Resolve(object sender,ResolveEventArgs e)
 {
  string name=new AssemblyName(e.Name).Name+".dll";
  foreach(string dir in new[]{Path.Combine(game,"TheEscapists2_Data","Managed"),Path.Combine(game,"BepInEx","core"),Path.Combine(repo,"src","TE2_ModMenu","bin","Release")})
  {string path=Path.Combine(dir,name);if(File.Exists(path))return Assembly.LoadFrom(path);}
  return null;
 }
 static int Main(string[] args)
 {
  repo=args[0];game=args[1];AppDomain.CurrentDomain.AssemblyResolve+=Resolve;
  try {
   var asm=Assembly.LoadFrom(Path.Combine(repo,"src","TE2_ModMenu","bin","Release","TE2_ModMenu.dll"));
   var harmony=new Harmony("TE2_ModMenu.offline-routing-check");int total=0;
   foreach(string name in new[]{"RoutedButtonPatches","RoutedAxisPatches","RoutedUiPatches"}){
    var type=asm.GetType("TE2_ModMenu."+name,true);
    var processor=harmony.CreateClassProcessor(type,true);
    var patches=(ICollection)processor.GetType().GetField("patchMethods",BindingFlags.NonPublic|BindingFlags.Instance).GetValue(processor);
    if(patches.Count!=1)throw new Exception(name+": expected one patch declaration");
    var targets=type.GetMethod("TargetMethods",BindingFlags.NonPublic|BindingFlags.Static);
    if(targets!=null){int count=0;foreach(var method in (IEnumerable<MethodBase>)targets.Invoke(null,null)){
      if(method==null||method.GetParameters().Length!=1)throw new Exception("Invalid native input signature");
      Console.WriteLine(method.DeclaringType.FullName+"."+method.Name+"("+method.GetParameters()[0].ParameterType.Name+")");count++;
     }
     if(count!=(name=="RoutedButtonPatches"?12:4))throw new Exception("Missing integer or string overload");total+=count;
    }else{
     var native=Assembly.LoadFrom(Path.Combine(game,"TheEscapists2_Data","Managed","Assembly-CSharp.dll"));
     var craft=native.GetType("CraftingMenu",true);if(AccessTools.Method(craft,"Update")==null)throw new Exception("Missing crafting update");
     foreach(string field in new[]{"m_CurrentClickedRecipeID","m_HoldToCraftTime","m_TooltipToShow"})if(AccessTools.Field(craft,field)==null)throw new Exception("Missing native crafting field "+field);total++;
    }
   }
   var gate=asm.GetType("TE2_ModMenu.BindingSavePatches",true);
   var gateProcessor=harmony.CreateClassProcessor(gate,true);
   var gatePatches=(ICollection)gateProcessor.GetType().GetField("patchMethods",BindingFlags.NonPublic|BindingFlags.Instance).GetValue(gateProcessor);
   if(gatePatches.Count!=1)throw new Exception("Native save gate is not registered");
   var writer=(MethodInfo)gate.GetMethod("Target",BindingFlags.NonPublic|BindingFlags.Static).Invoke(null,null);
   if(writer.Name!="SaveControllerMap"||writer.GetParameters().Length!=2||writer.GetParameters()[0].Name!="player")throw new Exception("Unexpected native save gate signature");
   Console.WriteLine("PASS native controller-map write gate discovery.");
   Console.WriteLine("PASS "+total+" actual native routing targets and crafting fields. No Unity detours or gameplay executed.");return 0;
  }catch(Exception e){Console.Error.WriteLine(e);return 1;}
 }
}
