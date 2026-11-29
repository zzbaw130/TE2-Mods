using System;
namespace TE2_Qol
{
    internal static class CapacityPolicy
    {
        internal const int Columns = 6;
        internal const int CombinedDeskMaximum = 18;
        internal static int DeskMaximum = 24;
        internal static int BackpackMaximum = 18;
        internal static int Normalize(int value, int minimum, int maximum)
        {
            int rounded = (int)Math.Round(value / (double)Columns, MidpointRounding.AwayFromZero) * Columns;
            return Math.Max(minimum, Math.Min(maximum, rounded));
        }
        internal static bool NativeDesk(int drawer, int hidden) { return drawer == 12 && hidden == 6; }
        internal static bool SplitDesk(int drawer,int hidden)
        {return drawer>0&&hidden>0&&drawer+hidden>CombinedDeskMaximum;}
        internal static bool RequiresShrinkConfirmation(int oldBackpack,int oldDrawer,int oldHidden,int backpack,int drawer,int hidden)
        {return backpack<oldBackpack || drawer<oldDrawer || hidden<oldHidden;}
    }
}
