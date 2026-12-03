namespace TE2_Qol {
    internal struct DeskClickRoute
    {
        internal bool FromHidden,IntoHidden;
        internal static bool Enabled(bool hasHiddenAccess,bool configured,bool left){return hasHiddenAccess&&configured&&left;}
        internal static DeskClickRoute Calculate(bool fromBackpack,bool fromHidden,bool contraband,bool drawerFull,bool hiddenFull)
        {
            // Contraband always targets the hidden compartment and never
            // spills into the visible drawer. Ordinary items spill one way
            // only when the drawer is full and hidden storage has room.
            bool overflow=fromBackpack&&!contraband&&drawerFull&&!hiddenFull;
            return new DeskClickRoute{FromHidden=!fromBackpack&&fromHidden,
                IntoHidden=fromBackpack&&(contraband||overflow)};
        }
    }
}
