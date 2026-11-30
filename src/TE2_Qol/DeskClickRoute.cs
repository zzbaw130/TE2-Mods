namespace TE2_Qol {
    internal struct DeskClickRoute
    {
        internal bool FromHidden,IntoHidden;
        internal static bool Enabled(bool hasHiddenAccess,bool configured,bool left){return hasHiddenAccess&&configured&&left;}
        internal static DeskClickRoute Calculate(bool fromBackpack,bool fromHidden,bool contraband)
        {return new DeskClickRoute{FromHidden=!fromBackpack&&fromHidden,IntoHidden=fromBackpack&&contraband};}
    }
}
