namespace TE2_Qol
{
    internal static class DeskSourceClassifier
    {
        internal static ItemSource FromTag(string tag)
        {
            switch(tag){
                case "Text.Desk.MedicDesk":case "Text.Editor.Zone.MedicDesk.Name":return ItemSource.MedicalDesk;
                case "Text.Desk.MaintenanceDesk":case "Text.Editor.Zone.MaintenanceDesk.Name":return ItemSource.MaintenanceDesk;
                case "Text.Desk.ContrabandDesk":case "Text.Editor.Zone.ContrabandDesk.Name":return ItemSource.ContrabandDesk;
                default:return ItemSource.None;
            }
        }
        internal static ItemSource Resolve(ItemContainer container,DeskInteraction desk)
        {
            var tagged=FromTag(desk.m_DeskNameOverrideTag);if(tagged!=ItemSource.None)return tagged;
            if(container.m_ContainerType==ItemContainer.ItemContainerType.DeskInmate)return ItemSource.InmateDesk;
            if(container.m_ContainerType==ItemContainer.ItemContainerType.DeskGuard)return ItemSource.GuardDesk;
            var owner=desk.GetOwner();
            if(owner!=null){if(owner.m_CharacterRole==CharacterRole.Inmate)return ItemSource.InmateDesk;
                if(owner.m_CharacterRole==CharacterRole.Guard)return ItemSource.GuardDesk;}
            var rooms=RoomManager.GetInstance();var room=rooms!=null&&rooms.IsInited()?rooms.LookUpRoom(desk.transform.position):null;
            if(room!=null)switch(room.location){
                case RoomBlob.eLocation.Infirmary:case RoomBlob.eLocation.InfirmaryStockRoom:return ItemSource.MedicalDesk;
                case RoomBlob.eLocation.Maintenance:return ItemSource.MaintenanceDesk;
                case RoomBlob.eLocation.ContrabandRoom:return ItemSource.ContrabandDesk;
            }
            return ItemSource.Desk;
        }
    }
}
