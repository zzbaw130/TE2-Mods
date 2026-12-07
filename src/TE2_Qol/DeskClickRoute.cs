namespace TE2_Qol {
    internal struct DeskClickRoute
    {
        internal bool FromHidden,IntoHidden;
        internal static bool Enabled(bool hasHiddenAccess,bool configured,bool left){return hasHiddenAccess&&configured&&left;}
        internal static DeskClickRoute Calculate(bool fromBackpack,bool fromHidden,bool contraband,bool drawerFull,bool hiddenFull)
        {
            // When both sections are full, let the native transfer report the preferred section as full.
            bool intoHidden=contraband ? !hiddenFull||drawerFull : drawerFull&&!hiddenFull;
            return new DeskClickRoute{FromHidden=!fromBackpack&&fromHidden,
                IntoHidden=fromBackpack&&intoHidden};
        }
    }
}
