using System;
using System.IO;
using System.Reflection;
class Probe
{
 static string root=Directory.GetCurrentDirectory();
 static string modFile;
 static Assembly Resolve(object sender,ResolveEventArgs args)
 {
  string name=new AssemblyName(args.Name).Name+".dll";
  foreach(string dir in new[]{Path.Combine(root,"BepInEx/core"),Path.Combine(root,"TheEscapists2_Data/Managed"),Path.GetDirectoryName(modFile)})
  {string file=Path.Combine(dir,name);if(File.Exists(file))return Assembly.LoadFrom(file);}
  return null;
 }
 static int Main(string[] args)
 {
  if(args.Length>0)root=Path.GetFullPath(args[0]);
  modFile=args.Length>1?Path.GetFullPath(args[1]):Path.Combine(root,"BepInEx/plugins/TE2_Qol/TE2_Qol.dll");
  AppDomain.CurrentDomain.AssemblyResolve+=Resolve;
  try{return Run();}catch(Exception e){Console.WriteLine(e);return 1;}
 }
 static int Run()
 {
  var mod=Assembly.LoadFrom(modFile);
  foreach(string name in new[]{"SendingRpcPatches","ReceivingRpcPatches"})
  {
    var target=(MethodBase)mod.GetType("TE2_Qol."+name,true).GetMethod("TargetMethod",BindingFlags.NonPublic|BindingFlags.Static).Invoke(null,null);
    if(target==null||target.DeclaringType.FullName!="NetworkingPeer")throw new Exception("Invalid native target");
    Console.WriteLine("PASS actual target resolver: "+target.DeclaringType.Assembly.GetName().Name+" / "+target);
  }
  var save=(MethodBase)mod.GetType("TE2_Qol.MenuMovementSavePatches",true).GetMethod("Target",BindingFlags.NonPublic|BindingFlags.Static).Invoke(null,null);
  if(save==null||save.DeclaringType.FullName!="T17UserDataStore"||save.Name!="SaveControllerMap")throw new Exception("Invalid native input-save target");
  Console.WriteLine("PASS actual target resolver: "+save.DeclaringType.Assembly.GetName().Name+" / "+save);
  return 0;
 }
}
