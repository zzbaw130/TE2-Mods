using System;
using System.Collections.Generic;
using System.IO;
using BepInEx;
using BepInEx.Bootstrap;
using BepInEx.Configuration;

namespace TE2_ModMenu
{
    internal static class Catalog
    {
        private static readonly Dictionary<string,Registration> Registrations=new Dictionary<string,Registration>(StringComparer.Ordinal);
        internal static int Revision;
        internal static void Touch(){Revision++;NativeInputRules.Invalidate();}
        internal static IEnumerable<Registration> Registered {get{return Registrations.Values;}}
        internal static Registration Find(string id){Registration owner;return Registrations.TryGetValue(id,out owner)?owner:null;}
        private static void CheckFileOwner(string id,ConfigFile file)
        {
            string path=Path.GetFullPath(file.ConfigFilePath);foreach(var owner in Registrations.Values)
                if(owner.Id!=id&&string.Equals(Path.GetFullPath(owner.File.ConfigFilePath),path,StringComparison.OrdinalIgnoreCase))throw new InvalidOperationException("Configuration file already belongs to "+owner.Id);
        }
        internal static Registration Register(BaseUnityPlugin owner,ConfigFile file)
        {
            if(owner==null||file==null)throw new ArgumentNullException("owner/file");
            string id=owner.Info.Metadata.GUID;CheckFileOwner(id,file);Registration previous;
            if(Registrations.TryGetValue(id,out previous))
            {if(!object.ReferenceEquals(previous.File,file))throw new InvalidOperationException("Different ConfigFile registered twice for "+id);return previous;}
            var registration=new Registration{Id=id,Name=owner.Info.Metadata.Name,File=file};Registrations.Add(id,registration);Touch();return registration;
        }
        internal static Registration Load(BaseUnityPlugin owner,string path,ConfigFile file)
        {
            Registration existing;
            if(Registrations.TryGetValue(owner.Info.Metadata.GUID,out existing)&&existing.Manifest!=null)
            {if(existing.Manifest!=Path.GetFullPath(path))throw new InvalidOperationException("Multiple manifests for "+existing.Id);return existing;}
            var manifest=Manifest.Parse(File.ReadAllText(path),owner.Info.Metadata.GUID,owner.GetType().Assembly);
            string destination=Path.GetFullPath(Path.Combine(Paths.ConfigPath,manifest.ConfigFile));
            if(file!=null&&!string.Equals(Path.GetFullPath(file.ConfigFilePath),destination,StringComparison.OrdinalIgnoreCase))throw new InvalidOperationException("Manifest configFile differs from registered file.");
            if(file==null)file=string.Equals(Path.GetFullPath(owner.Config.ConfigFilePath),destination,StringComparison.OrdinalIgnoreCase)?owner.Config:new ConfigFile(destination,false,owner.Info.Metadata);
            CheckFileOwner(manifest.Id,file);
            var registration=existing??new Registration{Id=manifest.Id,File=file};
            if(!object.ReferenceEquals(registration.File,file))throw new InvalidOperationException("Multiple configuration files for "+manifest.Id);
            manifest.Bind(registration);registration.Actions.Clear();registration.Actions.AddRange(manifest.Actions);registration.Manifest=Path.GetFullPath(path);registration.Name=manifest.Name;
            registration.NativeInputs.Clear();registration.NativeInputs.AddRange(manifest.NativeInputs);NativeInputRules.Set(registration.Id,registration.NativeInputs);
            registration.NameKey=manifest.NameKey;registration.Localization=manifest.Localization;
            Registrations[manifest.Id]=registration;Touch();return registration;
        }
        internal static List<Registration> Read()
        {
            var result=new List<Registration>();
            foreach(var pair in Chainloader.PluginInfos)
            {
                var info=pair.Value;if(info.Instance==null)continue;Registration registration;
                if(!Registrations.TryGetValue(info.Metadata.GUID,out registration))
                {
                    string directory=Path.GetDirectoryName(info.Instance.GetType().Assembly.Location);
                    try
                    {
                        var matches=new List<string>();
                        foreach(var name in Directory.GetFiles(directory,"*.modmenu.json"))
                        {var header=Newtonsoft.Json.Linq.JObject.Parse(File.ReadAllText(name));if((string)header["pluginId"]==info.Metadata.GUID)matches.Add(name);}
                        if(matches.Count>1)throw new InvalidOperationException("Multiple manifests for "+info.Metadata.GUID);
                        registration=matches.Count==1?Load(info.Instance,matches[0],null):Register(info.Instance,info.Instance.Config);
                    }
                    catch(Exception e){Plugin.Log.LogError("[manifest] "+info.Metadata.GUID+": "+e);registration=Register(info.Instance,info.Instance.Config);}
                }
                if(LifecycleControl.Enabled(registration.Id))registration.Provider.Refresh();
                result.Add(registration);
            }
            result.Sort(delegate(Registration a,Registration b){return string.Compare(a.Name,b.Name,StringComparison.OrdinalIgnoreCase);});
            return result;
        }
    }
}
