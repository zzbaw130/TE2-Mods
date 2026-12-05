namespace TE2_ModMenu
{
    internal static class BindingDialogLifetime
    {
        internal static void Release(T17DialogBox dialog)
        {if(dialog.IsActive)dialog.Hide();else T17DialogBoxManager.ReleaseMe(dialog);}
    }
}
