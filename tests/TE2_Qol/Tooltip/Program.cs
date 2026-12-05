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
void Frame(string action=null,bool down=false,bool held=false,bool up=false,float x=0,float y=0){Time.frameCount++;Time.unscaledTime+=.4f;pad.Keys.Clear();pad.Stick=new(x,y);if(action!=null)pad.Keys[action]=new(){Down=down,Held=held,Up=up};TooltipControllerBrowser.Advance(player);}
ItemData Tracked(){TooltipControllerBrowser.TrackedItem(player,out var item);return item;}
Frame("EnterTooltip",true,true);Check(a.Selected&&!b.Selected&&!c.Selected,"Y starts at top-left even when card storage order differs");Check(root.ControllerPinned,"controller entry pins its native root");Check(pad.Target==source.gameObject,"entry preserves native inventory focus");
a.Selected=false;root.ControllerPinned=false;Frame();Check(a.Selected&&root.ControllerPinned,"an unchanged layout refresh restores its controller highlight and pin");Frame(x:1);Check(b.Selected&&Tracked()==b.Item,"right stick moves by spatial position and tracking follows the cursor");Check(root.Reveals>1,"cursor changes request scrolling into view");Frame();Frame(x:-1);Check(a.Selected,"leftward right-stick input returns within the tooltip grid");
Frame("EnterTooltip",true,true);Check(deep.Selected&&!a.Selected&&child.ControllerPinned,"another Y pushes a nested tooltip and transfers highlight");Check(Tracked()==deep.Item,"nested tracking targets the highlighted child card");
Frame();Frame("EnterTooltip",true,true);Check(Tracked()==deep.Item&&leaf.ControllerPinned,"a leaf tooltip remains navigable and trackable without more cells");
Frame();Frame("UI_Cancel",true,true);Check(deep.Selected&&!leaf.gameObject.activeInHierarchy,"B pops exactly one level");Check(!TooltipControllerBrowser.CancelUp(pad,"UI_Cancel"),"cancel down is consumed");Frame("UI_Cancel",false,false,true);Check(!TooltipControllerBrowser.CancelUp(pad,"UI_Cancel"),"cancel release cannot close the underlying menu");
Frame();Frame("UI_Cancel",true,true);Check(a.Selected&&!child.gameObject.activeInHierarchy,"second B restores its previous parent cursor");Frame();Frame("UI_Cancel",true,true);Check(!a.Selected&&!root.ControllerPinned,"B at the first level returns to the inventory anchor");Frame("UI_Cancel",false,false,true);Check(TooltipControllerBrowser.Blocks(player),"return release stays protected after exiting");Frame();Check(!TooltipControllerBrowser.Blocks(player),"neutral releases the underlying controls after return");
Frame("TrackItem",true,true);Check(TooltipControllerBrowser.Blocks(player),"tracking an ordinary selected item consumes its shared scene button");Frame("TrackItem",false,false,true);Check(TooltipControllerBrowser.Blocks(player),"tracking release stays consumed too");Frame();Check(!TooltipControllerBrowser.Blocks(player),"tracking does not leave a permanent input block");
Frame("EnterTooltip",true,true);pad.Controller=false;Frame();Check(!root.ControllerPinned&&!a.Selected&&!TooltipControllerBrowser.Blocks(player),"switching to mouse exits and unpins the tooltip branch");pad.Controller=true;
Frame("EnterTooltip",true,true);T17DialogBoxManager.Dialog=true;Frame();Check(!root.ControllerPinned&&!a.Selected,"a dialog cancels the tooltip cursor");T17DialogBoxManager.Dialog=false;
Frame("EnterTooltip",true,true);source.Item=new(){Name="replaced"};Frame();Check(!root.ControllerPinned&&!a.Selected,"replacing the anchor item cannot keep a stale tooltip cursor");source.Item=root.TrackingItem;
Frame("EnterTooltip",true,true);pad.Page=InputPage.Map;Frame();Check(!root.ControllerPinned&&!TooltipControllerBrowser.Blocks(player),"leaving an inventory page restores native controls");pad.Page=InputPage.Game;
var craft=Node<CraftIngredientNames>();var material=Card("material",0,0);material.Next=child;craft.Cards.Add(material);CraftIngredientNames.Roots[source]=craft;
Frame("EnterTooltip",true,true);Check(material.Selected&&Tracked()==material.Item,"crafting tooltips enter their own ingredient cells");Frame();Frame("EnterTooltip",true,true);Check(deep.Selected&&child.ControllerPinned,"craft ingredients can open the same nested detail browser");TooltipControllerBrowser.StopAll();Check(!material.Selected&&!deep.Selected&&!child.ControllerPinned&&!TooltipControllerBrowser.Blocks(player),"stopping QoL clears cursors, pins and input consumption");
CraftIngredientNames.Roots.Remove(source);root.TrackingGamer=new Gamer();Frame("EnterTooltip",true,true);Check(!a.Selected&&!root.ControllerPinned,"a tooltip owned by another local gamer cannot be entered");root.TrackingGamer=player.m_Gamer;Frame();
var oldView=player.gameObject.GetComponent<TooltipControllerBrowser>();Frame("EnterTooltip",true,true);Check(a.Selected,"the first player can resume its own tooltip after ownership is restored");
player=Node<Player>();player.m_Gamer=new(){m_RewiredPlayer=pad};var source2=Node<InventoryItem>();source2.Item=new(){Name="next scene"};pad.Target=source2.gameObject;
var root2=Node<ItemTooltipDetails>();root2.TrackingItem=source2.Item;root2.TrackingGamer=player.m_Gamer;var fresh=Card("fresh",0,0);root2.Cards.Add(fresh);ItemTooltipDetails.Roots[source2]=root2;
Frame("EnterTooltip",true,true);Check(fresh.Selected&&!a.Selected&&root2.ControllerPinned,"a reused Rewired player starts a new scene with a fresh tooltip owner");
oldView.GetType().GetMethod("OnDestroy",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic).Invoke(oldView,null);Check(TooltipControllerBrowser.TrackedItem(player,out var freshItem)&&freshItem==fresh.Item,"destroying the old player cannot erase the new player's browser");TooltipControllerBrowser.StopAll();
var pageRoot=source2.gameObject.AddComponent<InGameRootMenu>();Frame("EnterTooltip",true,true);Check(fresh.Selected,"a self or interaction page can anchor a tooltip at the same inventory object");pageRoot.Page=new BaseMenuBehaviour();Frame();Check(!fresh.Selected&&!root2.ControllerPinned,"switching child pages cancels tooltip browsing even when they share the same backpack slot");TooltipControllerBrowser.StopAll();
var points=new[]{new Vector2(0,100),new Vector2(100,100),new Vector2(0,0)};
Check(TooltipNavigationMath.Move(points,1,BrowseDirection.Down)==2&&TooltipNavigationMath.Move(points,0,BrowseDirection.Left)==0,"spatial navigation permits a diagonal lower neighbor and stays at real edges");
Console.WriteLine($"{count} tooltip controller state checks passed (production controller with engine-boundary substitutes).");
