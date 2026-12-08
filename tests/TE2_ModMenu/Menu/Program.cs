using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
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
partial class Program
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
  output=TestPaths.Work("TE2_ModMenu", "checks");
  TE2_ModMenu.Plugin.Log=new ManualLogSource("ModMenuChecks");
  // The offline host cannot call Unity's Application.isPlaying language probe.
  Localization.LanguageOverride=Localization.GameSupportedLanguages.Chinese;
  if(args.Length==1&&args[0]=="--native-inputs"){CheckNativeInputs();Console.WriteLine("PASS "+count+" native input declaration and lifecycle checks");return;}
  if(args.Length==1&&args[0]=="--declaration-core"){CheckPublicDeclarations();Console.WriteLine("PASS "+count+" public declaration and retained-config checks");return;}
  if(args.Length==1&&args[0]=="--migration-core"){CheckMigrations();CheckUnifiedDeclarations();Console.WriteLine("PASS "+count+" migration and SDK checks");return;}
  if(args.Length==1&&args[0]=="--controller-ui"){CheckControllerUi();Console.WriteLine("PASS "+count+" controller settings and dialog checks");return;}
  if(args.Length==1&&args[0]=="--layout-core"){CheckContentLayout();CheckLayoutDrafts();Console.WriteLine("PASS "+count+" menu layout core checks");return;}
  if(args.Length==1&&args[0]=="--text-core"){CheckTextEditors();Console.WriteLine("PASS "+count+" text input core checks");return;}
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
  CheckLocalization();
  if(args.Length>0)InspectNative(args[0]);
  Console.WriteLine("PASS "+count+" manifest, permissions, preset, transaction and native-boundary checks");
 }
 static void CheckContentLayout()
 {
  // The desktop prefab has a left-pivot content and a 1055.095-wide centered row.
  // Native navigation can reset the row's position before the vertical layout runs.
  var desktopPage = new Rect(0, 0, 1111, 527);
  var desktopViewport = new Rect(0, 70, 1075.095f, 457);
  var desktopContent = new Rect(0, -286, 1075.095f, 813);
  var pendingRow = new Rect(-527.5475f, 495.5f, 1055.095f, 63);
  var settledRow = new Rect(10, 454, 1055.095f, 63);
  var desktopApply = new Rect(787, 11, 310, 58);
  var beforeNativeLayout = MenuContentLayout.Calculate(desktopPage,desktopViewport,pendingRow,desktopApply,63);
  Check(Math.Abs(beforeNativeLayout.Viewport.width - 527.5475f) < .01f,"native navigation's temporary position reproduces the half-width list");
  var correctedRow = MenuContentLayout.FirstVerticalRow(desktopContent,pendingRow.height,10,10,10);
  var firstOpen = MenuContentLayout.Calculate(desktopPage,desktopViewport,correctedRow,desktopApply,63);
  var reopened = MenuContentLayout.Calculate(desktopPage,desktopViewport,settledRow,desktopApply,63);
  Check(firstOpen.Viewport.Equals(reopened.Viewport),"first open matches settled list bounds");
  Check(firstOpen.Status.Equals(reopened.Status),"first open matches settled status bounds");
  var desktopDefaults = new Rect(450, 11, 310, 58);
  MenuContentLayout.Buttons(desktopPage,beforeNativeLayout.Viewport.xMin,desktopApply,desktopDefaults,
      out var originalBefore,out var recommendedBefore,out var applyBefore);
  MenuContentLayout.Buttons(desktopPage,firstOpen.Viewport.xMin,desktopApply,desktopDefaults,
      out var originalAfter,out var recommendedAfter,out var applyAfter);
  Check(originalBefore.Equals(originalAfter)&&recommendedBefore.Equals(recommendedAfter)&&applyBefore.Equals(applyAfter),
      "all desktop footer buttons keep their previous positions");
  foreach(float width in new[]{1280f,1920f,2560f,3840f})foreach(float pivot in new[]{0f,.5f})
  {
   float height=width*9f/16f;
   var page=new Rect(-width*pivot,-height*pivot,width,height);
   var native=Rect.MinMaxRect(page.xMin+width*.08f,page.yMin+height*.1f,page.xMax-width*.08f,page.yMax-height*.12f);
   // The native row extends beyond its own clipping viewport, as an inherited template can.
   var row=Rect.MinMaxRect(page.xMin-width*.04f,page.yMax-height*.19f,page.xMax+width*.04f,page.yMax-height*.13f);
   var apply=new Rect(page.xMax-width*.25f,page.yMin+height*.03f,width*.15f,height*.04f);
   var layout=MenuContentLayout.Calculate(page,native,row,apply,row.height);
   Check(layout.Viewport.xMin>=native.xMin&&layout.Viewport.xMax<=native.xMax,"list respects native clipping bounds "+width+"/"+pivot);
   Check(layout.Status.xMin==layout.Viewport.xMin&&layout.Status.xMax==layout.Viewport.xMax&&layout.Status.yMin>=page.yMin&&layout.Status.yMax<=layout.Viewport.yMin,"help shares list edges without overlap "+width+"/"+pivot);
   var min=MenuContentLayout.Anchor(page,layout.Viewport.min);var max=MenuContentLayout.Anchor(page,layout.Viewport.max);
   Check(min.x>=0&&min.y>=0&&max.x<=1&&max.y<=1&&max.x>min.x&&max.y>min.y,"relative parent anchors stay inside page "+width+"/"+pivot);
  }
  foreach(var resolution in new[]{new Vector2(2560,1440),new Vector2(1280,1024),new Vector2(1920,1200),new Vector2(3440,1440),new Vector2(2560,1440)})
  {
   var page=new Rect(-resolution.x*.5f,-resolution.y*.5f,resolution.x,resolution.y);
   var apply=new Rect(page.xMax-100,page.yMin-8,160,40);var defaults=new Rect(page.xMin+30,page.yMin-8,160,40);
   Rect original,recommended,commit;
   MenuContentLayout.Buttons(page,page.xMin+30,apply,defaults,out original,out recommended,out commit);
   Check(original.xMin>=page.xMin&&commit.xMax<=page.xMax&&commit.yMin>=page.yMin&&commit.yMax<=page.yMax&&original.xMax<=recommended.xMin&&recommended.xMax<=commit.xMin,"recomputed buttons fit changed resolution "+resolution);
   var row=new Rect(page.xMin,page.yMax-100,page.width,60);
   var layout=MenuContentLayout.Calculate(page,page,row,apply,60);
   Check(layout.Status.yMin>=commit.yMax,"help stays above repositioned buttons "+resolution);
  }
 }
 static void CheckLayoutDrafts()
 {
  var owner=Create("layout-drafts");
  Parse(Schema("{\"section\":\"Settings\",\"key\":\"Domain\",\"type\":\"string\",\"default\":\"local\"},"+
   "{\"section\":\"Settings\",\"key\":\"Port\",\"type\":\"int\",\"default\":5055,\"min\":1,\"max\":65535}")).Bind(owner);
  var domain=new ModSetting(owner,Entry(owner,"Domain"),()=>false);domain.SetDraft("pending.example");
  var port=new ModSetting(owner,Entry(owner,"Port"),()=>false);port.SetDraft("-");
  var group=new ModSettingsGroup();group.Settings.Add(new ModSetting(owner,domain.Entry,()=>false));group.Settings.Add(new ModSetting(owner,port.Entry,()=>false));
  ModSettingsCatalog.PreserveDrafts(new List<ModSettingsGroup>{group},new[]{domain,port});
  Check(group.Settings[0].Text=="pending.example"&&group.Settings[0].IsDirty,"layout rebuild retains uncommitted text");
  Check(group.Settings[1].Text=="-"&&group.Settings[1].IsDirty,"layout rebuild retains incomplete numeric input");
  Check((string)domain.Entry.BoxedValue=="local"&&(int)port.Entry.BoxedValue==5055,"layout rebuild never applies draft settings");
 }
 static void CheckTextEditors()
 {
  var owner=Create("text-input");
  Parse(Schema("{\"section\":\"Settings\",\"key\":\"Domain\",\"type\":\"string\",\"default\":\"127.0.0.1\"},"+
   "{\"section\":\"Settings\",\"key\":\"Port\",\"type\":\"int\",\"default\":5055,\"min\":1,\"max\":65535,\"step\":1},"+
   "{\"section\":\"Settings\",\"key\":\"Capacity\",\"type\":\"int\",\"default\":12,\"min\":6,\"max\":24,\"step\":6}")).Bind(owner);
  var domain=new ModSetting(owner,Entry(owner,"Domain"),()=>false);
  var port=new ModSetting(owner,Entry(owner,"Port"),()=>false);
  var before=File.ReadAllText(owner.File.ConfigFilePath);
  Check(domain.TextEditor&&port.TextEditor&&port.Numeric,"strings and numbers accept typed drafts");
  domain.SetDraft("lan.example.test");port.SetDraft("65535");
  Check(domain.IsDirty&&port.IsDirty&&(int)port.Pending==65535,"valid typed port updates staged number");
  Check((string)domain.Entry.BoxedValue=="127.0.0.1"&&(int)port.Entry.BoxedValue==5055&&File.ReadAllText(owner.File.ConfigFilePath)==before,"typing changes neither live settings nor disk");
  new MenuTransaction(new[]{domain,port}).Commit();domain.Reload();port.Reload();
  Check((string)domain.Entry.BoxedValue=="lan.example.test"&&(int)port.Entry.BoxedValue==65535&&!port.IsDirty,"domain and typed port apply together");
  var saved=File.ReadAllText(owner.File.ConfigFilePath);
  foreach(var invalid in new[]{"","-","0","65536","50.5","server.test","99999999999999999999999"})
  {
   port.SetDraft(invalid);Check(port.Text==invalid&&port.IsDirty,"incomplete/invalid draft remains editable: "+invalid);
   Fails(()=>new MenuTransaction(new[]{port}),"invalid typed port rejected: "+invalid);
  }
  Check((int)port.Entry.BoxedValue==65535&&File.ReadAllText(owner.File.ConfigFilePath)==saved,"invalid input cannot silently clamp or save");
  port.SetDraft("5055");port.Move(1);Check(port.Text=="5056"&&(int)port.ValueToApply()==5056,"step buttons synchronize typed text");
  port.SetNumber(6000);Check(port.Text=="6000"&&(int)port.ValueToApply()==6000,"slider synchronizes typed text");
  port.SetDraft("1234");port.Reload();Check(port.Text=="65535"&&!port.IsDirty,"discard restores saved value");
  var capacity=new ModSetting(owner,Entry(owner,"Capacity"),()=>false);capacity.SetDraft("13");
  Fails(()=>new MenuTransaction(new[]{capacity}),"typed capacity respects declared step");
  capacity.SetDraft("18");Check((int)capacity.ValueToApply()==18,"valid typed capacity accepted");
  var flag=new ModSetting(owner,owner.File.Bind("Settings","Flag",false),()=>false);
  Check(!flag.TextEditor&&flag.Choices.Length==2,"boolean choice control unchanged");
  port.Metadata.ReadOnly=true;port.SetDraft("1234");Check(port.Text=="65535"&&!port.IsDirty,"read-only numeric field rejects edits");
  using(var native=AssemblyDefinition.ReadAssembly(typeof(T17InputField).Assembly.Location))
  {
   var field=native.MainModule.GetType("T17InputField");
   Check(System.Linq.Enumerable.Any(field.Fields,f=>f.Name=="m_State"&&f.FieldType.Resolve().Fields.Any(v=>v.Name=="Idle")),"native input state cleanup boundary exists");
   Check(System.Linq.Enumerable.Any(field.Methods,m=>m.Name=="SetGameplayMapsForInputActive"&&m.Parameters.Count==1&&m.Parameters[0].ParameterType.FullName=="System.Boolean"),"native input snapshot restoration boundary exists");
  }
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
 static void CheckLocalization()
 {
  const string text=@"{
   'schemaVersion':1,'pluginId':'fixture','name':'Literal owner','nameKey':'Mod.Name',
   'localization':{'defaultLanguage':'en','strings':{
    'Mod.Name':{'en':'Example','zh-CN':'示例'},
    'Hint':{'en':'Show hints','Chinese':'显示提示'},
    'Description':{'en':'Local only.','zh':'仅本地生效。'},
    'Count':{'en':'{0} items for {1}','zh-CN':'给{1}的{0}件物品'},
    'Number':{'en':'{0:0.0}'},'Empty':{'en':''},'OnlyGerman':{'de':'Nur Deutsch'}
   }},
   'settings':[{'section':'Settings','key':'Hints','type':'bool','default':true,
    'label':'Literal label','labelKey':'Hint','description':'Literal description','descriptionKey':'Description'}],
   'actions':[{'id':'Hints','name':'Literal action','nameKey':'Hint','page':'game','default':'F10','handler':'ActionFixture.Pressed'}]
  }";
  var manifest=Parse(text);var table=manifest.Localization;
  Check(table.DefaultLanguage=="en","default localization language parsed");
  Check(table.GetText("Hint","zh-CN")=="显示提示","native-language aliases normalize to Chinese");
  Check(table.GetText("Hint","ja")=="Show hints","missing translation falls back to declared default");
  Check(table.GetText("Missing","en")=="Missing"&&table.GetText("hint","en")=="hint","missing keys return case-sensitive key");
  Check(table.GetText("OnlyGerman","ja")=="OnlyGerman","unrelated available language never selected arbitrarily");
  Check(table.GetText("OnlyGerman","ja","literal")=="literal","menu literal is final fallback");
  Check(table.GetText("Empty","ja")=="","intentional empty strings preserved");
  Check(table.FormatText("Count","zh-CN",3,"Alex")=="给Alex的3件物品","translated placeholders may reorder arguments");
  Check(table.FormatText("Number","de",1.5)=="1,5","formatting uses game language culture");
  Fails(()=>table.FormatText("Count","en",3),"incorrect format arguments fail clearly");
  var german=Parse(text.Replace("'defaultLanguage':'en'","'defaultLanguage':'de'"));
  Check(german.Localization.GetText("OnlyGerman","ja")=="Nur Deutsch","configured non-English fallback supported");
  Check(german.Localization.GetText("Hint","ja")=="Show hints","English used when declared fallback missing");
  var only=Parse("{'schemaVersion':1,'pluginId':'fixture','localization':{'strings':{'Hello':{'en':'Hello'}}}}");
  Check(only.Settings.Count==0&&only.Actions.Count==0&&only.Localization.GetText("Hello","en")=="Hello","localization-only manifest needs no settings/actions");
  Check(Parse(Schema("")).Localization==LocalizationTable.Empty,"legacy manifests have no localization requirements");
  Check(Parse(text.Replace("'defaultLanguage':'en',","")).Localization.DefaultLanguage=="en","omitted defaultLanguage uses English");
  string[] codes={"en","de","fr","es","ru","it","zh-CN","ja","ko"};
  string[] names={"English","German","French","Spanish","Russian","Italian","Chinese","Japanese","Korean"};
  for(int i=0;i<codes.Length;i++)
  {
   Check(LocalizationTable.LanguageCode(names[i])==codes[i],"native enum maps to supported code: "+names[i]);
   var native=(Localization.GameSupportedLanguages)Enum.Parse(typeof(Localization.GameSupportedLanguages),names[i]);
   var previous=Localization.LanguageOverride;
   try{Localization.LanguageOverride=native;Check(LocalizationApi.CurrentLanguage==codes[i],"API respects native language override: "+names[i]);}
   finally{Localization.LanguageOverride=previous;}
  }
  foreach(string invalid in new[]{
   text.Replace("'defaultLanguage':'en'","'defaultLanguage':'xx'"),
   text.Replace("'defaultLanguage':'en'","'defaultLanguage':null"),
   text.Replace("'Count':{'en'","'Count':{'xx'"),
   text.Replace("'Hint':{'en':'Show hints','Chinese':'显示提示'}","'Hint':[]"),
   text.Replace("'Hint':{'en':'Show hints','Chinese':'显示提示'}","'Hint':{}"),
   text.Replace("'en':'Show hints'","'en':123"),text.Replace("'en':'Show hints'","'en':null"),
   text.Replace("'Chinese':'显示提示'","'Chinese':'显示提示','zh-CN':'重复'"),
   text.Replace("'labelKey':'Hint'","'labelKey':'Missing'"),
   text.Replace("'descriptionKey':'Description'","'descriptionKey':'Missing'"),
   text.Replace("'nameKey':'Mod.Name'","'nameKey':'Missing'"),
   text.Replace("'nameKey':'Hint'","'nameKey':true"),
   text.Replace("'strings':{","'strings':null,'unused':{"),
   text.Replace("'Mod.Name':{","' ':{")})Fails(()=>Parse(invalid),"invalid localization rejected before binding");
  Fails(()=>Parse("{'schemaVersion':1,'pluginId':'fixture','localization':[]}"),"localization array rejected");
  Fails(()=>Parse("{'schemaVersion':1,'pluginId':'fixture','localization':null}"),"null localization rejected");
  Fails(()=>Parse("{'schemaVersion':1,'pluginId':'fixture','localization':{'strings':{}},'settings':null}"),"present malformed settings still rejected");
  var owner=Create("localized");manifest.Bind(owner);owner.Name=manifest.Name;owner.NameKey=manifest.NameKey;owner.Localization=table;
  var setting=new ModSetting(owner,owner.File["Settings","Hints"],()=>false);var config=new MenuConfig(owner);
  var registry=(Dictionary<string,Registration>)typeof(Catalog).GetField("Registrations",BindingFlags.NonPublic|BindingFlags.Static).GetValue(null);
  registry.Add(owner.Id,owner);
  var oldLanguage=Localization.LanguageOverride;
  try
  {
   Localization.LanguageOverride=Localization.GameSupportedLanguages.Chinese;
   Check(config.GetText("Hint")=="显示提示"&&LocalizationApi.GetText(owner.Id,"Hint")=="显示提示","handle and plugin-id APIs resolve same table");
   Check(config.FormatText("Count",2,"Alex")=="给Alex的2件物品"&&LocalizationApi.FormatText(owner.Id,"Count",2,"Alex")=="给Alex的2件物品","both public APIs format arguments");
   Check(owner.DisplayName=="示例"&&setting.Label=="显示提示"&&setting.Hint=="仅本地生效。","group/setting/description use declared keys");
   Check(manifest.Actions[0].DisplayName=="示例-显示提示","external action owner and caption localized");
   string bindingId=manifest.Actions[0].StoreId;setting.Move(1);
   Localization.LanguageOverride=Localization.GameSupportedLanguages.English;
   Check(config.GetText("Hint")=="Show hints"&&setting.Label=="Show hints"&&setting.Hint=="Local only.","language changes resolved without reloading manifest");
   Check(manifest.Actions[0].DisplayName=="Example-Show hints"&&manifest.Actions[0].StoreId==bindingId,"translation never changes stable binding id");
   Check(setting.IsDirty&&!(bool)setting.Pending&&(bool)setting.Entry.BoxedValue,"language change preserves unapplied values");
   var independent=Parse(text.Replace("'en':'Show hints'","'en':'Other plugin'"));
   Check(independent.Localization.GetText("Hint","en")=="Other plugin"&&config.GetText("Hint")=="Show hints","identical keys in separate manifests are isolated");
   Check(LocalizationApi.GetText("absent","Hint")=="Hint"&&config.GetText("absent")=="absent","missing plugin/key produces readable key");
   Fails(()=>LocalizationApi.GetText(null,"Hint"),"missing plugin id rejected");Fails(()=>config.GetText(""),"empty key rejected");
  }
  finally{registry.Remove(owner.Id);Localization.LanguageOverride=oldLanguage;}
  using(var native=AssemblyDefinition.ReadAssembly(Path.Combine(TestPaths.GameRoot,"TheEscapists2_Data/Managed/Assembly-CSharp.dll")))
  {
   var language=System.Linq.Enumerable.Single(native.MainModule.Types,t=>t.Name=="Localization");
   Check(System.Linq.Enumerable.Any(language.Methods,m=>m.Name=="GetLanguageIndex"&&m.Parameters.Count==0&&m.IsPublic&&m.IsStatic),"game language resolver exists in actual assembly");
   Check(System.Linq.Enumerable.Any(language.Properties,p=>p.Name=="LanguageOverride"&&p.GetMethod.IsPublic),"native language override available");
  }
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
  string game=Path.Combine(TestPaths.GameRoot,"TheEscapists2_Data/Managed/Assembly-CSharp.dll");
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
