using System;
using BepInEx.Configuration;
namespace TE2_Qol
{
    // Test fixtures describe their old capacity examples using the new generic
    // model. Runtime menu ownership/presets are tested by ModMenuChecks.
    internal sealed class ModSetting:TE2_ModMenu.ModSetting
    {
        private sealed class Provider:TE2_ModMenu.SettingsProvider
        {
            public override object EffectiveValue(ConfigEntryBase entry){return MultiplayerSession.SettingValue(entry);}
            public override bool ReadOnly(ConfigEntryBase entry){return MultiplayerSession.IsGuest&&MultiplayerSession.IsHostControlled(entry);}
        }
        private static TE2_ModMenu.Registration Fixture(ConfigEntryBase entry,string label,int kind)
        {
            var owner=new TE2_ModMenu.Registration{Id="fixture",File=entry.ConfigFile,Provider=new Provider()};
            owner.Metadata.Add(entry.Definition,new TE2_ModMenu.SettingMetadata{Label=label,Scope=kind>=0?"host":"local",Original=entry.DefaultValue});return owner;
        }
        internal ModSetting(ConfigEntryBase entry,string label,int kind=-1):base(Fixture(entry,label,kind),entry,()=>MultiplayerSession.IsGuest)
        {if(kind>=0){Min=kind==0?6:0;Max=kind==0?CapacityPolicy.BackpackMaximum:CapacityPolicy.DeskMaximum;Step=6;}}
    }
}
