using TE2_ModMenu;
namespace TE2_BetterKBM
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
            if(!Owned(player,item)||item.IsInUse()||item.m_ItemData==null||!item.m_ItemData.IsConsumable()
                ||!item.IsImmediateUse()||!player.CheckInputEnabled(Player.PlayerInputs.UseItem))return false;
            var allowed=(ItemData)Allowed.GetValue(player);
            if(allowed!=null&&allowed.m_ItemDataID!=item.ItemDataID)return false;
            // Backpack items normally have a null owner. Bind for immediate native
            // consumption without equipping, transferring, or replacing the hand.
            var owner=item.GetOwner();var data=item.m_ItemData;bool changed=owner!=player;
            try
            {
                if(changed)item.SetOwner(player);
                if(!item.CanUse())return false;
                item.Use();return true;
            }
            finally
            {
                // Do not overwrite another owner or an already recycled instance.
                if(changed&&item!=null&&item.m_ItemData==data&&item.GetOwner()==player)item.SetOwner(owner);
            }
        }
    }
}
