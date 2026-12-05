using System.Collections.Generic;
using System.Reflection.Emit;
using HarmonyLib;
using TE2_ModMenu;
using UnityEngine;

namespace TE2_Qol
{
    // Keep the native inventory selection as the anchor. The tooltip cursor never
    // submits an inventory button or synthesizes a pointer click.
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
        private Player _player;private Rewired.Player _input;private InventoryItem _origin;private ItemData _originItem;private BaseMenuBehaviour _page;private int _frame=-1,_consumed=-1;
        private bool _releaseCancel,_releaseEnter,_releaseTrack;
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
        internal static bool Blocks(Player player)
        {
            if(player==null||player.m_Gamer==null)return false;return Blocks(player.m_Gamer.m_RewiredPlayer);
        }
        internal static bool Blocks(Rewired.Player input)
        {TooltipControllerBrowser view;return InPage(input)&&States.TryGetValue(input,out view)&&view!=null&&(view._levels.Count>0||view._consumed==Time.frameCount||view._releaseCancel||view._releaseEnter||view._releaseTrack);}
        internal static bool Navigating(Rewired.Player input)
        {TooltipControllerBrowser view;return InPage(input)&&States.TryGetValue(input,out view)&&view!=null&&view._levels.Count>0;}
        internal static bool TrackedItem(Player player,out ItemData item)
        {
            item=null;TooltipControllerBrowser view;if(player==null||player.m_Gamer==null||player.m_Gamer.m_RewiredPlayer==null||!States.TryGetValue(player.m_Gamer.m_RewiredPlayer,out view)||view==null||view._levels.Count==0)return false;
            var level=view._levels[view._levels.Count-1];item=level.Selected!=null?level.Selected.Item:level.Subject;return item!=null;
        }
        private void Tick(Rewired.Player input)
        {
            var enter=InputApi.Read(input,Plugin.Id,"EnterTooltip");var track=InputApi.Read(input,Plugin.Id,"TrackItem");
            if(!enter.Held&&!enter.Up)_releaseEnter=false;if(!track.Held&&!track.Up)_releaseTrack=false;
            if(!input.GetButton("UI_Cancel")&&!input.GetButtonUp("UI_Cancel"))_releaseCancel=false;
            var target=InputApi.GetUiTarget(input);var slot=target!=null?target.GetComponentInParent<InventoryItem>():null;
            var item=ItemTargetData.Resolve(slot);
            if(!InPage(input)||T17DialogBoxManager.HasDialogsForGamer(_player.m_Gamer)||slot==null||item==null){Exit();return;}
            var root=slot.GetComponentInParent<InGameRootMenu>();var page=root!=null?root.GetCurrentOpenMenu():null;
            if(_levels.Count>0&&(_origin!=slot||item!=_originItem||page!=_page||!ValidLevels())){Exit();return;}
            foreach(var open in _levels)if(open.Details!=null)open.Details.ControllerPinned=true;
            if(_levels.Count>0&&_levels[_levels.Count-1].Selected!=null){_levels[_levels.Count-1].Selected.SelectController(true);_levels[_levels.Count-1].Preview();}
            if(track.Down){_consumed=Time.frameCount;_releaseTrack=true;}
            if(_levels.Count>0&&input.GetButtonDown("UI_Cancel")){
                _consumed=Time.frameCount;_releaseCancel=true;
                if(_levels.Count==1)Exit();else{
                    var last=_levels[_levels.Count-1];Select(last,null);if(last.Details!=null)last.Details.ControllerPinned=false;
                    last.CloseChild();_levels.RemoveAt(_levels.Count-1);Select(_levels[_levels.Count-1],_levels[_levels.Count-1].Selected);
                }_stick.Reset(true);return;
            }
            if(enter.Down){
                _consumed=Time.frameCount;_releaseEnter=true;
                if(_levels.Count==0){
                    _origin=slot;_originItem=item;_page=page;var craft=CraftIngredientNames.ControllerRoot(slot);var details=craft==null?ItemTooltipDetails.ControllerRoot(slot):null;
                    if(craft==null&&details==null){Traverse.Create(slot).Method("DisplayToolTip",slot.InteractableElement).GetValue();details=ItemTooltipDetails.ControllerRoot(slot);}
                    Push(details,craft,false);
                }else{
                    var current=_levels[_levels.Count-1];if(current.Selected!=null)Push(current.Preview(),null,true);
                }_stick.Reset(true);return;
            }
            if(_levels.Count==0)return;
            var stick=InputApi.ReadRightStick(input);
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
            if(details!=null)details.ControllerPinned=true;_levels.Add(level);
            int first=TooltipNavigationMath.First(Points(level));if(first>=0)Select(level,level.Cards[first]);
        }
        private static void Select(Level level,ItemTooltipCard card)
        {
            if(level.Selected!=null)level.Selected.SelectController(false);level.Selected=card;level.SelectedItem=card!=null?card.Item:null;
            if(card!=null){card.SelectController(true);if(level.Details!=null)level.Details.RevealControllerCard(card);level.Preview();}
        }
        private void Exit()
        {
            foreach(var level in _levels){if(level.Selected!=null)level.Selected.SelectController(false);if(level.Details!=null&&level.Details.TrackingItem==level.Subject)level.Details.ControllerPinned=false;}
            if(_levels.Count>0&&_levels[0].Live)_levels[0].CloseChild();_levels.Clear();_origin=null;_originItem=null;_page=null;_stick.Reset(true);
        }
        internal static bool CancelUp(Rewired.Player input,string action)
        {TooltipControllerBrowser view;if(States.TryGetValue(input,out view)&&view!=null)Advance(view._player);return !Blocks(input)&&input.GetButtonUp(action);}
        internal static void StopAll(){foreach(var view in new List<TooltipControllerBrowser>(States.Values))if(view!=null){view.Exit();view._releaseCancel=view._releaseEnter=view._releaseTrack=false;view._frame=view._consumed=-1;}States.Clear();}
        private void OnDisable(){Exit();}
        private void OnDestroy(){Exit();TooltipControllerBrowser current;if(_input!=null&&States.TryGetValue(_input,out current)&&current==this)States.Remove(_input);}
    }
    internal static class TooltipControllerPatches
    {
        [HarmonyTranspiler,HarmonyPatch(typeof(BaseMenuBehaviour),"Update")]
        private static IEnumerable<CodeInstruction> Cancel(IEnumerable<CodeInstruction> instructions)
        {
            var native=AccessTools.Method(typeof(Rewired.Player),"GetButtonUp",new[]{typeof(string)});var replacement=AccessTools.Method(typeof(TooltipControllerBrowser),"CancelUp");int count=0;
            foreach(var instruction in instructions){if(Equals(instruction.operand,native)){instruction.opcode=OpCodes.Call;instruction.operand=replacement;count++;}yield return instruction;}
            if(count!=1)throw new System.InvalidOperationException("Native menu cancel readers changed: "+count);
        }
        internal static float Axis(Rewired.Player input,string action){return TooltipControllerBrowser.Navigating(input)&&action.StartsWith("CombatTarget_")?0:input.GetAxis(action);}
        [HarmonyTranspiler,HarmonyPatch(typeof(Player),"OwnerFixedUpdate")]
        private static IEnumerable<CodeInstruction> Movement(IEnumerable<CodeInstruction> instructions)
        {
            var native=AccessTools.Method(typeof(Rewired.Player),"GetAxis",new[]{typeof(string)});var replacement=AccessTools.Method(typeof(TooltipControllerPatches),"Axis");int count=0;
            foreach(var instruction in instructions){if(Equals(instruction.operand,native)){instruction.opcode=OpCodes.Call;instruction.operand=replacement;count++;}yield return instruction;}
            if(count!=4)throw new System.InvalidOperationException("Native player movement readers changed: "+count);
        }
        [HarmonyPrefix,HarmonyPatch(typeof(CraftingMenu),"Update")]
        private static bool Craft(CraftingMenu __instance)
        {
            if(!TooltipControllerBrowser.Blocks(__instance.CurrentGamePlayer))return true;
            var native=Traverse.Create(__instance);native.Field("m_CurrentClickedRecipeID").SetValue(-1);native.Field("m_HoldToCraftTime").SetValue(0f);
            var tooltip=native.Field("m_TooltipToShow").GetValue<CraftingTooltip>();if(tooltip!=null&&tooltip.m_HoldToCraftBar!=null)tooltip.m_HoldToCraftBar.value=0;
            return false;
        }
    }
}
