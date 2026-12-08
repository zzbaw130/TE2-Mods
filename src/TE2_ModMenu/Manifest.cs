using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Reflection;
using BepInEx.Configuration;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace TE2_ModMenu
{
    internal sealed class ManifestSetting
    {
        internal ConfigDefinition Key;
        internal Type Type;
        internal object Default;
        internal ConfigDescription Description;
        internal SettingMetadata Metadata;
    }
    internal sealed class Manifest
    {
        internal string Id,Name,NameKey,ConfigFile;
        internal ConfigMigrationPlan Migrations;
        internal LocalizationTable Localization=LocalizationTable.Empty;
        internal readonly List<ExternalBinding> Actions=new List<ExternalBinding>();
        internal readonly List<NativeInputDeclaration> NativeInputs=new List<NativeInputDeclaration>();
        internal readonly List<ManifestSetting> Settings=new List<ManifestSetting>();
        private static readonly Dictionary<string,Type> Types=new Dictionary<string,Type>(StringComparer.OrdinalIgnoreCase)
        {{"bool",typeof(bool)},{"int",typeof(int)},{"float",typeof(float)},{"double",typeof(double)},{"string",typeof(string)},{"shortcut",typeof(KeyboardShortcut)}};
        internal static Manifest Parse(string json,string expectedId,Assembly assembly)
        {
            var root=JObject.Parse(json);
            if(Int(root["schemaVersion"],0)!=1)throw new FormatException("Unsupported mod-menu schema version.");
            var result=new Manifest{Id=(string)root["pluginId"],Name=(string)root["name"],ConfigFile=(string)root["configFile"]??expectedId+".cfg"};
            result.Migrations=ConfigMigrationPlan.Parse(root);
            if(string.IsNullOrEmpty(expectedId)||result.Id!=expectedId)throw new FormatException("Manifest pluginId does not match the loaded plugin.");
            if(string.IsNullOrEmpty(result.Name))result.Name=result.Id;
            result.Localization=LocalizationTable.Parse(root["localization"]);
            result.NameKey=result.Localization.Reference(root["nameKey"]);
            ValidateFileName(result.ConfigFile);
            var array=root["settings"] as JArray;if(array==null){if(root["settings"]!=null||(!(root["actions"] is JArray)&&!(root["nativeInputs"] is JArray)&&root["localization"]==null))throw new FormatException("settings must be an array.");array=new JArray();}
            if(root["actions"]!=null)result.Actions.AddRange(ExternalBindings.Parse(json,expectedId,assembly,result.Localization));
            if(root["nativeInputs"]!=null){
                var inputs=root["nativeInputs"] as JArray;if(inputs==null)throw new FormatException("nativeInputs must be an array.");
                var nativeIds=new HashSet<string>(StringComparer.Ordinal);
                foreach(var token in inputs){
                    var input=token as JObject;if(input==null)throw new FormatException("Each native input must be an object.");
                    foreach(var property in input.Properties())if(property.Name!="id"&&property.Name!="activeIn")throw new FormatException("Native inputs only accept id and activeIn: "+property.Name);
                    if(input["id"]==null||input["id"].Type!=JTokenType.String)throw new FormatException("Native input id must be a string.");
                    string id=(string)input["id"];NativeInputRules.Validate(id);if(!nativeIds.Add(id))throw new FormatException("Duplicate native input route: "+id);
                    var active=input["activeIn"] as JArray;if(active==null)throw new FormatException("nativeInputs.activeIn must be an array.");
                    InputArea areas=InputArea.None;foreach(var value in active){if(value.Type!=JTokenType.String)throw new FormatException("Native input area must be a string.");areas|=InputAreas.Parse((string)value);}
                    result.NativeInputs.Add(new NativeInputDeclaration{Id=id,ActiveIn=areas});
                }
            }
            var keys=new HashSet<ConfigDefinition>();int order=array.Count;
            foreach(var token in array)
            {
                var entry=token as JObject;if(entry==null)throw new FormatException("Each setting must be an object.");
                string section=(string)entry["section"],key=(string)entry["key"],typeName=(string)entry["type"];
                if(string.IsNullOrEmpty(section)||string.IsNullOrEmpty(key)||string.IsNullOrEmpty(typeName))throw new FormatException("section, key and type are required.");
                var definition=new ConfigDefinition(section,key);if(definition.Equals(ConfigMigrations.VersionKey))throw new FormatException("Reserved configuration migration marker: "+definition);if(!keys.Add(definition))throw new FormatException("Duplicate setting: "+definition);
                Type type;
                if(!Types.TryGetValue(typeName,out type))
                {type=assembly.GetType(typeName,false);if(type==null||!type.IsEnum)throw new FormatException("Unknown type: "+typeName);}
                var metadata=new SettingMetadata{Label=(string)entry["label"]??key,Scope=(string)entry["scope"]??"local",Order=Int(entry["order"],order--),
                    LabelKey=result.Localization.Reference(entry["labelKey"]),DescriptionKey=result.Localization.Reference(entry["descriptionKey"]),
                    Visible=(bool?)entry["visible"]??true,ReadOnly=(bool?)entry["readOnly"]??false,Step=Number(entry["step"])};
                if(metadata.Scope!="local"&&metadata.Scope!="host")throw new FormatException("scope must be local or host: "+key);
                bool numeric=type==typeof(int)||type==typeof(float)||type==typeof(double);
                if(metadata.Step.HasValue&&(!numeric||!Finite(metadata.Step.Value)||metadata.Step.Value<=0))throw new FormatException("Invalid step: "+key);
                object defaultValue=ConvertValue(entry["default"],type);
                AcceptableValueBase acceptable=null;
                bool min=entry["min"]!=null,max=entry["max"]!=null;
                if(min||max)
                {
                    if(!numeric||!min||!max)throw new FormatException("Numeric min and max must be supplied together: "+key);
                    object low=ConvertValue(entry["min"],type),high=ConvertValue(entry["max"],type);
                    if(Convert.ToDouble(low,CultureInfo.InvariantCulture)>Convert.ToDouble(high,CultureInfo.InvariantCulture))throw new FormatException("Reversed range: "+key);
                    acceptable=(AcceptableValueBase)Activator.CreateInstance(typeof(AcceptableValueRange<>).MakeGenericType(type),new[]{low,high});
                }
                var choices=entry["choices"] as JArray;
                if(choices!=null)
                {
                    if(acceptable!=null||choices.Count==0)throw new FormatException("choices must be nonempty and cannot be combined with min/max: "+key);
                    var values=Array.CreateInstance(type,choices.Count);for(int i=0;i<choices.Count;i++)values.SetValue(ConvertValue(choices[i],type),i);
                    acceptable=(AcceptableValueBase)Activator.CreateInstance(typeof(AcceptableValueList<>).MakeGenericType(type),new object[]{values});
                }
                metadata.Recommended=entry["recommended"]!=null?ConvertValue(entry["recommended"],type):defaultValue;
                metadata.Original=entry["original"]!=null?ConvertValue(entry["original"],type):defaultValue;
                foreach(var value in new[]{defaultValue,metadata.Recommended,metadata.Original})
                {
                    if(acceptable!=null&&!acceptable.IsValid(value))throw new FormatException("Preset outside allowed range: "+key);
                    if(numeric&&metadata.Step.HasValue)
                    {
                        double origin=min?Convert.ToDouble(ConvertValue(entry["min"],type),CultureInfo.InvariantCulture):0;
                        double n=(Convert.ToDouble(value,CultureInfo.InvariantCulture)-origin)/metadata.Step.Value;
                        if(Math.Abs(n-Math.Round(n))>0.0001)throw new FormatException("Preset is not on step: "+key);
                    }
                }
                result.Settings.Add(new ManifestSetting{Key=definition,Type=type,Default=defaultValue,Metadata=metadata,
                    Description=new ConfigDescription(metadata.DescriptionKey!=null
                        ?result.Localization.GetText(metadata.DescriptionKey,result.Localization.DefaultLanguage,(string)entry["description"]??string.Empty)
                        :(string)entry["description"]??string.Empty,acceptable,
                        new KeyValuePair<string,object>("RecommendedValue",metadata.Recommended),new KeyValuePair<string,object>("OriginalValue",metadata.Original))});
            }
            return result;
        }
        internal static void ValidateFileName(string name)
        {
            if(string.IsNullOrEmpty(name)||Path.GetFileName(name)!=name||name.IndexOfAny(new[]{'/','\\',':'})>=0||!name.EndsWith(".cfg",StringComparison.OrdinalIgnoreCase))
                throw new FormatException("configFile must be a .cfg filename, without directories.");
        }
        private static int Int(JToken token,int fallback){return token==null?fallback:int.Parse(token.ToString(Formatting.None),CultureInfo.InvariantCulture);}
        private static double? Number(JToken token){return token==null?(double?)null:double.Parse(token.ToString(Formatting.None),CultureInfo.InvariantCulture);}
        internal static bool Finite(double n){return !double.IsNaN(n)&&!double.IsInfinity(n);}
        private static object ConvertValue(JToken token,Type type)
        {
            if(token==null||token.Type==JTokenType.Null)throw new FormatException("Missing/null setting value.");
            string text=token.Type==JTokenType.String?(string)token:token.ToString(Formatting.None);
            object value=type==typeof(string)?text:type==typeof(KeyboardShortcut)?(object)KeyboardShortcut.Deserialize(text):TomlTypeConverter.ConvertToValue(text,type);
            if(value==null)throw new FormatException("Invalid value for "+type.Name);
            if((type==typeof(float)||type==typeof(double))&&!Finite(Convert.ToDouble(value,CultureInfo.InvariantCulture)))throw new FormatException("Nonfinite number.");
            if(type.IsEnum&&!Enum.IsDefined(type,value))throw new FormatException("Undefined enum value.");
            if(type==typeof(KeyboardShortcut)&&((KeyboardShortcut)value).MainKey==UnityEngine.KeyCode.None&&text!="None"&&text!="")throw new FormatException("Invalid shortcut: "+text);
            return value;
        }
        internal void Bind(Registration registration)
        {
            // Validate the entire manifest before changing any ConfigEntry.
            var method=FindBind();
            bool save=registration.File.SaveOnConfigSet;registration.File.SaveOnConfigSet=false;
            try
            {
                foreach(var setting in Settings)
                {
                    ConfigEntryBase existing;
                    if(((IDictionary<ConfigDefinition,ConfigEntryBase>)registration.File).TryGetValue(setting.Key,out existing)&&existing.SettingType!=setting.Type)
                        throw new FormatException("Existing entry has a different type: "+setting.Key);
                }
                if(Migrations!=null)ConfigMigrations.Apply(registration.File,Migrations,delegate(ConfigMigrationContext context){
                    foreach(var setting in Settings){string raw;if(!context.TryGet(setting.Key.Section,setting.Key.Key,out raw))continue;
                        object value=TomlTypeConverter.ConvertToValue(raw,setting.Type);
                        if(setting.Description.AcceptableValues!=null&&!setting.Description.AcceptableValues.IsValid(value))throw new FormatException("Migrated setting outside allowed range: "+setting.Key);
                        if((setting.Type==typeof(float)||setting.Type==typeof(double))&&!Finite(Convert.ToDouble(value,CultureInfo.InvariantCulture)))throw new FormatException("Nonfinite migrated setting: "+setting.Key);
                        if(setting.Type.IsEnum&&!Enum.IsDefined(setting.Type,value))throw new FormatException("Undefined migrated enum: "+setting.Key);
                        if(setting.Type==typeof(KeyboardShortcut)&&((KeyboardShortcut)value).MainKey==UnityEngine.KeyCode.None&&raw!="None"&&raw!="")throw new FormatException("Invalid migrated shortcut: "+setting.Key);
                    }
                });
                string language=null;
                foreach(var setting in Settings)
                {
                    var description=setting.Description;
                    if(setting.Metadata.DescriptionKey!=null)
                    {
                        if(language==null)language=LocalizationApi.CurrentLanguage;
                        description=new ConfigDescription(Localization.GetText(setting.Metadata.DescriptionKey,language,description.Description),
                            description.AcceptableValues,description.Tags);
                    }
                    method.MakeGenericMethod(setting.Type).Invoke(registration.File,new[]{(object)setting.Key,setting.Default,description});
                    registration.Metadata[setting.Key]=setting.Metadata;
                }
                registration.File.Save();
            }
            finally{registration.File.SaveOnConfigSet=save;}
        }
        internal static MethodInfo FindBind()
        {
            foreach(var method in typeof(ConfigFile).GetMethods())
            {var p=method.GetParameters();if(method.Name=="Bind"&&method.IsGenericMethodDefinition&&p.Length==3&&p[0].ParameterType==typeof(ConfigDefinition))return method;}
            throw new MissingMethodException("BepInEx ConfigFile.Bind<T>(ConfigDefinition,T,ConfigDescription)");
        }
    }
}
