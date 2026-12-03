using UnityEngine.EventSystems;
namespace TE2_Qol
{
    // Item slots always use the native left click. QoL's lower-priority
    // pointer filter still receives accepted clicks through ModMenu.
    internal static class ItemPointerFilter
    {
        internal static bool Click(T17Button button,PointerEventData data)
        {
            if(data==null||button.GetComponentInParent<InventoryItem>()==null)return true;
            return data.button==PointerEventData.InputButton.Left
                &&button.IsActive()&&button.IsInteractable()&&button.m_bCanInteractWithMouse
                &&T17RewiredStandaloneInputModule.ShouldSelectableAcceptPointer(button);
        }
    }
}
