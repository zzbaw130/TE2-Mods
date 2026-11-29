namespace TE2_Qol
{
    internal static class PlayerDeskPolicy
    {
        internal static bool HiddenVisible(bool own,bool playerDesk,bool shared){return own||(playerDesk&&shared);}
        internal static bool Instant(bool playerDesk,bool shared){return playerDesk&&shared;}
    }
}
