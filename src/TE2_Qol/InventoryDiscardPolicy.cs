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
