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
                if(item!=null && item.gameObject.scene.IsValid())result.Add(item);
            return result.ToArray();
        }
        internal static bool TryApply(int backpack,int drawer,int hidden,out string message)
        {
            message=string.Empty;if(Applying){message="正在应用配置。";return false;}Applying=true;
            try
            {
                backpack=CapacityPolicy.Normalize(backpack,6,CapacityPolicy.BackpackMaximum);
                drawer=CapacityPolicy.Normalize(drawer,12,CapacityPolicy.DeskMaximum);
                hidden=CapacityPolicy.Normalize(hidden,6,CapacityPolicy.DeskMaximum);
                var packs=new List<ItemContainer>();
                foreach(var c in SceneObjects<ItemContainer>())
                {
                    if(c.m_ContainerType!=ItemContainer.ItemContainerType.Inmate && c.m_ContainerType!=ItemContainer.ItemContainerType.Guard)continue;
                    packs.Add(c);
                }
                var ownDesks=new HashSet<ItemContainer>();
                foreach(var p in SceneObjects<Player>()){var d=p.GetMyDesk();if(d!=null && d.m_LinkedItemContainer!=null)ownDesks.Add(d.m_LinkedItemContainer);}
                bool save=Plugin.Cfg.SaveOnConfigSet;Plugin.Cfg.SaveOnConfigSet=false;
                try
                {
                    Plugin.BackpackSlots.Value=backpack;Plugin.DeskDrawerSlots.Value=drawer;Plugin.DeskHiddenSlots.Value=hidden;
                    foreach(var c in packs)ContainerCapacity.SetBackpack(c);
                    foreach(var c in ownDesks){c.m_MaxSize=drawer;c.m_MaxHiddenSize=hidden;}
                    foreach(var menu in SceneObjects<PlayerInventoryMenu>())
                    {
                        if(!menu.HasPerformedFirstTimeInitialise())continue;
                        InventoryPaging.RestoreNative(menu);menu.RefreshAllSlotsWithCurrentContainer();
                    }
                    foreach(var hud in SceneObjects<PlayerInventoryHUD>())
                    {
                        if(!hud.HasPerformedFirstTimeInitialise())continue;
                        if(backpack==6)NativeInventoryState.Restore(hud,"m_ExpandItemList");
                        hud.PopulateWithItemContainer(false);HudPaging.Adjust(hud);
                    }
                    foreach(var desk in SceneObjects<DeskMenu>())
                    {
                        if(!desk.HasPerformedFirstTimeInitialise())continue;
                        DeskTabs.Rebind(desk);DeskLayout.Prepare(desk);desk.RefreshAllSlotsWithCurrentContainer();DeskLayout.Apply(desk,"live");
                    }
                    Plugin.Cfg.Save();
                }
                finally{Plugin.Cfg.SaveOnConfigSet=save;}
                message="已应用：背包 "+backpack+" 格，工作台 "+drawer+" 格，隐藏隔间 "+hidden+" 格。";return true;
            }
            catch(Exception e){Plugin.Log.LogError("[live] "+e);message="应用失败，请查看日志。";return false;}
            finally{Applying=false;}
        }
    }
}
