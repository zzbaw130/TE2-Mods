namespace TE2_Qol {
    internal struct DeskClickRoute
    {
        internal bool FromHidden,IntoHidden;
        internal static bool Enabled(bool split,bool configured,bool left){return split&&configured&&left;}
        internal static DeskClickRoute Calculate(bool fromBackpack,bool hiddenTab)
        {return new DeskClickRoute{FromHidden=!fromBackpack&&hiddenTab,IntoHidden=fromBackpack&&hiddenTab};}
    }
}