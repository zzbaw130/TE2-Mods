using System;

namespace TE2_Qol
{
    internal static class InventoryDiscardPolicy
    {
        internal const int Hand=-1,Invalid=-2;
        internal static int HudIndex(int page,int slot,int columns,int capacity)
        {
            if(slot==Hand)return Hand;
            if(page<0||columns<=0||slot<0||slot>=columns)return Invalid;
            long index=(long)page*columns+slot;
            return index<capacity?(int)index:Invalid;
        }
    }
}


namespace TE2_Qol
{
    internal enum DiscardGestureResult {None,ShortClick,Drop}
    // A hold belongs to an item identity, not its mutable position in the inventory list.
    internal sealed class DiscardGesture
    {
        internal bool Pressed {get;private set;}
        internal bool Completed {get;private set;}
        internal bool Cancelled {get;private set;}
        internal float Elapsed {get;private set;}
        internal void Begin(){Pressed=true;Completed=false;Cancelled=false;Elapsed=0f;}
        internal void Reset(){Pressed=false;Completed=false;Cancelled=false;Elapsed=0f;}
        internal DiscardGestureResult Step(bool held,bool released,bool sameTarget,float delta,float duration)
        {
            if(!Pressed)return DiscardGestureResult.None;
            if(!sameTarget)Cancelled=true;
            if(released||!held)
            {
                bool shortClick=released&&!Cancelled&&!Completed;
                Reset();return shortClick?DiscardGestureResult.ShortClick:DiscardGestureResult.None;
            }
            if(Cancelled||Completed)return DiscardGestureResult.None;
            Elapsed+=Math.Max(0f,delta);
            if(Elapsed<Math.Max(0f,duration))return DiscardGestureResult.None;
            Completed=true;return DiscardGestureResult.Drop;
        }
    }
}
