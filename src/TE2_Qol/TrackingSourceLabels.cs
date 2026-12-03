namespace TE2_Qol
{
    internal static class TrackingSourceLabels
    {
        internal static string Describe(TrackingSource source)
        {
            if(source==null)return QolText.T("Tracking.NotFound");
            if(source.Desk!=null)
            {
                var owner=source.Desk.GetOwner();
                if(owner!=null&&owner.m_CharacterCustomisation!=null)return QolText.DeskName(owner.m_CharacterCustomisation.m_DisplayName);
                string tag=source.Desk.m_DeskNameOverrideTag,text;
                if(!string.IsNullOrEmpty(tag)&&tag!="Text.Desk.UnownedDesk")
                {if(Localization.Get(tag,out text,Localization.GameSupportedLanguages.Unset)&&!string.IsNullOrEmpty(text)&&text!=tag)return text;}
                return source.Container!=null?ItemKnowledgeIndex.Label(DeskSourceClassifier.Resolve(source.Container,source.Desk)):ItemKnowledgeIndex.Label(ItemSource.Desk);
            }
            var character=source.Character;
            string name=character!=null&&character.m_CharacterCustomisation!=null?character.m_CharacterCustomisation.m_DisplayName:"NPC";
            return source.Kind==TrackingSourceKind.Vendor?QolText.Parts(QolText.N("Text.Shop.ForSale"),name):QolText.Owned("Text.Looting.Pockets",name);
        }
    }
}
