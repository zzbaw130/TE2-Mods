using System;
using System.Collections.Generic;
using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using HarmonyLib;
using UnityEngine;

namespace TE2_Qol
{
    [BepInPlugin("com.trisoil.esc2tweaks", "TE2_Qol", "1.1.1")]
    public class Plugin : BaseUnityPlugin
    {
        internal static ManualLogSource Log;
        internal static ConfigFile Cfg;

        internal static ConfigEntry<int> BackpackSlots;
        internal static ConfigEntry<int> DeskHiddenSlots;
        internal static ConfigEntry<int> CraftRows;
        internal static ConfigEntry<float> PanelSpace;
        internal static ConfigEntry<int> CellMax;
        internal static ConfigEntry<bool> Verbose;
        internal static ConfigEntry<bool> EnableModTab;
        internal static ConfigEntry<bool> SkipIntro;



        /// <summary>背包容量：强制 10 的倍数（10~100）。</summary>
        internal static int BackpackCapacity()
        {
            int raw = BackpackSlots.Value;
            int rounded = Mathf.RoundToInt(raw / 10f) * 10;
            return Mathf.Clamp(rounded, 10, 100);
        }

        private void Awake()
        {
            Log = Logger;
            Cfg = Config;

            BackpackSlots = Config.Bind("容量", "背包格数", 20,
                "背包总格数，必须是 10 的倍数（HUD 一行 8 格，C 页一行 8 格）。");
            DeskHiddenSlots = Config.Bind("容量", "工作台隐藏格数", 12,
                "自己工作台隐藏夹层的格数（原版 6），默认两行六列共 12 格。");
            CraftRows = Config.Bind("容量", "制作页显示行数", 5,
                "C 页右侧物品栏一次显示几行。");
            Verbose = Config.Bind("调试", "详细日志", true, "输出补丁命中细节。");
            EnableModTab = Config.Bind("调试", "启用模组页签", true,
                "在帮助与选项里加入模组配置页签，点击应用后保存并实时更新容量。");
            PanelSpace = Config.Bind("调试", "界面间距", 16f, "C 页右侧面板与星级/制作页/屏幕之间的间距，热键重建后生效。");
            CellMax = Config.Bind("调试", "格子最大边长", 122, "C 页格子边长上限，热键重建后生效。");
            SkipIntro = Config.Bind("启动", "跳过开场动画", true,
                "跳过法律声明、Logo 视频与厂商面板，直接进入主界面。");

            // 每个补丁类单独注册：任何一个失败都不影响其余功能
            ApplyPatches(typeof(CapacityPatches));
            ApplyPatches(typeof(UiPatches));
            ApplyPatches(typeof(PagingPatches));
            ApplyPatches(typeof(ModTabPatches));
            ApplyPatches(typeof(BootFlowPatches));
            Log.LogInfo("TE2_Qol 1.1.1 loaded.");
        }

        internal static void ApplyPatches(Type patchClass)
        {
            try
            {
                Harmony.CreateAndPatchAll(patchClass);
                Log.LogInfo("[patch] ok: " + patchClass.Name);
            }
            catch (Exception e)
            {
                Log.LogError("[patch] FAILED: " + patchClass.Name + " -> " + e.Message);
            }
        }
    }

    internal static class CapacityPatches
    {
        [HarmonyPostfix]
        [HarmonyPatch(typeof(ItemContainer), "Awake")]
        private static void Awake_Postfix(ItemContainer __instance)
        {
            if (__instance == null)
            {
                return;
            }
            var t = __instance.m_ContainerType;
            if (t == ItemContainer.ItemContainerType.Inmate || t == ItemContainer.ItemContainerType.Guard)
            {
                __instance.m_MaxSize = Plugin.BackpackCapacity();
            }
        }
    }

    internal static class UiPatches
    {
        [HarmonyPrefix]
        [HarmonyPatch(typeof(PlayerInventoryMenu), "SingleTimeInitialize")]
        private static void PlayerInventoryMenu_Prefix(PlayerInventoryMenu __instance)
        {
            SlotExpander.Expand(__instance.transform, InventoryPaging.SlotsPerPage, "PlayerInventoryMenu");
        }

        [HarmonyPrefix]
        [HarmonyPatch(typeof(PlayerInventoryHUD), "SingleTimeInitialize")]
        private static void PlayerInventoryHUD_Prefix(PlayerInventoryHUD __instance)
        {
            var parent = Traverse.Create(__instance).Field("m_ExpandParent").GetValue<GameObject>();
            if (parent != null)
            {
                SlotExpander.Expand(parent.transform, HudPaging.SlotsPerPage, "PlayerInventoryHUD");
            }
        }

