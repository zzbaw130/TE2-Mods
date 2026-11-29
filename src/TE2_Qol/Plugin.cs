using System;
using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using HarmonyLib;
using UnityEngine;
namespace TE2_Qol
{
    [BepInPlugin("com.trisoil.esc2tweaks","TE2_Qol",SessionFrame.Version)]
    public class Plugin:BaseUnityPlugin
    {
        internal static ManualLogSource Log;
        internal static ConfigFile Cfg;
        internal static ConfigEntry<int> BackpackSlots,DeskHiddenSlots,DeskDrawerSlots,CraftRows,CellMax;
        internal static ConfigEntry<float> PanelSpace,CraftOpacity;
        internal static ConfigEntry<bool> Verbose,EnableModTab,SkipIntro,CraftHighlight,AlwaysHud,LeftClickOptimization;
        internal static ConfigEntry<DeskDefaultTab> DefaultDeskTab;
        internal static ConfigEntry<BackpackHudMode> BackpackHudDisplay;
        internal static ConfigEntry<bool> SharePlayerDesks;
        internal static ConfigEntry<int> PotatoReductionSeconds;
        internal static ConfigEntry<float> DeskSearchRate,MovementRate;
        internal static int BackpackCapacity(){return MultiplayerSession.Settings.Backpack;}
        internal static int HiddenCapacity(){return MultiplayerSession.Settings.Hidden;}
        internal static int DrawerCapacity(){return MultiplayerSession.Settings.Drawer;}
        private void Awake()
        {
            Log=Logger;
            Cfg=new ConfigFile(ConfigMigration.Prepare(Paths.ConfigPath,base.Config.ConfigFilePath),true,Info.Metadata);
            bool migrated=Cfg.Bind("兼容","输入设置已迁回QoL",false,"记录一次配置迁移。").Value;
            AlwaysHud=Cfg.Bind("界面","背包HUD始终显示",true,"始终展示背包HUD。关闭后恢复原版栏位键切换显示行为，仅影响本地界面。");
            LeftClickOptimization=Cfg.Bind("工作台","多tab左键优化",true,"分为两个工作台页签时，左键将背包物品转入当前页，当前页物品统一转回背包。右键行为保持不变。");
            if(!migrated)
            {
                var hud=InputSettingMigration.Read(Paths.ConfigPath,"背包HUD始终显示");if(hud.HasValue)AlwaysHud.Value=hud.Value;
                var left=InputSettingMigration.Read(Paths.ConfigPath,"多tab左键优化");if(left.HasValue)LeftClickOptimization.Value=left.Value;
                Cfg.Bind("兼容","输入设置已迁回QoL",false,"记录一次配置迁移。").Value=true;
            }
            BackpackHudDisplay=Cfg.Bind("界面","背包HUD展示方式",BackpackHudMode.分页,"扩容背包HUD使用分页，或将普通物品格缩小为一半、分两行平铺。手持位保持原样。仅影响本地显示。");
            BackpackHudDisplay.SettingChanged+=delegate{HudPaging.RequestRefresh();};
            SharePlayerDesks=Cfg.Bind("联机","玩家工作台共享",false,"开启后玩家可以查看彼此的隐藏隔间，并立即打开彼此的工作台。由房主统一设置，不影响NPC工作台。");
            BackpackSlots=Cfg.Bind("容量","背包格数",6,"6保持原生背包界面，大于6则将背包移动至右侧独立区域展示");
            DeskDrawerSlots=Cfg.Bind("容量","工作台格数",12,"0格区域不展示，两区域总计≤18原生界面展示，大于18分页展示");
            DeskHiddenSlots=Cfg.Bind("容量","工作台隐藏格数",6,"0格区域不展示，两区域总计≤18原生界面展示，大于18分页展示");
            DefaultDeskTab=Cfg.Bind("工作台","默认工作台tab",DeskDefaultTab.工作台,"有两个工作台页签时，打开工作台默认选中的页签。");
            CraftRows=Cfg.Bind("容量","制作页显示行数",5,"兼容旧配置；新版不再使用滚动行数。");
            PanelSpace=Cfg.Bind("调试","界面间距",16f,"兼容旧配置；新增布局从原生控件间距计算。");
            CellMax=Cfg.Bind("调试","格子最大边长",122,"兼容旧配置；新版采用原生格子尺寸。");
            Verbose=Cfg.Bind("调试","详细日志",true,"输出补丁日志。");
            EnableModTab=Cfg.Bind("调试","启用模组页签",true,"在帮助与选项中增加模组配置页，应用后实时生效。");
            SkipIntro=Cfg.Bind("启动","跳过开场动画",true,"跳过开场动画。");
            CraftOpacity=Cfg.Bind("制作","制作项不透明度",CraftOpacityPolicy.Minimum,new ConfigDescription(
                "调整制作页淡化图标的不透明度，0.25为原版效果。设为1时，可制作项绿色高亮强制开启",
                new AcceptableValueRange<float>(CraftOpacityPolicy.Minimum,CraftOpacityPolicy.Maximum)));
            CraftHighlight=Cfg.Bind("制作","可制作项绿色高亮",false,"为满足材料和智力要求的制作项添加绿色背景。不透明度设为1时强制开启。");
            PotatoReductionSeconds=Cfg.Bind("交互","削土豆时间减少",InteractionTimingPolicy.PotatoMinimum,new ConfigDescription(
                "每次成功削土豆后减少的禁闭时间，单位为秒，按10秒调整；10秒为原版效果。应用后下次成功时生效。",
                new AcceptableValueRange<int>(InteractionTimingPolicy.PotatoMinimum,InteractionTimingPolicy.PotatoMaximum)));
            DeskSearchRate=Cfg.Bind("工作台","工作台搜索速率",1f,new ConfigDescription(
                "所有工作台的搜索等待时间＝原版时间×此值，包含无人、医生等工作台及复用该逻辑的餐具盘；1为原版，0表示立即打开。应用后实时生效。",
                new AcceptableValueRange<float>(0f,1f)));
            MovementRate=Cfg.Bind("角色","移动速率",1f,new ConfigDescription(
                "玩家最终移动速度的倍率，在原版属性、行走和冲刺等速度计算完成后相乘；1为原版速度，按0.25调整。不影响NPC，应用后实时生效。",
                new AcceptableValueRange<float>(1f,3f)));
            bool save=Cfg.SaveOnConfigSet;Cfg.SaveOnConfigSet=false;
            int old=BackpackSlots.Value;
            BackpackSlots.Value=CapacityPolicy.Normalize(BackpackSlots.Value,6,18);
            DeskDrawerSlots.Value=CapacityPolicy.Normalize(DeskDrawerSlots.Value,0,24);
            DeskHiddenSlots.Value=CapacityPolicy.Normalize(DeskHiddenSlots.Value,0,24);
            PotatoReductionSeconds.Value=InteractionTimingPolicy.PotatoSeconds(PotatoReductionSeconds.Value);
            DeskSearchRate.Value=InteractionTimingPolicy.NormalizeDeskRate(DeskSearchRate.Value);
            MovementRate.Value=InteractionTimingPolicy.NormalizeMovementRate(MovementRate.Value);
            Cfg.SaveOnConfigSet=save;Cfg.Save();
            if(old!=BackpackSlots.Value)Log.LogInfo("[migration] backpack setting "+old+" -> "+BackpackSlots.Value);
            MultiplayerSession.Initialize();
            ApplyPatches(typeof(MultiplayerPatches));
            ApplyPatches(typeof(SendingRpcPatches));ApplyPatches(typeof(ReceivingRpcPatches));
            ApplyPatches(typeof(ReplicatedInventoryPatches));
            ApplyPatches(typeof(CapacityPatches));ApplyPatches(typeof(UiPatches));ApplyPatches(typeof(PagingPatches));
            ApplyPatches(typeof(InventoryDiscardPatches));
            ApplyPatches(typeof(HudVisibilityPatches));ApplyPatches(typeof(DeskLeftClickPatches));
            ApplyPatches(typeof(ModTabPatches));ApplyPatches(typeof(BootFlowPatches));
            ApplyPatches(typeof(CraftTooltipPatches));
            ApplyPatches(typeof(CraftRecipeAppearancePatches));
            ApplyPatches(typeof(ItemTrackingPatches));
            ApplyPatches(typeof(TrackingTopologyPatches));
            ApplyPatches(typeof(TrackingJournalPatches));
            ApplyPatches(typeof(ItemTooltipPatches));
            ApplyPatches(typeof(InteractionTimingPatches));
            ApplyPatches(typeof(NpcInspectionPatches));ApplyPatches(typeof(NativeMapKeyPatches));
            Log.LogInfo("TE2_Qol "+SessionFrame.Version+" loaded.");
        }
        private void LateUpdate(){MultiplayerSession.Tick();ItemTrackingInput.Tick();}
        internal static void ApplyPatches(Type type)
        {try{Harmony.CreateAndPatchAll(type);Log.LogInfo("[patch] ok: "+type.Name);}catch(Exception e){Log.LogError("[patch] failed "+type.Name+": "+e);}}
    }
    internal static class CapacityPatches
    {
        [HarmonyPostfix,HarmonyPatch(typeof(ItemContainer),"Awake")]
        private static void ContainerAwake(ItemContainer __instance)
        {
            ContainerCapacity.Remember(__instance);
            MultiplayerSession.Ensure();ContainerCapacity.Apply(__instance);
        }
        [HarmonyPostfix,HarmonyPatch(typeof(ItemContainer),"OnDestroy")]
        private static void ContainerDestroyed(ItemContainer __instance){ContainerCapacity.Forget(__instance);}
        [HarmonyPostfix,HarmonyPatch(typeof(ItemContainer),"SetCharacterOwner")]
        private static void ContainerOwner(ItemContainer __instance){MultiplayerSession.Ensure();ContainerCapacity.Apply(__instance);}
        [HarmonyPostfix,HarmonyPatch(typeof(GameMenuBehaviour),"SetGameMenuInformation")]
        private static void Information(GameMenuBehaviour __instance)
        {var desk=__instance as DeskMenu;if(desk!=null)DeskTabs.Register(desk);}
        [HarmonyPostfix,HarmonyPatch(typeof(DeskInteraction),"SetOwner")]
        private static void DeskOwner(DeskInteraction __instance,Character owner)
        {
            MultiplayerSession.Ensure();
            if(owner is Player && __instance.m_LinkedItemContainer!=null)ContainerCapacity.Apply(__instance.m_LinkedItemContainer);
        }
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
            if(parent!=null){NativeInventoryState.Capture(__instance,parent.transform);if(Plugin.BackpackCapacity()>6)SlotExpander.Expand(parent.transform,HudPaging.VisibleSlots,"HUD");}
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
            HudPaging.Prepare(__instance);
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
