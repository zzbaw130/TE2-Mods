using System;
using System.Collections.Generic;
using System.IO;
using BepInEx.Configuration;
using Rewired;
using UnityEngine;
namespace TE2_ModMenu
{
    public sealed class KeyBinding
    {
        public KeyCode Key {get;internal set;}public ModifierKeyFlags Modifiers {get;internal set;}
        internal KeyBinding(KeyCode key,ModifierKeyFlags modifiers=ModifierKeyFlags.None){Key=key;Modifiers=modifiers;}
        internal string Serialize(){return ((int)Key)+":"+((int)Modifiers);}
        internal static KeyBinding Parse(string text)
        {var parts=text.Split(':');int key,mods;if(parts.Length!=2||!int.TryParse(parts[0],out key)||!int.TryParse(parts[1],out mods)||!Enum.IsDefined(typeof(KeyCode),key))return new KeyBinding(KeyCode.None);return new KeyBinding((KeyCode)key,(ModifierKeyFlags)mods);}
        public bool Down {get{return Key!=KeyCode.None&&Input.GetKeyDown(Key)&&ModifiersHeld();}}
        public bool Held {get{return Key!=KeyCode.None&&Input.GetKey(Key)&&ModifiersHeld();}}
        public bool Up {get{return Key!=KeyCode.None&&Input.GetKeyUp(Key);}}
        public bool ModifiersHeld()
        {
            if(Modifiers==ModifierKeyFlags.None)return true;
            // Rewired exposes flags for left/right/either modifier. Capture uses
            // its own keyboard API so these flags match native ElementAssignment.
            var current=CurrentModifiers();
            return (current&Modifiers)==Modifiers;
        }
        internal static ModifierKeyFlags CurrentModifiers()
        {
            ModifierKeyFlags flags=ModifierKeyFlags.None;
            foreach(var key in ModifierKeys)
                if(Input.GetKey(key))flags|=Rewired.Keyboard.KeyCodeToModifierKeyFlags(key);
            return flags;
        }
        private static readonly KeyCode[] ModifierKeys={KeyCode.LeftControl,KeyCode.RightControl,KeyCode.LeftShift,KeyCode.RightShift,KeyCode.LeftAlt,KeyCode.RightAlt,KeyCode.LeftCommand,KeyCode.RightCommand};
        public override string ToString()
        {
            if(Key==KeyCode.None)return "未绑定";
            string name=Key.ToString();if(Key==KeyCode.Mouse0)name="LeftMouseButton";else if(Key==KeyCode.Mouse1)name="RightMouseButton";else if(Key==KeyCode.Mouse2)name="MouseButton3";else if(name=="Escape")name="ESC";
            string prefix=string.Empty;
            if(Modifiers!=ModifierKeyFlags.None){var parts=Modifiers.ToString().Split(',');for(int i=0;i<parts.Length;i++)parts[i]=Localization.GetPCInputTranslation(parts[i].Trim());prefix=string.Join(" + ",parts)+" + ";}
            return prefix+Localization.GetPCInputTranslation(name);
        }
    }
    internal static class BindingStore
    {
        private static ConfigFile _file;
        private static readonly Dictionary<string,ConfigEntry<string>> Entries=new Dictionary<string,ConfigEntry<string>>();
        private sealed class Effective {internal string Raw;internal KeyCode Original;internal ModifierKeyFlags Modifiers;internal KeyBinding Value;}
        private static readonly Dictionary<string,Effective> Cache=new Dictionary<string,Effective>();
        private static readonly Dictionary<KeyCode,KeyBinding> Defaults=new Dictionary<KeyCode,KeyBinding>();
        internal static int Revision;
        private static ConfigEntry<int> _gamePresetVersion;private static bool _gamePresetChecked;
        internal static void Initialize(ConfigFile file)
        {
            _file=file;_file.SaveOnConfigSet=false;
            ControllerBindingStore.Initialize(file);
            _gamePresetVersion=_file.Bind("兼容","游戏默认键位版本",0,"一次性迁移用户指定的游戏界面键位；不重置其他页面。");_gamePresetChecked=false;
            // ConfigFile keeps definitions from unopened interfaces as orphaned
            // entries. Bind those keys too, so migration preserves stored contexts
            // even when their settings page has not been visited.
            if(!File.Exists(file.ConfigFilePath))return;
            bool section=false;
            foreach(string raw in File.ReadAllLines(file.ConfigFilePath))
            {
                string line=raw.Trim();if(line.StartsWith("[")){section=line=="[界面绑定]";continue;}
                if(!section||line.StartsWith("#"))continue;int equals=line.IndexOf('=');if(equals<=0)continue;
                string id=line.Substring(0,equals).Trim();if(id.Length>0)Entry(id);
            }
        }
        internal static void ApplyGameDefaults()
        {
            if(_gamePresetChecked||_file==null||!ReInput.isReady||ReInput.mapping.Actions.Count==0)return;
            _gamePresetChecked=true;if(_gamePresetVersion.Value>=2)return;
            bool initial=_gamePresetVersion.Value<1;
            foreach(var entry in Entries){var parts=entry.Key.Split('/');int actionId;
                if(parts.Length!=7||parts[0]!="游戏"||!int.TryParse(parts[4],out actionId))continue;
                var action=ReInput.mapping.GetAction(actionId);if(action!=null&&(initial&&BindingGroups.HasGameDefault(action.name)||action.name=="UI_Drop"))entry.Value.Value="native";
            }
            _gamePresetVersion.Value=2;Cache.Clear();Revision++;_file.Save();
        }
        internal static string Id(string context,ControllerMap map,int action,Pole pole,int slot)
        {return BindingPolicy.Normalize(context)+"/"+map.categoryId+"/"+map.layoutId+"/"+map.controllerType+"/"+action+"/"+pole+"/"+slot;}
        private static ConfigEntry<string> Entry(string id)
        {ConfigEntry<string> entry;if(!Entries.TryGetValue(id,out entry)){entry=_file.Bind("界面绑定",id,"inherit","inherit=继承游戏绑定；0:0=未绑定。可在游戏按键设置中编辑。");Entries.Add(id,entry);}return entry;}
        internal static KeyBinding Get(string id,KeyBinding original,string context,string action)
        {
            string value=Raw(id);Effective effective;
            if(Cache.TryGetValue(id,out effective)&&effective.Raw==value&&effective.Original==original.Key&&effective.Modifiers==original.Modifiers)return effective.Value;
            var result=BindingGroups.Effective(action,original,value,context,id);
            Cache[id]=new Effective{Raw=value,Original=original.Key,Modifiers=original.Modifiers,Value=result};return result;
        }
        internal static bool Known(string id){return Entries.ContainsKey(id);}
        internal static string[] Ids(){var ids=new List<string>(Entries.Keys);return ids.ToArray();}
        internal static string Raw(string id)
        {
            var entry=Entry(id);if(entry.Value!="inherit")return entry.Value;
            if(!id.StartsWith(BindingPolicy.SelfContext+"/")&&!id.StartsWith(BindingPolicy.InteractionContext+"/")&&!id.StartsWith("小游戏/"))return entry.Value;
            int slash=id.IndexOf('/');if(slash<0)return entry.Value;string group=id.Substring(0,slash),suffix=id.Substring(slash);
            var aliases=group==BindingPolicy.SelfContext?new[]{"制作","档案","日志"}:group=="小游戏"?new[]{"MiniGames"}:null;
            if(aliases!=null)foreach(var alias in aliases){ConfigEntry<string> old;if(Entries.TryGetValue(alias+suffix,out old)&&old.Value!="inherit"){entry.Value=old.Value;return entry.Value;}}
            if(group==BindingPolicy.InteractionContext)
            {
                ConfigEntry<string> desk;if(Entries.TryGetValue("交互/Desk"+suffix,out desk)&&desk.Value!="inherit"){entry.Value=desk.Value;return entry.Value;}
                foreach(var key in new List<string>(Entries.Keys))if(key.StartsWith("交互/")&&key.EndsWith(suffix)&&key!=id&&Entries[key].Value!="inherit"){entry.Value=Entries[key].Value;return entry.Value;}
            }
            return entry.Value;
        }
        internal static void Set(string id,string value){Entry(id).Value=value;Revision++;}
        internal static void Save(){_file.Save();}
        internal static KeyBinding Capture(KeyCode code)
        {return new KeyBinding(code,code>=KeyCode.Mouse0&&code<=KeyCode.Mouse6?ModifierKeyFlags.None:KeyBinding.CurrentModifiers());}
    }
}
