namespace TE2_Qol
{
    internal static class NpcPocketKnowledge
    {
        internal static MapItemTracker.NetSaveData OrdinarySnapshot(MapItemTracker.NetSaveData data)
        {
            if(data==null||data.m_SerializedData==null)return data;
            var result=new MapItemTracker.NetSaveData();
            foreach(var entry in data.m_SerializedData)
            {
                if(entry==null)continue;
                var container=T17NetView.Find<ItemContainer>(entry.viewID);
                if(container==null||!NpcInspectionPolicy.Human(container.GetCharacterOwner())){result.m_SerializedData.Add(entry);continue;}
                var visible=new MapItemTracker.NetSaveData.NetContainerData{viewID=entry.viewID};
                if(entry.itemViewIDs!=null)foreach(int id in entry.itemViewIDs)
                    if(container.HasSpecificItem(id))visible.itemViewIDs.Add(id);
                if(visible.itemViewIDs.Count>0)result.m_SerializedData.Add(visible);
            }
            return result;
        }
        internal static void Reveal(Player player,Character npc)
        {
            if(player==null||player.m_MapItemTracker==null||!NpcInspectionPolicy.Human(npc))return;
            // Match native looting: only the ordinary inventory participates.
            // Native discovery handles pins, cooperative broadcast and saved state.
            player.m_MapItemTracker.OnContainerViewed(npc.m_ItemContainer);
            player.m_MapItemTracker.OnContainerClosed(npc.m_ItemContainer);
        }
    }
}
