using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using BepInEx.Configuration;
using TE2_ModMenu;

partial class Program
{
 static void CheckNativeInputs()
 {
  string bootstrap=Path.Combine(output,"native-bootstrap");Directory.CreateDirectory(bootstrap);
  foreach(var property in new[]{"ConfigPath","BepInExConfigPath"})typeof(BepInEx.Paths).GetProperty(property,BindingFlags.Public|BindingFlags.Static).GetSetMethod(true).Invoke(null,new object[]{property=="ConfigPath"?bootstrap:Path.Combine(bootstrap,"BepInEx.cfg")});
  NativeInputRules.Reset();
  string Root(string value)=>"{\"schemaVersion\":1,\"pluginId\":\"native.fixture\",\"nativeInputs\":"+value+"}";
  string Input(string id,string active)=>"[{\"id\":\""+id+"\",\"activeIn\":"+active+"}]";
  Manifest Load(string value)=>Manifest.Parse(Root(value),"native.fixture",Assembly.GetExecutingAssembly());
  string sdk=File.ReadAllText(Path.Combine(TestPaths.RepoRoot,"src/TE2_ModMenu/SDK/README-ModMenu.txt"));
  foreach(string id in InputApi.GetNativeInputIds()){
   var manifest=Load(Input(id,"[\"game.hud\"]"));
   Check(manifest.NativeInputs.Count==1&&manifest.NativeInputs[0].Id==id&&manifest.NativeInputs[0].ActiveIn==InputArea.InventoryHud&&manifest.Actions.Count==0&&manifest.Settings.Count==0&&sdk.Contains(id),"a native-only declaration parses without a custom action or setting: "+id);
  }
  var empty=Load(Input("ui.navigate.leftStick","[]"));Check(empty.NativeInputs[0].ActiveIn==InputArea.None,"an explicit empty native scope disables the route");
  var aliases=Load(Input("ui.navigate.leftStick","[\"game.inventoryHud\",\"self.inventory\"]"));Check(aliases.NativeInputs[0].ActiveIn==(InputArea.InventoryHud|InputArea.SelfPanels),"native inputs share the existing area aliases");
  foreach(string invalid in new[]{"null","{}","[1]","[{}]",Input("unknown","[]"),Input("ui.navigate.leftStick","null"),Input("ui.navigate.leftStick","\"game.hud\""),Input("ui.navigate.leftStick","[1]"),Input("ui.navigate.leftStick","[\"bindingCapture\"]"),Input("ui.navigate.leftStick","[\"Self\"]"),"[{\"id\":3,\"activeIn\":[]}]","[{\"id\":\"ui.confirm\",\"activeIn\":[],\"handler\":\"Anything\"}]","[{\"id\":\"ui.confirm\",\"activeIn\":[],\"page\":\"game\"}]","[{\"id\":\"ui.confirm\",\"activeIn\":[],\"default\":\"R\"}]","[{\"id\":\"ui.confirm\",\"activeIn\":[]},{\"id\":\"ui.confirm\",\"activeIn\":[]}]"})
   Fails(()=>Load(invalid),"invalid native declaration is rejected before binding: "+invalid);
  var exampleAssembly=Assembly.LoadFrom(Path.Combine(TestPaths.RepoRoot,"src/TE2_ModMenu/SDK/ExampleMod/bin/Release/ExampleMod.dll"));
  var example=Manifest.Parse(File.ReadAllText(Path.Combine(TestPaths.RepoRoot,"src/TE2_ModMenu/SDK/ExampleMod/ExampleMod.modmenu.json")),"ExampleMod",exampleAssembly);
  Check(example.NativeInputs.Count==1&&example.Actions.Count==3,"SDK example keeps native ranges separate from its existing three custom actions");
  var qolAssembly=Assembly.LoadFrom(Path.Combine(TestPaths.RepoRoot,"src/TE2_Qol/bin/Release/TE2_Qol.dll"));
  var qol=Manifest.Parse(File.ReadAllText(Path.Combine(TestPaths.RepoRoot,"src/TE2_Qol/TE2_Qol.modmenu.json")),"com.trisoil.esc2tweaks",qolAssembly);
  Check(qol.NativeInputs.Count==1&&qol.NativeInputs[0].Id=="ui.navigate.leftStick"&&(qol.NativeInputs[0].ActiveIn&InputArea.InventoryHud)==0&&(qol.NativeInputs[0].ActiveIn&InputArea.SelfCrafting)!=0,"QoL declares only its changed left-stick navigation range");
  string path=Path.Combine(output,"native-input-personal.cfg");File.WriteAllText(path,"[Personal]\nStrength = 80\nUnknownPad = preserve\n");var file=new ConfigFile(path,false){SaveOnConfigSet=false};
  var parsed=Load(Input("ui.navigate.leftStick","[\"map\"]"));var owner=new Registration{Id="native.fixture",Name="Native fixture",File=file};parsed.Bind(owner);owner.NativeInputs.AddRange(parsed.NativeInputs);
  Check(file.Bind("Personal","Strength",0).Value==80&&File.ReadAllText(path).Contains("UnknownPad = preserve"),"binding native metadata retains explicit personal and unknown configuration values");
  var registrations=(Dictionary<string,Registration>)typeof(Catalog).GetField("Registrations",BindingFlags.NonPublic|BindingFlags.Static).GetValue(null);
  registrations.Add(owner.Id,owner);
  try{
   NativeInputRules.Set(owner.Id,owner.NativeInputs);var runtime=new NativeLifecycleFixture();LifecycleControl.Attach(owner,runtime,null);
   Check(InputApi.GetNativeInputAreas("ui.navigate.leftStick")==InputArea.Map&&runtime.Starts==1,"native declarations follow an actually running ModMenu lifecycle owner");
   Check(LifecycleControl.Change(owner,false).Success&&InputApi.GetNativeInputAreas("ui.navigate.leftStick")==NativeInputRules.Ordinary,"real lifecycle stop restores the framework base scope without input callbacks");
   Check(LifecycleControl.Change(owner,true).Success&&InputApi.GetNativeInputAreas("ui.navigate.leftStick")==InputArea.Map&&runtime.Starts==2,"real lifecycle restart reapplies the same metadata");
   Check(!File.ReadAllText(path).Contains("ui.navigate.leftStick")&&!File.ReadAllText(path).Contains("手柄绑定")&&!File.ReadAllText(path).Contains("界面绑定"),"native policies do not create duplicate keyboard/controller binding entries");
  }finally{registrations.Remove(owner.Id);NativeInputRules.Reset();Catalog.Touch();}
  using(var assembly=Mono.Cecil.AssemblyDefinition.ReadAssembly(typeof(MenuApi).Assembly.Location)){
   var load=assembly.MainModule.Types.Single(t=>t.Name=="Catalog").Methods.Single(m=>m.Name=="Load");
   Check(load.Body.Instructions.Any(i=>i.Operand is Mono.Cecil.MethodReference m&&m.DeclaringType.Name=="NativeInputRules"&&m.Name=="Set"),"actual manifest loading installs the declared native inputs automatically");
   var change=assembly.MainModule.Types.Single(t=>t.Name=="LifecycleControl").Methods.Single(m=>m.Name=="Change");
   Check(change.Body.Instructions.Any(i=>i.Operand is Mono.Cecil.MethodReference m&&m.DeclaringType.Name=="InputApi"&&m.Name=="RefreshBindings")&&!change.Body.Instructions.Any(i=>i.Operand is Mono.Cecil.MethodReference m&&m.DeclaringType.Name=="InputApi"&&m.Name=="Reset"),"actual lifecycle changes preserve old gesture consumption while refreshing bindings");
   var api=assembly.MainModule.Types.Single(t=>t.Name=="InputApi");
   Check(api.Methods.Where(m=>m.Name=="ReadRightStick").All(m=>m.Body.Instructions.Any(i=>i.Operand is Mono.Cecil.MethodReference r&&r.DeclaringType.Name=="InputRouting"&&r.Name=="RightStick")),"both public right-stick overloads use the unified router");
   Check(!assembly.MainModule.Types.Single(t=>t.Name=="InputRouting").Methods.Any(m=>m.Name=="HudDirection"||m.Name=="ReservedForMovement"||m.Name=="HudNavigation"),"HUD-specific area eligibility branches have been removed");
  }
 }
}
class NativeLifecycleFixture:IModLifecycle
{
 public int Starts;public void Start(){Starts++;}public StopResult Stop(){return StopResult.Ok();}
}
