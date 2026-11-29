using System;
using System.Collections.Generic;
using System.Globalization;
using BepInEx;
using BepInEx.Bootstrap;
using BepInEx.Configuration;

namespace TE2_Qol
{
    // 编辑中的值不写 ConfigEntry，只有“应用”才提交。
    internal sealed class ModSetting
    {
        internal readonly ConfigEntryBase Entry;
        internal readonly string Label;
        internal readonly int CapacityKind;
        internal object Pending;
        internal string Text;
        internal double Min, Max, Step;
        internal object[] Choices;
        internal bool Numeric;
        internal bool HostControlled {get {return MultiplayerSession.IsHostControlled(Entry);}}
        internal bool Locked {get {return HostControlled&&MultiplayerSession.IsGuest;}}
        internal string Hint { get { return Entry.Description.Description+(Locked?" 联机时由房主统一设置，当前只读。":string.Empty); } }
        internal bool IsDirty
        {
            get { return !Locked&&(TextEditor ? Text != Entry.GetSerializedValue() : !object.Equals(Pending, MultiplayerSession.SettingValue(Entry))); }
        }
        internal bool TextEditor { get { return !Numeric && Choices == null; } }

        internal ModSetting(ConfigEntryBase entry, string label, int capacityKind = -1)
        {
            Entry = entry; Label = label; CapacityKind = capacityKind;
            Type type = entry.SettingType;
            Numeric = type == typeof(int) || type == typeof(float) || type == typeof(double)
                || type == typeof(long) || type == typeof(short) || type == typeof(byte) || type == typeof(decimal);
            if (capacityKind >= 0)
            {
                Min = capacityKind == 0 ? 6 : 0;
                Max = capacityKind == 0 ? CapacityPolicy.BackpackMaximum : CapacityPolicy.DeskMaximum;
                Step = CapacityPolicy.Columns;
            }
            else if (type == typeof(bool)) Choices = new object[] { false, true };
            else if (type.IsEnum)
            {
                Array values = Enum.GetValues(type); Choices = new object[values.Length];
                values.CopyTo(Choices, 0);
            }
            else if (Numeric)
            {
                double current = Convert.ToDouble(entry.BoxedValue, CultureInfo.InvariantCulture);
                Min = Math.Min(0, current); Max = Math.Max(100, Math.Abs(current) * 2);
                Step = type == typeof(float) || type == typeof(double) || type == typeof(decimal) ? 0.1 : 1;
            }
            var acceptable = entry.Description.AcceptableValues;
            if (acceptable != null && capacityKind < 0)
            {
                var rangeMin = acceptable.GetType().GetProperty("MinValue");
                var rangeMax = acceptable.GetType().GetProperty("MaxValue");
                var list = acceptable.GetType().GetProperty("AcceptableValues");
                if (rangeMin != null && rangeMax != null && Numeric)
                {
                    Min = Convert.ToDouble(rangeMin.GetValue(acceptable, null), CultureInfo.InvariantCulture);
                    Max = Convert.ToDouble(rangeMax.GetValue(acceptable, null), CultureInfo.InvariantCulture);
                }
                if (list != null)
                {
                    Array values = list.GetValue(acceptable, null) as Array;
                    if (values != null)
                    {
                        Choices = new object[values.Length]; values.CopyTo(Choices, 0); Numeric = false;
                    }
                }
            }
            Reload();
        }

        internal void Reload()
        {
            Pending = MultiplayerSession.SettingValue(Entry); Text = Entry.GetSerializedValue();
            if (CapacityKind >= 0&&!Locked) SetNumber(Convert.ToDouble(Pending, CultureInfo.InvariantCulture));
        }
        internal void Defaults()
        {
            if(Locked)return;
            Pending = Entry.DefaultValue;
            Text = TomlTypeConverter.ConvertToString(Pending, Entry.SettingType);
        }
        internal void Move(int direction)
        {
            if(Locked)return;
            if (Choices != null && Choices.Length > 0)
            {
                int index = Array.IndexOf(Choices, Pending);
                Pending = Choices[(Math.Max(0, index) + direction + Choices.Length) % Choices.Length];
            }
            else if (Numeric) SetNumber(Convert.ToDouble(Pending, CultureInfo.InvariantCulture) + direction * Step);
        }
        internal void SetNumber(double value)
        {
            if(Locked)return;
            if (CapacityKind >= 0) value = Math.Round(value / Step, MidpointRounding.AwayFromZero) * Step;
            value = Math.Max(Min, Math.Min(Max, value));
            Pending = Convert.ChangeType(value, Entry.SettingType, CultureInfo.InvariantCulture);
        }
        internal float Fraction
        {
            get
            {
                if (Choices != null) return Choices.Length < 2 ? 0 : Math.Max(0, Array.IndexOf(Choices, Pending)) / (float)(Choices.Length - 1);
                if (!Numeric || Max <= Min) return 0;
                return (float)Math.Max(0, Math.Min(1, (Convert.ToDouble(Pending, CultureInfo.InvariantCulture) - Min) / (Max - Min)));
            }
        }
        internal string Display
        {
            get
            {
                if (Pending is bool) return (bool)Pending ? "开" : "关";
                return Numeric ? Convert.ToDouble(Pending, CultureInfo.InvariantCulture).ToString("0.###", CultureInfo.InvariantCulture) : Convert.ToString(Pending, CultureInfo.InvariantCulture);
            }
        }
        internal object ValueToApply()
        {
            if(Locked)return MultiplayerSession.SettingValue(Entry);
            object value = TextEditor ? TomlTypeConverter.ConvertToValue(Text, Entry.SettingType) : Pending;
            var acceptable = Entry.Description.AcceptableValues;
            if (acceptable != null && !acceptable.IsValid(value)) throw new ArgumentException(Label + "超出允许范围。");
            return value;
        }
    }

