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
        public override bool ReadOnly(ConfigEntryBase entry){return CoordinatedStop.Active||HostProfileResume.Active||(MultiplayerSession.IsGuest&&MultiplayerSession.IsHostControlled(entry));}
        public override string Status
        {
            get
            {
                string status=MultiplayerSession.Status;
                var settings=MultiplayerSession.Settings;
                if(settings.SleepAcceleration&&QolPeers.Online&&!QolPeers.AllSupported)
                    status+="\n"+QolText.T("Sleep.UnsupportedRoom");
                if(settings.HasCustomPlayerRates&&QolPeers.Online&&!MultiplayerSession.PlayerRatesAvailable)
                    status+="\n"+QolText.T("Network.NativePlayerRates");
                return status;
            }
        }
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
            if(CoordinatedStop.Active)throw new InvalidOperationException(QolText.T("Lifecycle.WaitingPeers"));
            if(HostProfileResume.Active)throw new InvalidOperationException(QolText.T("Lifecycle.Resuming"));
            MultiplayerSession.Ensure();
            if(!MultiplayerSession.MixedCapacityAllowed(Target(changes,Plugin.BackpackSlots,Plugin.BackpackCapacity()),
                Target(changes,Plugin.DeskDrawerSlots,Plugin.DrawerCapacity()),Target(changes,Plugin.DeskHiddenSlots,Plugin.HiddenCapacity())))
                throw new InvalidOperationException(QolText.T("Network.NativeCapacityLimit"));
            foreach(var pair in changes)
            {
                if(MultiplayerSession.IsGuest&&MultiplayerSession.IsHostControlled(pair.Key))throw new InvalidOperationException(QolText.T("Settings.HostOnly"));
                int minimum=object.ReferenceEquals(pair.Key,Plugin.BackpackSlots)?6:0;
                if(object.ReferenceEquals(pair.Key,Plugin.BackpackSlots)||object.ReferenceEquals(pair.Key,Plugin.DeskDrawerSlots)||object.ReferenceEquals(pair.Key,Plugin.DeskHiddenSlots))
                {
                    int n=(int)pair.Value,max=(int)Maximum(pair.Key).Value;
                    if(n!=CapacityPolicy.Normalize(n,minimum,max))throw new ArgumentException(QolText.T("Settings.InvalidCapacity"));
                }
            }
        }
        public override Confirmation Confirm(IDictionary<ConfigEntryBase,object> changes)
        {
            string message=string.Empty;
            foreach(var entry in new[]{Plugin.BackpackSlots,Plugin.DeskDrawerSlots,Plugin.DeskHiddenSlots})
            {
                int current=(int)MultiplayerSession.SettingValue(entry),target=Target(changes,entry,current);
                if(target<current)message+=QolText.SettingLabel(entry.Definition.Key)+" "+current+"→"+target+"  ";
            }
            return message.Length==0?null:new Confirmation(QolText.T("Settings.ShrinkTitle"),QolText.F("Settings.ShrinkWarning",message.TrimEnd()));
        }
        public override void Applied(IDictionary<ConfigEntryBase,object> changes)
        {
            // SettingChanged marks host settings dirty; commit once after all entries
            // change, so live containers and peers observe a coherent frame.
            MultiplayerSession.HostCommitted();
        }
    }
}
