using System;
namespace TE2_Qol
{
    // A newly shown/pooled tooltip gets one post-layout pass without needing
    // another selection event. Internal rebinds do not schedule an endless loop.
    internal sealed class TooltipLayoutGate
    {
        private object _owner,_item;
        private bool _pending,_refreshing;
        internal void Open(object owner,object item)
        {
            if(object.ReferenceEquals(owner,_owner)&&object.ReferenceEquals(item,_item))return;
            _owner=owner;_item=item;_pending=true;
        }
        internal bool Reconcile(Action refresh)
        {
            if(!_pending||_refreshing)return false;
            _pending=false;_refreshing=true;
            try{refresh();return true;}
            finally{_refreshing=false;}
        }
        internal void Reset(){_owner=_item=null;_pending=false;}
    }
}
