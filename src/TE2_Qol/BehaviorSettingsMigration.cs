using System;
using System.Globalization;
using System.IO;
using BepInEx.Configuration;
namespace TE2_Qol
{
    internal sealed class BehaviorSettingsMigration
    {
        private bool? _walking;
        internal static BehaviorSettingsMigration Capture(string ownPath,string directory)
        {
            var result=new BehaviorSettingsMigration();string raw;int version;
            if(Read(ownPath,"兼容","操作体验配置迁移版本",out raw)&&int.TryParse(raw,out version)&&version>=1)return result;
            // The current framework value wins over stale QoL/KeyboardTweak
            // orphan entries. After the first migration only QoL owns the values.
            foreach(string file in new[]{Path.Combine(directory,"TE2_ModMenu.cfg"),Path.Combine(directory,"te2_KeyboardTweak.cfg"),ownPath})
            {
                bool walking;
                if(!result._walking.HasValue&&Read(file,"操作","随身界面允许移动",out raw)&&bool.TryParse(raw,out walking))result._walking=walking;

            }
            return result;
        }
        internal void Apply(ConfigEntry<bool> walking,ConfigEntry<int> version)
        {
            if(version.Value>=1)return;
            bool save=Plugin.Cfg.SaveOnConfigSet;Plugin.Cfg.SaveOnConfigSet=false;
            try{if(_walking.HasValue)walking.Value=_walking.Value;version.Value=1;}
            finally{Plugin.Cfg.SaveOnConfigSet=save;}
        }
        private static bool Read(string path,string section,string key,out string value)
        {
            value=null;if(!File.Exists(path))return false;bool inside=false;
            foreach(string source in File.ReadAllLines(path))
            {
                string line=source.Trim();if(line.StartsWith("[")){inside=line=="["+section+"]";continue;}
                if(!inside||line.StartsWith("#")||line.StartsWith(";"))continue;int equals=line.IndexOf('=');
                if(equals>0&&line.Substring(0,equals).Trim()==key){value=line.Substring(equals+1).Trim();return true;}
            }
            return false;
        }
    }
}