        [HarmonyPrefix]
        [HarmonyPatch(typeof(DeskMenu), "SingleTimeInitialize")]
        private static void DeskMenu_Prefix(DeskMenu __instance)
        {
            var parent = Traverse.Create(__instance).Field("m_HiddenCompartementParent").GetValue<GameObject>();
            if (parent != null)
            {
                SlotExpander.Expand(parent.transform, Plugin.DeskHiddenSlots.Value, "DeskMenu.hidden");
            }
        }

        [HarmonyPostfix]
        [HarmonyPatch(typeof(DeskMenu), "SingleTimeInitialize")]
        private static void DeskMenu_Postfix(DeskMenu __instance)
        {
            DeskLayout.Apply(__instance, "init");
        }

        [HarmonyPostfix]
        [HarmonyPatch(typeof(DeskMenu), "Show")]
        private static void DeskMenu_Show(DeskMenu __instance)
        {
            try
            {
                var container = Traverse.Create(__instance).Field("m_HiddenCompContainer").GetValue<ItemContainer>();
                int want = Plugin.DeskHiddenSlots.Value;

                if (container != null && want > container.m_MaxHiddenSize)
                {
                    container.m_MaxHiddenSize = want;
                    var parent = Traverse.Create(__instance).Field("m_HiddenCompartementParent").GetValue<GameObject>();
                    if (parent != null)
                    {
                        SlotExpander.Expand(parent.transform, want, "DeskMenu.show");
                    }
                    __instance.RefreshAllSlotsWithCurrentContainer();
                    var arr = Traverse.Create(__instance).Field("m_HiddenItems").GetValue<InventoryItem[]>();
                    Plugin.Log.LogInfo(string.Format("[desk] hidden capacity: want={0} containerMax={1} uiSlots={2}",
                        want, container.m_MaxHiddenSize, arr != null ? arr.Length : -1));
                }

                DeskLayout.Apply(__instance, "show");
            }
            catch (Exception e)
            {
                Plugin.Log.LogError("[desk] show patch failed: " + e);
            }
        }

        // 隐藏夹层容器在切页时才赋值，这里才是设置容量的正确时机
        [HarmonyPrefix]
        [HarmonyPatch(typeof(DeskMenu), "PopulateHiddenCompartementWithItemContainer")]
        private static void HiddenPopulate_Prefix(DeskMenu __instance, ref ItemContainer container)
        {
            if (container == null)
            {
                return;
            }
            int want = Plugin.DeskHiddenSlots.Value;
            container.m_MaxHiddenSize = want;

            var parent = Traverse.Create(__instance).Field("m_HiddenCompartementParent").GetValue<GameObject>();
            if (parent != null)
            {
                SlotExpander.Expand(parent.transform, want, "DeskMenu.hiddenPopulate");
            }
            var arr = Traverse.Create(__instance).Field("m_HiddenItems").GetValue<InventoryItem[]>();
            Plugin.Log.LogInfo(string.Format("[desk] hidden populate: capacity={0} uiSlots={1}",
                container.m_MaxHiddenSize, arr != null ? arr.Length : -1));
        }

        [HarmonyPostfix]
        [HarmonyPatch(typeof(DeskMenu), "PopulateHiddenCompartementWithItemContainer")]
        private static void HiddenPopulate_Postfix(DeskMenu __instance)
        {
            DeskLayout.Apply(__instance, "hiddenPopulate");
        }

        [HarmonyPostfix]
        [HarmonyPatch(typeof(BaseMenuBehaviour), "Show")]
        private static void MenuShow_Dump(BaseMenuBehaviour __instance, bool __result)
        {
            if (__result && Plugin.Verbose.Value && __instance is PlayerInventoryMenu)
            {
                LayoutDump.Run(__instance);
            }
        }
    }

    internal static class PagingPatches
    {
        [HarmonyPrefix]
        [HarmonyPatch(typeof(PlayerInventoryMenu), "PopulateWithItemContainer")]
        private static bool Populate_Prefix(PlayerInventoryMenu __instance, ref ItemContainer container, Player player)
        {
            try
            {
                Traverse.Create(__instance).Field("m_CurrentContainer").SetValue(container);
                InventoryPaging.Apply(__instance, container, player);
            }
            catch (Exception e)
            {
                Plugin.Log.LogError("[paging] override failed: " + e);
            }
            return false;
        }

