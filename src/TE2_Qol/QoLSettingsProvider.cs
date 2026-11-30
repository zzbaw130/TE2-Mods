using System;
using System.Collections.Generic;
using BepInEx.Configuration;
using TE2_ModMenu;

namespace TE2_Qol
{
    // Gameplay policy stays here; the independent menu knows no capacity rules.
    internal sealed class QoLSettingsProvider:SettingsProvider
    {
        public override bool HandlesNetwork {get{return true;}}
        public override void Refresh(){MultiplayerSession.Ensure();}
        public override object EffectiveValue(ConfigEntryBase entry){return MultiplayerSession.SettingValue(entry);}
        public override bool ReadOnly(ConfigEntryBase entry){return MultiplayerSession.IsGuest&&MultiplayerSession.IsHostControlled(entry);}
        public override string Status {get{return MultiplayerSession.Status;}}
        public override double? Maximum(ConfigEntryBase entry)
        {
            if(object.ReferenceEquals(entry,Plugin.BackpackSlots))return CapacityPolicy.BackpackMaximum;
            if(object.ReferenceEquals(entry,Plugin.DeskDrawerSlots)||object.ReferenceEquals(entry,Plugin.DeskHiddenSlots))return CapacityPolicy.DeskMaximum;
            return null;
        }
        private static int Target(IDictionary<ConfigEntryBase,object> changes,ConfigEntry<int> entry,int current)
        {object value;return changes.TryGetValue(entry,out value)?(int)value:current;}
        public override void Validate(IDictionary<ConfigEntryBase,object> changes)
        {
            MultiplayerSession.Ensure();
            foreach(var pair in changes)
            {
                if(MultiplayerSession.IsGuest&&MultiplayerSession.IsHostControlled(pair.Key))throw new InvalidOperationException("联机参数仅房主可修改。");
                int minimum=object.ReferenceEquals(pair.Key,Plugin.BackpackSlots)?6:0;
                if(object.ReferenceEquals(pair.Key,Plugin.BackpackSlots)||object.ReferenceEquals(pair.Key,Plugin.DeskDrawerSlots)||object.ReferenceEquals(pair.Key,Plugin.DeskHiddenSlots))
                {
                    int n=(int)pair.Value,max=(int)Maximum(pair.Key).Value;
                    if(n!=CapacityPolicy.Normalize(n,minimum,max))throw new ArgumentException("容量必须为当前布局支持的6的倍数。");
                }
            }
        }
        public override Confirmation Confirm(IDictionary<ConfigEntryBase,object> changes)
        {
            string message=string.Empty;
            foreach(var entry in new[]{Plugin.BackpackSlots,Plugin.DeskDrawerSlots,Plugin.DeskHiddenSlots})
            {
                int current=(int)MultiplayerSession.SettingValue(entry),target=Target(changes,entry,current);
                if(target<current)message+=entry.Definition.Key+" "+current+"→"+target+"  ";
            }
            return message.Length==0?null:new Confirmation("确认缩小容量",message.TrimEnd()+"\n超出容量的物品可能丢失。\n请先整理物品，是否继续？");
        }
        public override void Applied(IDictionary<ConfigEntryBase,object> changes)
        {
            // SettingChanged marks host settings dirty; commit once after all entries
            // change, so live containers and peers observe a coherent frame.
            MultiplayerSession.HostCommitted();
        }
    }
}
