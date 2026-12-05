using TE2_ModMenu;
namespace TE2_Qol
{
    internal static class GameplayInputContext
    {
        internal static bool AllowsWorld(Player player)
        {
            return player!=null&&player.m_Gamer!=null&&InputApi.IsScope(player.m_Gamer.m_RewiredPlayer,InputUseScope.World)
                &&!HudControllerBrowser.BlocksWorld(player)&&!HudItemActions.ConsumesMouse(player)&&!ControllerMenuInput.Reserved(player);
        }
    }
}
