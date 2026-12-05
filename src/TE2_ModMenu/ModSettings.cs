using System;
using System.Collections.Generic;
using System.Globalization;
using System.Reflection;
using BepInEx.Configuration;

namespace TE2_ModMenu
{
    internal static class Authority
    {internal static bool Guest {get{return PhotonNetwork.room!=null&&!PhotonNetwork.offlineMode&&!PhotonNetwork.isMasterClient;}}}
    internal class ModSetting
    {
        internal readonly Registration Owner;
        internal readonly ConfigEntryBase Entry;
        internal string Label {get{return Owner.Localize(Metadata.LabelKey,Metadata.Label??Entry.Definition.Key);}}
        internal readonly SettingMetadata Metadata;
        private readonly Func<bool> _guest;
        internal object Pending;
        internal string Text;
        internal double Min,Max,Step;
        internal object[] Choices;
        internal bool Numeric;
        internal bool HostControlled {get{return Metadata.Scope=="host";}}
        internal bool Locked {get{return !LifecycleControl.Enabled(Owner.Id)||Metadata.ReadOnly||(HostControlled&&_guest())||Owner.Provider.ReadOnly(Entry);}}
        internal string Hint {get{return Owner.Localize(Metadata.DescriptionKey,Metadata.Hint??Entry.Description.Description)+(Locked?" 当前只读。":"")+(HostControlled?" 联机时由房主统一设置。":"")+Owner.Provider.Hint(Entry)+(HostControlled?Owner.SyncStatus:string.Empty);}}
        internal bool TextEditor {get{return Choices==null;}}
        internal bool IsDirty {get{return !Locked&&(TextEditor?Text!=Serialize(Owner.Provider.EffectiveValue(Entry)):!object.Equals(Pending,Owner.Provider.EffectiveValue(Entry)));}}
        internal ModSetting(Registration owner,ConfigEntryBase entry,Func<bool> guest=null)
        {
            Owner=owner;Entry=entry;_guest=guest??delegate{return Authority.Guest;};
            SettingMetadata metadata;if(!owner.Metadata.TryGetValue(entry.Definition,out metadata))metadata=ReadMetadata(entry);Metadata=metadata;
            Type type=entry.SettingType;
            Numeric=type==typeof(int)||type==typeof(float)||type==typeof(double)||type==typeof(long)||type==typeof(short)||type==typeof(byte)||type==typeof(decimal);
            Step=Metadata.Step??(type==typeof(float)||type==typeof(double)||type==typeof(decimal)?.1:1);
            if(type==typeof(bool))Choices=new object[]{false,true};
            else if(type.IsEnum){var values=Enum.GetValues(type);Choices=new object[values.Length];values.CopyTo(Choices,0);}
            if(Numeric){double current=Convert.ToDouble(entry.BoxedValue,CultureInfo.InvariantCulture);Min=Math.Min(0,current);Max=Math.Max(100,Math.Abs(current)*2);}
            var acceptable=entry.Description.AcceptableValues;
            if(acceptable!=null)
            {
                var min=acceptable.GetType().GetProperty("MinValue");var max=acceptable.GetType().GetProperty("MaxValue");var list=acceptable.GetType().GetProperty("AcceptableValues");
                if(Numeric&&min!=null&&max!=null){Min=Convert.ToDouble(min.GetValue(acceptable,null));Max=Convert.ToDouble(max.GetValue(acceptable,null));}
                if(list!=null){var values=list.GetValue(acceptable,null) as Array;if(values!=null){Choices=new object[values.Length];values.CopyTo(Choices,0);Numeric=false;}}
            }
            double? cap=owner.Provider.Maximum(entry);if(cap.HasValue)Max=Math.Max(Min,Math.Min(Max,cap.Value));
            Reload();
        }
        internal static SettingMetadata ReadMetadata(ConfigEntryBase entry)
        {
            var result=new SettingMetadata{Label=entry.Definition.Key,Original=entry.DefaultValue,Recommended=null};
            foreach(var tag in entry.Description.Tags)
            {
                if(tag==null)continue;
                if(tag is KeyValuePair<string,object>)
                {
                    var pair=(KeyValuePair<string,object>)tag;
                    if(pair.Key=="RecommendedValue")result.Recommended=pair.Value;
                    if(pair.Key=="OriginalValue")result.Original=pair.Value;
                    if(pair.Key=="Scope")result.Scope=Convert.ToString(pair.Value);
                    if(pair.Key=="Step")result.Step=Convert.ToDouble(pair.Value,CultureInfo.InvariantCulture);
                }
                if(tag.GetType().Name!="ConfigurationManagerAttributes")continue;
                object value=Field(tag,"Browsable");if(value is bool)result.Visible=(bool)value;
                value=Field(tag,"ReadOnly");if(value is bool)result.ReadOnly=(bool)value;
                value=Field(tag,"DispName");if(value is string)result.Label=(string)value;
                value=Field(tag,"Description");if(value is string)result.Hint=(string)value;
                value=Field(tag,"Order");if(value is int)result.Order=(int)value;
            }
            return result;
        }
        private static object Field(object value,string name){var f=value.GetType().GetField(name,BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic);return f!=null?f.GetValue(value):null;}
        private string Serialize(object value){return TomlTypeConverter.ConvertToString(value,Entry.SettingType);}
        internal void Reload(){Pending=Owner.Provider.EffectiveValue(Entry);Text=Serialize(Pending);}
        internal void Defaults(){Stage(Metadata.Original??Entry.DefaultValue);}
        internal void Recommended(){if(Metadata.Recommended!=null)Stage(Metadata.Recommended);}
        internal void Stage(object value){if(Locked)return;if(Numeric)SetNumber(Convert.ToDouble(value,CultureInfo.InvariantCulture));else Pending=value;Text=Serialize(Pending);}
        internal void Move(int direction)
        {
            if(Locked)return;
            if(Choices!=null&&Choices.Length>0){int i=Array.IndexOf(Choices,Pending);Pending=Choices[(Math.Max(0,i)+direction+Choices.Length)%Choices.Length];}
            else if(Numeric)SetNumber(Convert.ToDouble(Pending,CultureInfo.InvariantCulture)+direction*Step);
        }
        internal void AdjustWithController(int direction)
        {if(Entry.SettingType==typeof(bool))Stage(direction>0);else Move(direction);}
        internal void SetNumber(double value)
        {
            if(Locked)return;if(!Manifest.Finite(value))throw new ArgumentException("数值必须有限。");
            value=Min+Math.Round((value-Min)/Step,MidpointRounding.AwayFromZero)*Step;
            value=Math.Max(Min,Math.Min(Max,value));Pending=Convert.ChangeType(value,Entry.SettingType,CultureInfo.InvariantCulture);Text=Serialize(Pending);
        }
        internal void SetDraft(string value)
        {
            if(Locked)return;
            Text=value;
            // Keep incomplete/invalid input visible. Only a valid draft updates the slider;
            // applying the page validates again before any configuration is changed.
            if(Numeric){try{Pending=ValueToApply();}catch(ArgumentException){}catch(FormatException){}catch(OverflowException){}}
        }
        internal float Fraction {get{return Choices!=null?Choices.Length<2?0:Math.Max(0,Array.IndexOf(Choices,Pending))/(float)(Choices.Length-1):!Numeric||Max<=Min?0:(float)Math.Max(0,Math.Min(1,(Convert.ToDouble(Pending,CultureInfo.InvariantCulture)-Min)/(Max-Min)));}}
        internal string Display {get{return Pending is bool?(bool)Pending?"开":"关":Numeric?Convert.ToDouble(Pending,CultureInfo.InvariantCulture).ToString("0.###",CultureInfo.InvariantCulture):Convert.ToString(Pending,CultureInfo.InvariantCulture);}}
        internal object ValueToApply()
        {
            if(Locked)return Owner.Provider.EffectiveValue(Entry);
            object value=TextEditor?TomlTypeConverter.ConvertToValue(Text,Entry.SettingType):Pending;
            var acceptable=Entry.Description.AcceptableValues;
            if(Numeric)
            {
                double number=Convert.ToDouble(value,CultureInfo.InvariantCulture);
                if(!Manifest.Finite(number))throw new ArgumentException(Label+"必须为有限数值。");
                double? cap=Owner.Provider.Maximum(Entry);
                if(cap.HasValue&&number>cap.Value)throw new ArgumentException(Label+"超出允许范围。");
                if(Metadata.Step.HasValue)
                {
                    double origin=acceptable!=null&&acceptable.GetType().GetProperty("MinValue")!=null?Min:0;
                    double steps=(number-origin)/Step;
                    if(Math.Abs(steps-Math.Round(steps))>0.0001)throw new ArgumentException(Label+"不符合数值步长。");
                }
            }
            if(value==null||(acceptable!=null&&!acceptable.IsValid(value)))throw new ArgumentException(Label+"超出允许范围。");
            if(Entry.SettingType==typeof(KeyboardShortcut)&&((KeyboardShortcut)value).MainKey==UnityEngine.KeyCode.None&&Text!="None"&&Text!="")throw new ArgumentException("无效快捷键："+Text);
            return value;
        }
    }
    internal sealed class ModSettingsGroup
    {internal string Id,Name;internal Registration Owner;internal readonly List<ModSetting> Settings=new List<ModSetting>();}
    internal static class ModSettingsCatalog
    {
        internal static void PreserveDrafts(List<ModSettingsGroup> groups,IEnumerable<ModSetting> previous)
        {
            var entries=new Dictionary<ConfigEntryBase,ModSetting>();
            foreach(var setting in previous)entries[setting.Entry]=setting;
            foreach(var group in groups)for(int i=0;i<group.Settings.Count;i++)
            {ModSetting draft;if(entries.TryGetValue(group.Settings[i].Entry,out draft))group.Settings[i]=draft;}
        }
        internal static List<ModSettingsGroup> Read()
        {
            var groups=new List<ModSettingsGroup>();
            foreach(var owner in Catalog.Read())
            {
                if(owner.Id==MenuApi.PluginId)continue;
                var group=new ModSettingsGroup{Id=owner.Id,Name=owner.DisplayName,Owner=owner};
                foreach(var pair in owner.File)
                {
                    // A manifest lists the menu's public surface explicitly; legacy
                    // internal/orphaned keys remain intact in the user's cfg.
                    if(owner.Manifest!=null&&!owner.Metadata.ContainsKey(pair.Key))continue;
                    var setting=new ModSetting(owner,pair.Value);if(setting.Metadata.Visible)group.Settings.Add(setting);
                }
                group.Settings.Sort(delegate(ModSetting a,ModSetting b){int n=b.Metadata.Order.CompareTo(a.Metadata.Order);return n!=0?n:string.Compare(a.Entry.Definition.ToString(),b.Entry.Definition.ToString(),StringComparison.Ordinal);});
                groups.Add(group);
            }
            return groups;
        }
    }
}
