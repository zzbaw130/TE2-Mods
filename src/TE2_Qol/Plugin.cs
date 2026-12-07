using System;
using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using HarmonyLib;
using UnityEngine;
namespace TE2_Qol
{
    [BepInDependency(TE2_ModMenu.MenuApi.PluginId,"2.0.0")]
    [BepInPlugin(Id,"TE2_Qol",SessionFrame.Version)]
    public class Plugin:BaseUnityPlugin,TE2_ModMenu.IModLifecycle
    {
        public const string Id="com.trisoil.esc2tweaks";
        internal static ConfigEntry<float> MapZoomStep;
        internal static ConfigEntry<bool> Walking;
        private IDisposable PointerRegistration,MapTagRegistration;
        internal static bool Focused=true;
        internal static ManualLogSource Log;
        internal static ConfigFile Cfg;
        internal static ConfigEntry<int> BackpackSlots,DeskHiddenSlots,DeskDrawerSlots;
        internal static ConfigEntry<float> CraftOpacity;
        internal static ConfigEntry<bool> Verbose,SkipIntro,CraftHighlight,SmartStorage;
        internal static ConfigEntry<bool> SharePlayerDesks;
        internal static ConfigEntry<bool> DisableFriendlyFire;
        internal static ConfigEntry<bool> SleepAcceleration;
        internal static ConfigEntry<int> DeskMarkStrength;
        private TE2_ModMenu.MenuConfig _menu;
        private static Harmony _harmony;
        private bool _running,_cleanupNeeded;
        internal static ConfigEntry<int> PotatoReductionSeconds,TrainingMultiplier,HeatDecayMultiplier;
        internal static ConfigEntry<float> DeskSearchRate,MovementRate;
        internal static int BackpackCapacity(){return MultiplayerSession.Settings.Backpack;}
        internal static int HiddenCapacity(){return MultiplayerSession.Settings.Hidden;}
        internal static int DrawerCapacity(){return MultiplayerSession.Settings.Drawer;}
        private void Awake()
        {
            Log=Logger;
            string configPath=System.IO.Path.Combine(Paths.ConfigPath,"te2qol.cfg");
            Cfg=new ConfigFile(configPath,false,Info.Metadata);
            QolConfigMigration.BeforeBind(Cfg);
            var menu=_menu=TE2_ModMenu.MenuApi.Load(this,"TE2_Qol.modmenu.json",Cfg);
            SmartStorage=menu.Get<bool>("工作台","智能存放");
            DeskMarkStrength=menu.Get<int>("工作台","标记强度");
            SharePlayerDesks=menu.Get<bool>("联机","玩家工作台共享");
            DisableFriendlyFire=menu.Get<bool>("联机","关闭友伤");
            SleepAcceleration=menu.Get<bool>("联机","睡觉加速");
            BackpackSlots=menu.Get<int>("容量","背包格数");
            DeskDrawerSlots=menu.Get<int>("容量","工作台格数");
            DeskHiddenSlots=menu.Get<int>("容量","工作台隐藏格数");
            Verbose=menu.File.Bind("调试","详细日志",true,"输出补丁日志。");

            SkipIntro=menu.Get<bool>("启动","跳过开场动画");
            CraftOpacity=menu.Get<float>("制作","制作项不透明度");
            CraftHighlight=menu.Get<bool>("制作","可制作项绿色高亮");
            PotatoReductionSeconds=menu.Get<int>("交互","削土豆时间减少");
            DeskSearchRate=menu.Get<float>("工作台","工作台搜索速率");
            MovementRate=menu.Get<float>("角色","移动速率");
            TrainingMultiplier=menu.Get<int>("角色","锻炼倍率");
            HeatDecayMultiplier=menu.Get<int>("角色","关注度下降速率");
bool save=Cfg.SaveOnConfigSet;Cfg.SaveOnConfigSet=false;
            int old=BackpackSlots.Value;
            BackpackSlots.Value=CapacityPolicy.Normalize(BackpackSlots.Value,6,18);
            DeskDrawerSlots.Value=CapacityPolicy.Normalize(DeskDrawerSlots.Value,0,24);
            DeskHiddenSlots.Value=CapacityPolicy.Normalize(DeskHiddenSlots.Value,0,24);
            PotatoReductionSeconds.Value=InteractionTimingPolicy.PotatoSeconds(PotatoReductionSeconds.Value);
            DeskSearchRate.Value=InteractionTimingPolicy.NormalizeDeskRate(DeskSearchRate.Value);
            MovementRate.Value=InteractionTimingPolicy.NormalizeMovementRate(MovementRate.Value);
            TrainingMultiplier.Value=SessionSettings.NormalizePlayerRate(TrainingMultiplier.Value);
            HeatDecayMultiplier.Value=SessionSettings.NormalizePlayerRate(HeatDecayMultiplier.Value);
            Cfg.SaveOnConfigSet=save;Cfg.Save();
            if(old!=BackpackSlots.Value)Log.LogInfo("[migration] backpack setting "+old+" -> "+BackpackSlots.Value);
            menu.SetProvider(new QoLSettingsProvider());
            menu.SetLifecycle(this);
        }
        void TE2_ModMenu.IModLifecycle.Start()
        {
            if(!HostProfilePolicy.CanToggle(QolPeers.Online,PhotonNetwork.isMasterClient))throw new InvalidOperationException(QolText.T("Lifecycle.ClientLocked"));
            _cleanupNeeded=true;
            bool restoreOnline=QolPeers.Online;
            if(restoreOnline)HostProfileResume.Begin();
            NetworkClockLifetime.Acquire();
            QolPeers.Initialize(this);
            _harmony=new Harmony(Id+".runtime");
            QolRuntimeCleanup.CaptureExisting();
            PointerRegistration=TE2_ModMenu.KeyboardApi.RegisterPointerFilter(this,"SmartStorage",0,StorageUiAccess.Primary);
            MapTagRegistration=TE2_ModMenu.InputApi.RegisterInputInheritance(this,"MapTag",TE2_ModMenu.InputPage.Map,TE2_ModMenu.InputPage.Game,new[]{"Tag"},delegate{return true;},delegate(InGameRootMenu root){return Focused;});
            ApplyPatches(typeof(MultiTagPatches));ApplyPatches(typeof(MapTagPatches));
            InputFeatures.Initialize(this,_menu);
            MultiplayerSession.Initialize(restoreOnline);
            SleepAccelerationRuntime.Initialize();
            ApplyPatches(typeof(MultiplayerPatches));ApplyPatches(typeof(GamePausePatches));ApplyPatches(typeof(PausedMapPatches));

            ApplyPatches(typeof(ReplicatedInventoryPatches));
            ApplyPatches(typeof(CapacityPatches));ApplyPatches(typeof(UiPatches));ApplyPatches(typeof(PagingPatches));ApplyPatches(typeof(InventorySlotNavigation));
            ApplyPatches(typeof(SplitScreenInventoryPatches));
            ApplyPatches(typeof(SwagBagPatches));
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
            ApplyPatches(typeof(PlayerStatRatePatches));
            ApplyPatches(typeof(FriendlyFirePatches));
            ApplyPatches(typeof(SleepAccelerationPatches));
            ApplyPatches(typeof(DeskSearchMarkPatches));DeskSearchMarks.Initialize();
            ApplyPatches(typeof(NpcInspectionPatches));ApplyPatches(typeof(NativeMapKeyPatches));
            ApplyPatches(typeof(VendorRecoveryPatches));
            ApplyPatches(typeof(QolLayoutPatches));QolLayoutRefresh.Start();
            MultiplayerSession.Ensure();MultiplayerSession.ApplyContainers();
            foreach(var slot in LiveCapacity.SceneObjects<InventoryItem>())ItemTooltipPatches.InstallHitFilter(slot);
            LiveCapacity.RefreshInterfaces();
            _running=true;
            if(restoreOnline)GamePause.Notify(QolText.T("Lifecycle.Resuming"));
            Log.LogInfo("TE2_Qol "+SessionFrame.Version+" started.");
        }
        TE2_ModMenu.StopResult TE2_ModMenu.IModLifecycle.Stop()
        {
            if(_stopFailure!=null)return TE2_ModMenu.StopResult.Failed(_stopFailure);
            int dropped=0;
            if(_running)
            {
                if(CoordinatedStop.Active&&!CoordinatedStop.Ready)return TE2_ModMenu.StopResult.Failed(QolText.T("Lifecycle.WaitingPeers"));
                var result=QolStopCapacity.Prepare(out dropped);if(!result.Success)return result;
                HostProfileResume.Reset();
                if(CoordinatedStop.Active)dropped+=CoordinatedStop.Dropped;
                else
                {
                    // Reliable messages must precede the fresh settings acknowledgement:
                    // native item moves -> pause release -> native tag projection -> native settings.
                    SleepAccelerationRuntime.Shutdown();GamePause.Shutdown();MultiTagStore.Stop();MultiplayerSession.PrepareStop();
                    if(QolPeers.Online)
                    {
                        CoordinatedStop.Begin(dropped);
                        return TE2_ModMenu.StopResult.Failed(QolText.T("Lifecycle.WaitingPeers"));
                    }
                }
            }
            Cleanup();
            return TE2_ModMenu.StopResult.Ok(QolText.F("Lifecycle.Stopped",dropped));
        }
        private void Cleanup()
        {
            if(!_cleanupNeeded)return;
            _running=false;
            DeskSearchMarks.Shutdown();
            QolLayoutRefresh.Stop();
            InputFeatures.Shutdown();MultiTagInput.Shutdown();
            if(MapTagRegistration!=null){MapTagRegistration.Dispose();MapTagRegistration=null;}
            if(PointerRegistration!=null){PointerRegistration.Dispose();PointerRegistration=null;}
            GamePause.Shutdown();
            SleepAccelerationRuntime.Shutdown();
            if(_harmony!=null){_harmony.UnpatchSelf();_harmony=null;}
            QolRuntimeCleanup.Restore();MultiplayerSession.Shutdown();QolPeers.Shutdown();
            CoordinatedStop.Reset();HostProfileResume.Reset();NetworkClockLifetime.Release();
            _cleanupNeeded=false;
        }
        private void Update()
        {
            NetworkClockLifetime.Tick();if(!_running)return;
            QolPeers.Tick();MultiTagStore.ApplyPending();KeyboardActions.Poll();
            if(CoordinatedStop.Active)
            {
                var decision=CoordinatedStop.Poll();
                if(decision==StopWait.Ready)
                {
                    var result=_menu.SetEnabled(false);
                    if(!result.Success)CancelStop(result.Reason);
                    TE2_ModMenu.MenuApi.NotifyChanged(Id);
                }
                else if(decision!=StopWait.Waiting)CancelStop(QolText.T(decision==StopWait.TimedOut?"Lifecycle.PeerTimeout":"Lifecycle.RoomChanged"));
                else MultiplayerSession.Tick();
                return;
            }
            HostProfileResume.Tick();
            if(!HostProfileResume.Active)MixedCapacity.Tick();
            GamePause.Tick();SleepAccelerationRuntime.Tick();SoloSleepConfirmation.Tick();MultiTagInput.Tick();
        }
        private void CancelStop(string reason)
        {
            Log.LogWarning("[stop] "+reason);CoordinatedStop.Reset();MultiplayerSession.CancelStop();
            // Record the rejection in the existing lifecycle result so the menu displays it.
            _stopFailure=reason;_menu.SetEnabled(false);_stopFailure=null;
            TE2_ModMenu.MenuApi.NotifyChanged(Id);
        }
        private string _stopFailure;
        private void LateUpdate(){if(!_running||CoordinatedStop.Active)return;QolLayoutRefresh.Tick();NativeInventoryPanels.TickMinimaps();MultiTagStore.Flush();MultiplayerSession.Tick();ItemTrackingInput.Tick();GamePause.Enforce();PausedNetwork.Tick();VendorRecovery.Tick();ItemKnowledgeCatalog.Tick();}
        private void OnApplicationFocus(bool focused){Focused=focused;SelfMenuMovement.Focus(focused);GamePause.Focus(focused);}
        private void OnDestroy(){Cleanup();NetworkClockLifetime.Shutdown();}
        private void OnGUI(){if(_running)GamePause.Draw();}
        internal static void ApplyPatches(Type type)
        {var result=_harmony.CreateClassProcessor(type,true).Patch();if(result==null||result.Count==0)throw new InvalidOperationException("Missing QoL hooks: "+type.Name);Log.LogInfo("[patch] "+type.Name+": "+result.Count);}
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
        [HarmonyPostfix,HarmonyPatch(typeof(BaseMenuBehaviour),"OnDestroy")]
        private static void ForgetDestroyedMenu(BaseMenuBehaviour __instance)
        {
            var inventory=__instance as PlayerInventoryMenu;
            if(!ReferenceEquals(inventory,null))
            {
                NativeInventoryState.Forget(inventory);
                InventoryPaging.Forget(inventory);
            }
            var desk=__instance as DeskMenu;
            if(!ReferenceEquals(desk,null))
            {
                DeskLayout.Forget(desk);
                DeskTabs.Forget(desk);
            }
        }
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
            if(parent!=null){NativeInventoryState.Capture(__instance,parent.transform);if(Plugin.BackpackCapacity()>6)BackpackHud.ExpandSlots(parent.transform,"HUD");}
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
        private static bool Populate(PlayerInventoryMenu __instance,ref ItemContainer container,Player player,out InventoryRefreshFocus __state)
        {
            __state=InventoryRefreshFocus.Capture(__instance);
            if(InventoryPaging.UseNative(__instance,container)){InventoryPaging.RestoreNative(__instance);if(container!=null)ContainerCapacity.SetBackpack(container);return true;}
            try{Traverse.Create(__instance).Field("m_CurrentContainer").SetValue(container);InventoryPaging.Apply(__instance,container,player);}
            catch(Exception e){Plugin.Log.LogError("[inventory] "+e);}
            return false;
        }
        [HarmonyPostfix,HarmonyPatch(typeof(PlayerInventoryMenu),"PopulateWithItemContainer")]
        private static void RestoreFocus(InventoryRefreshFocus __state){if(__state!=null)__state.Restore();}
        [HarmonyPrefix,HarmonyPatch(typeof(PlayerInventoryMenu),"ClearInventoryData")]
        private static bool ClearContents(PlayerInventoryMenu __instance){return !InventoryPaging.ClearExpandedContents(__instance);}
        [HarmonyPostfix,HarmonyPatch(typeof(PlayerInventoryMenu),"Update")]
        private static void UpdateMenu(PlayerInventoryMenu __instance){InventoryPaging.Tick(__instance);}
        [HarmonyPostfix,HarmonyPatch(typeof(PlayerInventoryMenu),"Hide")]
        private static void InventoryHidden(PlayerInventoryMenu __instance,bool __result){if(__result)InventoryPaging.Hidden(__instance);}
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
