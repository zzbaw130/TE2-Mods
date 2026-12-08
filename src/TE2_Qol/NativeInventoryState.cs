using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;
using UnityEngine.UI;
namespace TE2_Qol
{
    internal sealed class GridState
    {
        private readonly T17GridLayoutGroup _grid;
        private readonly Vector2 _cell,_gap,_scale;
        private readonly bool _aspect,_resize;
        private readonly RectOffset _padding,_ourPadding;
        private readonly TextAnchor _alignment;
        internal T17GridLayoutGroup Target { get { return _grid; } }
        internal GridState(T17GridLayoutGroup grid)
        {
            _grid=grid;_cell=grid.cellSize;_gap=grid.spacing;_scale=grid.scalingFactor;
            _aspect=grid.scaleAspect;_resize=grid.resizeToFitChildren;_alignment=grid.childAlignment;
            _padding=new RectOffset(grid.padding.left,grid.padding.right,grid.padding.top,grid.padding.bottom);
            _ourPadding=new RectOffset(grid.ourPadding.left,grid.ourPadding.right,grid.ourPadding.top,grid.ourPadding.bottom);
        }
        internal void Restore()
        {
            CopyTo(_grid);
        }
        internal void CopyTo(T17GridLayoutGroup grid)
        {
            grid.cellSize=_cell;grid.spacing=_gap;grid.scalingFactor=_scale;grid.scaleAspect=_aspect;
            grid.resizeToFitChildren=_resize;grid.childAlignment=_alignment;
            grid.padding=new RectOffset(_padding.left,_padding.right,_padding.top,_padding.bottom);
            grid.ourPadding=new RectOffset(_ourPadding.left,_ourPadding.right,_ourPadding.top,_ourPadding.bottom);grid.ForceRefresh();
        }
    }
    internal static class NativeInventoryState
    {
        private sealed class Snapshot
        {
            internal InventoryItem[] Slots;
            internal Transform Root;
            internal readonly List<RectState> Rects=new List<RectState>();
            internal readonly Dictionary<LayoutGroup,bool> Groups=new Dictionary<LayoutGroup,bool>();
            internal readonly Dictionary<Selectable,Navigation> Navigation=new Dictionary<Selectable,Navigation>();
        }
        private static readonly Dictionary<Component,Snapshot> States=new Dictionary<Component,Snapshot>();
        internal static void Forget(Component owner){States.Remove(owner);}
        internal static void Capture(Component owner, Transform root)
        {
            if(States.ContainsKey(owner))return;
            var s=new Snapshot { Root=root,Slots=root.GetComponentsInChildren<InventoryItem>(true) };
            foreach(var rect in root.GetComponentsInChildren<RectTransform>(true))s.Rects.Add(new RectState(rect));
            foreach(var group in root.GetComponentsInChildren<LayoutGroup>(true))s.Groups[group]=group.enabled;
            foreach(var selectable in root.GetComponentsInChildren<Selectable>(true))s.Navigation[selectable]=selectable.navigation;
            States[owner]=s;
        }
        internal static void CaptureNavigation(Component owner,Selectable selectable)
        {
            Snapshot s;if(selectable!=null&&States.TryGetValue(owner,out s)&&!s.Navigation.ContainsKey(selectable))
                s.Navigation.Add(selectable,selectable.navigation);
        }
        internal static void Restore(Component owner,string arrayField)
        {
            Snapshot s;if(!States.TryGetValue(owner,out s))return;
            foreach(var slot in s.Root.GetComponentsInChildren<InventoryItem>(true))
                if(System.Array.IndexOf(s.Slots,slot)<0)slot.gameObject.SetActive(false);
            foreach(var rect in s.Rects)rect.Restore();
            foreach(var pair in s.Groups)if(pair.Key!=null)pair.Key.enabled=pair.Value;
            foreach(var pair in s.Navigation)if(pair.Key!=null)pair.Key.navigation=pair.Value;
            foreach(var slot in s.Slots)
            {
                slot.gameObject.SetActive(true);
                var group=slot.GetComponent<CanvasGroup>();
                if(group!=null){group.alpha=1f;group.blocksRaycasts=true;}
            }
            Traverse.Create(owner).Field(arrayField).SetValue(s.Slots);
        }
        // The native split-screen flow clones player one's live hierarchy, including
        // inactive slots. Hide alone would let those slots become the clone's baseline.
        internal static void PrepareClone(Component owner,string arrayField)
        {
            Snapshot s;if(!States.TryGetValue(owner,out s))return;
            Restore(owner,arrayField);
            foreach(var slot in s.Root.GetComponentsInChildren<InventoryItem>(true))
                if(System.Array.IndexOf(s.Slots,slot)<0)InventoryUiLifetime.Retire(slot.gameObject);
        }
    }
}
