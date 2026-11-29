namespace TE2_Qol
{
    internal enum BackpackHudMode { 分页, 平铺 }
    internal static class HudDisplayPolicy
    {
        internal static bool Flat(BackpackHudMode mode,int capacity)
        {return mode==BackpackHudMode.平铺&&capacity>CapacityPolicy.Columns;}
        internal static int Columns(bool flat,int capacity)
        {return flat?(capacity+1)/2:CapacityPolicy.Columns;}
        internal static int Index(bool flat,int page,int slot,int capacity)
        {return InventoryDiscardPolicy.HudIndex(flat?0:page,slot,flat?capacity:CapacityPolicy.Columns,capacity);}
    }
}
