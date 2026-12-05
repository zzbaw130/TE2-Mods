using TE2_ModMenu;
using UnityEngine;

namespace TE2_Qol
{
    internal enum TransferFocusStep {Cancel,Wait,Remaining,Deposited}
    internal static class StorageFocusPolicy
    {
        internal static TransferFocusStep Decide(bool valid,bool expired,bool stored,bool owned,bool remaining,bool displayed)
        {
            if(!valid||expired)return TransferFocusStep.Cancel;
            if(!stored||owned)return TransferFocusStep.Wait;
            if(remaining)return TransferFocusStep.Remaining;
            return displayed?TransferFocusStep.Deposited:TransferFocusStep.Wait;
        }
    }
    // Track one authoritative transfer, including its asynchronous inventory UI
    // refresh. An empty source cell is not a usable controller selection.
    internal sealed class StorageTransferFocus:MonoBehaviour
    {
        private InGameRootMenu _root;private DeskMenu _desk;private PlayerInventoryMenu _pack;
        private Player _player;private ItemContainer _container;private Item _item;private InventoryItem _source;
        private int _id,_frame;private float _deadline;
        internal static void Arm(T17Button button)
        {
            var slot=button.GetComponentInParent<InventoryItem>();if(slot==null)return;
            var pack=slot.GetComponentInParent<PlayerInventoryMenu>();var root=slot.GetComponentInParent<InGameRootMenu>();
            var desk=root!=null?root.GetCurrentOpenMenu() as DeskMenu:null;
            if(pack==null||desk==null)return;
            var info=DeskLayout.Information(desk);var player=info.m_Player;var item=slot.GetLinkedItem();
            if(player==null||player.m_Gamer==null||player.m_Gamer.m_RewiredPlayer==null||!InputApi.IsController(player.m_Gamer.m_RewiredPlayer)
                ||player.m_bPendingRequest||!HudItemUse.Owned(player,item)||info.m_MenuRepresentativeContainer==null)return;
            var view=root.GetComponent<StorageTransferFocus>();if(view==null)view=root.gameObject.AddComponent<StorageTransferFocus>();
            view._root=root;view._desk=desk;view._pack=pack;view._player=player;view._container=info.m_MenuRepresentativeContainer;
            view._item=item;view._source=slot;view._id=item.m_NetView.viewID;view._deadline=Time.unscaledTime+10f;view._frame=Time.frameCount;view.enabled=true;
        }
        private static bool Selectable(InventoryItem slot)
        {return slot!=null&&slot.gameObject.activeInHierarchy&&slot.InteractableElement!=null&&slot.InteractableElement.IsActive()&&slot.InteractableElement.IsInteractable();}
        private void LateUpdate()
        {
            if(_player==null||_player.m_Gamer==null){Cancel();return;}
            var input=_player.m_Gamer.m_RewiredPlayer;
            bool valid=Plugin.Focused&&input!=null&&InputApi.IsController(input)&&_root!=null&&_desk!=null&&_root.GetCurrentOpenMenu()==_desk
                &&_pack!=null&&_pack.gameObject.activeInHierarchy&&_container!=null&&_item!=null&&_item.m_NetView!=null&&_item.m_NetView.viewID==_id
                &&!_player.IsBrowsingPauseMenu&&!_player.IsBrowsingMainMap&&!T17DialogBoxManager.HasDialogsForGamer(_player.m_Gamer);
            if(valid){var info=DeskLayout.Information(_desk);valid=info.m_Player==_player&&info.m_MenuRepresentativeContainer==_container;}
            if(!valid||Time.unscaledTime>_deadline){Cancel();return;}
            var target=InputApi.GetUiTarget(input);var selected=target!=null?target.GetComponentInParent<InventoryItem>():null;
            // Respect a deliberate later navigation; native refreshes can also
            // select another cell, so selection identity alone is insufficient.
            var stick=InputApi.ReadRightStick(input);
            if(Time.frameCount>_frame&&selected!=null&&selected!=_source&&Selectable(selected)
                &&(stick.sqrMagnitude>.25f||Mathf.Abs(input.GetAxis("UI_Horizontal"))>.5f||Mathf.Abs(input.GetAxis("UI_Vertical"))>.5f||input.GetButtonDown("UI_Submit"))){Cancel();return;}
            bool hidden=_container.GetHiddenItemByViewID(_id)!=null;
            bool stored=hidden||_container.HasSpecificItem(_id);
            InventoryItem remaining=null,deposited=null;
            foreach(var slot in _pack.GetComponentsInChildren<InventoryItem>(true)){
                var item=slot.GetLinkedItem();if(Selectable(slot)&&item!=_item&&HudItemUse.Owned(_player,item)&&item!=_player.GetEquippedItem()){remaining=slot;break;}
            }
            foreach(var slot in _desk.GetComponentsInChildren<InventoryItem>(true)){
                if(slot.GetComponentInParent<PlayerInventoryMenu>()!=null)continue;
                var item=slot.GetLinkedItem();if(Selectable(slot)&&item!=null&&item.m_NetView!=null&&item.m_NetView.viewID==_id){deposited=slot;break;}
            }
            var step=StorageFocusPolicy.Decide(valid,false,stored,HudItemUse.Owned(_player,_item),remaining!=null,deposited!=null);
            if(step==TransferFocusStep.Wait){
                if(stored&&!HudItemUse.Owned(_player,_item)&&remaining==null&&deposited==null&&DeskLayout.Split(_desk)&&DeskTabs.HiddenSelected(_desk)!=hidden&&_root.m_MainTabPanel!=null){
                    _root.m_MainTabPanel.SetTabIndex(hidden?1:0,null,false);_desk=_root.GetCurrentOpenMenu() as DeskMenu;
                }
                return;
            }
            if(step==TransferFocusStep.Deposited)InputApi.FocusUi(input,deposited.gameObject);
            else if(step==TransferFocusStep.Remaining&&(selected==null||selected==_source||!Selectable(selected)||!HudItemUse.Owned(_player,selected.GetLinkedItem())))InputApi.FocusUi(input,remaining.gameObject);
            Cancel();
        }
        private void Cancel(){enabled=false;_root=null;_desk=null;_pack=null;_player=null;_container=null;_item=null;_source=null;}
        private void OnDisable(){_root=null;_desk=null;_pack=null;_player=null;_container=null;_item=null;_source=null;}
    }
}
