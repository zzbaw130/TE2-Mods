using System;
using UnityEngine;
namespace TE2_Qol
{
    internal struct TooltipLayoutGeometry
    {
        internal object Parent,Scope,Player,RecipeSlot,Font;
        internal int Version,FontSize;
        internal float RootWidth,LineSpacing;
        internal Rect ParentRect,SafeBounds,RecipeRect;
        internal Vector3 ParentScale,ScopeScale,RecipeScale;
        internal Vector2 RecipeGap;
        internal string Language,Primary,Secondary,Cancel;
        internal bool Craft;

        internal bool SameLayout(TooltipLayoutGeometry other)
        {
            return Version==other.Version&&FontSize==other.FontSize&&RootWidth==other.RootWidth&&LineSpacing==other.LineSpacing
                &&ReferenceEquals(Parent,other.Parent)&&ReferenceEquals(Scope,other.Scope)&&ReferenceEquals(Player,other.Player)
                &&ReferenceEquals(RecipeSlot,other.RecipeSlot)&&ReferenceEquals(Font,other.Font)
                &&ParentRect.Equals(other.ParentRect)&&SafeBounds.size.Equals(other.SafeBounds.size)
                &&RecipeRect.Equals(other.RecipeRect)&&ParentScale.Equals(other.ParentScale)&&ScopeScale.Equals(other.ScopeScale)
                &&RecipeScale.Equals(other.RecipeScale)&&RecipeGap.Equals(other.RecipeGap)
                &&Language==other.Language&&Primary==other.Primary&&Secondary==other.Secondary&&Cancel==other.Cancel&&Craft==other.Craft;
        }
    }

    // A newly shown/pooled tooltip gets one post-layout pass without needing
    // another selection event. Internal rebinds do not schedule an endless loop.
    internal sealed class TooltipLayoutGate
    {
        private object _owner,_item;
        private bool _pending,_refreshing;
        private TooltipLayoutGeometry? _settled;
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
        internal bool NeedsLayout(TooltipLayoutGeometry bound,TooltipLayoutGeometry current)
        {return !_settled.HasValue||!_settled.Value.SameLayout(bound)||!bound.SameLayout(current);}
        internal void RememberLayout(TooltipLayoutGeometry layout){_settled=layout;}
    }
}
