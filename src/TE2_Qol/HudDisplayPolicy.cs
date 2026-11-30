namespace TE2_Qol
{
    internal static class HudDisplayPolicy
    {
        internal static bool Flat(int capacity){return capacity>CapacityPolicy.Columns;}
        internal static int Columns(int capacity){return Flat(capacity)?(capacity+1)/2:CapacityPolicy.Columns;}
        internal static int Index(int slot,int capacity)
        {return InventoryDiscardPolicy.HudIndex(0,slot,capacity,capacity);}
    }
}
