using HarmonyLib;
using UnityEngine;
using System.Collections.Generic;

namespace TE2_Qol
{
    internal static class QolLayoutRefresh
    {
        internal static int Version{get;private set;}
        internal static int TooltipVersion{get;private set;}
        internal static bool Refreshing;
        internal static bool Pending{get{return _pending;}}
        private static bool _active;
        private static bool _pending;
        private static bool _geometryPending;
        private static readonly List<QolLayoutWatcher> Views=new List<QolLayoutWatcher>();
        private static int _width,_height;
        internal static void Start()
        {
            if(_active)return;_active=true;
            _width=Screen.width;_height=Screen.height;Version++;TooltipVersion++;
            QualityManager.PostScreenChangeEvent+=Changed;
            foreach(var menu in LiveCapacity.SceneObjects<BaseMenuBehaviour>())Watch(menu);
            foreach(var hud in LiveCapacity.SceneObjects<PlayerInventoryHUD>())Watch(hud);
        }
        internal static void Stop(){if(_active)QualityManager.PostScreenChangeEvent-=Changed;_active=false;_pending=_geometryPending=false;Views.Clear();NativeInventoryPanels.ResetAll();}
        internal static void Changed(){if(_active&&!Refreshing){_pending=true;_geometryPending=true;}}
        internal static void Wake(){if(_active)_pending=true;}
        internal static void Register(QolLayoutWatcher view){if(!Views.Contains(view))Views.Add(view);view.CheckGeometry(true);}
        internal static void Unregister(QolLayoutWatcher view){Views.Remove(view);}
        internal static void Tick()
        {
            if(!_active)return;
            if(PlayerViewport.Changed()){_pending=true;_geometryPending=true;}
            if(_width!=Screen.width||_height!=Screen.height)
            {_width=Screen.width;_height=Screen.height;_pending=_geometryPending=true;}
            if(!_pending)return;
            Refreshing=true;
            try
            {
                Canvas.ForceUpdateCanvases();_pending=false;
                bool geometryChanged=_geometryPending;_geometryPending=false;
                if(geometryChanged)Version++;
                var views=new List<QolLayoutWatcher>(Views);
                foreach(var view in views)if(view!=null)view.CheckGeometry(false);
                views.RemoveAll(view=>view==null||!view.NeedsRefresh());
                views.Sort((a,b)=>Priority(a!=null?a.Target:null).CompareTo(Priority(b!=null?b.Target:null)));
                foreach(var view in views)if(view!=null)view.Refresh();
                // Dependent anchors must be final before rebuilding their tooltip trees.
                if(geometryChanged||views.Count>0)
                {
                    TooltipVersion++;
                    CraftIngredientNames.RefreshOpenGeometry();
                    ItemTooltipDetails.RefreshOpenGeometry();
                }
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
            if(!_active)return;
            var page=target as GameMenuBehaviour;if(page!=null)StorageNavigation.Mark(page);
            if(!(target is PlayerInventoryMenu||target is GameMenuBehaviour||target is MainMap
                ||target is InGameRootMenu||target is PlayerInventoryHUD))return;
            var watcher=target.GetComponent<QolLayoutWatcher>();
            if(watcher==null)watcher=target.gameObject.AddComponent<QolLayoutWatcher>();
            watcher.Target=target;watcher.CheckGeometry(true);
        }
        internal static void Reflow(Component target)
        {
            var page=target as GameMenuBehaviour;if(page!=null)StorageNavigation.Mark(page);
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
        private void OnEnable(){QolLayoutRefresh.Register(this);}
        private void OnDisable(){QolLayoutRefresh.Unregister(this);}
        private void OnDestroy(){QolLayoutRefresh.Unregister(this);}
        private void OnRectTransformDimensionsChange()
        {
            if(QolLayoutRefresh.Refreshing)return;
            CheckGeometry(true);
        }
        internal bool NeedsRefresh(){return Target!=null&&_gate.NeedsRefresh(QolLayoutRefresh.Version,gameObject.activeInHierarchy);}
        internal void CheckGeometry(bool notify)
        {
            if(Target==null)return;
            var rect=Target.transform as RectTransform;if(rect==null)return;
            var parent=rect.parent as RectTransform;
            bool changed=_gate.Observe(rect.rect,parent!=null?parent.rect:rect.rect);
            if(notify&&changed)QolLayoutRefresh.Changed();
            if(notify&&NeedsRefresh())QolLayoutRefresh.Wake();
        }
        internal void Refresh()
        {
            if(!NeedsRefresh())return;
            try{QolLayoutRefresh.Reflow(Target);CheckGeometry(false);_gate.Complete(QolLayoutRefresh.Version);}
            catch(System.Exception e){_gate.Invalidate();Plugin.Log.LogWarning("[qol layout] "+e);}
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
