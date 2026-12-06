using System;
using System.Collections.Generic;
using UnityEngine;
namespace TE2_Qol
{
    internal static class LiveCapacity
    {
        private static bool Applying;
        internal static T[] SceneObjects<T>() where T:Component
        {
            var result=new List<T>();foreach(var item in Resources.FindObjectsOfTypeAll<T>())
                if(item!=null && item.gameObject.scene.IsValid()&&!InventoryUiLifetime.IsRetiring(item))result.Add(item);
            return result.ToArray();
        }
        internal static bool TryApply(int backpack,int drawer,int hidden,out string message)
        {
            message=string.Empty;if(Applying){message="正在应用配置。";return false;}Applying=true;
            try
            {
                MultiplayerSession.Ensure();
                if(!MultiplayerSession.MixedCapacityAllowed(backpack,drawer,hidden))
                {message=QolText.T("Network.NativeCapacityLimit");return false;}
                if(MultiplayerSession.IsGuest)
                {
                    if(backpack!=Plugin.BackpackCapacity()||drawer!=Plugin.DrawerCapacity()||hidden!=Plugin.HiddenCapacity())
                    {message="联机容量由房主设置，当前不可修改。";return false;}
                    return true;
                }
                backpack=CapacityPolicy.Normalize(backpack,6,CapacityPolicy.BackpackMaximum);
                drawer=CapacityPolicy.Normalize(drawer,0,CapacityPolicy.DeskMaximum);
                hidden=CapacityPolicy.Normalize(hidden,0,CapacityPolicy.DeskMaximum);
                bool save=Plugin.Cfg.SaveOnConfigSet;Plugin.Cfg.SaveOnConfigSet=false;
                try
                {
                    Plugin.BackpackSlots.Value=backpack;Plugin.DeskDrawerSlots.Value=drawer;Plugin.DeskHiddenSlots.Value=hidden;
                    MultiplayerSession.HostCommitted();
                    Plugin.Cfg.Save();
                }
                finally{Plugin.Cfg.SaveOnConfigSet=save;}
                message="已应用";return true;
            }
            catch(Exception e){Plugin.Log.LogError("[live] "+e);message="应用失败，请查看日志。";return false;}
            finally{Applying=false;}
        }
        internal static void RefreshInterfaces()
        {
            // Remove old cross-panel links before restoring snapshots or hiding slots.
            StorageNavigation.BeforeRefresh();
            foreach(var menu in SceneObjects<PlayerInventoryMenu>())
            {
                if(!menu.HasPerformedFirstTimeInitialise())continue;
                var focus=InventoryRefreshFocus.Capture(menu);
                InventoryPaging.RestoreNative(menu);menu.RefreshAllSlotsWithCurrentContainer();
                if(focus!=null)focus.Restore();
            }
            foreach(var hud in SceneObjects<PlayerInventoryHUD>())
            {
                if(!hud.HasPerformedFirstTimeInitialise())continue;
                if(Plugin.BackpackCapacity()==6)NativeInventoryState.Restore(hud,"m_ExpandItemList");
                hud.PopulateWithItemContainer(false);BackpackHud.Adjust(hud);
            }
            foreach(var desk in SceneObjects<DeskMenu>())
            {
                if(!desk.HasPerformedFirstTimeInitialise())continue;
                DeskTabs.Rebind(desk);DeskLayout.Prepare(desk);desk.RefreshAllSlotsWithCurrentContainer();
                if(desk.gameObject.activeInHierarchy)DeskTabs.Shown(desk);else DeskLayout.Apply(desk,"live");
            }
            Canvas.ForceUpdateCanvases();StorageNavigation.AfterRefresh();QolLayoutRefresh.Changed();
        }
    }
}
