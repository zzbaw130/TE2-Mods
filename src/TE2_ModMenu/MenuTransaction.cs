using System;
using System.Collections.Generic;
using BepInEx.Configuration;

namespace TE2_ModMenu
{
    internal sealed class MenuTransaction
    {
        private readonly Dictionary<ModSetting,object> _values=new Dictionary<ModSetting,object>();
        private readonly Dictionary<Registration,Dictionary<ConfigEntryBase,object>> _groups=new Dictionary<Registration,Dictionary<ConfigEntryBase,object>>();
        internal MenuTransaction(IEnumerable<ModSetting> settings)
        {
            foreach(var setting in settings)
            {
                if(!setting.IsDirty)continue;
                var value=setting.ValueToApply();_values.Add(setting,value);
                Dictionary<ConfigEntryBase,object> group;if(!_groups.TryGetValue(setting.Owner,out group)){group=new Dictionary<ConfigEntryBase,object>();_groups.Add(setting.Owner,group);}
                group.Add(setting.Entry,value);
            }
            Validate();
        }
        internal void Validate()
        {
            foreach(var pair in _values)
            {
                if(pair.Key.Locked)throw new InvalidOperationException("配置权限已变化，请重新打开设置。");
                var range=pair.Key.Entry.Description.AcceptableValues;
                if(range!=null&&!range.IsValid(pair.Value))throw new ArgumentException("无效配置："+pair.Key.Label);
            }
            foreach(var group in _groups)group.Key.Provider.Validate(group.Value);
        }
        internal Confirmation Confirmation()
        {
            string title=null,message=string.Empty;
            foreach(var group in _groups)
            {var c=group.Key.Provider.Confirm(group.Value);if(c==null)continue;if(title==null)title=c.Title;if(message.Length>0)message+="\n\n";message+=c.Message;}
            return title!=null?new Confirmation(title,message):null;
        }
        internal void Commit()
        {
            Validate();
            var old=new Dictionary<ConfigEntryBase,object>();var save=new Dictionary<ConfigFile,bool>();
            foreach(var pair in _values)
            {old[pair.Key.Entry]=pair.Key.Entry.BoxedValue;var file=pair.Key.Entry.ConfigFile;if(!save.ContainsKey(file)){save.Add(file,file.SaveOnConfigSet);file.SaveOnConfigSet=false;}}
            try
            {
                foreach(var pair in _values)pair.Key.Entry.BoxedValue=pair.Value;
                foreach(var group in _groups)group.Key.Provider.Applied(group.Value);
                foreach(var file in save.Keys)file.Save();
            }
            catch
            {
                foreach(var pair in old)pair.Key.BoxedValue=pair.Value;
                foreach(var group in _groups)
                {try{var values=new Dictionary<ConfigEntryBase,object>();foreach(var entry in group.Value.Keys)values[entry]=old[entry];group.Key.Provider.Applied(values);}catch(Exception e){Plugin.Log.LogError("[rollback] "+e);}}
                foreach(var file in save.Keys){try{file.Save();}catch(Exception e){Plugin.Log.LogError("[rollback save] "+e);}}
                throw;
            }
            finally{foreach(var pair in save)pair.Key.SaveOnConfigSet=pair.Value;}
        }
    }
}
