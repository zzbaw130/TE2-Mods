using System;
using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using HarmonyLib;
using UnityEngine;
namespace TE2_Qol
{
    [BepInDependency(TE2_ModMenu.MenuApi.PluginId,"1.3.0")]
    [BepInPlugin("com.trisoil.esc2tweaks","TE2_Qol",SessionFrame.Version)]
    public class Plugin:BaseUnityPlugin
    {
        private IDisposable PointerRegistration;
        internal static ManualLogSource Log;
        internal static ConfigFile Cfg;
        internal static ConfigEntry<int> BackpackSlots,DeskHiddenSlots,DeskDrawerSlots,CraftRows,CellMax;
        internal static ConfigEntry<float> PanelSpace,CraftOpacity;
        internal static ConfigEntry<bool> Verbose,SkipIntro,CraftHighlight,SmartStorage,Walking;
        internal static ConfigEntry<bool> SharePlayerDesks;
        internal static ConfigEntry<int> PotatoReductionSeconds;
        internal static ConfigEntry<float> DeskSearchRate,MovementRate;
        internal static int BackpackCapacity(){return MultiplayerSession.Settings.Backpack;}
        internal static int HiddenCapacity(){return MultiplayerSession.Settings.Hidden;}
        internal static int DrawerCapacity(){return MultiplayerSession.Settings.Drawer;}
        private void Awake()
        {
            Log=Logger;
            string configPath=ConfigMigration.Prepare(Paths.ConfigPath,base.Config.ConfigFilePath);
            var behaviorMigration=BehaviorSettingsMigration.Capture(configPath,Paths.ConfigPath);
            RetiredStorageSettings.Remove(configPath);
            Cfg=new ConfigFile(configPath,true,Info.Metadata);
            var menu=TE2_ModMenu.MenuApi.Load(this,"TE2_Qol.modmenu.json",Cfg);
            Walking=menu.Get<bool>("操作","随身界面允许移动");
            behaviorMigration.Apply(Walking,menu.Get<int>("兼容","操作体验配置迁移版本"));
            SelfMenuMovement.Initialize(this);
            PointerRegistration=TE2_ModMenu.KeyboardApi.RegisterPointerFilter(this,"SmartStorage",0,StorageUiAccess.Primary);
            SaveModeDiagnostics.Install(new Harmony("com.trisoil.esc2tweaks.save-diagnostics"));
            SmartStorage=menu.Get<bool>("工作台","智能存放");
            SharePlayerDesks=menu.Get<bool>("联机","玩家工作台共享");
            BackpackSlots=menu.Get<int>("容量","背包格数");
            DeskDrawerSlots=menu.Get<int>("容量","工作台格数");
            DeskHiddenSlots=menu.Get<int>("容量","工作台隐藏格数");
CraftRows=menu.Get<int>("容量","制作页显示行数");
            PanelSpace=menu.Get<float>("调试","界面间距");
            CellMax=menu.Get<int>("调试","格子最大边长");
            Verbose=menu.Get<bool>("调试","详细日志");

            SkipIntro=menu.Get<bool>("启动","跳过开场动画");
            CraftOpacity=menu.Get<float>("制作","制作项不透明度");
            CraftHighlight=menu.Get<bool>("制作","可制作项绿色高亮");
            PotatoReductionSeconds=menu.Get<int>("交互","削土豆时间减少");
            DeskSearchRate=menu.Get<float>("工作台","工作台搜索速率");
            MovementRate=menu.Get<float>("角色","移动速率");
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
            MultiplayerSession.Initialize();menu.SetProvider(new QoLSettingsProvider());
            ApplyPatches(typeof(MultiplayerPatches));ApplyPatches(typeof(GamePausePatches));ApplyPatches(typeof(PausedMapPatches));
            ApplyPatches(typeof(SendingRpcPatches));ApplyPatches(typeof(ReceivingRpcPatches));
            ApplyPatches(typeof(ReplicatedInventoryPatches));
            ApplyPatches(typeof(CapacityPatches));ApplyPatches(typeof(UiPatches));ApplyPatches(typeof(PagingPatches));
            ApplyPatches(typeof(InventoryDiscardPatches));
            ApplyPatches(typeof(HudVisibilityPatches));
            ApplyPatches(typeof(BootFlowPatches));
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
        private void Update(){GamePause.Tick();}
        private void LateUpdate(){MultiplayerSession.Tick();ItemTrackingInput.Tick();GamePause.Enforce();}
        private void OnApplicationFocus(bool focused){GamePause.Focus(focused);SelfMenuMovement.Focus(focused);}
        private void OnDestroy(){if(PointerRegistration!=null)PointerRegistration.Dispose();SelfMenuMovement.Shutdown();GamePause.Shutdown();}
        private void OnGUI(){GamePause.Draw();}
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
        [HarmonyPrefix,HarmonyPatch(typeof(GlobalStart),"EndLevel")]
        private static void NewSession(){DeskTabs.ResetRemembered();}

        [HarmonyPrefix,HarmonyPatch(typeof(InGameRootMenu),"Show")]
        private static void RootShow(InGameRootMenu __instance){DeskTabs.BeforeRootShow(__instance);}
        [HarmonyPrefix,HarmonyPatch(typeof(PlayerInventoryMenu),"SingleTimeInitialize")]
        private static void InventoryInit(PlayerInventoryMenu __instance)
        {NativeInventoryState.Capture(__instance,__instance.transform);}
        [HarmonyPrefix,HarmonyPatch(typeof(PlayerInventoryHUD),"SingleTimeInitialize")]
        private static void HudInit(PlayerInventoryHUD __instance)
        {
            var parent=Traverse.Create(__instance).Field("m_ExpandParent").GetValue<GameObject>();
            if(parent!=null){NativeInventoryState.Capture(__instance,parent.transform);if(Plugin.BackpackCapacity()>6)SlotExpander.Expand(parent.transform,BackpackHud.VisibleSlots,"HUD");}
        }
        [HarmonyPrefix,HarmonyPatch(typeof(DeskMenu),"SingleTimeInitialize")]
        private static void DeskInit(DeskMenu __instance){DeskLayout.Capture(__instance);}
        [HarmonyPostfix,HarmonyPatch(typeof(DeskMenu),"Show")]
        private static void DeskShow(DeskMenu __instance,bool __result){if(__result)DeskTabs.Shown(__instance);}
        [HarmonyPostfix,HarmonyPatch(typeof(DeskMenu),"Hide")]
        private static void DeskHide(DeskMenu __instance,bool __result){if(__result)DeskTitleText.Restore(__instance);}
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
            var desk=__instance.m_MenuBodies[__instance.CurrentTabIndex] as DeskMenu;if(desk!=null){DeskLayout.Apply(desk,"tab");DeskTabs.RememberSelection(desk);}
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
            BackpackHud.Prepare(__instance);
        }
        [HarmonyPostfix,HarmonyPatch(typeof(PlayerInventoryHUD),"PopulateWithItemContainer")]
        private static void HudAfter(PlayerInventoryHUD __instance){BackpackHud.Adjust(__instance);}
[HarmonyPostfix,HarmonyPatch(typeof(PlayerInventoryMenu),"Update")]
        private static void Reload(PlayerInventoryMenu __instance)
        {
            if(!Input.GetKeyDown(KeyCode.F8))return;
            Plugin.Cfg.Reload();string message;LiveCapacity.TryApply(Plugin.BackpackCapacity(),Plugin.DrawerCapacity(),Plugin.HiddenCapacity(),out message);Plugin.Log.LogInfo(message);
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
