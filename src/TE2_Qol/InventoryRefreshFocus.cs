using HarmonyLib;
using TE2_ModMenu;
using UnityEngine;
using UnityEngine.UI;
namespace TE2_Qol
{
    // Slot content refresh must not manufacture a second controller highlight.
    internal sealed class InventoryRefreshFocus
    {
        private static readonly System.Reflection.FieldInfo Slots=AccessTools.Field(typeof(PlayerInventoryMenu),"m_InventoryItems");
        private static readonly System.Reflection.MethodInfo Clear=AccessTools.Method(typeof(Selectable),"InstantClearState");
        private static readonly System.Reflection.MethodInfo UpdateState=AccessTools.Method(typeof(Selectable),"UpdateSelectionState");
        private static readonly System.Reflection.MethodInfo Transition=AccessTools.Method(typeof(Selectable),"InternalEvaluateAndTransitionToSelectionState");
        private readonly PlayerInventoryMenu _menu;private readonly T17EventSystem _events;private readonly GameObject _selected;
        private InventoryRefreshFocus(PlayerInventoryMenu menu){_menu=menu;_events=menu.CachedEventSystem;_selected=_events!=null?_events.currentSelectedGameObject:null;}
        internal static InventoryRefreshFocus Capture(PlayerInventoryMenu menu)
        {return menu!=null&&menu.CurrentGamer!=null&&InputApi.IsController(menu.CurrentGamer.m_RewiredPlayer)?new InventoryRefreshFocus(menu):null;}
        internal void Restore()
        {
            if(_events==null||_menu==null||_menu.CurrentGamer==null||!InputApi.IsController(_menu.CurrentGamer.m_RewiredPlayer)||T17DialogBoxManager.HasDialogsForGamer(_menu.CurrentGamer))return;
            if(_selected!=null&&_selected.activeInHierarchy&&_selected.GetComponentInParent<PlayerInventoryMenu>()!=_menu){
                var button=_selected.GetComponent<Selectable>();
                if(button!=null&&button.IsInteractable()&&_events.currentSelectedGameObject!=_selected)InputApi.FocusUi(_menu.CurrentGamer.m_RewiredPlayer,_selected);
            }
            var slots=Slots.GetValue(_menu) as InventoryItem[];
            var hand=slots!=null&&slots.Length>0&&slots[0]!=null?slots[0].InteractableElement:null;
            if(hand!=null&&_events.currentSelectedGameObject!=hand.gameObject&&Clear!=null){
                Clear.Invoke(hand,null);
                // Unity 5.5 leaves m_CurrentSelectionState intact in InstantClearState.
                // Recompute it from the cleared flags before later navigation/style
                // setters can paint the stale Highlighted state again.
                if(UpdateState!=null)UpdateState.Invoke(hand,new object[]{null});
                if(Transition!=null)Transition.Invoke(hand,new object[]{true});
            }
        }
    }
}
