namespace TE2_Qol
{
    internal sealed class LayoutRefreshGate
    {
        private int _version=-1;
        private bool _dirty=true;
        internal void Invalidate(){_dirty=true;}
        internal bool NeedsRefresh(int version,bool visible){return visible&&(_dirty||_version!=version);}
        internal void Complete(int version){_version=version;_dirty=false;}
    }
}
