namespace TE2_Qol
{
    // Rebound primary input can invoke QoL's storage behavior without giving
    // ModMenu ownership of the setting or transfer routing. Mouse/rebound input
    // and native UI submission share DeskLeftClick.Activate's validated transfer.
    public static class StorageUiAccess
    {
        public static bool Split(DeskMenu desk){return desk!=null&&DeskLayout.Split(desk);}
        public static bool Hidden(DeskMenu desk){return desk!=null&&DeskTabs.HiddenSelected(desk);}
        public static bool Primary(T17Button button,UnityEngine.EventSystems.PointerEventData data)
        {return DeskLeftClick.PointerClick(button,data,Plugin.SmartStorage.Value);}
        public static bool BlockBackpackSecondary(PlayerInventoryMenu menu)
        {
            if(!Plugin.SmartStorage.Value||menu==null)return false;
            var root=menu.GetComponentInParent<InGameRootMenu>();
            if(root==null||root.m_CurrentInGameMenuType!=InGameRootMenu.InGameMenuTypeToOpen.Desk)return false;
            var desk=root.GetCurrentOpenMenu() as DeskMenu;
            return desk!=null&&DeskLayout.CanViewHidden(desk);
        }
    }
}
