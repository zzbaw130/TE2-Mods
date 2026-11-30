using System;
using System.IO;
using System.Linq;
using System.Reflection;
using Mono.Cecil;
using TE2_ModMenu;
class Program
{
 static int count;
 static void Check(bool value,string message){if(!value)throw new Exception(message);count++;}
 static void Main(string[] args)
 {
  string root=args[0],dir=Path.GetFullPath("_mod_work/unified-migration-"+Guid.NewGuid().ToString("N"));Directory.CreateDirectory(dir);
  string old=Path.Combine(dir,"te2_KeyboardTweak.cfg"),current=Path.Combine(dir,"TE2_ModMenu.cfg");
  string original="[操作]\n随身界面允许移动 = false\n[地图]\n滚轮缩放步长 = 0.8\n";File.WriteAllText(old,original);
  Check(typeof(KeyboardApi).GetMethod("RegisterInputInheritance")!=null&&typeof(KeyboardApi).GetMethod("GetActionInput")!=null,"framework exposes generic mapping extensions");
  string legacyBindings=Path.Combine(dir,"te2_keyboardbindings.cfg"),bindings="[界面绑定]\n游戏/mods/com.trisoil.esc2tweaks/PauseGame = 0:0\n地图/test = 120:0\n";File.WriteAllText(legacyBindings,bindings);
  string migrated=InputMigration.BindingPath(dir);Check(File.ReadAllText(migrated)==bindings,"key overrides and explicit unbound values preserved");File.WriteAllText(migrated,"new bindings");InputMigration.BindingPath(dir);Check(File.ReadAllText(migrated)=="new bindings"&&File.ReadAllText(legacyBindings)==bindings,"existing binding store is not replaced");
  using(var module=AssemblyDefinition.ReadAssembly(typeof(MenuApi).Assembly.Location))
  {
   Check(module.MainModule.Types.Count(t=>t.CustomAttributes.Any(a=>a.AttributeType.Name=="BepInPlugin"))==1,"single BepInEx plugin entry");
   Check(typeof(MenuApi).Assembly==typeof(KeyboardApi).Assembly,"menu and keyboard APIs share one DLL");
   Check(module.MainModule.Types.Any(t=>t.Name=="KeyboardRuntime")&&module.MainModule.Types.Any(t=>t.Name=="ModMenuPage"),"input and settings implementations merged");
   Check(!module.MainModule.AssemblyReferences.Any(r=>r.Name=="te2_KeyboardTweak"||r.Name=="TE2_Qol"||r.Name=="TE2_ChatCheat"),"infrastructure has no business/old-keyboard dependency");
  }
  foreach(string name in new[]{"TE2_ModMenu","TE2_Qol","TE2_ChatCheat"})
  {
   string dll=Path.Combine(root,name,"bin/Release/"+name+".dll");var assembly=Assembly.LoadFrom(dll);
   var manifest=Manifest.Parse(File.ReadAllText(Path.Combine(root,name,name+".modmenu.json")),name=="TE2_Qol"?"com.trisoil.esc2tweaks":name,assembly);
   Check(name=="TE2_ModMenu"?manifest.Settings.Count==0:manifest.Settings.Count>0,"business settings live in their own manifest: "+name);
   if(name=="TE2_Qol")Check(manifest.Actions.Count==1&&manifest.Actions[0].Id.EndsWith("/PauseGame")&&manifest.Actions[0].Default.Key==UnityEngine.KeyCode.F9,"QoL pause and settings use one manifest");
   if(name!="TE2_ModMenu")using(var module=AssemblyDefinition.ReadAssembly(dll))
    Check(module.MainModule.Types.Single(t=>t.Name=="Plugin").CustomAttributes.Any(a=>a.AttributeType.Name=="BepInDependency"&&(string)a.ConstructorArguments[0].Value=="TE2_ModMenu"),"business plugin depends only on unified infrastructure: "+name);
  }
  Console.WriteLine("PASS "+count+" focused merge/migration checks");
 }
}
