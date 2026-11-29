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
        internal string Hint { get { return Entry.Description.Description; } }
        internal bool IsDirty
        {
            get { return TextEditor ? Text != Entry.GetSerializedValue() : !object.Equals(Pending, Entry.BoxedValue); }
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
            Pending = Entry.BoxedValue; Text = Entry.GetSerializedValue();
            if (CapacityKind >= 0) SetNumber(Convert.ToDouble(Pending, CultureInfo.InvariantCulture));
        }
        internal void Defaults()
        {
            Pending = Entry.DefaultValue;
            Text = TomlTypeConverter.ConvertToString(Pending, Entry.SettingType);
        }
        internal void Move(int direction)
        {
            if (Choices != null && Choices.Length > 0)
            {
                int index = Array.IndexOf(Choices, Pending);
                Pending = Choices[(Math.Max(0, index) + direction + Choices.Length) % Choices.Length];
            }
            else if (Numeric) SetNumber(Convert.ToDouble(Pending, CultureInfo.InvariantCulture) + direction * Step);
        }
        internal void SetNumber(double value)
        {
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
            object value = TextEditor ? TomlTypeConverter.ConvertToValue(Text, Entry.SettingType) : Pending;
            var acceptable = Entry.Description.AcceptableValues;
            if (acceptable != null && !acceptable.IsValid(value)) throw new ArgumentException(Label + "超出允许范围。");
            return value;
        }
    }

    internal sealed class ModSettingsGroup
    {
        internal string Name;
        internal readonly List<ModSetting> Settings = new List<ModSetting>();
    }

    internal static class ModSettingsCatalog
    {
        internal static List<ModSettingsGroup> Read()
        {
            var groups = new List<ModSettingsGroup>();
            var own = new ModSettingsGroup { Name = "TE2_QoL" };
            own.Settings.Add(new ModSetting(Plugin.BackpackSlots, "背包容量", 0));
            own.Settings.Add(new ModSetting(Plugin.DeskDrawerSlots, "工作台容量", 2));
            own.Settings.Add(new ModSetting(Plugin.DeskHiddenSlots, "隐藏隔间容量", 1));
            own.Settings.Add(new ModSetting(Plugin.DefaultDeskTab, "默认工作台tab"));
            own.Settings.Add(new ModSetting(Plugin.MultiTabLeftClick, "多tab左键优化"));
            own.Settings.Add(new ModSetting(Plugin.CraftOpacity, "制作项不透明度") { Step=CraftOpacityPolicy.Step });
            own.Settings.Add(new ModSetting(Plugin.CraftHighlight, "可制作项绿色高亮"));
            own.Settings.Add(new ModSetting(Plugin.MapZoomStep, "地图滚轮缩放步长"));
            groups.Add(own);
            var plugins = new List<PluginInfo>(Chainloader.PluginInfos.Values);
            plugins.Sort(delegate(PluginInfo a, PluginInfo b) { return string.Compare(a.Metadata.Name, b.Metadata.Name, StringComparison.OrdinalIgnoreCase); });
            for (int i = 0; i < plugins.Count; i++)
            {
                var info = plugins[i];
                if (info.Instance == null || info.Metadata.GUID == "com.trisoil.esc2tweaks") continue;
                var group = new ModSettingsGroup { Name = info.Metadata.Name };
                foreach (var pair in info.Instance.Config)
                    group.Settings.Add(new ModSetting(pair.Value, pair.Key.Section + " / " + pair.Key.Key));
                groups.Add(group);
            }
            return groups;
        }
    }
}
