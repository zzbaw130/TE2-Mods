using TE2_ModMenu;
namespace TE2_Qol
{
    internal static class HudItemUse
    {
        private static readonly System.Reflection.FieldInfo Allowed=HarmonyLib.AccessTools.Field(typeof(Player),"m_AllowedUsableItem");
        internal static bool Owned(Player player,Item item)
        {
            return player!=null&&item!=null&&item.m_NetView!=null
                &&(player.GetEquippedItem()==item||(player.m_ItemContainer!=null&&player.m_ItemContainer.HasSpecificItem(item.m_NetView.viewID)));
        }
        internal static bool TryUse(Player player,Item item)
        {
            if(!Owned(player,item))return Reject(player,"item missing or no longer owned");
            if(item.IsInUse())return Reject(player,"item already in use");
            if(item.m_ItemData==null||!item.m_ItemData.IsConsumable())return Reject(player,"item is not a consumable");
            if(!item.IsImmediateUse())return Reject(player,"item is not immediate-use");
            if(!player.CheckInputEnabled(Player.PlayerInputs.UseItem))return Reject(player,"native UseItem input disabled");
            var allowed=(ItemData)Allowed.GetValue(player);
            if(allowed!=null&&allowed.m_ItemDataID!=item.ItemDataID)return Reject(player,"native allowed-item restriction="+allowed.m_ItemDataID+" actual="+item.ItemDataID);
            // Backpack items normally have a null owner. Bind for immediate native
            // consumption without equipping, transferring, or replacing the hand.
            var owner=item.GetOwner();var data=item.m_ItemData;bool changed=owner!=player;
            try
            {
                if(changed)item.SetOwner(player);
                if(!item.CanUse())return Reject(player,"native Item.CanUse returned false for item="+item.ItemDataID);
                if(HudUseTrace.Enabled)HudUseTrace.Write(player,"calling native Item.Use item="+item.ItemDataID+" temporaryOwner="+changed);
                item.Use();if(HudUseTrace.Enabled)HudUseTrace.Write(player,"native Item.Use returned inUse="+(item!=null&&item.IsInUse())+" owned="+Owned(player,item));return true;
            }
            finally
            {
                // Do not overwrite another owner or an already recycled instance.
                if(changed&&item!=null&&item.m_ItemData==data&&item.GetOwner()==player)item.SetOwner(owner);
            }
        }
        private static bool Reject(Player player,string reason){HudUseTrace.Write(player,"reject "+reason);return false;}
    }
}
