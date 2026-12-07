using HarmonyLib;
using UnityEngine;
namespace TE2_Qol
{
    internal static class QolRuntimeCleanup
    {
        internal static void CaptureExisting()
        {
            foreach(var c in LiveCapacity.SceneObjects<ItemContainer>())ContainerCapacity.Remember(c);
            foreach(var menu in LiveCapacity.SceneObjects<PlayerInventoryMenu>())
                if(menu.HasPerformedFirstTimeInitialise())NativeInventoryState.Capture(menu,menu.transform);
            foreach(var hud in LiveCapacity.SceneObjects<PlayerInventoryHUD>())
            {
                if(!hud.HasPerformedFirstTimeInitialise())continue;
                var root=Traverse.Create(hud).Field("m_ExpandParent").GetValue<GameObject>();
                if(root!=null)NativeInventoryState.Capture(hud,root.transform);
            }
            foreach(var desk in LiveCapacity.SceneObjects<DeskMenu>())if(desk.HasPerformedFirstTimeInitialise())DeskLayout.Capture(desk);
        }
        internal static void Restore()
        {
            VendorRecovery.Reset();
            InventorySlotNavigation.Restore();
            // Called after unpatching, so native repopulation cannot re-install mod UI.
            foreach(var tracker in LiveCapacity.SceneObjects<DeskItemTracker>())tracker.Cancel(true);
            foreach(var view in LiveCapacity.SceneObjects<TrackingJournalView>())view.Stop();
            NpcTalkPages.Stop();
            foreach(var view in LiveCapacity.SceneObjects<CraftRecipeAppearance>())view.Stop();
            foreach(var view in LiveCapacity.SceneObjects<CraftIngredientNames>())view.Stop();
            foreach(var view in LiveCapacity.SceneObjects<ItemTooltipDetails>())if(view!=null)view.Stop();
            // Every remaining Unity behaviour belongs to this assembly; remove it so its
            // own Update/events cannot keep running after the plugin is disabled.
            foreach(var behaviour in LiveCapacity.SceneObjects<MonoBehaviour>())
            {
                if(behaviour==null||behaviour is Plugin||behaviour.GetType().Assembly!=typeof(Plugin).Assembly)continue;
                Object.DestroyImmediate(behaviour);
            }
            ContainerCapacity.RestoreNative();
            foreach(var menu in LiveCapacity.SceneObjects<PlayerInventoryMenu>())
                if(menu.HasPerformedFirstTimeInitialise()){InventoryPaging.RestoreNative(menu);menu.RefreshAllSlotsWithCurrentContainer();}
            foreach(var hud in LiveCapacity.SceneObjects<PlayerInventoryHUD>())
            {
                if(!hud.HasPerformedFirstTimeInitialise())continue;
                BackpackHud.InvalidateNavigation(hud);
                NativeInventoryState.Restore(hud,"m_ExpandItemList");hud.PopulateWithItemContainer(false);
            }
            foreach(var desk in LiveCapacity.SceneObjects<DeskMenu>())
                if(desk.HasPerformedFirstTimeInitialise()){DeskLayout.Restore(desk);DeskTitleText.Restore(desk);desk.RefreshAllSlotsWithCurrentContainer();}
            HudVisibilityPatches.Restore();ItemKnowledgeCatalog.Stop();TooltipTextMeasurements.Clear();TrackingTopology.DesksChanged();
        }
    }
}
