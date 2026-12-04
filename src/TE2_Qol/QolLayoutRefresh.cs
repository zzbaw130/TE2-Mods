using HarmonyLib;
using UnityEngine;
using System.Collections.Generic;

namespace TE2_Qol
{
    internal static class QolLayoutRefresh
    {
        internal static int Version{get;private set;}
        internal static bool Refreshing;
        internal static bool Pending{get{return _pending;}}
        private static bool _active;
        private static bool _pending;
        private static readonly List<QolLayoutWatcher> Views=new List<QolLayoutWatcher>();
        private static int _width,_height;
        internal static void Start()
        {
            if(_active)return;_active=true;
            _width=Screen.width;_height=Screen.height;Version++;
            QualityManager.PostScreenChangeEvent+=Changed;
            foreach(var menu in LiveCapacity.SceneObjects<BaseMenuBehaviour>())Watch(menu);
            foreach(var hud in LiveCapacity.SceneObjects<PlayerInventoryHUD>())Watch(hud);
        }
        internal static void Stop(){if(_active)QualityManager.PostScreenChangeEvent-=Changed;_active=false;_pending=false;Views.Clear();}
        internal static void Changed(){if(_active&&!Refreshing)_pending=true;}
        internal static void Register(QolLayoutWatcher view){if(!Views.Contains(view))Views.Add(view);if(_active)_pending=true;}
        internal static void Unregister(QolLayoutWatcher view){Views.Remove(view);}
        internal static void Tick()
        {
            if(!_active)return;
            if(_width!=Screen.width||_height!=Screen.height)
            {_width=Screen.width;_height=Screen.height;_pending=true;}
            if(!_pending)return;
            Refreshing=true;
            try
            {
                Canvas.ForceUpdateCanvases();_pending=false;Version++;
                var views=new List<QolLayoutWatcher>(Views);
                views.Sort((a,b)=>Priority(a!=null?a.Target:null).CompareTo(Priority(b!=null?b.Target:null)));
                foreach(var view in views)if(view!=null)view.Refresh();
                // Dependent anchors must be final before rebuilding their tooltip trees.
                CraftIngredientNames.RefreshOpenGeometry();
                ItemTooltipDetails.RefreshOpenGeometry();
            }
            catch(System.Exception e){_pending=false;Plugin.Log.LogWarning("[qol layout batch] "+e);}
            finally{Refreshing=false;}
        }
        private static int Priority(Component target)
        {
            if(target is InGameRootMenu)return 0;
            if(target is PlayerInventoryHUD)return 1;
            if(target is PlayerInventoryMenu)return 2;
            if(target is DeskMenu)return 3;
            return 4;
        }
        internal static void Watch(Component target)
        {
            if(!_active||!(target is PlayerInventoryMenu||target is DeskMenu||target is CraftingMenu
                ||target is JournalFavoursMenu||target is LootingMenu||target is MainMap
                ||target is InGameRootMenu||target is PlayerInventoryHUD))return;
            var watcher=target.GetComponent<QolLayoutWatcher>();
            if(watcher==null)watcher=target.gameObject.AddComponent<QolLayoutWatcher>();
            watcher.Target=target;watcher.Invalidate();Changed();
        }
        internal static void Reflow(Component target)
        {
            var root=target as InGameRootMenu;
            if(root!=null){DeskTabs.RefreshGeometry();NpcTalkPages.RefreshGeometry(root);return;}
            var inventory=target as PlayerInventoryMenu;if(inventory!=null){InventoryPaging.RefreshGeometry(inventory);return;}
            var desk=target as DeskMenu;if(desk!=null){DeskTabs.RefreshGeometry();DeskLayout.Apply(desk,"resolution");return;}
            var hud=target as PlayerInventoryHUD;if(hud!=null){BackpackHud.RefreshGeometry(hud);return;}
            var journal=target as JournalFavoursMenu;
            if(journal!=null){var view=journal.GetComponent<TrackingJournalView>();if(view!=null)view.RefreshGeometry();return;}
            var craft=target as CraftingMenu;
            if(craft!=null){foreach(var tint in craft.GetComponentsInChildren<CraftRecipeTint>(true))tint.RefreshGeometry();return;}
            var pockets=target.GetComponent<NativePocketPreview>();if(pockets!=null){pockets.RefreshGeometry();return;}
            var map=target as MainMap;if(map!=null)MapNameControls.For(map).AfterPins();
        }
    }
    public sealed class QolLayoutWatcher:MonoBehaviour
    {
        internal Component Target;
        private readonly LayoutRefreshGate _gate=new LayoutRefreshGate();
        private void OnEnable(){_gate.Invalidate();QolLayoutRefresh.Register(this);}
        private void OnDisable(){QolLayoutRefresh.Unregister(this);}
        private void OnDestroy(){QolLayoutRefresh.Unregister(this);}
        private void OnRectTransformDimensionsChange()
        {
            if(QolLayoutRefresh.Refreshing)return;
            _gate.Invalidate();QolLayoutRefresh.Changed();
        }
        internal void Invalidate(){_gate.Invalidate();}
        internal void Refresh()
        {
            if(Target==null||!_gate.NeedsRefresh(QolLayoutRefresh.Version,gameObject.activeInHierarchy))return;
            try{QolLayoutRefresh.Reflow(Target);}
            catch(System.Exception e){Plugin.Log.LogWarning("[qol layout] "+e);}
            finally{_gate.Complete(QolLayoutRefresh.Version);}
        }
    }
    internal static class QolLayoutPatches
    {
        [HarmonyPostfix,HarmonyPatch(typeof(BaseMenuBehaviour),"Show")]
        private static void Shown(BaseMenuBehaviour __instance,bool __result){if(__result)QolLayoutRefresh.Watch(__instance);}
        [HarmonyPostfix,HarmonyPatch(typeof(PlayerInventoryHUD),"SingleTimeInitialize")]
        private static void HudReady(PlayerInventoryHUD __instance){QolLayoutRefresh.Watch(__instance);}
    }
}
