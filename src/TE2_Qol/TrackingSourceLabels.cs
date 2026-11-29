namespace TE2_Qol
{
    internal static class TrackingSourceLabels
    {
        internal static string Describe(TrackingSource source)
        {
            if(source==null)return "暂未找到";
            if(source.Desk!=null)
            {
                var owner=source.Desk.GetOwner();
                if(owner!=null&&owner.m_CharacterCustomisation!=null)return owner.m_CharacterCustomisation.m_DisplayName+"的工作台";
                string tag=source.Desk.m_DeskNameOverrideTag,text;
                if(!string.IsNullOrEmpty(tag))
                {Localization.Get(tag,out text,Localization.GameSupportedLanguages.Unset);if(!string.IsNullOrEmpty(text)&&text!=tag)return text;}
                return "公共工作台";
            }
            var character=source.Character;
            string name=character!=null&&character.m_CharacterCustomisation!=null?character.m_CharacterCustomisation.m_DisplayName:"NPC";
            return source.Kind==TrackingSourceKind.Vendor?name+"出售中":name+"的口袋";
        }
    }
}
