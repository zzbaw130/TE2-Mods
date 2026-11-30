namespace TE2_ModMenu
{
    internal static class KeyboardFocusPolicy
    {
        internal static bool FilterRawKeyboard(string context)
        {return BindingPolicy.Self(context)||context==BindingPolicy.InteractionContext||context=="地图";}
        internal static bool UiAction(string action,string horizontal,string vertical,string submit,string cancel)
        {return action!="UI_Close"&&(action==horizontal||action==vertical||action==submit||action==cancel||BindingPolicy.Navigation(action)||action=="UI_Save");}
    }
}
