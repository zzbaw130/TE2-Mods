namespace TE2_Qol
{
    internal enum TrackingSourceKind { NpcDesk,OtherDesk,Pocket,Vendor }
    internal sealed class TrackingSource
    {
        internal TrackingSourceKind Kind;
        internal DeskInteraction Desk;
        internal Character Character;
        internal Vendor Vendor;
        internal ItemContainer Container;
    }
}
