namespace TE2_KeyboardTweak
{
    internal static class KeyboardFocusPolicy
    {
        internal static bool UiAction(string action,string horizontal,string vertical,string submit,string cancel)
        {return action==horizontal||action==vertical||action==submit||action==cancel||BindingPolicy.Navigation(action)||action=="UI_Close"||action=="UI_Save";}
    }
}
