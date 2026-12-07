using System.Collections.Generic;
using HarmonyLib;
using TE2_ModMenu;
using UnityEngine;
using UnityEngine.UI;

namespace TE2_Qol
{
    internal static class PanelNavigationMath
    {
        internal static List<int> Edge(Vector2[] points,bool horizontal,bool maximum,int skip=-1)
        {
            var result=new List<int>();float edge=maximum?float.MinValue:float.MaxValue;
            for(int i=0;i<points.Length;i++){if(i==skip)continue;float value=horizontal?points[i].x:points[i].y;edge=maximum?Mathf.Max(edge,value):Mathf.Min(edge,value);}
            for(int i=0;i<points.Length;i++)if(i!=skip&&Mathf.Abs((horizontal?points[i].x:points[i].y)-edge)<.01f)result.Add(i);return result;
        }
        internal static List<int> Entrance(Vector2[] points,bool horizontal,int hand)
        {var result=Edge(points,horizontal,!horizontal,hand);if(hand>=0&&hand<points.Length)result.Insert(0,hand);return result;}
        internal static int Nearest(Vector2[] points,List<int> edge,Vector2 from,bool horizontal)
        {int best=-1;float distance=float.MaxValue;foreach(int i in edge){float next=Mathf.Abs(horizontal?points[i].y-from.y:points[i].x-from.x);if(next<distance){distance=next;best=i;}}return best;}
        internal static int Closest(Vector2[] points,List<int> candidates,Vector2 from)
        {int best=-1;float distance=float.MaxValue;foreach(int i in candidates){float next=(points[i]-from).sqrMagnitude;if(next<distance){distance=next;best=i;}}return best;}
    }
    internal sealed class StorageNavigation:MonoBehaviour
    {
        private struct Link {internal Selectable From,Before,Applied;internal bool Horizontal,Forward;internal Navigation.Mode Mode;}
        private readonly List<Link> _links=new List<Link>();private GameMenuBehaviour _menu;private bool _dirty=true;
        private readonly List<Selectable> _left=new List<Selectable>(),_backpack=new List<Selectable>(),_controls=new List<Selectable>();
        private readonly List<Selectable> _previousLeft=new List<Selectable>(),_previousBackpack=new List<Selectable>();
        private readonly List<Link> _destinations=new List<Link>();
        private readonly HashSet<Selectable> _controlSet=new HashSet<Selectable>(),_backpackSet=new HashSet<Selectable>();
        private Vector2[] _leftPoints,_backpackPoints;
        private bool _horizontal;
        private int _handIndex=-1;
        private readonly HudStickRepeat _stick=new HudStickRepeat();private int _frame=-1;
        private InventoryItem[] _bag;private Player _player;
        private static readonly System.Reflection.FieldInfo BackpackItems=AccessTools.Field(typeof(PlayerInventoryMenu),"m_InventoryItems");
        private static readonly List<StorageNavigation> Views=new List<StorageNavigation>();
        internal static void Mark(GameMenuBehaviour menu)
        {
            if(menu==null||menu.GetComponentInParent<InGameRootMenu>()==null)return;
            var view=menu.GetComponent<StorageNavigation>();if(view==null)view=menu.gameObject.AddComponent<StorageNavigation>();
            view.Register(menu);view._dirty=true;
        }
        private void Register(GameMenuBehaviour menu)
        {if(menu==null)return;_menu=menu;if(!Views.Contains(this))Views.Add(this);}
        internal static void BeforeRefresh()
        {
            foreach(var view in new List<StorageNavigation>(Views))
            {
                if(view==null)continue;
                view.Hidden();view._destinations.Clear();view._previousLeft.Clear();view._previousBackpack.Clear();
                view._leftPoints=view._backpackPoints=null;
            }
        }
        internal static void AfterRefresh()
        {
            foreach(var view in new List<StorageNavigation>(Views))
                if(view!=null){view._dirty=true;if(view.isActiveAndEnabled)view.LateUpdate();}
        }
        private static readonly AccessTools.FieldRef<GameMenuBehaviour,GameMenuBehaviour.GameMenuInformation> MenuInformation=
            AccessTools.FieldRefAccess<GameMenuBehaviour,GameMenuBehaviour.GameMenuInformation>("m_GameMenuInformation");
        private static GameMenuBehaviour.GameMenuInformation Information(GameMenuBehaviour menu){return MenuInformation(menu);}
        internal static void Mark(PlayerInventoryMenu menu)
        {foreach(var view in Views)if(view!=null&&view._menu!=null){var info=Information(view._menu);if(info.m_PlayerInventoryMenu==menu)view._dirty=true;}}
        internal static void Advance(Player player)
        {
            if(TooltipControllerBrowser.Blocks(player))return;
            if(player==null||player.m_Gamer==null||!player.m_Gamer.IsLocal())return;
            foreach(var view in Views){
                if(view==null||!view.isActiveAndEnabled||view._menu==null||!view._menu.HasPerformedFirstTimeInitialise())continue;
                var info=Information(view._menu);if(info.m_Player!=player||view._frame==Time.frameCount)continue;
                view._frame=Time.frameCount;view._player=player;
                try{view.LateUpdate();view.Browse(info.m_PlayerInventoryMenu);}catch(System.Exception e){view._stick.Reset(true);Plugin.Log.LogError("[storage controller] "+e);}
            }
        }
        private void Browse(PlayerInventoryMenu menu)
        {
            var input=_player.m_Gamer.m_RewiredPlayer;var root=_menu.GetComponentInParent<InGameRootMenu>();
            if(!Plugin.Focused||input==null||_player.m_Gamer.m_bIsInPlayerSelectMenu||_player.m_Gamer.m_eCharacterSelectionStage!=Gamer.CharacterSelectionStage.EnabledInGame
                ||!InputApi.IsController(input)||!(InputApi.IsContext(input,InputPage.Interaction)||InputApi.IsContext(input,InputPage.Self))
                ||menu==null||!menu.gameObject.activeInHierarchy||root==null||root.GetCurrentOpenMenu()!=_menu
                ||_player.IsBrowsingPauseMenu||_player.IsBrowsingMainMap||T17DialogBoxManager.HasDialogsForGamer(_player.m_Gamer)){
                _stick.Reset(input!=null&&InputApi.IsController(input));return;
            }
            var stick=InputApi.ReadRightStick(input);var direction=_stick.Step(stick.x,stick.y,Time.unscaledTime);if(direction==BrowseDirection.None)return;
            // The native and expanded arrays both reserve representation zero for the hand.
            _bag=BackpackItems.GetValue(menu) as InventoryItem[];if(_bag==null||_bag.Length<2)return;
            var target=InputApi.GetUiTarget(input);var selected=target!=null?target.GetComponentInParent<InventoryItem>():null;int current=HudBrowseMath.Outside;
            int count=Mathf.Min(_bag.Length-1,Plugin.BackpackCapacity());
            for(int i=-1;i<count;i++)if(_bag[i+1]==selected){current=i;break;}
            int handReturn=current==HudBrowseMath.Hand&&direction==BrowseDirection.Left?InventoryPaging.SideHandReturn(menu,Valid):-1;
            int next=InventoryPaging.SideHand(menu)?HudBrowseMath.WithSideHand(count,CapacityPolicy.Columns,current,direction,Valid(HudBrowseMath.Hand),Valid,handReturn)
                :HudBrowseMath.WithHand(count,CapacityPolicy.Columns,current,direction,true,Valid(HudBrowseMath.Hand),Valid,Plugin.BackpackCapacity()==CapacityPolicy.Columns);
            if(Valid(next))InputApi.FocusUi(input,_bag[next+1].gameObject);
        }
        private bool Valid(int index)
        {
            var slot=index>=HudBrowseMath.Hand&&_bag!=null&&index+1<_bag.Length?_bag[index+1]:null;
            return slot!=null&&slot.gameObject.activeInHierarchy&&slot.InteractableElement!=null&&slot.InteractableElement.IsInteractable()
                &&(index==HudBrowseMath.Hand||HudItemUse.Owned(_player,slot.GetLinkedItem()));
        }
        private void OnEnable(){Register(GetComponent<GameMenuBehaviour>());_dirty=true;_stick.Reset(true);}
        private void LateUpdate()
        {
            if(!_dirty||_menu==null||!_menu.HasPerformedFirstTimeInitialise())return;
            var info=Information(_menu);if(info.m_PlayerInventoryMenu==null)return;
            var root=_menu.GetComponentInParent<InGameRootMenu>();if(root==null||root.GetCurrentOpenMenu()!=_menu)return;
            var desk=_menu as DeskMenu;var craft=_menu as CraftingMenu;
            // Six slots retain the native below-panel links outside the customized desk.
            if(Plugin.BackpackCapacity()==CapacityPolicy.Columns&&desk==null){Restore();_dirty=false;return;}
            _left.Clear();_backpack.Clear();_controls.Clear();
            if(desk!=null){Collect(desk.m_DrawerParent,_left);Collect(desk.m_HiddenCompartementParent,_left);}
            else if(craft!=null)Collect(craft.m_RecipeSlotsParent,_left);
            else
            {
                Collect(_menu.gameObject,_left);
                if(_left.Count==0)CollectControls(_menu.gameObject,_left);
            }
            _left.RemoveAll(item=>item.GetComponentInParent<PlayerInventoryMenu>()!=null);
            Collect(info.m_PlayerInventoryMenu.gameObject,_backpack);
            Restore();
            if(_backpack.Count==0){_dirty=false;return;}
            CollectControls(_menu.gameObject,_controls);
            _backpackSet.Clear();_backpackSet.UnionWith(_backpack);_controlSet.Clear();_controlSet.UnionWith(_controls);
            ClearBetween(_controls,_backpackSet);ClearBetween(_backpack,_controlSet);
            bool horizontal=InventoryPaging.Horizontal(info.m_PlayerInventoryMenu);
            var slots=BackpackItems.GetValue(info.m_PlayerInventoryMenu) as InventoryItem[];
            var hand=slots!=null&&slots.Length>0&&slots[0]!=null?slots[0].InteractableElement:null;
            int handIndex=hand!=null?_backpack.IndexOf(hand):-1;
            var space=_menu.transform;
            // Shared backpack buttons have to be unlinked on close, but the
            // destinations can survive until a button or its position changes.
            if(_horizontal!=horizontal||_handIndex!=handIndex||!SameTargets(_left,_previousLeft,_leftPoints,space)
                ||!SameTargets(_backpack,_previousBackpack,_backpackPoints,space))
            {
                Canvas.ForceUpdateCanvases();
                _leftPoints=Points(_left,space);_backpackPoints=Points(_backpack,space);
                _previousLeft.Clear();_previousLeft.AddRange(_left);
                _previousBackpack.Clear();_previousBackpack.AddRange(_backpack);
                _horizontal=horizontal;_handIndex=handIndex;
                BuildDestinations(hand);
            }
            foreach(var link in _destinations)Connect(link.From,link.Applied,link.Horizontal,link.Forward);
            _dirty=false;
        }
        private void BuildDestinations(Selectable hand)
        {
            _destinations.Clear();
            var lp=_leftPoints;var bp=_backpackPoints;bool horizontal=_horizontal;int handIndex=_handIndex;
            var le=PanelNavigationMath.Edge(lp,horizontal,horizontal);var be=PanelNavigationMath.Entrance(bp,horizontal,handIndex);
            foreach(int i in le){int other=PanelNavigationMath.Nearest(bp,be,lp[i],horizontal);if(other>=0)Remember(_left[i],_backpack[other],horizontal,true);}
            foreach(int i in be){int other=PanelNavigationMath.Nearest(lp,le,bp[i],horizontal);if(other>=0)Remember(_backpack[i],_left[other],horizontal,false);}
            if(horizontal){
                if(handIndex>=0){
                    var top=PanelNavigationMath.Edge(bp,false,true,handIndex);
                    foreach(int i in top)Remember(_backpack[i],hand,false,false);
                    int next=PanelNavigationMath.Nearest(bp,top,bp[handIndex],false);
                    if(next>=0)Remember(hand,_backpack[next],false,true);
                }
            }
        }
        private void Remember(Selectable from,Selectable to,bool horizontal,bool forward)
        {_destinations.Add(new Link{From=from,Applied=to,Horizontal=horizontal,Forward=forward});}
        private static void CollectControls(GameObject root,List<Selectable> result)
        {
            foreach(var item in root.GetComponentsInChildren<Selectable>(true))
                if(item.gameObject.activeInHierarchy&&item.IsInteractable()&&!(item is Scrollbar)
                    &&item.GetComponentInParent<BaseTooltip>()==null&&item.GetComponentInParent<PlayerInventoryMenu>()==null)result.Add(item);
        }
        private static void Collect(GameObject root,List<Selectable> result)
        {
            if(root==null||!root.activeInHierarchy)return;
            foreach(var item in root.GetComponentsInChildren<InventoryItem>(true)){
                if(item.GetComponentInParent<BaseTooltip>()!=null||!item.gameObject.activeInHierarchy)continue;
                var button=item.InteractableElement;if(button!=null&&button.IsInteractable())result.Add(button);
            }
        }
        private static Vector2[] Points(List<Selectable> items,Transform space)
        {var points=new Vector2[items.Count];for(int i=0;i<items.Count;i++)points[i]=Point(items[i],space);return points;}
        private static Vector2 Point(Selectable item,Transform space)
        {
            var rect=item.transform as RectTransform;
            var world=rect!=null?rect.TransformPoint(rect.rect.center):item.transform.position;
            return space.InverseTransformPoint(world);
        }
        private static bool SameTargets(List<Selectable> current,List<Selectable> previous,Vector2[] points,Transform space)
        {
            if(points==null||current.Count!=previous.Count)return false;
            for(int i=0;i<current.Count;i++)
                if(current[i]!=previous[i]||(Point(current[i],space)-points[i]).sqrMagnitude>=.0001f)return false;
            return true;
        }
        private static Selectable Read(Navigation nav,bool horizontal,bool forward)
        {return horizontal?(forward?nav.selectOnRight:nav.selectOnLeft):(forward?nav.selectOnDown:nav.selectOnUp);}
        private static Navigation Write(Navigation nav,Selectable value,bool horizontal,bool forward)
        {nav.mode=Navigation.Mode.Explicit;if(horizontal){if(forward)nav.selectOnRight=value;else nav.selectOnLeft=value;}else{if(forward)nav.selectOnDown=value;else nav.selectOnUp=value;}return nav;}
        private void Connect(Selectable from,Selectable to,bool horizontal,bool forward)
        {var nav=from.navigation;_links.Add(new Link{From=from,Before=Read(nav,horizontal,forward),Applied=to,Horizontal=horizontal,Forward=forward,Mode=nav.mode});from.navigation=Write(nav,to,horizontal,forward);}
        private void ClearBetween(List<Selectable> from,HashSet<Selectable> other)
        {foreach(var item in from)for(int axis=0;axis<2;axis++)for(int direction=0;direction<2;direction++)if(other.Contains(Read(item.navigation,axis==1,direction==1)))Connect(item,null,axis==1,direction==1);}
        private void Restore()
        {for(int i=_links.Count-1;i>=0;i--){var link=_links[i];if(link.From!=null&&Read(link.From.navigation,link.Horizontal,link.Forward)==link.Applied){var nav=Write(link.From.navigation,link.Before,link.Horizontal,link.Forward);nav.mode=link.Mode;link.From.navigation=nav;}}_links.Clear();}
        internal void Hidden(){Restore();_dirty=true;_stick.Reset(true);_bag=null;_player=null;}
        private void OnDisable(){Hidden();}
        private void OnDestroy(){Restore();Views.Remove(this);}
    }
    internal static class StorageNavigationPatches
    {
        [HarmonyPostfix,HarmonyPatch(typeof(GameMenuBehaviour),"Show")]
        private static void Shown(GameMenuBehaviour __instance,bool __result){if(__result)StorageNavigation.Mark(__instance);}
        [HarmonyPostfix,HarmonyPatch(typeof(GameMenuBehaviour),"Hide")]
        private static void Hidden(GameMenuBehaviour __instance,bool __result){var view=__instance.GetComponent<StorageNavigation>();if(__result&&view!=null)view.Hidden();}
        [HarmonyPostfix,HarmonyPatch(typeof(CraftingMenu),"PopulateRecipeSlots")]
        private static void Recipes(CraftingMenu __instance){StorageNavigation.Mark(__instance);}
    }
}
