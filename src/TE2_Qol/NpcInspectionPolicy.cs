namespace TE2_Qol
{
    internal static class NpcInspectionPolicy
    {
        internal static bool Human(Character npc)
        {
            if(npc==null||npc is Player||npc.m_ItemContainer==null)return false;
            var kind=npc.m_ItemContainer.m_ContainerType;
            return kind==ItemContainer.ItemContainerType.Inmate||kind==ItemContainer.ItemContainerType.Guard;
        }
    }
}
