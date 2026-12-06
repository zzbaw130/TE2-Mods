using HarmonyLib;
using UnityEngine;

namespace TE2_Qol
{
    internal static class SplitScreenInventory
    {
        internal static void Prepare(GameObject source)
        {
            NativeInventoryPanels.PrepareClone(source.transform);
            StorageNavigation.BeforeRefresh();
            DeskTabs.PrepareClone(source);
            foreach(var menu in source.GetComponentsInChildren<PlayerInventoryMenu>(true))
            {
                if(!menu.HasPerformedFirstTimeInitialise())continue;
                InventoryPaging.RestoreNative(menu);
                NativeInventoryState.PrepareClone(menu,"m_InventoryItems");
            }
            foreach(var hud in source.GetComponentsInChildren<PlayerInventoryHUD>(true))
                if(hud.HasPerformedFirstTimeInitialise())NativeInventoryState.PrepareClone(hud,"m_ExpandItemList");
            foreach(var desk in source.GetComponentsInChildren<DeskMenu>(true))
                if(desk.HasPerformedFirstTimeInitialise())DeskLayout.PrepareClone(desk);
        }
        internal static void Complete()
        {
            // The native flow has now assigned each clone its gamer, camera and
            // container. Rebuild every screen, including the temporarily restored source.
            MultiplayerSession.ApplyContainers();LiveCapacity.RefreshInterfaces();
        }
    }
    internal static class SplitScreenInventoryPatches
    {
        [HarmonyPrefix,HarmonyPatch(typeof(HUDMenuFlow),"CheckMenuInstances")]
        private static void HudBefore(HUDMenuFlow __instance,out bool __state)
        {
            var camera=CameraManager.GetInstance();var data=__instance.m_PlayersHUDData;
            __state=camera!=null&&data!=null&&data.Count>0&&data.Count<camera.GetUsedCameraCount(false)
                &&data[0]!=null&&data[0].m_ParentObject!=null;
            if(__state)SplitScreenInventory.Prepare(data[0].m_ParentObject.gameObject);
        }
        [HarmonyPrefix,HarmonyPatch(typeof(InGameMenuFlow),"CheckMenuInstances")]
        private static void MenuBefore(InGameMenuFlow __instance,out bool __state)
        {
            var camera=CameraManager.GetInstance();var data=__instance.m_PlayersIGMData;
            __state=camera!=null&&data!=null&&data.Count>0&&data.Count<camera.GetUsedCameraCount(false)
                &&data[0]!=null&&data[0].m_ParentObject!=null;
            if(__state)SplitScreenInventory.Prepare(data[0].m_ParentObject.gameObject);
        }
        [HarmonyFinalizer,HarmonyPatch(typeof(HUDMenuFlow),"CheckMenuInstances")]
        private static void HudFinished(bool __state){Finished(__state);}
        [HarmonyFinalizer,HarmonyPatch(typeof(InGameMenuFlow),"CheckMenuInstances")]
        private static void MenuFinished(bool __state){Finished(__state);}
        private static void Finished(bool prepared)
        {
            if(!prepared)return;
            try{SplitScreenInventory.Complete();}
            catch(System.Exception e){Plugin.Log.LogError("[split-screen inventory] "+e);}
        }
    }
}