    internal sealed class ModSettingsGroup
    {
        internal string Id;
        internal string Name;
        internal readonly List<ModSetting> Settings = new List<ModSetting>();
    }

    internal static class QoLSettingsPresets
    {
        // 仅填入待应用值；沿用原有应用、缩容和离开页面时的确认流程。
        internal static bool Stage(ModSetting setting,bool recommended)
        {
            if(setting.Locked)return false;
            var entry=setting.Entry;object value;
            if(object.ReferenceEquals(entry,Plugin.BackpackSlots))value=recommended?12d:6d;
            else if(object.ReferenceEquals(entry,Plugin.DeskDrawerSlots))value=recommended?6d:12d;
            else if(object.ReferenceEquals(entry,Plugin.DeskHiddenSlots))value=recommended?12d:6d;
            else if(object.ReferenceEquals(entry,Plugin.DefaultDeskTab))value=recommended?DeskDefaultTab.隐藏隔间:DeskDefaultTab.工作台;
            else if(object.ReferenceEquals(entry,Plugin.SharePlayerDesks))value=recommended;
            else if(object.ReferenceEquals(entry,Plugin.AlwaysHud)||object.ReferenceEquals(entry,Plugin.LeftClickOptimization))value=recommended;
            else if(object.ReferenceEquals(entry,Plugin.CraftOpacity))value=recommended?.4f:CraftOpacityPolicy.Minimum;
            else if(object.ReferenceEquals(entry,Plugin.CraftHighlight))value=recommended;
            else if(object.ReferenceEquals(entry,Plugin.PotatoReductionSeconds))value=recommended?60:10;
            else if(object.ReferenceEquals(entry,Plugin.DeskSearchRate))value=recommended?.2f:1f;
            else if(object.ReferenceEquals(entry,Plugin.MovementRate))value=recommended?1.25f:1f;
            else
            {
                // Other plugins may expose preset metadata without giving this
                // settings UI ownership of their configuration or behavior.
                bool tagged=false;value=entry.DefaultValue;
                foreach(var tag in entry.Description.Tags)if(tag is KeyValuePair<string,object>)
                {var preset=(KeyValuePair<string,object>)tag;if(preset.Key=="RecommendedValue"){if(recommended)value=preset.Value;tagged=true;break;}}
                if(!tagged)return false;
            }
            if(setting.Numeric)setting.SetNumber(Convert.ToDouble(value,CultureInfo.InvariantCulture));
            else setting.Pending=value;
            return true;
        }
    }

    internal static class ModSettingsCatalog
    {
        internal static List<ModSettingsGroup> Read()
        {
            var groups = new List<ModSettingsGroup>();
            var own = new ModSettingsGroup { Name = "TE2_QoL",Id="com.trisoil.esc2tweaks" };
            own.Settings.Add(new ModSetting(Plugin.BackpackSlots, "背包容量", 0));
            own.Settings.Add(new ModSetting(Plugin.BackpackHudDisplay, "背包HUD展示方式"));
            own.Settings.Add(new ModSetting(Plugin.AlwaysHud,"背包HUD始终显示"));
            own.Settings.Add(new ModSetting(Plugin.DeskDrawerSlots, "工作台容量", 2));
            own.Settings.Add(new ModSetting(Plugin.DeskHiddenSlots, "隐藏隔间容量", 1));
            own.Settings.Add(new ModSetting(Plugin.DefaultDeskTab, "默认工作台tab"));
            own.Settings.Add(new ModSetting(Plugin.LeftClickOptimization,"多tab左键优化"));
            own.Settings.Add(new ModSetting(Plugin.SharePlayerDesks, "玩家工作台共享"));
            own.Settings.Add(new ModSetting(Plugin.CraftOpacity, "制作项不透明度") { Step=CraftOpacityPolicy.Step });
            own.Settings.Add(new ModSetting(Plugin.CraftHighlight, "可制作项绿色高亮"));
            own.Settings.Add(new ModSetting(Plugin.PotatoReductionSeconds, "削土豆时间减少") { Step=InteractionTimingPolicy.PotatoStep });
            own.Settings.Add(new ModSetting(Plugin.DeskSearchRate, "工作台搜索速率") { Step=InteractionTimingPolicy.DeskStep });
            own.Settings.Add(new ModSetting(Plugin.MovementRate, "移动速率") { Step=InteractionTimingPolicy.MovementStep });
            groups.Add(own);
            var plugins = new List<PluginInfo>(Chainloader.PluginInfos.Values);
            plugins.Sort(delegate(PluginInfo a, PluginInfo b) { return string.Compare(a.Metadata.Name, b.Metadata.Name, StringComparison.OrdinalIgnoreCase); });
            for (int i = 0; i < plugins.Count; i++)
            {
                var info = plugins[i];
                if (info.Instance == null || info.Metadata.GUID == "com.trisoil.esc2tweaks") continue;
                var group = new ModSettingsGroup { Name = info.Metadata.Name,Id=info.Metadata.GUID };
                foreach (var pair in info.Instance.Config)
                    group.Settings.Add(new ModSetting(pair.Value, pair.Key.Section + " / " + pair.Key.Key));
                groups.Add(group);
            }
            return groups;
        }
    }
}
