using TE2_Qol;
using TE2_ModMenu;
using UnityEngine;
int count=0;
void Check(bool value,string message){if(!value)throw new Exception(message);count++;}
T Node<T>() where T:Component,new()=>new GameObject().AddComponent<T>();
ItemTooltipCard Card(string name,float x,float y){var c=Node<ItemTooltipCard>();c.Item=new(){Name=name};((RectTransform)c.transform).Point=new(x,y);return c;}
var player=Node<Player>();var pad=new Rewired.Player();player.m_Gamer=new(){m_RewiredPlayer=pad};
var source=Node<InventoryItem>();source.Item=new(){Name="source"};pad.Target=source.gameObject;
var root=Node<ItemTooltipDetails>();root.TrackingItem=source.Item;
var a=Card("A",0,100);var b=Card("B",100,100);var c=Card("C",0,0);root.Cards.AddRange(new[]{c,b,a});ItemTooltipDetails.Roots[source]=root;
var child=Node<ItemTooltipDetails>();child.TrackingItem=a.Item;var deep=Card("deep",0,0);child.Cards.Add(deep);a.Next=child;
var leaf=Node<ItemTooltipDetails>();leaf.TrackingItem=deep.Item;deep.Next=leaf;
void Frame(string action=null,bool down=false,bool held=false,bool up=false,float x=0,float y=0,float lx=0,float ly=0){Time.frameCount++;Time.unscaledTime+=.4f;pad.Keys.Clear();pad.Stick=new(x,y);pad.LeftStick=new(lx,ly);if(action!=null)pad.Keys[action]=new(){Down=down,Held=held,Up=up};TooltipControllerBrowser.Advance(player);}
ItemData Tracked(){TooltipControllerBrowser.TrackedItem(player,out var item);return item;}
Frame("EnterTooltip",true,true);Check(a.Selected&&!b.Selected&&!c.Selected,"Y starts at top-left even when card storage order differs");Check(root.ControllerPinned,"controller entry pins its native root");Check(child.gameObject.activeInHierarchy&&child.ControllerPinned&&!deep.Selected,"highlight shows its child preview before Y enters that child");Check(pad.Target==source.gameObject,"entry preserves native inventory focus");
a.Selected=false;root.ControllerPinned=false;Frame();Check(a.Selected&&root.ControllerPinned,"an unchanged layout refresh restores its controller highlight and pin");Frame(x:1);Check(b.Selected&&Tracked()==b.Item,"right stick moves by spatial position and tracking follows the cursor");Check(root.Reveals>1,"cursor changes request scrolling into view");Frame();Frame(x:-1);Check(a.Selected,"leftward right-stick input returns within the tooltip grid");
Frame();Frame(ly:-1);Check(a.Selected&&child.gameObject.activeInHierarchy,"left stick leaves the tooltip cursor and preview unchanged");Check(TooltipControllerPatches.Axis(pad,"Move_Vertical")==-1,"left stick keeps its ordinary character movement in tooltip mode");Frame(y:-1);Check(c.Selected&&!child.gameObject.activeInHierarchy,"right stick changes tooltip cells and replaces the preview");Frame();Frame(y:1);Check(a.Selected&&child.gameObject.activeInHierarchy,"right stick can return to the prior cell and its preview");Check(TooltipControllerPatches.Axis(pad,"CombatTarget_Vertical")==0,"right-stick tooltip input cannot also change a combat target");
Frame("EnterTooltip",true,true);Check(deep.Selected&&!a.Selected&&child.ControllerPinned,"another Y pushes a nested tooltip and transfers highlight");Check(Tracked()==deep.Item,"nested tracking targets the highlighted child card");
Frame();Frame("EnterTooltip",true,true);Check(Tracked()==deep.Item&&leaf.ControllerPinned,"a leaf tooltip remains navigable and trackable without more cells");
Frame();Frame("UI_Cancel",true,true);Check(deep.Selected&&leaf.gameObject.activeInHierarchy,"B pops focus exactly one level while keeping the parent cell preview");Check(!TooltipControllerBrowser.CancelUp(pad,"UI_Cancel"),"cancel down is consumed");Frame("UI_Cancel",false,false,true);Check(!TooltipControllerBrowser.CancelUp(pad,"UI_Cancel"),"cancel release cannot close the underlying menu");
Frame();Frame("UI_Cancel",true,true);Check(a.Selected&&child.gameObject.activeInHierarchy&&!deep.Selected,"second B restores the parent cursor and its visible child preview");Frame();Frame("UI_Cancel",true,true);Check(!a.Selected&&!root.ControllerPinned,"B at the first level returns to the inventory anchor");Frame("UI_Cancel",false,false,true);Check(TooltipControllerBrowser.Blocks(player),"return release stays protected after exiting");Frame();Check(!TooltipControllerBrowser.Blocks(player),"neutral releases the underlying controls after return");
Frame("TrackItem",true,true);Check(TooltipControllerBrowser.Blocks(player),"tracking an ordinary selected item consumes its shared scene button");Frame("TrackItem",false,false,true);Check(TooltipControllerBrowser.Blocks(player),"tracking release stays consumed too");Frame();Check(!TooltipControllerBrowser.Blocks(player),"tracking does not leave a permanent input block");
Frame("EnterTooltip",true,true);pad.Controller=false;Frame();Check(!root.ControllerPinned&&!a.Selected&&!TooltipControllerBrowser.Blocks(player),"switching to mouse exits and unpins the tooltip branch");pad.Controller=true;
Frame("EnterTooltip",true,true);T17DialogBoxManager.Dialog=true;Frame();Check(!root.ControllerPinned&&!a.Selected,"a dialog cancels the tooltip cursor");T17DialogBoxManager.Dialog=false;
Frame("EnterTooltip",true,true);source.Item=new(){Name="replaced"};Frame();Check(!root.ControllerPinned&&!a.Selected,"replacing the anchor item cannot keep a stale tooltip cursor");source.Item=root.TrackingItem;
Frame("EnterTooltip",true,true);pad.Page=InputPage.Map;Frame();Check(!root.ControllerPinned&&!TooltipControllerBrowser.Blocks(player),"leaving an inventory page restores native controls");pad.Page=InputPage.Game;
source.LinkedItemDataID=42;ItemManager.Instance.Items[42]=source.Item;source.Item=null;Check(ItemTargetData.Resolve(source)==null,"an empty slot with a stale product ID cannot open item details");source.m_ContentObject=new(){sprite=new object()};Check(ItemTargetData.Resolve(source)==root.TrackingItem,"recipe targets resolve their product ID without an inventory Item object");
var craft=Node<CraftIngredientNames>();var material=Card("material",0,0);material.Next=child;craft.Cards.Add(material);CraftIngredientNames.Roots[source]=craft;
Frame("EnterTooltip",true,true);Check(material.Selected&&Tracked()==material.Item,"crafting tooltips enter their own ingredient cells");Frame();Frame("EnterTooltip",true,true);Check(deep.Selected&&child.ControllerPinned,"craft ingredients can open the same nested detail browser");TooltipControllerBrowser.StopAll();Check(!material.Selected&&!deep.Selected&&!child.ControllerPinned&&!TooltipControllerBrowser.Blocks(player),"stopping QoL clears cursors, pins and input consumption");
source.Item=root.TrackingItem;source.LinkedItemDataID=-1;CraftIngredientNames.Roots.Remove(source);root.TrackingGamer=new Gamer();Frame("EnterTooltip",true,true);Check(!a.Selected&&!root.ControllerPinned,"a tooltip owned by another local gamer cannot be entered");root.TrackingGamer=player.m_Gamer;Frame();
var oldView=player.gameObject.GetComponent<TooltipControllerBrowser>();Frame("EnterTooltip",true,true);Check(a.Selected,"the first player can resume its own tooltip after ownership is restored");
player=Node<Player>();player.m_Gamer=new(){m_RewiredPlayer=pad};var source2=Node<InventoryItem>();source2.Item=new(){Name="next scene"};pad.Target=source2.gameObject;
var root2=Node<ItemTooltipDetails>();root2.TrackingItem=source2.Item;root2.TrackingGamer=player.m_Gamer;var fresh=Card("fresh",0,0);root2.Cards.Add(fresh);ItemTooltipDetails.Roots[source2]=root2;
Frame("EnterTooltip",true,true);Check(fresh.Selected&&!a.Selected&&root2.ControllerPinned,"a reused Rewired player starts a new scene with a fresh tooltip owner");
oldView.GetType().GetMethod("OnDestroy",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic).Invoke(oldView,null);Check(TooltipControllerBrowser.TrackedItem(player,out var freshItem)&&freshItem==fresh.Item,"destroying the old player cannot erase the new player's browser");TooltipControllerBrowser.StopAll();
var pageRoot=source2.gameObject.AddComponent<InGameRootMenu>();Frame("EnterTooltip",true,true);Check(fresh.Selected,"a self or interaction page can anchor a tooltip at the same inventory object");pageRoot.Page=new BaseMenuBehaviour();Frame();Check(!fresh.Selected&&!root2.ControllerPinned,"switching child pages cancels tooltip browsing even when they share the same backpack slot");TooltipControllerBrowser.StopAll();
var guard=typeof(HudInputIsolationPatches).GetMethod("Guard",System.Reflection.BindingFlags.Static|System.Reflection.BindingFlags.NonPublic);
HudControllerBrowser.HudActive=true;foreach(var action in HudInputIsolationPatches.Actions){object[] call={player,typeof(Player).GetMethod(action),true};Check(!(bool)guard.Invoke(null,call)&&!(bool)call[2],"HUD context blocks unrelated native action: "+action);}player.m_bInventoryRequested=true;object[] pending={player,typeof(Player).GetMethod("ProcessShowSelfMenu"),true};guard.Invoke(null,pending);Check(!player.m_bInventoryRequested,"a swallowed self-menu request cannot open after leaving the HUD");
HudControllerBrowser.HudActive=false;object[] normal={player,typeof(Player).GetMethod("ProcessShowSelfMenu"),false};Check((bool)guard.Invoke(null,normal),"outside the HUD or tooltip the native menu opener remains available");
foreach(string shortcut in ControllerMenuInput.Shortcuts){
 pad.Keys.Clear();pad.Keys[shortcut]=new(){Down=true,Held=true};pad.Page=InputPage.Game;pad.Controller=true;
 Check(ControllerMenuInput.Reserved(player),"menu key reserves its down/hold: "+shortcut);
 foreach(string action in HudInputIsolationPatches.Actions){object[] call={player,typeof(Player).GetMethod(action),false};bool allow=(bool)guard.Invoke(null,call);Check(allow==ControllerMenuInput.OpensMenu(action),"only menu openers run before a reserved shortcut: "+shortcut+"/"+action);}
 pad.Keys[shortcut]=new(){Up=true};Check(ControllerMenuInput.Reserved(player),"menu release cannot be swallowed by a nearby object: "+shortcut);
 pad.Controller=false;Check(!ControllerMenuInput.Reserved(player),"keyboard native behavior stays available: "+shortcut);pad.Controller=true;
 pad.Page=InputPage.Self;Check(!ControllerMenuInput.Reserved(player),"UI page interactions are not scene menu shortcuts: "+shortcut);pad.Page=InputPage.Game;
}
pad.Keys.Clear();Check(!ControllerMenuInput.Reserved(player),"menu priority ends on neutral input");
StorageFocusChecks.Run(Check);
HudUseChecks.Run(Check);
InventoryFocusChecks.Run(Check);
var hintText=new T17Text();hintText.SetRendered("[IN=mod:fixture/TrackItem] Track","<quad name=stick size=20 width=1 /> Track");
Check(ItemPromptLayout.Height(hintText,240)==20&&hintText.cachedTextGeneratorForLayout.Measured.StartsWith("<quad"),"hint sizing measures native rendered quads, never raw action tokens");
Check(hintText.cachedTextGeneratorForLayout.Settings.generationExtents.x==240&&!hintText.cachedTextGeneratorForLayout.Settings.resizeTextForBestFit,"hint measurement uses the available row width with native font size");
hintText.cachedTextGeneratorForLayout.Height=40;Check(ItemPromptLayout.Height(hintText,80)==40,"a real wrapped hint keeps its required height");
Check(ItemPromptLayout.Height(hintText,80)==40&&hintText.cachedTextGeneratorForLayout.Calls==2,"an unchanged rendered prompt and width require no new text measurement");
hintText.pixelsPerUnit=2;
Check(ItemPromptLayout.Height(hintText,80)==20&&hintText.cachedTextGeneratorForLayout.Calls==3,"a split canvas pixel scale change is measured independently");
hintText.SetRendered("same action","<quad different binding>");
Check(ItemPromptLayout.Height(hintText,80)==20&&hintText.cachedTextGeneratorForLayout.Calls==4,"a different rendered binding does not reuse the previous result");
var stowOwner=new GameObject().AddComponent<Player>();var held=new Item();held.m_NetView.viewID=12;
stowOwner.Equipped=held;stowOwner.m_ItemContainer.Capacity=1;
Check(!HeldItemStow.TryStow(stowOwner,new Item())&&stowOwner.Equipped==held,"a stale slot or another player's item cannot stow the current hand");
stowOwner.m_bPendingRequest=true;
Check(!HeldItemStow.TryStow(stowOwner,held)&&stowOwner.Equipped==held,"stow waits for the current item transfer");
stowOwner.m_bPendingRequest=false;held.Busy=true;
Check(!HeldItemStow.TryStow(stowOwner,held)&&stowOwner.Equipped==held,"native use restrictions keep the item in the hand");
held.Busy=false;
Check(HeldItemStow.TryStow(stowOwner,held)&&stowOwner.Equipped==null&&stowOwner.m_ItemContainer.Items.SetEquals(new[]{12}),"stow adds the held item to the owner's free backpack slot");
Check(!HeldItemStow.TryStow(stowOwner,null),"confirming an empty hand is harmless");
var nextHeld=new Item();nextHeld.m_NetView.viewID=15;stowOwner.Equipped=nextHeld;
Check(!HeldItemStow.TryStow(stowOwner,nextHeld)&&stowOwner.Equipped==nextHeld&&stowOwner.m_ItemContainer.Items.SetEquals(new[]{12}),"a full backpack preserves the held item");
var worn=new Item{OutfitData=new object()};
stowOwner.Outfit=worn;nextHeld.OutfitData=new object();
Check(HeldItemStow.TryStow(stowOwner,nextHeld)&&stowOwner.Equipped==worn&&stowOwner.Outfit==nextHeld
    &&stowOwner.m_ItemContainer.Items.SetEquals(new[]{12}),"a held outfit with a full backpack follows the native profile swap");
var hintRect=new RectTransform();ItemPromptLayout.PlaceLabel(hintRect,240,20,50);
Check(hintRect.pivot.x==.5f&&hintRect.pivot.y==.5f&&hintRect.anchoredPosition.x==120&&hintRect.anchoredPosition.y==-60,"hint text retains a centered native glyph origin while rows stack from the top left");
Check((.5f-hintRect.pivot.x)*hintRect.sizeDelta.x==0&&(.5f-hintRect.pivot.y)*hintRect.sizeDelta.y==0,"native center-anchored inline icons receive no extra half-row offset");
pad.LeftStick=new(.7f,-.6f);Check(TooltipControllerPatches.Axis(pad,"Move_Horizontal")==.7f,"leaving tooltip navigation restores ordinary movement axes");
var points=new[]{new Vector2(0,100),new Vector2(100,100),new Vector2(0,0)};
Check(TooltipNavigationMath.Move(points,1,BrowseDirection.Down)==2&&TooltipNavigationMath.Move(points,0,BrowseDirection.Left)==0,"spatial navigation permits a diagonal lower neighbor and stays at real edges");
Console.WriteLine($"{count} tooltip controller state checks passed (production controller with engine-boundary substitutes).");
