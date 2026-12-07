using UnityEngine.EventSystems;
namespace TE2_Qol
{
    // Accepted item clicks continue to ModMenu's lower-priority storage filter.
    internal static class ItemPointerFilter
    {
        internal static bool Click(T17Button button,PointerEventData data)
        {
            if(data==null||button==null)return true;
            var slot=button.GetComponentInParent<InventoryItem>();
            if(slot==null)return true;
            if(data.button!=PointerEventData.InputButton.Left||!button.IsActive()||!button.IsInteractable()
                ||!button.m_bCanInteractWithMouse||!T17RewiredStandaloneInputModule.ShouldSelectableAcceptPointer(button))return false;

            var hud=slot.GetComponentInParent<PlayerInventoryHUD>();
            if(hud==null||slot!=hud.m_CurrentEquippedItem||slot.InteractableElement!=button)return true;
            var player=hud.CurrentGamePlayer;
            if(Plugin.Focused&&player!=null&&player.m_Gamer!=null&&player.m_Gamer.IsLocal()
                &&!player.IsBrowsingMainMap&&!player.IsBrowsingPauseMenu&&!player.GetIsImmobilised()&&!player.IsInteracting()
                &&InGameMenuFlow.Instance!=null&&!InGameMenuFlow.Instance.AnyMenusOpen(player.m_PlayerCameraManagerBindingID)
                &&!T17DialogBoxManager.HasDialogsForGamer(player.m_Gamer)&&!HudItemActions.ConsumesMouse(player))
                HeldItemStow.TryStow(player,slot.GetLinkedItem());
            return false;
        }
    }
}
