using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text.Json.Nodes;
using BepInEx.Configuration;
using TE2_ModMenu;

partial class Program
{
 static void CheckPublicDeclarations()
 {
  var previousLanguage=Localization.LanguageOverride;
  try
  {
  Localization.LanguageOverride=Localization.GameSupportedLanguages.Chinese;
  foreach(var mod in new[]{"TE2_Qol","TE2_Lan","TE2_ChatCheat"})
  {
   var root=JsonNode.Parse(File.ReadAllText(Path.Combine(TestPaths.RepoRoot,"src",mod,mod+".modmenu.json")));
   var settings=root["settings"].AsArray();
   Check(settings.All(s=>new[]{"original","visible","order","label","description"}.All(k=>s[k]==null)),mod+": declarations omit redundant presentation fields");
   Check(settings.All(s=>s["labelKey"]!=null),mod+": public labels use localization keys");
   // Only settings changed. Do not invoke business action handlers in this host.
   root["actions"]=new JsonArray();
   string id=root["pluginId"].GetValue<string>();
   var manifest=Manifest.Parse(root.ToJsonString(),id,Assembly.GetExecutingAssembly());
   string section=mod=="TE2_Qol"?"调试":mod=="TE2_Lan"?"State":"General";
   string key=mod=="TE2_Qol"?"详细日志":mod=="TE2_Lan"?"LanMode":"Enabled";
   bool saved=mod=="TE2_Lan";
   string path=Path.Combine(output,mod+"-public.cfg");
   File.WriteAllText(path,"["+section+"]\n"+key+" = "+saved.ToString().ToLowerInvariant()+"\n[Unrelated]\nUserEntry = retain\n"
    +(mod=="TE2_Qol"?"[工作台]\n标记强度 = 80\n":""));
   var file=new ConfigFile(path,false);file.SaveOnConfigSet=false;
   var owner=new Registration{Id=id,Name=mod,File=file};manifest.Bind(owner);
   Check(manifest.Settings.Where(s=>s.Metadata.DescriptionKey!=null).All(s=>
    file[s.Key].Description.Description==manifest.Localization.GetText(s.Metadata.DescriptionKey,"zh-CN")),mod+": cfg descriptions come from the same localized keys as the menu");
   string savedCfg=File.ReadAllText(path);
   Check(manifest.Settings.Where(s=>s.Metadata.DescriptionKey!=null).All(s=>
    savedCfg.Contains("## "+file[s.Key].Description.Description.Split('\n')[0])),mod+": BepInEx writes localized description-key text as cfg comments");
   Check(!owner.Metadata.ContainsKey(new ConfigDefinition(section,key)),mod+": internal state is outside the public manifest");
   var internalEntry=file.Bind(section,key,!saved,"");
   Check(internalEntry.Value==saved,mod+": binding internal state preserves its existing cfg value");
   Check(file.Bind("Unrelated","UserEntry","new","").Value=="retain",mod+": unrelated user cfg entries survive binding");
   Check(manifest.Settings.All(s=>s.Metadata.Visible&&Equals(s.Metadata.Original,s.Default)),mod+": public rows are visible and reset to their declared defaults");
   var ordered=manifest.Settings.OrderByDescending(s=>s.Metadata.Order).Select(s=>s.Key.ToString());
   Check(ordered.SequenceEqual(manifest.Settings.Select(s=>s.Key.ToString())),mod+": generated menu order follows the JSON array");
   if(mod=="TE2_Qol")
   {
    var strength=manifest.Settings.Single(s=>s.Key.Section=="工作台"&&s.Key.Key=="标记强度");
    Check((int)strength.Metadata.Recommended==80&&file["工作台","标记强度"].BoxedValue.Equals(80),"QoL: recommended strength and the existing personal value both remain 80");
   }
   if(settings.Count>1)
   {
    var reverse=new JsonArray();foreach(var setting in settings.Reverse())reverse.Add(setting.DeepClone());
    root["settings"]=reverse;
    var reordered=Manifest.Parse(root.ToJsonString(),id,Assembly.GetExecutingAssembly());
    Check(reordered.Settings.OrderByDescending(s=>s.Metadata.Order).Select(s=>s.Key.ToString())
     .SequenceEqual(manifest.Settings.Select(s=>s.Key.ToString()).Reverse()),mod+": moving JSON entries changes display order without renaming cfg keys");
   }
  }
  }
  finally{Localization.LanguageOverride=previousLanguage;}
 }
}
