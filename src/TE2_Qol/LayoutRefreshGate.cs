namespace TE2_Qol
{
    internal sealed class LayoutRefreshGate
    {
        private int _version=-1;
        private bool _dirty=true;
        private bool _hasGeometry;
        private UnityEngine.Rect _bounds,_parent;
        internal bool Observe(UnityEngine.Rect bounds,UnityEngine.Rect parent)
        {
            bool changed=_hasGeometry&&(!Same(bounds,_bounds)||!Same(parent,_parent));
            if(!_hasGeometry||changed){_bounds=bounds;_parent=parent;_hasGeometry=true;_dirty=true;}
            return changed;
        }
        private static bool Same(UnityEngine.Rect a,UnityEngine.Rect b)
        {return (a.position-b.position).sqrMagnitude<.0001f&&(a.size-b.size).sqrMagnitude<.0001f;}
        internal void Invalidate(){_dirty=true;}
        internal bool NeedsRefresh(int version,bool visible){return visible&&(_dirty||_version!=version);}
        internal void Complete(int version){_version=version;_dirty=false;}
    }
}
