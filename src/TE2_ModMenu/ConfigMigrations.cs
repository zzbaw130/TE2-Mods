using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Text;
using BepInEx.Configuration;
using Newtonsoft.Json.Linq;

namespace TE2_ModMenu
{
    /// <summary>Work on a private snapshot. Unknown entries are retained unless explicitly removed.</summary>
    public sealed class ConfigMigrationContext
    {
        internal readonly Dictionary<ConfigDefinition,string> Values;
        internal ConfigMigrationContext(Dictionary<ConfigDefinition,string> values){Values=values;}
        public bool TryGet(string section,string key,out string value){return Values.TryGetValue(new ConfigDefinition(section,key),out value);}
        public bool Contains(string section,string key){return Values.ContainsKey(new ConfigDefinition(section,key));}
        public void Set(string section,string key,string serializedValue){if(serializedValue==null||serializedValue.IndexOfAny(new[]{'\r','\n'})>=0)throw new ArgumentException("Use BepInEx serialized single-line values.");Values[new ConfigDefinition(section,key)]=serializedValue;}
        public void Remove(string section,string key){Values.Remove(new ConfigDefinition(section,key));}
        /// <summary>A present destination always wins, even when its value equals the default.</summary>
        public void Move(string oldSection,string oldKey,string newSection,string newKey)
        {string value;if(!TryGet(oldSection,oldKey,out value))return;if(!Contains(newSection,newKey))Set(newSection,newKey,value);if(oldSection!=newSection||oldKey!=newKey)Remove(oldSection,oldKey);}
        public void Transform(string oldSection,string oldKey,string newSection,string newKey,Func<string,string> convert)
        {string value;if(!TryGet(oldSection,oldKey,out value))return;if(oldSection==newSection&&oldKey==newKey||!Contains(newSection,newKey))Set(newSection,newKey,convert(value));if(oldSection!=newSection||oldKey!=newKey)Remove(oldSection,oldKey);}
    }
    public sealed class ConfigMigrationPlan
    {
        internal readonly SortedDictionary<int,Action<ConfigMigrationContext>> Steps=new SortedDictionary<int,Action<ConfigMigrationContext>>();
        public int Version {get;private set;}
        public ConfigMigrationPlan(int version){if(version<1)throw new ArgumentOutOfRangeException("version");Version=version;}
        public ConfigMigrationPlan Step(int version,Action<ConfigMigrationContext> migrate)
        {if(version<1||version>Version||migrate==null||Steps.ContainsKey(version))throw new ArgumentException("Migration steps need unique increasing target versions.");Steps.Add(version,migrate);return this;}
        internal void Validate(){for(int i=1;i<=Version;i++)if(!Steps.ContainsKey(i))throw new ArgumentException("Missing configuration migration step "+i);}
        internal static ConfigMigrationPlan Parse(JObject root)
        {
            if(root["configVersion"]==null){if(root["migrations"]!=null)throw new FormatException("migrations requires configVersion.");return null;}int version=ReadVersion(root["configVersion"]);var plan=new ConfigMigrationPlan(version);
            var migrations=root["migrations"] as JArray;if(migrations==null)throw new FormatException("migrations must accompany configVersion.");
            foreach(var token in migrations){int target=ReadVersion(token["version"]);var operations=token["operations"] as JArray;if(operations==null)throw new FormatException("Migration operations must be an array.");
                var tasks=new List<Action<ConfigMigrationContext>>();
                foreach(var operation in operations){string kind=(string)operation["op"],section=(string)operation["section"],key=(string)operation["key"];if(string.IsNullOrEmpty(section)||string.IsNullOrEmpty(key))throw new FormatException("Migration section/key required.");
                    if(kind=="remove")tasks.Add(delegate(ConfigMigrationContext c){c.Remove(section,key);});
                    else if(kind=="move"){string toSection=(string)operation["toSection"],toKey=(string)operation["toKey"];if(string.IsNullOrEmpty(toSection)||string.IsNullOrEmpty(toKey))throw new FormatException("Move destination required.");tasks.Add(delegate(ConfigMigrationContext c){c.Move(section,key,toSection,toKey);});}
                    else throw new FormatException("Unknown migration operation: "+kind);
                }
                plan.Step(target,delegate(ConfigMigrationContext context){foreach(var task in tasks)task(context);});
            }plan.Validate();return plan;
        }
        private static int ReadVersion(JToken token)
        {int version;if(token==null||token.Type!=JTokenType.Integer||!int.TryParse(token.ToString(),NumberStyles.None,CultureInfo.InvariantCulture,out version)||version<1)throw new FormatException("Configuration migration versions must be positive integers.");return version;}
    }
    public static class ConfigMigrations
    {
        internal static readonly ConfigDefinition VersionKey=new ConfigDefinition("_ModMenu","ConfigVersion");
        private static readonly PropertyInfo Orphans=typeof(ConfigFile).GetProperty("OrphanedEntries",BindingFlags.Instance|BindingFlags.NonPublic);
        /// <summary>Call before binding settings. Successful migration replaces the cfg atomically; no backup files accumulate.</summary>
        public static bool Apply(ConfigFile file,ConfigMigrationPlan plan)
        {return Apply(file,plan,null);}
        internal static bool Apply(ConfigFile file,ConfigMigrationPlan plan,Action<ConfigMigrationContext> validate)
        {
            if(file==null||plan==null)throw new ArgumentNullException("file/plan");plan.Validate();
            var before=new Dictionary<ConfigDefinition,string>();var orphans=Orphans.GetValue(file,null) as Dictionary<ConfigDefinition,string>;
            if(orphans==null)throw new NotSupportedException("This BepInEx configuration store is unsupported.");
            foreach(var pair in orphans)before[pair.Key]=pair.Value;foreach(var pair in file)before[pair.Key]=pair.Value.GetSerializedValue();
            string raw;int version=0;if(before.TryGetValue(VersionKey,out raw)&&(!int.TryParse(raw,NumberStyles.None,CultureInfo.InvariantCulture,out version)||version<0))throw new FormatException("Invalid configuration structure version.");
            if(version>plan.Version)throw new InvalidOperationException("Configuration was created by a newer schema; refusing to rewrite it.");
            if(version==plan.Version)return false;
            var context=new ConfigMigrationContext(new Dictionary<ConfigDefinition,string>(before));
            foreach(var step in plan.Steps)if(step.Key>version)step.Value(context);
            if(validate!=null)validate(context);context.Set(VersionKey.Section,VersionKey.Key,plan.Version.ToString(CultureInfo.InvariantCulture));
            // A bound object might already be referenced by business code. Do not
            // change its identity/type under that code; migration belongs before Bind.
            foreach(var pair in file){string value;if(!context.Values.TryGetValue(pair.Key,out value)||value!=pair.Value.GetSerializedValue())throw new InvalidOperationException("Migrate before binding settings: "+pair.Key);}
            string path=file.ConfigFilePath,temp=path+".modmenu-migration.tmp";string directory=Path.GetDirectoryName(path);if(!string.IsNullOrEmpty(directory))Directory.CreateDirectory(directory);
            var keys=new List<ConfigDefinition>(context.Values.Keys);keys.Sort(delegate(ConfigDefinition a,ConfigDefinition b){int n=string.CompareOrdinal(a.Section,b.Section);return n!=0?n:string.CompareOrdinal(a.Key,b.Key);});
            try{
                using(var writer=new StreamWriter(temp,false,new UTF8Encoding(false))){string section=null;foreach(var key in keys){if(section!=key.Section){if(section!=null)writer.WriteLine();section=key.Section;writer.WriteLine("["+section+"]");}writer.WriteLine(key.Key+" = "+context.Values[key]);}}
                if(File.Exists(path))File.Replace(temp,path,null);else File.Move(temp,path);
            }finally{if(File.Exists(temp))File.Delete(temp);}
            orphans.Clear();foreach(var pair in context.Values)if(!file.ContainsKey(pair.Key))orphans[pair.Key]=pair.Value;
            return true;
        }
    }
}