        [HarmonyPostfix]
        [HarmonyPatch(typeof(PlayerInventoryMenu), "Update")]
        private static void Update_Postfix(PlayerInventoryMenu __instance)
        {
            try
            {
                InventoryPaging.Tick(__instance);
            }
            catch (Exception e)
            {
                Plugin.Log.LogError("[paging] tick failed: " + e);
            }
        }

        [HarmonyPostfix]
        [HarmonyPatch(typeof(PlayerInventoryHUD), "PopulateWithItemContainer")]
        private static void HudPopulate_Postfix(PlayerInventoryHUD __instance)
        {
            try
            {
                HudPaging.Adjust(__instance);
            }
            catch (Exception e)
            {
                Plugin.Log.LogError("[hud] adjust failed: " + e);
            }
        }

        [HarmonyPostfix]
        [HarmonyPatch(typeof(PlayerInventoryHUD), "Update")]
        private static void HudUpdate_Postfix(PlayerInventoryHUD __instance)
        {
            try
            {
                HudPaging.Tick(__instance);
            }
            catch (Exception e)
            {
                Plugin.Log.LogError("[hud] tick failed: " + e);
            }
        }

        // F8：重读配置 + 重建 C 页布局，不用重启游戏
        [HarmonyPostfix]
        [HarmonyPatch(typeof(PlayerInventoryMenu), "Update")]
        private static void Hotkey_Postfix(PlayerInventoryMenu __instance)
        {
            try
            {
                if (!Input.GetKeyDown(KeyCode.F8))
                {
                    return;
                }
                Plugin.Cfg.Reload();
                InventoryPaging.ResetAll(__instance);
                __instance.RefreshAllSlotsWithCurrentContainer();
                Plugin.Log.LogInfo("[hotkey] F8 reloaded config and rebuilt C page layout");
                LayoutDump.Run(__instance);
            }
            catch (Exception e)
            {
                Plugin.Log.LogError("[hotkey] failed: " + e);
            }
        }
    }

    internal static class ModTabPatches
    {
        [HarmonyPostfix]
        [HarmonyPatch(typeof(SettingsFrontendMenu), "Show")]
        private static void SettingsShow_Postfix(SettingsFrontendMenu __instance, bool __result)
        {
            if (Plugin.EnableModTab.Value && __result) ModTab.Ensure(__instance.m_OptionsTabPanel);
        }

        [HarmonyPrefix]
        [HarmonyPatch(typeof(OptionsSettingsMenu), "Show")]
        private static void OptionsShow_Prefix(OptionsSettingsMenu __instance)
        {
            if (Plugin.EnableModTab.Value) ModTab.EnsureForOptions(__instance);
        }

        [HarmonyPostfix]
        [HarmonyPatch(typeof(T17TabPanel), "Awake")]
        private static void Awake_Postfix(T17TabPanel __instance)
        {
            if (Plugin.EnableModTab.Value) ModTab.Ensure(__instance);
        }

        [HarmonyPostfix]
        [HarmonyPatch(typeof(T17TabPanel), "SetMenuBodies")]
        private static void SetMenuBodies_Postfix(T17TabPanel __instance)
        {
            if (Plugin.EnableModTab.Value) ModTab.Ensure(__instance);
        }

        [HarmonyPrefix]
        [HarmonyPatch(typeof(T17TabPanel), "SingleTimeInitialize")]
        private static void Initialize_Prefix(T17TabPanel __instance)
        {
            if (Plugin.EnableModTab.Value) ModTab.Ensure(__instance);
        }

        [HarmonyPostfix]
        [HarmonyPatch(typeof(T17TabPanel), "SwitchToTab")]
        private static void Switch_Postfix(T17TabPanel __instance)
        {
            if (Plugin.EnableModTab.Value) ModTab.AfterSwitch(__instance);
        }
    }
    internal static class BootFlowPatches
    {
        [HarmonyPostfix]
        [HarmonyPatch(typeof(BootFlow), "Start")]
        private static void BootFlow_Start_Postfix(BootFlow __instance)
        {
            if (!Plugin.SkipIntro.Value || __instance == null)
            {
                return;
            }
            try
            {
                Traverse.Create(__instance).Method("SkipToShowBootScreen").GetValue();
                Plugin.Log.LogInfo("[boot] intro skipped -> boot screen");
            }
            catch (Exception e)
            {
                Plugin.Log.LogError("[boot] skip failed: " + e);
            }
        }
    }
}










