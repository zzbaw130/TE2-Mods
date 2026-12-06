using UnityEngine;
namespace TE2_Qol
{
    internal static class InventoryUiLifetime
    {
        internal static void Retire(GameObject view)
        {
            if(view==null)return;
            if(view.GetComponent<RetiredInventoryUi>()==null)view.AddComponent<RetiredInventoryUi>();
            // Camera target changes can be invoking InventoryItem.ResetTooltip while
            // split-screen creation removes extra slots. Unsubscribing in OnDestroy
            // does not remove a delegate from the invocation already in progress.
            // Keep its native object alive but inactive until that dispatch finishes.
            view.SetActive(false);
            view.transform.SetParent(null,false);
            Object.Destroy(view);
        }
        internal static bool IsRetiring(Component view)
        {
            for(var node=view.transform;node!=null;node=node.parent)
                if(node.GetComponent<RetiredInventoryUi>()!=null)return true;
            return false;
        }
    }
    public sealed class RetiredInventoryUi:MonoBehaviour{}
}
