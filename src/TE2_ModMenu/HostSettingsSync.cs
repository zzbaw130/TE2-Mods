using System;
using System.Collections.Generic;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using BepInEx.Configuration;
using HarmonyLib;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using UnityEngine;
using PhotonHash=ExitGames.Client.Photon.Hashtable;

namespace TE2_ModMenu
{
    // ConfigEntry.Value is authoritative in memory; a shadow retains guest values
    // and serializes personal values even if a plugin calls ConfigFile.Save().
    internal sealed class ConfigMirror
    {
        private readonly Dictionary<ConfigEntryBase,object> _personal=new Dictionary<ConfigEntryBase,object>();
        private readonly Dictionary<ConfigEntryBase,object> _host=new Dictionary<ConfigEntryBase,object>();
        private bool _writing;
        private readonly HashSet<ConfigFile> _files=new HashSet<ConfigFile>();
        internal void Apply(IDictionary<ConfigEntryBase,object> values)
        {
            _writing=true;
            try
            {
                foreach(var pair in values)
                {
                    var entry=pair.Key;
                    if(!_personal.ContainsKey(entry)){_personal.Add(entry,entry.BoxedValue);if(_files.Add(entry.ConfigFile))entry.ConfigFile.SettingChanged+=RejectLocalEdit;}
                    _host[entry]=pair.Value;Set(entry,pair.Value);
                }
            }
            finally{_writing=false;}
        }
        private void RejectLocalEdit(object sender,SettingChangedEventArgs args)
        {
            if(_writing)return;var entry=args.ChangedSetting;object expected;
            if(entry==null||!_host.TryGetValue(entry,out expected)||object.Equals(entry.BoxedValue,expected))return;
            _writing=true;try{Set(entry,expected);}finally{_writing=false;}
        }
        private static void Set(ConfigEntryBase entry,object value)
        {var file=entry.ConfigFile;bool save=file.SaveOnConfigSet;file.SaveOnConfigSet=false;try{entry.BoxedValue=value;}finally{file.SaveOnConfigSet=save;}}
        internal bool SavePersonal(ConfigFile file)
        {
            bool owns=false;foreach(var key in _personal.Keys)if(object.ReferenceEquals(key.ConfigFile,file)){owns=true;break;}
            if(!owns)return false;
            var copy=new ConfigFile(file.ConfigFilePath,false);copy.SaveOnConfigSet=false;var bind=Manifest.FindBind();
            foreach(var pair in file)
            {
                var entry=pair.Value;var clone=(ConfigEntryBase)bind.MakeGenericMethod(entry.SettingType).Invoke(copy,new[]{(object)entry.Definition,entry.DefaultValue,entry.Description});
                object original;clone.BoxedValue=_personal.TryGetValue(entry,out original)?original:entry.BoxedValue;
            }
            copy.Save();return true;
        }
        internal void Retain(HashSet<ConfigEntryBase> active)
        {
            _writing=true;
            try
            {
                foreach(var entry in new List<ConfigEntryBase>(_personal.Keys))
                {if(active.Contains(entry))continue;var value=_personal[entry];_personal.Remove(entry);_host.Remove(entry);Set(entry,value);}
                foreach(var file in new List<ConfigFile>(_files))
                {
                    bool needed=false;foreach(var entry in _personal.Keys)if(object.ReferenceEquals(entry.ConfigFile,file)){needed=true;break;}
                    if(!needed){file.SettingChanged-=RejectLocalEdit;_files.Remove(file);}
                }
            }
            finally{_writing=false;}
        }
        internal Dictionary<ConfigEntryBase,object> Restore()
        {
            var restored=new Dictionary<ConfigEntryBase,object>();foreach(var pair in _personal)if(!object.Equals(pair.Key.BoxedValue,pair.Value))restored.Add(pair.Key,pair.Value);
            _host.Clear();_writing=true;
            try{foreach(var file in _files)file.SettingChanged-=RejectLocalEdit;_files.Clear();foreach(var pair in _personal)Set(pair.Key,pair.Value);}
            finally{_personal.Clear();_writing=false;}
            return restored;
        }
    }
    internal static class HostSettingsSync
    {
        internal const string Property="te2modmenu.settings.v1";
        private static readonly ConfigMirror Mirror=new ConfigMirror();
        private static Room _room;
        private static int _host;
        private static bool _guest,_context;
        private static float _next;
        private static string _last,_payload,_incoming;
        private static int _incomingGeneration=-1,_generation=-1;
        private static readonly Dictionary<int,string> Sent=new Dictionary<int,string>();
        internal static void Receive(int actor,int message,object value)
        {var peer=PhotonPlayer.Find(actor);if(message==0&&peer!=null&&peer.IsMasterClient){_incoming=value as string;_incomingGeneration=NetworkApi.Generation;}}
        private sealed class Remote {internal Registration Owner;internal List<ConfigEntryBase> Entries;internal string Hash;}
        private static readonly List<Remote> RemoteSettings=new List<Remote>();
        private static readonly HashSet<ConfigFile> ObservedFiles=new HashSet<ConfigFile>();
        private static int _registryVersion=-1;private static bool _dirty=true;
        private static void Changed(object sender,SettingChangedEventArgs args){_dirty=true;}
        private static void RefreshRegistry()
        {
            if(_registryVersion==Catalog.Revision)return;_registryVersion=Catalog.Revision;_dirty=true;_last=null;RemoteSettings.Clear();
            foreach(var owner in Catalog.Registered)
            {
                var entries=Entries(owner);if(entries.Count==0)continue;RemoteSettings.Add(new Remote{Owner=owner,Entries=entries,Hash=Fingerprint(entries)});
                if(ObservedFiles.Add(owner.File))owner.File.SettingChanged+=Changed;
            }
            var active=new HashSet<ConfigEntryBase>();foreach(var remote in RemoteSettings)foreach(var entry in remote.Entries)active.Add(entry);
            Mirror.Retain(active);
        }
        internal static bool SavePersonal(ConfigFile file){return Mirror.SavePersonal(file);}
        internal static void Shutdown(){ApplyRestored(Mirror.Restore());foreach(var file in ObservedFiles)file.SettingChanged-=Changed;ObservedFiles.Clear();}
        private static void ApplyRestored(Dictionary<ConfigEntryBase,object> restored)
        {
            foreach(var remote in RemoteSettings)
            {
                var values=new Dictionary<ConfigEntryBase,object>();foreach(var entry in remote.Entries){object value;if(restored.TryGetValue(entry,out value))values[entry]=value;}
                if(values.Count==0)continue;try{remote.Owner.Provider.Applied(values);}catch(Exception e){Plugin.Log.LogError("[restore hook] "+e);}
            }
        }
        internal static string Key(ConfigEntryBase entry){return entry.Definition.Section+"\n"+entry.Definition.Key;}
        private static List<ConfigEntryBase> Entries(Registration registration)
        {
            var result=new List<ConfigEntryBase>();if(!LifecycleControl.Enabled(registration.Id)||registration.Provider.HandlesNetwork)return result;
            foreach(var pair in registration.File)
            {
                SettingMetadata metadata;
                if(registration.Manifest!=null&&!registration.Metadata.TryGetValue(pair.Key,out metadata))continue;
                if(!registration.Metadata.TryGetValue(pair.Key,out metadata))metadata=ModSetting.ReadMetadata(pair.Value);
                if(metadata.Scope=="host")result.Add(pair.Value);
            }
            result.Sort(delegate(ConfigEntryBase a,ConfigEntryBase b){return string.CompareOrdinal(Key(a),Key(b));});return result;
        }
        internal static string Fingerprint(List<ConfigEntryBase> entries)
        {
            var text=new StringBuilder();
            foreach(var entry in entries)text.Append(Key(entry)).Append('|').Append(entry.SettingType.FullName).Append('|').Append(entry.Description.AcceptableValues!=null?entry.Description.AcceptableValues.ToDescriptionString():"").Append('\n');
            using(var hash=SHA256.Create())return BitConverter.ToString(hash.ComputeHash(Encoding.UTF8.GetBytes(text.ToString()))).Replace("-","");
        }
        internal static Dictionary<ConfigEntryBase,object> Decode(JObject block,List<ConfigEntryBase> entries)
        {
            if((string)block["schema"]!=Fingerprint(entries))throw new FormatException("房主与本机的配置结构不一致。");
            var values=block["values"] as JObject;if(values==null)throw new FormatException("缺少房主配置值。");
            var result=new Dictionary<ConfigEntryBase,object>();
            foreach(var entry in entries)
            {
                var token=values[Key(entry)];if(token==null||token.Type!=JTokenType.String)throw new FormatException("缺少房主配置项。");
                var value=TomlTypeConverter.ConvertToValue((string)token,entry.SettingType);
                if(value==null||(entry.Description.AcceptableValues!=null&&!entry.Description.AcceptableValues.IsValid(value)))throw new FormatException("房主配置超出允许范围。");
                if((entry.SettingType==typeof(float)||entry.SettingType==typeof(double))&&!Manifest.Finite(Convert.ToDouble(value,CultureInfo.InvariantCulture)))throw new FormatException("房主配置包含非有限数值。");
                if(entry.SettingType.IsEnum&&!Enum.IsDefined(entry.SettingType,value))throw new FormatException("房主配置包含未定义的枚举值。");
                result.Add(entry,value);
            }
            return result;
        }
        internal static void Tick()
        {
            if(Time.realtimeSinceStartup<_next)return;_next=Time.realtimeSinceStartup+.25f;
            var room=PhotonNetwork.room;int host=room!=null&&!PhotonNetwork.offlineMode&&PhotonNetwork.masterClient!=null?PhotonNetwork.masterClient.ID:0;
            bool guest=host!=0&&!PhotonNetwork.isMasterClient;
            if(!_context||!object.ReferenceEquals(room,_room)||host!=_host||guest!=_guest||_generation!=NetworkApi.Generation)
            {
                ApplyRestored(Mirror.Restore());_context=true;_room=room;_host=host;_guest=guest;_last=null;if(_incomingGeneration!=NetworkApi.Generation)_incoming=null;_generation=NetworkApi.Generation;Sent.Clear();_dirty=true;
                foreach(var registration in Catalog.Registered)registration.SyncStatus=guest&&!registration.Provider.HandlesNetwork?" 等待房主同步。":string.Empty;
                ModMenuPage.RefreshProvider(null);
            }
            RefreshRegistry();
            if(host==0)return;
            if(!guest)
            {
                if(_dirty||_payload==null)
                {
                _dirty=false;var mods=new JObject();
                foreach(var remote in RemoteSettings)
                {
                    var values=new JObject();foreach(var entry in remote.Entries)values[Key(entry)]=entry.GetSerializedValue();
                    mods[remote.Owner.Id]=new JObject(new JProperty("schema",remote.Hash),new JProperty("values",values));
                }
                _payload=new JObject(new JProperty("host",host),new JProperty("mods",mods)).ToString(Formatting.None);
                }
                foreach(var peer in PhotonNetwork.otherPlayers)
                {
                    if(NetworkApi.GetSupport(peer.ID,MenuApi.PluginId,"settings-v1")!=PeerSupport.Supported){Sent.Remove(peer.ID);continue;}
                    var allowed=new HashSet<string>();foreach(var mod in NetworkApi.GetMods(peer.ID))allowed.Add(mod.Id);
                    var source=JObject.Parse(_payload);var filtered=new JObject();foreach(var mod in (JObject)source["mods"])if(allowed.Contains(mod.Key))filtered[mod.Key]=mod.Value.DeepClone();
                    source["mods"]=filtered;string frame=source.ToString(Formatting.None),key=NetworkApi.GetSessionToken(peer.ID)+frame,previous;
                    if(Sent.TryGetValue(peer.ID,out previous)&&previous==key)continue;
                    if(NetworkApi.Send(peer.ID,MenuApi.PluginId,0,frame))Sent[peer.ID]=key;
                }
                return;
            }
            string raw=_incoming;if(raw==_last||raw==null)return;_last=raw;
            try
            {
                var root=JObject.Parse(raw);if(root["host"]==null||root["host"].ToString()!=host.ToString(CultureInfo.InvariantCulture))return;
                var mods=root["mods"] as JObject;if(mods==null)return;
                foreach(var remote in RemoteSettings)
                {
                    var registration=remote.Owner;var entries=remote.Entries;
                    try
                    {
                        var block=mods[registration.Id] as JObject;if(block==null)throw new FormatException("房主尚未提供此模组的配置。");
                        var values=Decode(block,entries);registration.Provider.Validate(values);
                        bool changed=false;var previous=new Dictionary<ConfigEntryBase,object>();foreach(var entry in entries){previous[entry]=entry.BoxedValue;if(!object.Equals(entry.BoxedValue,values[entry]))changed=true;}
                        Mirror.Apply(values);try{if(changed)registration.Provider.Applied(values);}catch{Mirror.Apply(previous);throw;}registration.SyncStatus=string.Empty;
                    }
                    catch(Exception e){registration.SyncStatus=" "+e.Message;Plugin.Log.LogWarning("[host config] "+registration.Id+": "+e.Message);}
                    ModMenuPage.RefreshProvider(registration.Id);
                }
            }
            catch(Exception e){Plugin.Log.LogWarning("[host config] Invalid frame: "+e.Message);}
        }
    }
    internal static class ConfigSavePatches
    {
        [HarmonyPrefix,HarmonyPatch(typeof(ConfigFile),"Save")]
        private static bool Save(ConfigFile __instance){return !HostSettingsSync.SavePersonal(__instance);}
    }
}
