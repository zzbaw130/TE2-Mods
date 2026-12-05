using TE2_Qol;
using TE2_ModMenu;
using UnityEngine;
internal static class InventoryFocusChecks
{
    internal static void Run(Action<bool,string> check)
    {
        T Node<T>(GameObject parent=null) where T:Component,new(){var go=new GameObject();if(parent!=null){go.transform.parent=parent.transform;parent.Children.Add(go);}return go.AddComponent<T>();}
        var input=new Rewired.Player{id=40};var gamer=new Gamer{m_RewiredPlayer=input};
        var menu=Node<PlayerInventoryMenu>();menu.CurrentGamer=gamer;menu.CachedEventSystem=new(){Input=input};
        var hand=Node<InventoryItem>(menu.gameObject);hand.InteractableElement=hand.gameObject.AddComponent<T17Button>();menu.m_InventoryItems=new[]{hand};
        var left=Node<T17Button>();left.Highlight=true;input.Target=left.gameObject;menu.CachedEventSystem.currentSelectedGameObject=left.gameObject;
        var capture=InventoryRefreshFocus.Capture(menu);menu.CachedEventSystem.currentSelectedGameObject=hand.gameObject;input.Target=hand.gameObject;hand.InteractableElement.PrimeHighlight();
        capture.Restore();check(input.Target==left.gameObject&&menu.CachedEventSystem.currentSelectedGameObject==left.gameObject,"an equipment refresh restores the actual left-panel selection through the unified focus API");
        check(!hand.InteractableElement.Highlight&&hand.InteractableElement.Cleared==1&&left.Highlight,"an unselected hand loses only its stale visual state while the left highlight remains");
        hand.InteractableElement.ReevaluateProperty();check(!hand.InteractableElement.Highlight,"a later navigation property refresh cannot resurrect the cleared hand highlight");
        input.Target=hand.gameObject;menu.CachedEventSystem.currentSelectedGameObject=hand.gameObject;hand.InteractableElement.PrimeHighlight();capture=InventoryRefreshFocus.Capture(menu);capture.Restore();
        check(hand.InteractableElement.Highlight&&hand.InteractableElement.Cleared==1,"a genuinely focused hand keeps its highlight during refresh");
        hand.InteractableElement.ReevaluateProperty();check(hand.InteractableElement.Highlight,"a later property refresh keeps the actual hand selection highlighted");
        input.Target=left.gameObject;menu.CachedEventSystem.currentSelectedGameObject=left.gameObject;hand.InteractableElement.Interactable=false;hand.InteractableElement.PrimeHighlight();
        InventoryRefreshFocus.Capture(menu).Restore();hand.InteractableElement.Interactable=true;hand.InteractableElement.ReevaluateProperty();
        check(!hand.InteractableElement.Highlight,"refilling and re-enabling a previously disabled hand cannot restore stale selection state");
        input.Controller=false;check(InventoryRefreshFocus.Capture(menu)==null,"mouse inventory refresh does not override hover visuals");input.Controller=true;
        input.Target=left.gameObject;menu.CachedEventSystem.currentSelectedGameObject=left.gameObject;capture=InventoryRefreshFocus.Capture(menu);T17DialogBoxManager.Dialog=true;
        menu.CachedEventSystem.currentSelectedGameObject=hand.gameObject;input.Target=hand.gameObject;capture.Restore();check(input.Target==hand.gameObject,"a newly opened dialog prevents a stale inventory focus handoff");T17DialogBoxManager.Dialog=false;

        var first=Node<InventoryItem>(menu.gameObject);first.InteractableElement=first.gameObject.AddComponent<T17Button>();
        var removed=Node<InventoryItem>(menu.gameObject);removed.InteractableElement=removed.gameObject.AddComponent<T17Button>();
        menu.m_InventoryItems=new[]{hand,first,removed};input.Target=removed.gameObject;menu.CachedEventSystem.currentSelectedGameObject=removed.gameObject;
        capture=InventoryRefreshFocus.Capture(menu);removed.gameObject.activeInHierarchy=false;menu.m_InventoryItems=new[]{hand,first};capture.Restore();
        check(input.Target==first.gameObject&&menu.CachedEventSystem.currentSelectedGameObject==first.gameObject,"shrinking capacity moves a hidden selected slot to the last remaining slot on the same player's screen");
        input.Target=first.gameObject;menu.CachedEventSystem.currentSelectedGameObject=first.gameObject;capture=InventoryRefreshFocus.Capture(menu);capture.Restore();
        check(input.Target==first.gameObject,"a surviving backpack selection is not reset to the hand during configuration refresh");

        var player=Node<Player>();player.m_Gamer=gamer;input.Target=null;
        check(GameplayInputContext.AllowsWorld(player),"world polling remains available outside inventory focus");
        var hud=Node<PlayerInventoryHUD>();var slot=Node<InventoryItem>(hud.gameObject);input.Target=slot.gameObject;
        check(!GameplayInputContext.AllowsWorld(player),"an actual HUD selection blocks raw custom world actions before controller update order matters");
        input.Target=null;HudControllerBrowser.HudActive=true;check(!GameplayInputContext.AllowsWorld(player),"HUD release protection still blocks world polling after selection clears");HudControllerBrowser.HudActive=false;
        input.Keys["Hotkey_CraftingMenu"]=new(){Down=true,Held=true};check(!GameplayInputContext.AllowsWorld(player),"custom world polling also yields to a menu shortcut");input.Keys.Clear();

        Plugin.Log.Messages.Clear();HudUseTrace.Reset();Time.frameCount++;input.Target=slot.gameObject;
        var pad=new Rewired.Joystick();pad.ButtonElementIdentifiers.Add(new(){id=8,name="X"});pad.Down.Add(8);input.controllers.Joysticks.Add(pad);
        HudUseTrace.Poll(player);check(Plugin.Log.Messages.Count==1&&Plugin.Log.Messages[0].Contains("rawPad=pad:X#8")&&Plugin.Log.Messages[0].Contains("unified=False/False/False"),"temporary diagnostics record a physical controller press even when unified use input is unavailable");
        HudUseTrace.Poll(player);check(Plugin.Log.Messages.Count==1,"several input entry points cannot duplicate a diagnostic edge in one frame");
        pad.Down.Clear();Time.frameCount++;HudUseTrace.Poll(player);check(Plugin.Log.Messages.Count==1,"neutral frames do not produce a diagnostic log stream");
        KeyboardApi.Use.Down=true;Time.frameCount++;HudUseTrace.Poll(player);check(Plugin.Log.Messages.Count==2&&Plugin.Log.Messages[1].Contains("keyDown=True"),"physical keyboard/mouse presses are also visible when the scoped input is blocked");KeyboardApi.Use.Down=false;
        pad.Up.Add(8);Time.frameCount++;HudUseTrace.Poll(player);check(Plugin.Log.Messages.Count==3&&Plugin.Log.Messages[2].Contains("X#8 up held=False"),"physical controller release remains visible even if the scoped action has no Up event");pad.Up.Clear();HudUseTrace.Reset();
    }
}
