using System.Collections.Generic;
using HarmonyLib;
using TE2_ModMenu;
using UnityEngine;

namespace TE2_Qol
{
    // Keep the inventory item as the business anchor; visible cards own normal UI
    // focus. Never submit an inventory button or synthesize a pointer click.
    internal sealed class TooltipControllerBrowser:MonoBehaviour
    {
        private sealed class Level
        {
            internal ItemTooltipDetails Details;internal CraftIngredientNames Craft;internal ItemData Subject;
            internal readonly List<ItemTooltipCard> Cards=new List<ItemTooltipCard>();internal ItemTooltipCard Selected;internal ItemData SelectedItem;
            internal bool Live{get{return Details!=null?Details.gameObject.activeInHierarchy&&Details.TrackingItem==Subject:Craft!=null&&Craft.gameObject.activeInHierarchy;}}
            internal Vector2 Position(ItemTooltipCard card){return Details!=null?Details.ControllerPosition(card):NativeInventoryPanels.BoundsIn(Craft.TooltipRect,card.transform as RectTransform).center;}
            internal void CloseChild(){if(Details!=null)Details.ControllerCloseChild();else if(Craft!=null)Craft.CloseControllerChild();}
            internal ItemTooltipDetails Preview()
            {
                if(Selected==null)return null;ItemTooltipDetails view;
                if(Details!=null){Details.OpenChild(Selected);view=Details.ControllerChild;}else view=Craft.OpenControllerChild(Selected);
                if(view!=null)view.ControllerPinned=true;return view;
            }
        }
        private static readonly Dictionary<Rewired.Player,TooltipControllerBrowser> States=new Dictionary<Rewired.Player,TooltipControllerBrowser>();
        private readonly List<Level> _levels=new List<Level>();private readonly HudStickRepeat _stick=new HudStickRepeat();
        private Player _player;private Rewired.Player _input;private InventoryItem _origin;private ItemData _originItem;private BaseMenuBehaviour _page;private int _frame=-1;
        private static bool InPage(Rewired.Player input)
        {return Plugin.Focused&&input!=null&&InputApi.IsController(input)&&(InputApi.IsContext(input,InputPage.Game)||InputApi.IsContext(input,InputPage.Self)||InputApi.IsContext(input,InputPage.Interaction));}
        internal static void Advance(Player player)
        {
            if(player==null||player.m_Gamer==null||!player.m_Gamer.IsLocal()||player.m_Gamer.m_RewiredPlayer==null)return;
            var input=player.m_Gamer.m_RewiredPlayer;TooltipControllerBrowser view;
            States.TryGetValue(input,out view);if(view!=null&&view._player!=player){view.Exit();States.Remove(input);view=null;}
            if(view==null){
                if(!InPage(input)||!InputApi.Read(input,Plugin.Id,"EnterTooltip").Down&&!InputApi.Read(input,Plugin.Id,"TrackItem").Down)return;
                view=player.gameObject.GetComponent<TooltipControllerBrowser>();if(view==null)view=player.gameObject.AddComponent<TooltipControllerBrowser>();
                view._player=player;view._input=input;States[input]=view;
            }
            if(view._frame==Time.frameCount)return;view._frame=Time.frameCount;
            try{view.Tick(input);}catch(System.Exception e){view.Exit();Plugin.Log.LogError("[tooltip controller] "+e);}
        }
        internal static bool TrackedItem(Player player,out ItemData item)
        {
            item=null;TooltipControllerBrowser view;if(player==null||player.m_Gamer==null||player.m_Gamer.m_RewiredPlayer==null||!States.TryGetValue(player.m_Gamer.m_RewiredPlayer,out view)||view==null||view._levels.Count==0)return false;
            var level=view._levels[view._levels.Count-1];item=level.Selected!=null?level.Selected.Item:level.Subject;return item!=null;
        }
        private void Tick(Rewired.Player input)
        {
            var enter=InputApi.Read(input,Plugin.Id,"EnterTooltip");var track=InputApi.Read(input,Plugin.Id,"TrackItem");
            var target=InputApi.GetUiTarget(input);var slot=target!=null?target.GetComponentInParent<InventoryItem>():null;
            if(_levels.Count>0){if(!InputApi.IsArea(input,InputArea.ItemTooltip)){Exit();return;}slot=_origin;}
            var item=ItemTargetData.Resolve(slot);
            if(!InPage(input)||T17DialogBoxManager.HasDialogsForGamer(_player.m_Gamer)||slot==null||item==null){Exit();return;}
            var root=slot.GetComponentInParent<InGameRootMenu>();var page=root!=null?root.GetCurrentOpenMenu():null;
            if(_levels.Count>0&&(_origin!=slot||item!=_originItem||page!=_page||!ValidLevels())){Exit();return;}
            foreach(var open in _levels){if(open.Details!=null)open.Details.ControllerPinned=true;else if(open.Craft!=null)open.Craft.ControllerPinned=true;}
            if(_levels.Count>0&&_levels[_levels.Count-1].Selected!=null){_levels[_levels.Count-1].Selected.SelectController(true);_levels[_levels.Count-1].Preview();}
            if(_levels.Count>0&&InputApi.ButtonDown(input,"UI_Cancel",InputArea.ItemTooltip)){

                if(_levels.Count==1)Exit();else{
                    var last=_levels[_levels.Count-1];Select(last,null);if(last.Details!=null)last.Details.ControllerPinned=false;
                    last.CloseChild();_levels.RemoveAt(_levels.Count-1);Select(_levels[_levels.Count-1],_levels[_levels.Count-1].Selected);
                }_stick.Reset(true);return;
            }
            if(enter.Down){

                if(_levels.Count==0){
                    _origin=slot;_originItem=item;_page=page;var craft=CraftIngredientNames.ControllerRoot(slot);var details=craft==null?ItemTooltipDetails.ControllerRoot(slot):null;
                    if(craft==null&&details==null){Traverse.Create(slot).Method("DisplayToolTip",slot.InteractableElement).GetValue();details=ItemTooltipDetails.ControllerRoot(slot);}
                    Push(details,craft,false);
                }else{
                    var current=_levels[_levels.Count-1];if(current.Selected!=null)Push(current.Preview(),null,true);
                }_stick.Reset(true);return;
            }
            if(_levels.Count==0)return;
            var stick=InputApi.ReadRightStick(input,InputArea.ItemTooltip);
            var direction=_stick.Step(stick.x,stick.y,Time.unscaledTime);if(direction==BrowseDirection.None)return;
            var level=_levels[_levels.Count-1];var points=Points(level);int currentIndex=level.Cards.IndexOf(level.Selected);
            int nextIndex=TooltipNavigationMath.Move(points,currentIndex,direction);if(nextIndex>=0)Select(level,level.Cards[nextIndex]);
        }
        private bool ValidLevels()
        {foreach(var level in _levels)if(!level.Live||level.Selected!=null&&(!level.Selected.gameObject.activeInHierarchy||level.Selected.Item!=level.SelectedItem))return false;return true;}
        private static Vector2[] Points(Level level)
        {var points=new Vector2[level.Cards.Count];for(int i=0;i<points.Length;i++)points[i]=level.Position(level.Cards[i]);return points;}
        private void Push(ItemTooltipDetails details,CraftIngredientNames craft,bool leaf)
        {
            if(details==null&&craft==null||details!=null&&(details.TrackingItem==null||details.TrackingGamer!=null&&details.TrackingGamer!=_player.m_Gamer)
                ||craft!=null&&craft.TrackingGamer!=null&&craft.TrackingGamer!=_player.m_Gamer)return;
            var level=new Level{Details=details,Craft=craft,Subject=details!=null?details.TrackingItem:null};
            if(details!=null)details.ControllerCards(level.Cards);else craft.ControllerCards(level.Cards);
            if(level.Cards.Count==0&&!leaf)return;
            if(_levels.Count>0&&_levels[_levels.Count-1].Selected!=null)_levels[_levels.Count-1].Selected.SelectController(false);
            if(details!=null)details.ControllerPinned=true;else if(craft!=null)craft.ControllerPinned=true;_levels.Add(level);
            int first=TooltipNavigationMath.First(Points(level));if(first>=0)Select(level,level.Cards[first]);
        }
        private void Select(Level level,ItemTooltipCard card)
        {
            if(level.Selected!=null)level.Selected.SelectController(false);level.Selected=card;level.SelectedItem=card!=null?card.Item:null;
            if(card!=null){card.SelectController(true);if(level.Details!=null)level.Details.RevealControllerCard(card);level.Preview();InputApi.FocusUi(_input,card.ControllerFocus);}
        }
        private void Exit()
        {
            var restore=_origin;bool focused=InputApi.IsArea(_input,InputArea.ItemTooltip);
            foreach(var level in _levels){if(level.Selected!=null)level.Selected.SelectController(false);if(level.Details!=null&&level.Details.TrackingItem==level.Subject)level.Details.ControllerPinned=false;if(level.Craft!=null)level.Craft.ControllerPinned=false;}
            if(_levels.Count>0&&_levels[0].Live)_levels[0].CloseChild();_levels.Clear();_origin=null;_originItem=null;_page=null;_stick.Reset(true);
            if(focused&&restore!=null&&restore.gameObject.activeInHierarchy)InputApi.FocusUi(_input,restore.gameObject);
        }
        internal static void StopAll(){foreach(var view in new List<TooltipControllerBrowser>(States.Values))if(view!=null){view.Exit();view._frame=-1;}States.Clear();}
        private void OnDisable(){Exit();}
        private void OnDestroy(){Exit();TooltipControllerBrowser current;if(_input!=null&&States.TryGetValue(_input,out current)&&current==this)States.Remove(_input);}
    }
}
