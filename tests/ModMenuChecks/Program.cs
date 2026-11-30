using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using BepInEx.Configuration;
using BepInEx.Logging;
using Mono.Cecil;
using TE2_ModMenu;
using UnityEngine;
enum FixtureOption{One,Two}
class ConfigurationManagerAttributes{public bool? Browsable,ReadOnly;public string DispName;public int? Order;}
class Provider:SettingsProvider
{
 public bool Guest,Reject,FailApply;public object Effective;public int AppliedCount;
 public override object EffectiveValue(ConfigEntryBase e){return Effective??e.BoxedValue;}
 public override bool ReadOnly(ConfigEntryBase e){return false;}
 public override void Validate(IDictionary<ConfigEntryBase,object> changes){if(Reject)throw new InvalidOperationException("rejected");}
 public override Confirmation Confirm(IDictionary<ConfigEntryBase,object> c){return new Confirmation("confirm","review");}
 public override void Applied(IDictionary<ConfigEntryBase,object> c){AppliedCount++;if(FailApply)throw new InvalidOperationException("apply failed");}
}
class Program
{
 static int count;static string output;
 static void Check(bool ok,string message){if(!ok)throw new Exception(message);count++;}
 static void Fails(Action action,string message){try{action();}catch{count++;return;}throw new Exception("Expected failure: "+message);}
 static string Schema(string settings,string config="fixture.cfg"){return "{\"schemaVersion\":1,\"pluginId\":\"fixture\",\"name\":\"Fixture\",\"configFile\":\""+config+"\",\"settings\":["+settings+"]}";}
 static Manifest Parse(string s){return Manifest.Parse(s,"fixture",Assembly.GetExecutingAssembly());}
 static Registration Create(string name="fixture")
 {var file=new ConfigFile(Path.Combine(output,name+".cfg"),false);file.SaveOnConfigSet=false;return new Registration{Id=name,Name=name,File=file};}
 static ConfigEntryBase Entry(Registration r,string key){return r.File["Settings",key];}
 static void Main(string[] args)
 {
  output=Path.GetFullPath("_mod_work/ModMenuChecks/run-"+Guid.NewGuid().ToString("N"));Directory.CreateDirectory(output);
  TE2_ModMenu.Plugin.Log=new ManualLogSource("ModMenuChecks");
  string source=Schema("{\"section\":\"Settings\",\"key\":\"Slots\",\"type\":\"int\",\"default\":12,\"recommended\":18,\"original\":6,\"min\":6,\"max\":24,\"step\":6,\"scope\":\"host\"},"+
    "{\"section\":\"Settings\",\"key\":\"Mode\",\"type\":\"FixtureOption\",\"default\":\"One\",\"recommended\":\"Two\"},"+
    "{\"section\":\"Settings\",\"key\":\"Key\",\"type\":\"shortcut\",\"default\":\"F9\",\"recommended\":\"P + LeftControl\"},"+
    "{\"section\":\"Settings\",\"key\":\"Enabled\",\"type\":\"bool\",\"default\":true,\"original\":false}");
  var m=Parse(source);Check(m.Settings.Count==4,"all declared types parsed");var r=Create();m.Bind(r);var slots=Entry(r,"Slots");
  Check((int)slots.BoxedValue==12&&slots.SettingType==typeof(int),"typed default and BepInEx entry created");
  slots.BoxedValue=24;r.File.Save();var fresh=Create();m.Bind(fresh);Check((int)Entry(fresh,"Slots").BoxedValue==24,"existing user cfg preserved across manifest binding");
  var s=new ModSetting(r,slots,()=>false);s.Recommended();Check((int)s.Pending==18&&(int)slots.BoxedValue==24&&s.IsDirty,"recommendation only stages changes");
  s.Defaults();Check((int)s.Pending==6,"original preset differs from initial default");s.SetNumber(11);Check((int)s.Pending==12,"step quantizes capacity");s.SetNumber(100);Check((int)s.Pending==24,"range clamps slider");
  var provider=new Provider{Guest=true,Effective=18};r.Provider=provider;var locked=new ModSetting(r,slots,()=>provider.Guest);
  Check(locked.Locked&&(int)locked.Pending==18,"guest sees authoritative value");locked.Defaults();locked.Recommended();locked.Move(-1);Check(!locked.IsDirty&&(int)locked.Pending==18,"host scope locks presets and editing");
  var local=new ModSetting(r,Entry(r,"Enabled"),()=>true);provider.Effective=null;local.Reload();local.Move(1);Check(!local.Locked&&local.IsDirty,"local scope editable as guest");
  provider.Guest=false;provider.Effective=null;var moving=new ModSetting(r,slots,()=>provider.Guest);moving.SetNumber(12);var tx=new MenuTransaction(new[]{moving});Check(tx.Confirmation().Title=="confirm","provider confirmation used");
  provider.Guest=true;Fails(()=>tx.Commit(),"authority changed while confirming");Check((int)slots.BoxedValue==24,"authority rejection makes no changes");provider.Guest=false;tx.Commit();Check((int)slots.BoxedValue==12&&provider.AppliedCount==1,"host commits exactly once");
  var key=new ModSetting(r,Entry(r,"Key"),()=>false);key.Recommended();var shortcut=(KeyboardShortcut)key.ValueToApply();Check(shortcut.MainKey==KeyCode.P,"text/shortcut recommendation updates text editor");key.Text="None";Check(((KeyboardShortcut)key.ValueToApply()).MainKey==KeyCode.None,"shortcut supports unbinding");
  var mode=new ModSetting(r,Entry(r,"Mode"),()=>false);mode.Recommended();Check((FixtureOption)mode.ValueToApply()==FixtureOption.Two,"enum recommendation has enum type");
  var other=Create("other");var otherEntry=other.File.Bind("Settings","Toggle",false);var otherProvider=new Provider{Reject=true};other.Provider=otherProvider;
  var a=new ModSetting(r,slots,()=>false);a.SetNumber(18);var b=new ModSetting(other,otherEntry,()=>false);b.Move(1);
  Fails(()=>new MenuTransaction(new[]{a,b}),"all providers validated before any assignment");Check((int)slots.BoxedValue==12&&!(bool)otherEntry.Value,"validation failure leaves all files untouched");
  otherProvider.Reject=false;otherProvider.FailApply=true;Fails(()=>new MenuTransaction(new[]{a,b}).Commit(),"provider failure rolls back files");Check((int)slots.BoxedValue==12&&!otherEntry.Value,"rollback restores values in both mods");Check(!r.File.SaveOnConfigSet&&!other.File.SaveOnConfigSet,"save mode restored after failure");
  otherProvider.FailApply=false;new MenuTransaction(new[]{a,b}).Commit();Check((int)slots.BoxedValue==18&&otherEntry.Value,"multi-mod commit works");
  var attributed=other.File.Bind("Metadata","Attribute",2,new ConfigDescription("desc",new AcceptableValueRange<int>(0,10),new ConfigurationManagerAttributes{DispName="Name",Order=9,ReadOnly=true,Browsable=false}));var metadata=ModSetting.ReadMetadata(attributed);
  Check(metadata.Label=="Name"&&metadata.Order==9&&!metadata.Visible&&metadata.ReadOnly,"ConfigurationManager display attributes supported without DLL dependency");
  foreach(var invalid in new[]{source.Replace("\"host\"","\"remote-typo\""),source.Replace("\"schemaVersion\":1","\"schemaVersion\":2"),source.Replace("\"pluginId\":\"fixture\"","\"pluginId\":\"other\""),source.Replace("\"int\"","\"NotAType\""),source.Replace("\"recommended\":18","\"recommended\":99"),source.Replace("\"step\":6","\"step\":0"),source.Replace("\"recommended\":18","\"recommended\":17"),source.Replace("\"max\":24","\"max\":0"),source.Replace("\"fixture.cfg\"","\"../fixture.cfg\""),source.Replace("\"default\":true","\"default\":null"),source.Replace("\"Two\"","\"Missing\""),source.Replace("\"F9\"","\"BogusKey\"")})Fails(()=>Parse(invalid),"malformed manifest rejected");
  Fails(()=>Parse(Schema("{\"section\":\"S\",\"key\":\"K\",\"type\":\"int\",\"default\":1},{\"section\":\"S\",\"key\":\"K\",\"type\":\"int\",\"default\":2}")),"duplicate setting rejected");
  var list=Parse(Schema("{\"section\":\"Settings\",\"key\":\"Choice\",\"type\":\"string\",\"default\":\"a\",\"choices\":[\"a\",\"b\"],\"recommended\":\"b\"}"));var choices=Create("choices");list.Bind(choices);var choice=new ModSetting(choices,Entry(choices,"Choice"),()=>false);choice.Move(1);Check((string)choice.ValueToApply()=="b","declarative choices use a typed list");
  CheckHostMirroring();
  CheckExternalActions();
  if(args.Length>0)InspectNative(args[0]);
  Console.WriteLine("PASS "+count+" manifest, permissions, preset, transaction and native-boundary checks");
 }
 static void CheckHostMirroring()
 {
  var r=Create("personal-host");var remote=r.File.Bind("Shared","Rate",.4f,new ConfigDescription("",new AcceptableValueRange<float>(0,1)));var local=r.File.Bind("Local","Color","blue");r.File.Save();
  var mirror=new ConfigMirror();mirror.Apply(new Dictionary<ConfigEntryBase,object>{{remote,.8f}});
  Check(remote.Value==.8f,"host value becomes effective in ConfigEntry.Value");remote.Value=.2f;Check(remote.Value==.8f,"guest cannot override a mirrored host entry");local.Value="green";Check(mirror.SavePersonal(r.File),"saving a mixed local/host file uses a personal shadow");
  var reloaded=new ConfigFile(r.File.ConfigFilePath,false);reloaded.SaveOnConfigSet=false;Check(reloaded.Bind("Shared","Rate",0f).Value==.4f&&reloaded.Bind("Local","Color","").Value=="green","personal disk retains guest host-setting value and new local edit");
  mirror.Restore();Check(remote.Value==.4f&&local.Value=="green","leaving room restores personal remote values without reverting local edits");remote.Value=.3f;Check(remote.Value==.3f&&!mirror.SavePersonal(r.File),"disconnect removes guest write lock and save interception");
  var entries=new List<ConfigEntryBase>{remote};var values=new Newtonsoft.Json.Linq.JObject();values[HostSettingsSync.Key(remote)]="0.7";var frame=new Newtonsoft.Json.Linq.JObject(new Newtonsoft.Json.Linq.JProperty("schema",HostSettingsSync.Fingerprint(entries)),new Newtonsoft.Json.Linq.JProperty("values",values));
  Check((float)HostSettingsSync.Decode(frame,entries)[remote]==.7f,"typed host frame decoded within declared range");values[HostSettingsSync.Key(remote)]="9";Fails(()=>HostSettingsSync.Decode(frame,entries),"out-of-range remote value rejected");frame["schema"]="different";Fails(()=>HostSettingsSync.Decode(frame,entries),"incompatible remote schema rejected");
 }
 static void CheckExternalActions()
 {
  TE2_ModMenu.BindingStore.Initialize(new ConfigFile(Path.Combine(output,"bindings.cfg"),false));
  string text="{\"schemaVersion\":1,\"pluginId\":\"fixture\",\"actions\":[{\"id\":\"Test\",\"name\":\"测试\",\"page\":\"game\",\"contexts\":[\"map\",\"pause\"],\"default\":\"F9\",\"handler\":\"ActionFixture.Pressed\",\"onRegistered\":\"ActionFixture.Registered\"}]}";
  var parsed=TE2_ModMenu.ExternalBindings.Parse(text,"fixture",Assembly.GetExecutingAssembly());
  Check(parsed.Count==1&&parsed[0].Page=="游戏"&&parsed[0].Active("地图")&&parsed[0].Active("暂停设置")&&!parsed[0].Active("交互"),"custom action page and activation contexts are distinct");
  TE2_ModMenu.ExternalBindings.Add(parsed[0]);Check(ActionFixture.Managed,"manifest registration callback executes");parsed[0].Pressed();Check(ActionFixture.Count==1,"manifest calls declaring mod's public handler");
  Check(parsed[0].Binding.Key==KeyCode.F9,"file default enters editable binding store");TE2_ModMenu.BindingStore.Set(parsed[0].StoreId,"0:0");Check(parsed[0].Binding.Key==KeyCode.None,"custom action can be unbound");
  TE2_ModMenu.BindingStore.Set(parsed[0].StoreId,((int)KeyCode.F10)+":0");Check(parsed[0].Binding.Key==KeyCode.F10,"custom rebind uses same store as native settings");
  foreach(var invalid in new[]{text.Replace("\"page\":\"game\"","\"page\":\"unknown\""),text.Replace("ActionFixture.Pressed","System.Environment.Exit"),text.Replace("\"F9\"","\"BadKey\""),text.Replace("\"id\":\"Test\"","\"id\":\"bad/path\""),text.Replace("ActionFixture.Pressed","ActionFixture.Hidden")})
   Fails(()=>TE2_ModMenu.ExternalBindings.Parse(invalid,"fixture",Assembly.GetExecutingAssembly()),"invalid external action declaration rejected");
  Fails(()=>TE2_ModMenu.ExternalBindings.Add(parsed[0]),"duplicate owner/action registration rejected");
 }
 static void InspectNative(string directory)
 {
  string game=Path.GetFullPath("TheEscapists2_Data/Managed/Assembly-CSharp.dll");
  using(var native=AssemblyDefinition.ReadAssembly(game))using(var menu=AssemblyDefinition.ReadAssembly(typeof(MenuApi).Assembly.Location))
  {
   foreach(var reference in menu.MainModule.AssemblyReferences)Check(reference.Name!="TE2_Qol"&&reference.Name!="te2_KeyboardTweak"&&reference.Name!="TE2_ChatCheat","menu independent of business mods");
   foreach(var type in menu.MainModule.Types)foreach(var method in type.Methods)foreach(var attr in method.CustomAttributes)
   {
    if(attr.AttributeType.FullName!="HarmonyLib.HarmonyPatch"||attr.ConstructorArguments.Count<2)continue;
    string owner=((TypeReference)attr.ConstructorArguments[0].Value).FullName,name=(string)attr.ConstructorArguments[1].Value;
    if(owner=="BepInEx.Configuration.ConfigFile"){using(var bep=AssemblyDefinition.ReadAssembly(typeof(ConfigFile).Assembly.Location)){var target=System.Linq.Enumerable.Single(bep.MainModule.Types,t=>t.FullName==owner);Check(System.Linq.Enumerable.Count(target.Methods,v=>v.Name==name)==1,"BepInEx save hook resolves");}}else{var target=System.Linq.Enumerable.Single(native.MainModule.Types,t=>t.FullName==owner);Check(System.Linq.Enumerable.Count(target.Methods,v=>v.Name==name)==1,"native hook resolves: "+owner+"."+name);}
   }
   var page=System.Linq.Enumerable.Single(menu.MainModule.Types,t=>t.Name=="ModMenuPage");
   foreach(var name in new[]{"Awake","OnDestroy"}){var method=System.Linq.Enumerable.Single(page.Methods,v=>v.Name==name);Check(method.IsVirtual,"menu base lifecycle overridden: "+name);Check(System.Linq.Enumerable.Any(method.Body.Instructions,i=>i.Operand is MethodReference&&((MethodReference)i.Operand).DeclaringType.Name=="BaseMenuBehaviour"&&((MethodReference)i.Operand).Name==name),"native lifecycle retained: "+name);}
  }
  foreach(var mod in new[]{"TE2_Qol","TE2_ModMenu","TE2_ChatCheat"})
  {
   string dll=Path.Combine(directory,mod,"bin/Release/"+mod+".dll");using(var asm=AssemblyDefinition.ReadAssembly(dll))
   {Check(System.Linq.Enumerable.Any(asm.MainModule.AssemblyReferences,r=>r.Name=="TE2_ModMenu"),"plugin references menu API: "+mod);if(mod=="TE2_Qol")Check(!System.Linq.Enumerable.Any(asm.MainModule.Types,t=>t.Name=="QoLMenuPage"||t.Name=="ModTabPatches"||t.Name=="QoLSettingsPresets"),"QoL owns no settings menu or preset catalog");}
   var json=File.ReadAllText(Path.Combine(directory,mod,mod+".modmenu.json"));var asmRuntime=Assembly.LoadFrom(dll);string id=mod=="TE2_Qol"?"com.trisoil.esc2tweaks":mod;
   var manifest=Manifest.Parse(json,id,asmRuntime);Check(manifest.Settings.Count>0,"shipped schema parsed: "+mod);
   foreach(var setting in manifest.Settings)Check(setting.Metadata.Scope=="host"||setting.Metadata.Scope=="local","every option declares valid authority");
  }
 }
}

public static class ActionFixture{public static int Count;public static bool Managed;public static void Pressed(){Count++;}public static void Registered(){Managed=true;}private static void Hidden(){}}
