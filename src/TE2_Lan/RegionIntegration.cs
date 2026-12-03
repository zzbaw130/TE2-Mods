using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using UnityEngine;

namespace TE2_Lan
{
    internal static class RegionIntegration
    {
        internal const float LanValue = 7f;
        private static readonly FieldInfo Lookup = AccessTools.Field(typeof(PhotonRegionOptionSelector), "m_LookupTable");
        private static readonly FieldInfo Selector = AccessTools.Field(typeof(PhotonRegionOptionItem), "m_Option");
        private static readonly FieldInfo Initial = AccessTools.Field(typeof(BaseOptionItem), "m_InitialValue");
        private static readonly FieldInfo Current = AccessTools.Field(typeof(BaseOptionItem), "m_CurrentValue");
        private static readonly FieldInfo Dirty = AccessTools.Field(typeof(BaseOptionItem), "m_bDirty");
        private static readonly FieldInfo Options = AccessTools.Field(typeof(OptionsSettingsMenu), "m_Options");
        private static PhotonRegionOptionSelector.LookupData[] original;
        internal static void Install()
        {
            if (original != null) return;
            original = (PhotonRegionOptionSelector.LookupData[])Lookup.GetValue(null);
            var values = new PhotonRegionOptionSelector.LookupData[original.Length + 1];
            Array.Copy(original, values, original.Length);
            // Virtual UI value only. It is never assigned to PhotonRegion or GlobalSave.
            values[original.Length] = new PhotonRegionOptionSelector.LookupData(LanValue, (CloudRegionCode)250, "Text.UI.AutomaticRegion");
            Lookup.SetValue(null, values);
        }
        internal static void Uninstall()
        {
            if (original == null) return;
            // The game's selector.m_TheOption field is not populated by OptionsSettingsMenu.
            // Read its actual option array, including inactive tabs, before removing the UI value.
            foreach (var item in ExistingItems()) item.Initialise();
            foreach (var selector in Resources.FindObjectsOfTypeAll<PhotonRegionOptionSelector>())
            {
                if (selector == null || !selector.gameObject.scene.IsValid()) continue;
                // Clear both pending and initial virtual values before native OnApply is restored.
                // This also covers the inactive region tab while ModMenu is visible.
                if (selector.m_CurrentIndex >= original.Length) selector.SetFromRegion(NetConnectAndJoinRoom.PhotonRegion);
            }
            Lookup.SetValue(null, original);
            original = null;
        }
        internal static void RefreshExisting()
        {
            foreach (var item in ExistingItems()) item.Initialise();
        }
        private static IEnumerable<PhotonRegionOptionItem> ExistingItems()
        {
            foreach (var menu in Resources.FindObjectsOfTypeAll<OptionsSettingsMenu>())
            {
                if (menu == null || !menu.gameObject.scene.IsValid()) continue;
                var options = Options.GetValue(menu) as BaseOptionItem[];
                if (options == null) continue;
                foreach (var option in options)
                {
                    var item = option as PhotonRegionOptionItem;
                    if (item != null) yield return item;
                }
            }
        }
        internal static void Initialise(PhotonRegionOptionItem item)
        {
            if (!Plugin.Instance.LanMode.Value) return;
            MarkApplied(item, LanValue);
            var selector = (PhotonRegionOptionSelector)Selector.GetValue(item);
            if (selector != null) selector.SetFromOptionsSettingValue(LanValue);
        }
        internal static void Label(PhotonRegionOptionSelector selector)
        {
            if (selector.GetCurrent().m_OptionValue == LanValue && selector.m_UIObject != null)
                selector.m_UIObject.SetNonLocalizedText(Plugin.Text("Region.Lan"));
        }
        private static void MarkApplied(PhotonRegionOptionItem item, float value)
        {
            Initial.SetValue(item, value);
            Current.SetValue(item, value);
            Dirty.SetValue(item, false);
        }
        internal static bool Apply(PhotonRegionOptionItem item)
        {
            var selector = (PhotonRegionOptionSelector)Selector.GetValue(item);
            if (selector == null) return true;
            bool lan = selector.GetCurrent().m_OptionValue == LanValue;
            var plugin = Plugin.Instance;
            if (Plugin.InOnlineRoom && lan != plugin.LanMode.Value)
            {
                Plugin.ShowMessage(Plugin.Text("Error.InRoom"));
                item.ResetToInitialValue();
                return false;
            }
            try { plugin.SelectMode(lan); }
            catch (Exception error)
            {
                plugin.LanMode.Value = false;
                plugin.Runtime.Disable();
                Plugin.ShowMessage(Plugin.Text("Error.Start") + "\n" + error.Message);
                item.ResetToInitialValue();
                return false;
            }
            if (!lan) return true; // Official regions use the original apply and persistence, unchanged.
            // Only the two bookkeeping fields and dirty flag from BaseOptionItem.OnApply are needed.
            // Do not call the native save path: 7 has no meaning when the mod is removed.
            MarkApplied(item, LanValue);
            return false;
        }
    }
    internal static class RegionPatches
    {
        [HarmonyPostfix, HarmonyPatch(typeof(PhotonRegionOptionItem), "Initialise")]
        private static void Initialise(PhotonRegionOptionItem __instance) { RegionIntegration.Initialise(__instance); }
        [HarmonyPrefix, HarmonyPatch(typeof(PhotonRegionOptionItem), "OnApply")]
        private static bool Apply(PhotonRegionOptionItem __instance) { return RegionIntegration.Apply(__instance); }
        [HarmonyPostfix, HarmonyPatch(typeof(PhotonRegionOptionSelector), "SetFromRegion")]
        private static void Label(PhotonRegionOptionSelector __instance) { RegionIntegration.Label(__instance); }
        [HarmonyPostfix, HarmonyPatch(typeof(PhotonRegionOptionSelector), "SetFromOptionsSettingValue")]
        private static void LabelValue(PhotonRegionOptionSelector __instance) { RegionIntegration.Label(__instance); }
        [HarmonyPostfix, HarmonyPatch(typeof(PhotonRegionOptionSelector), "SelectPrevious")]
        private static void LabelPrevious(PhotonRegionOptionSelector __instance) { RegionIntegration.Label(__instance); }
        [HarmonyPostfix, HarmonyPatch(typeof(PhotonRegionOptionSelector), "SelectNext")]
        private static void LabelNext(PhotonRegionOptionSelector __instance) { RegionIntegration.Label(__instance); }
    }
}
