using TE2_Qol;
using TE2_ModMenu;
using UnityEngine;

internal static class HudUseChecks
{
    internal static void Run(Action<bool,string> check)
    {
        T Node<T>(GameObject parent=null) where T:Component,new(){var go=new GameObject();if(parent!=null){go.transform.parent=parent.transform;parent.Children.Add(go);}return go.AddComponent<T>();}
        var player=Node<Player>();var input=new Rewired.Player();player.m_Gamer=new(){m_RewiredPlayer=input};
        var hud=Node<PlayerInventoryHUD>();player.m_PlayerInventoryHUD=hud;
        var slot=Node<InventoryItem>(hud.gameObject);slot.InteractableElement=slot.gameObject.AddComponent<T17Button>();
        var item=new Item{m_NetView=new(){viewID=601}};slot.Linked=item;player.m_ItemContainer.Items.Add(601);input.Target=slot.gameObject;hud.CachedEventSystem.Hit=slot.gameObject;
        void Frame(bool down=false,bool held=false,bool up=false,bool shared=false,float delta=.02f){
            Time.frameCount++;Time.unscaledDeltaTime=delta;Time.unscaledTime+=delta;input.Keys.Clear();
            input.Keys["UseBackpackConsumable"]=new(){Down=down,Held=held,Up=up};if(shared)input.Keys["UI_Drop"]=new(){Down=down,Held=held,Up=up};
            HudItemActions.Advance(player);
        }
        HudControllerBrowser.HudActive=true;
        Frame(true,true);check(item.Used==1&&HudItemActions.ConsumesMouse(player),"a dedicated controller use key uses the focused HUD consumable on press");
        HudItemActions.Advance(player);check(item.Used==1,"HUD, UI and player entry points cannot use twice in the same frame");
        Frame(held:true,delta:.3f);check(item.Used==1&&HudItemActions.ConsumesMouse(player),"a normal held controller press is not lost to the mouse click threshold and cannot repeat");
        Frame(up:true);check(item.Used==1&&HudItemActions.ConsumesMouse(player),"dedicated use release cannot leak into world actions");Frame();check(!HudItemActions.ConsumesMouse(player),"neutral finishes dedicated use consumption");
        input.Controller=false;HudControllerBrowser.HudActive=false;
        Frame(true,true,shared:true);check(item.Used==1&&HudItemActions.ConsumesMouse(player),"a shared mouse use/drop press is reserved before native HUD update or click can equip the item");
        Frame(up:true,shared:true);check(item.Used==2,"a shared mouse short click still uses the hovered consumable");check(item.GetOwner()==null&&player.Equipped==null,"quick use restores temporary ownership without equipping the item");Frame();
        Frame(true,true,shared:true);Frame(held:true,shared:true,delta:.55f);Frame(up:true,shared:true);check(player.Dropped==1&&item.Used==2,"a shared mouse hold drops once and cannot also use the item");Frame();
        input.Controller=true;HudControllerBrowser.HudActive=true;input.Target=slot.gameObject;
        slot.Linked=null;Frame(true,true);check(item.Used==2,"an empty HUD slot cannot use a stale item");Frame();slot.Linked=item;
        var panel=Node<PlayerInventoryMenu>();var panelSlot=Node<InventoryItem>(panel.gameObject);panelSlot.Linked=item;input.Target=panelSlot.gameObject;
        Frame(true,true);check(item.Used==2,"the same key never quick-uses an item in an open inventory panel");Frame();
        input.Target=slot.gameObject;item.m_ItemData.Consumable=false;Frame(true,true);check(item.Used==2,"non-consumables remain ineligible for quick use");Frame();item.m_ItemData.Consumable=true;
        InGameMenuFlow.Instance.Open=true;Frame(true,true);check(item.Used==2,"an open self or interaction menu disables HUD quick use");Frame();InGameMenuFlow.Instance.Open=false;
        item.Usable=false;Frame(true,true);check(item.Used==2&&player.Equipped==null,"native CanUse rejection does not fall back to equipment");Frame(up:true);Frame();item.Usable=true;
        check(!HudItemActions.ConsumesMouse(null),"unowned UI events have no HUD gesture");
        HudControllerBrowser.HudActive=false;Time.unscaledDeltaTime=.02f;
    }
}
