namespace TE2_Qol
{
    internal static class ItemTargetData
    {
        internal static ItemData Resolve(InventoryItem slot)
        {
            if(slot==null)return null;var item=slot.GetItemDataForItem();
            if(item==null&&slot.LinkedItemDataID>=0&&slot.m_ContentObject!=null&&slot.m_ContentObject.sprite!=null&&slot.m_ContentObject.gameObject.activeInHierarchy&&ItemManager.GetInstance()!=null)item=ItemManager.GetInstance().GetItemDataWithID(slot.LinkedItemDataID);
            return item;
        }
    }
}
