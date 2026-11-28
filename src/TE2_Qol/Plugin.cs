using System;
using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using HarmonyLib;
using UnityEngine;
namespace TE2_Qol
{
    [BepInPlugin("com.trisoil.esc2tweaks","TE2_Qol","1.5.1")]
    public class Plugin:BaseUnityPlugin
    {
        internal static ManualLogSource Log;
        internal static ConfigFile Cfg;
        internal static ConfigEntry<int> BackpackSlots,DeskHiddenSlots,DeskDrawerSlots,CraftRows,CellMax;
        internal static ConfigEntry<float> PanelSpace,MapZoomStep;
        internal static ConfigEntry<bool> Verbose,EnableModTab,SkipIntro,CraftOpaque;
        internal static int BackpackCapacity(){return CapacityPolicy.Normalize(BackpackSlots.Value,6,CapacityPolicy.BackpackMaximum);}
        internal static int HiddenCapacity(){return CapacityPolicy.Normalize(DeskHiddenSlots.Value,6,CapacityPolicy.DeskMaximum);}
        internal static int DrawerCapacity(){return CapacityPolicy.Normalize(DeskDrawerSlots.Value,12,CapacityPolicy.DeskMaximum);}
        private void Awake()
        {
            Log=Logger;Cfg=Config;
            BackpackSlots=Config.Bind("容量","背包格数",6,"每次增加 6，范围 6~18；6 保留原生背包界面，扩容后六列展示且不滚动。");
            DeskDrawerSlots=Config.Bind("容量","工作台格数",12,"每次增加 6，最低 12；最高为原版格子自然填满工作台背景的行数×6，标准布局为 24。");
            DeskHiddenSlots=Config.Bind("容量","工作台隐藏格数",6,"每次增加 6，范围 6~原生面板最大行数×6，标准布局为 24；12 工作台+6 隐藏保留原版布局。");
            CraftRows=Config.Bind("容量","制作页显示行数",5,"兼容旧配置；新版不再使用滚动行数。");
            PanelSpace=Config.Bind("调试","界面间距",16f,"兼容旧配置；新增布局从原生控件间距计算。");
            CellMax=Config.Bind("调试","格子最大边长",122,"兼容旧配置；新版采用原生格子尺寸。");
            Verbose=Config.Bind("调试","详细日志",true,"输出补丁日志。");
            EnableModTab=Config.Bind("调试","启用模组页签",true,"在帮助与选项中增加模组配置页，应用后实时生效。");
            SkipIntro=Config.Bind("启动","跳过开场动画",true,"跳过开场动画。");
            CraftOpaque=Config.Bind("制作","制造项不透明",true,"制作项图标保持不透明，可制作项使用浅绿色背景；关闭后恢复原生淡化效果。应用后实时生效。");
            MapZoomStep=Config.Bind("地图","滚轮缩放步长",0.5f,new ConfigDescription("每格滚轮改变的地图缩放值，范围 0.1~2，数值越大缩放越快。应用后实时生效；键盘与手柄速度保持原生。",new AcceptableValueRange<float>(0.1f,2f)));
            bool save=Cfg.SaveOnConfigSet;Cfg.SaveOnConfigSet=false;
            int old=BackpackSlots.Value;
            BackpackSlots.Value=BackpackCapacity();DeskDrawerSlots.Value=DrawerCapacity();DeskHiddenSlots.Value=HiddenCapacity();
            Cfg.SaveOnConfigSet=save;Cfg.Save();
            if(old!=BackpackSlots.Value)Log.LogInfo("[migration] backpack setting "+old+" -> "+BackpackSlots.Value);
            ApplyPatches(typeof(CapacityPatches));ApplyPatches(typeof(UiPatches));ApplyPatches(typeof(PagingPatches));
            ApplyPatches(typeof(ModTabPatches));ApplyPatches(typeof(BootFlowPatches));
            ApplyPatches(typeof(CraftTooltipPatches));
            ApplyPatches(typeof(CraftRecipeAppearancePatches));
            ApplyPatches(typeof(MapControlPatches));
            Log.LogInfo("TE2_Qol 1.5.1 loaded.");
        }
        internal static void ApplyPatches(Type type)
        {try{Harmony.CreateAndPatchAll(type);Log.LogInfo("[patch] ok: "+type.Name);}catch(Exception e){Log.LogError("[patch] failed "+type.Name+": "+e);}}
    }
    internal static class CapacityPatches
    {
        [HarmonyPostfix,HarmonyPatch(typeof(ItemContainer),"Awake")]
        private static void ContainerAwake(ItemContainer __instance)
        {
            ContainerCapacity.Remember(__instance);
            var t=__instance.m_ContainerType;
            if(t==ItemContainer.ItemContainerType.Inmate||t==ItemContainer.ItemContainerType.Guard)
                if(Plugin.BackpackCapacity()>6)__instance.m_MaxSize=Plugin.BackpackCapacity();
        }
        [HarmonyPostfix,HarmonyPatch(typeof(GameMenuBehaviour),"SetGameMenuInformation")]
        private static void Information(GameMenuBehaviour __instance)
        {var desk=__instance as DeskMenu;if(desk!=null)DeskTabs.Register(desk);}
        [HarmonyPostfix,HarmonyPatch(typeof(DeskInteraction),"SetOwner")]
        private static void DeskOwner(DeskInteraction __instance,Character owner)
        {
            if(owner is Player && __instance.m_LinkedItemContainer!=null)SetDeskCapacity(__instance.m_LinkedItemContainer);
        }
        private static void SetDeskCapacity(ItemContainer c)
        {c.m_MaxSize=Plugin.DrawerCapacity();c.m_MaxHiddenSize=Plugin.HiddenCapacity();}
    }
    internal static class UiPatches
    {
        [HarmonyPrefix,HarmonyPatch(typeof(InGameRootMenu),"Show")]
        private static void RootShow(InGameRootMenu __instance){DeskTabs.BeforeRootShow(__instance);}
        [HarmonyPrefix,HarmonyPatch(typeof(PlayerInventoryMenu),"SingleTimeInitialize")]
        private static void InventoryInit(PlayerInventoryMenu __instance)
        {NativeInventoryState.Capture(__instance,__instance.transform);}
        [HarmonyPrefix,HarmonyPatch(typeof(PlayerInventoryHUD),"SingleTimeInitialize")]
        private static void HudInit(PlayerInventoryHUD __instance)
        {
            var parent=Traverse.Create(__instance).Field("m_ExpandParent").GetValue<GameObject>();
            if(parent!=null){NativeInventoryState.Capture(__instance,parent.transform);if(Plugin.BackpackCapacity()>6)SlotExpander.Expand(parent.transform,HudPaging.SlotsPerPage,"HUD");}
        }
        [HarmonyPrefix,HarmonyPatch(typeof(DeskMenu),"SingleTimeInitialize")]
        private static void DeskInit(DeskMenu __instance){DeskLayout.Capture(__instance);}
        [HarmonyPostfix,HarmonyPatch(typeof(DeskMenu),"Show")]
        private static void DeskShow(DeskMenu __instance,bool __result){if(__result)DeskTabs.Shown(__instance);}
        [HarmonyPostfix,HarmonyPatch(typeof(DeskMenu),"Hide")]
        private static void DeskHide(DeskMenu __instance,bool __result){if(__result)DeskTitleText.Restore(__instance);}
        [HarmonyPostfix,HarmonyPatch(typeof(T17DialogBox),"Hide")]
        private static void DialogHide(T17DialogBox __instance){ShrinkDialogText.Restore(__instance);}
        [HarmonyPrefix,HarmonyPatch(typeof(DeskMenu),"PopulateDrawerWithItemContainer")]
        private static void Drawer(DeskMenu __instance,ref ItemContainer container)
        {
            if(DeskLayout.IsOwn(__instance)&&container!=null)container.m_MaxSize=Plugin.DrawerCapacity();
            DeskLayout.Prepare(__instance);
        }
        [HarmonyPrefix,HarmonyPatch(typeof(DeskMenu),"PopulateHiddenCompartementWithItemContainer")]
        private static void Hidden(DeskMenu __instance,ref ItemContainer container)
        {
            if(DeskLayout.IsOwn(__instance)&&container!=null)container.m_MaxHiddenSize=Plugin.HiddenCapacity();
            DeskLayout.Prepare(__instance);
        }
        [HarmonyPostfix,HarmonyPatch(typeof(DeskMenu),"PopulateHiddenCompartementWithItemContainer")]
        private static void HiddenAfter(DeskMenu __instance){DeskLayout.Apply(__instance,"hidden");}
        [HarmonyPostfix,HarmonyPatch(typeof(T17TabPanel),"SwitchToTab")]
        private static void TabChanged(T17TabPanel __instance)
        {
            if(__instance.m_MenuBodies==null||__instance.CurrentTabIndex>=__instance.m_MenuBodies.Length)return;
            var desk=__instance.m_MenuBodies[__instance.CurrentTabIndex] as DeskMenu;if(desk!=null)DeskLayout.Apply(desk,"tab");
        }
    }
    internal static class PagingPatches
    {
        [HarmonyPrefix,HarmonyPatch(typeof(PlayerInventoryMenu),"PopulateWithItemContainer")]
        private static bool Populate(PlayerInventoryMenu __instance,ref ItemContainer container,Player player)
        {
            if(InventoryPaging.UseNative(__instance,container)){InventoryPaging.RestoreNative(__instance);if(container!=null)ContainerCapacity.SetBackpack(container);return true;}
            try{Traverse.Create(__instance).Field("m_CurrentContainer").SetValue(container);InventoryPaging.Apply(__instance,container,player);}
            catch(Exception e){Plugin.Log.LogError("[inventory] "+e);}
            return false;
        }
        [HarmonyPostfix,HarmonyPatch(typeof(PlayerInventoryMenu),"Update")]
        private static void UpdateMenu(PlayerInventoryMenu __instance){InventoryPaging.Tick(__instance);}
        [HarmonyPrefix,HarmonyPatch(typeof(PlayerInventoryHUD),"PopulateWithItemContainer")]
        private static void HudBefore(PlayerInventoryHUD __instance)
        {
            if(Plugin.BackpackCapacity()==6)NativeInventoryState.Restore(__instance,"m_ExpandItemList");
        }
        [HarmonyPostfix,HarmonyPatch(typeof(PlayerInventoryHUD),"PopulateWithItemContainer")]
        private static void HudAfter(PlayerInventoryHUD __instance){HudPaging.Adjust(__instance);}
        [HarmonyPostfix,HarmonyPatch(typeof(PlayerInventoryHUD),"Update")]
        private static void HudUpdate(PlayerInventoryHUD __instance){HudPaging.Tick(__instance);}
        [HarmonyPostfix,HarmonyPatch(typeof(PlayerInventoryMenu),"Update")]
        private static void Reload(PlayerInventoryMenu __instance)
        {
            if(!Input.GetKeyDown(KeyCode.F8))return;
            Plugin.Cfg.Reload();string message;LiveCapacity.TryApply(Plugin.BackpackCapacity(),Plugin.DrawerCapacity(),Plugin.HiddenCapacity(),out message);Plugin.Log.LogInfo(message);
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
