using TE2_ModMenu;
namespace TE2_Qol
{
    // Native interactions run before menu shortcuts and can consume a shared
    // button even when the nearby object has no corresponding interaction.
    internal static class ControllerMenuInput
    {
        internal static readonly string[] Shortcuts={"Open Ingame Menu","Hotkey_CraftingMenu","Hotkey_Journal","OpenMainMap","Pause"};
        internal static bool Reserved(Player player)
        {
            if(!Plugin.Focused||player==null||player.m_Gamer==null||!player.m_Gamer.IsLocal())return false;
            var input=player.m_Gamer.m_RewiredPlayer;
            if(input==null||!InputApi.IsController(input)||!InputApi.IsContext(input,InputPage.Game))return false;
            foreach(string action in Shortcuts)if(input.GetButtonDown(action)||input.GetButton(action)||input.GetButtonUp(action))return true;
            return false;
        }
        internal static bool OpensMenu(string method)
        {return method=="ProcessShowSelfMenu"||method=="ProcessShowMap"||method=="ProcessShowPauseMenu";}
    }
}
