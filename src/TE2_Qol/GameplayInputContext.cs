using TE2_ModMenu;
namespace TE2_Qol
{
    internal static class GameplayInputContext
    {
        internal static bool AllowsWorld(Player player)
        {
            return InputApi.IsArea(player,InputArea.World);
        }
    }
}
