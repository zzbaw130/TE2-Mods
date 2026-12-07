namespace TE2_Qol
{
    internal static class HeldItemStow
    {
        internal static bool TryStow(Player player,Item item)
        {
            if(player==null||item==null||player.GetEquippedItem()!=item||player.GetIsKnockedOut()||player.m_bPendingRequest
                ||item.m_ItemData==null||!item.m_ItemData.m_CanBeEquiped||player.m_ItemContainer==null)return false;

            if(player.m_ItemContainer.GetFreeSpaceCount()>0)
                return player.SetEquippedItem(null,true,true,RPC_CallContexts.Unknown);

            // The profile menu can still put on a held outfit with a full backpack.
            // The outfit that was worn takes the newly freed hand slot.
            if(item.OutfitData==null)return false;
            var worn=player.GetOutFit();
            if(worn==item||!player.CanEquipItem(worn)||!player.SetEquippedItem(null,true,false,RPC_CallContexts.Unknown))return false;
            player.SetOutFit(item,true,false,RPC_CallContexts.Unknown);
            if(worn!=null)player.SetEquippedItem(worn,true,false,RPC_CallContexts.Unknown);
            return true;
        }
    }
}
