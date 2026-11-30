using System;
using System.Collections.Generic;
using System.IO;
using BepInEx;
using BepInEx.Configuration;

namespace TE2_ModMenu
{
    /// <summary>Optional gameplay hooks. The menu owns editing, not gameplay/network state.</summary>
    public abstract class SettingsProvider
    {
        public virtual bool HandlesNetwork {get{return false;}}
        public virtual void Refresh() { }
        public virtual object EffectiveValue(ConfigEntryBase entry) { return entry.BoxedValue; }
        public virtual bool ReadOnly(ConfigEntryBase entry) { return false; }
        public virtual string Hint(ConfigEntryBase entry) { return string.Empty; }
        public virtual string Status { get { return string.Empty; } }
        public virtual double? Maximum(ConfigEntryBase entry) { return null; }
        public virtual void Validate(IDictionary<ConfigEntryBase,object> changes) { }
        public virtual Confirmation Confirm(IDictionary<ConfigEntryBase,object> changes) { return null; }
        public virtual void Applied(IDictionary<ConfigEntryBase,object> changes) { }
    }
    public sealed class Confirmation
    {
        public string Title {get;private set;}
        public string Message {get;private set;}
        public Confirmation(string title,string message){Title=title;Message=message;}
    }
    /// <summary>A typed view over the same ConfigEntry objects edited by the menu.</summary>
    public sealed class MenuConfig
    {
        internal readonly Registration Registration;
        internal MenuConfig(Registration registration){Registration=registration;}
        public ConfigFile File {get{return Registration.File;}}
        public ConfigEntry<T> Get<T>(string section,string key)
        {
            ConfigEntry<T> entry;
            if(!File.TryGetEntry<T>(new ConfigDefinition(section,key),out entry))
                throw new ArgumentException("Missing setting or type mismatch: "+section+"/"+key);
            return entry;
        }
        public void SetProvider(SettingsProvider provider){Registration.Provider=provider??Registration.DefaultProvider;MenuApi.NotifyChanged(Registration.Id);}
    }
    public static class MenuApi
    {
        public const string PluginId="TE2_ModMenu";
        /// <summary>Ship manifest beside the calling plugin DLL. Existing cfg values are preserved.</summary>
        public static MenuConfig Load(BaseUnityPlugin owner,string manifestName,ConfigFile existingFile=null)
        {
            if(owner==null)throw new ArgumentNullException("owner");
            if(Path.GetFileName(manifestName)!=manifestName)throw new ArgumentException("Manifest must be a filename beside the plugin DLL.");
            string manifest=Path.Combine(Path.GetDirectoryName(owner.GetType().Assembly.Location),manifestName);
            return new MenuConfig(Catalog.Load(owner,manifest,existingFile));
        }
        /// <summary>Standard Config.Bind plugins may register an alternate ConfigFile and optional hooks.</summary>
        public static MenuConfig Register(BaseUnityPlugin owner,ConfigFile file,SettingsProvider provider=null)
        {var r=Catalog.Register(owner,file);r.Provider=provider??Registration.DefaultProvider;return new MenuConfig(r);}
        public static void NotifyChanged(string pluginId){Catalog.Touch();ModMenuPage.RefreshProvider(pluginId);}
    }
    internal sealed class DefaultSettingsProvider:SettingsProvider { }
    internal sealed class Registration
    {
        internal static readonly SettingsProvider DefaultProvider=new DefaultSettingsProvider();
        internal string Id,Name,Manifest;
        internal readonly List<ExternalBinding> Actions=new List<ExternalBinding>();
        internal string SyncStatus=string.Empty;
        internal ConfigFile File;
        internal SettingsProvider Provider=DefaultProvider;
        internal readonly Dictionary<ConfigDefinition,SettingMetadata> Metadata=new Dictionary<ConfigDefinition,SettingMetadata>();
    }
    internal sealed class SettingMetadata
    {
        internal string Label,Scope="local",Hint;
        internal double? Step;
        internal int Order;
        internal bool Visible=true,ReadOnly;
        internal object Recommended,Original;
    }
}
