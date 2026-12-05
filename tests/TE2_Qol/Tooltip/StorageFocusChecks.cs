using TE2_Qol;
using TE2_ModMenu;
using UnityEngine;
using System.Reflection;

internal static class StorageFocusChecks
{
    internal static void Run(Action<bool,string> check)
    {
        T Node<T>(GameObject parent=null) where T:Component,new(){var go=new GameObject();if(parent!=null){go.transform.parent=parent.transform;parent.Children.Add(go);}return go.AddComponent<T>();}
        var tick=typeof(StorageTransferFocus).GetMethod("LateUpdate",BindingFlags.Instance|BindingFlags.NonPublic);
        var root=Node<InGameRootMenu>();var pack=Node<PlayerInventoryMenu>(root.gameObject);var source=Node<InventoryItem>(pack.gameObject);
        var button=source.gameObject.AddComponent<T17Button>();source.InteractableElement=button;
        var player=Node<Player>();var input=new Rewired.Player();player.m_Gamer=new(){m_RewiredPlayer=input};var container=new ItemContainer();
        var desk=new DeskMenu{Info=new(){m_Player=player,m_MenuRepresentativeContainer=container}};root.Page=desk;
        var item=new Item{m_NetView=new(){viewID=333}};source.Linked=item;player.m_ItemContainer.Items.Add(333);input.Target=source.gameObject;
        var last=Node<InventoryItem>();last.Linked=item;last.InteractableElement=last.gameObject.AddComponent<T17Button>();
        var sameName=Node<InventoryItem>();sameName.Linked=new(){m_NetView=new(){viewID=334}};sameName.InteractableElement=sameName.gameObject.AddComponent<T17Button>();desk.Slots.Add(sameName);
        StorageTransferFocus view=null;
        void Arm(){Time.frameCount++;Time.unscaledTime+=.1f;StorageTransferFocus.Arm(button);view=root.GetComponent<StorageTransferFocus>();}
        void Tick(){Time.frameCount++;Time.unscaledTime+=.1f;tick.Invoke(view,null);}
        Arm();Tick();check(input.FocusCount==0&&view.enabled,"a pending transfer cannot move focus before authoritative storage");
        player.m_ItemContainer.Items.Remove(333);container.Items.Add(333);source.Linked=null;Tick();check(input.FocusCount==0&&view.enabled,"a successful transfer waits for its destination UI instead of choosing a different item");
        desk.Slots.Add(last);Tick();check(input.Target==last.gameObject&&input.FocusCount==1&&!view.enabled,"the last item selects its exact network instance in the workbench after UI refresh");

        void Reset(){source.Linked=item;player.m_ItemContainer.Items.Add(333);container.Items.Clear();container.Hidden.Clear();input.Target=source.gameObject;input.Keys.Clear();input.Stick=new();input.Controller=true;Time.unscaledTime+=.1f;root.Page=desk;}
        Reset();Arm();Time.unscaledTime+=11;Tick();check(input.Target==source.gameObject&&!view.enabled,"a rejected or timed-out transfer cannot steal focus");
        Reset();Arm();player.m_ItemContainer.Items.Remove(333);container.Items.Add(333);input.Controller=false;Tick();check(!view.enabled&&input.Target==source.gameObject,"switching to mouse cancels controller focus recovery");
        Reset();Arm();root.Page=new BaseMenuBehaviour();Tick();check(!view.enabled,"leaving the source page cancels a pending transfer");
        Reset();Arm();player.m_ItemContainer.Items.Remove(333);container.Items.Add(333);input.Target=sameName.gameObject;input.Keys["UI_Submit"]=new(){Down=true};Tick();check(!view.enabled&&input.Target==sameName.gameObject,"later deliberate input on another cell wins over a late transfer response");
        Reset();var remaining=Node<InventoryItem>(pack.gameObject);remaining.Linked=new(){m_NetView=new(){viewID=335}};remaining.InteractableElement=remaining.gameObject.AddComponent<T17Button>();player.m_ItemContainer.Items.Add(335);
        Arm();player.m_ItemContainer.Items.Remove(333);container.Items.Add(333);source.Linked=null;input.Target=null;Tick();check(input.Target==remaining.gameObject&&!view.enabled,"when items remain, a cleared source focus recovers to a real owned backpack item");
        player.m_ItemContainer.Items.Remove(335);remaining.Linked=null;
        Reset();Arm();player.m_ItemContainer.Items.Remove(333);container.Hidden.Add(333);source.Linked=null;desk.Slots.Remove(last);desk.Split=true;
        var hidden=new DeskMenu{Hidden=true,Split=true,Info=desk.Info};hidden.Slots.Add(last);root.m_MainTabPanel=new(){Root=root,Target=hidden};Tick();check(root.Page==hidden&&view.enabled,"a final smart-stored contraband item can reveal its actual hidden compartment");Tick();check(input.Target==last.gameObject&&!view.enabled,"hidden-compartment refresh focuses the exact deposited item");desk.Split=false;
        Reset();Arm();player.m_bPendingRequest=true;StorageTransferFocus.Arm(button);player.m_bPendingRequest=false;Tick();check(view.enabled,"an ignored extra submit does not replace the original pending request");
        T17DialogBoxManager.Dialog=true;Tick();check(!view.enabled,"opening a dialog cancels pending focus recovery");T17DialogBoxManager.Dialog=false;
        check(StorageFocusPolicy.Decide(false,false,true,false,false,true)==TransferFocusStep.Cancel&&StorageFocusPolicy.Decide(true,true,true,false,false,true)==TransferFocusStep.Cancel,"invalid or expired recovery never reaches a destination");
        input.Keys.Clear();
    }
}
