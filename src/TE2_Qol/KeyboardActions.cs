namespace TE2_Qol
{
    public static class KeyboardActions
    {
        public static void TogglePause(){GamePause.RequestToggle();}
        internal static void Poll()
        {
            foreach(var gamer in Gamer.GetLocalGamers())if(gamer!=null&&gamer.m_RewiredPlayer!=null
                &&TE2_ModMenu.InputApi.Read(gamer.m_RewiredPlayer,Plugin.Id,"PauseGame").Down){TogglePause();break;}
        }
    }
}
