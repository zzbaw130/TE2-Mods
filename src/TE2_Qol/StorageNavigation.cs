using System.Collections.Generic;
using HarmonyLib;
using TE2_ModMenu;
using UnityEngine;
using UnityEngine.UI;

namespace TE2_Qol
{
    internal static class PanelNavigationMath
    {
        internal static List<int> Edge(Vector2[] points,bool horizontal,bool maximum)
        {
            var result=new List<int>();float edge=maximum?float.MinValue:float.MaxValue;
            foreach(var point in points){float value=horizontal?point.x:point.y;edge=maximum?Mathf.Max(edge,value):Mathf.Min(edge,value);}
            for(int i=0;i<points.Length;i++)if(Mathf.Abs((horizontal?points[i].x:points[i].y)-edge)<.01f)result.Add(i);return result;
        }
        internal static int Nearest(Vector2[] points,List<int> edge,Vector2 from,bool horizontal)
        {int best=-1;float distance=float.MaxValue;foreach(int i in edge){float next=Mathf.Abs(horizontal?points[i].y-from.y:points[i].x-from.x);if(next<distance){distance=next;best=i;}}return best;}
    }
    internal sealed class StorageNavigation:MonoBehaviour
    {
        private sealed class Link {internal Selectable From,Before,Applied;internal bool Horizontal,Forward;internal Navigation.Mode Mode;}
        private readonly List<Link> _links=new List<Link>();private DeskMenu _desk;private bool _dirty=true;
        private readonly HudStickRepeat _stick=new HudStickRepeat();private int _frame=-1;
        private InventoryItem[] _bag;private Player _player;
        private static readonly System.Reflection.FieldInfo BackpackItems=AccessTools.Field(typeof(PlayerInventoryMenu),"m_InventoryItems");
        private static readonly List<StorageNavigation> Views=new List<StorageNavigation>();
        internal static void Mark(DeskMenu desk)
        {if(desk==null)return;var view=desk.GetComponent<StorageNavigation>();if(view==null){view=desk.gameObject.AddComponent<StorageNavigation>();view._desk=desk;Views.Add(view);}view._dirty=true;}
        internal static void Mark(PlayerInventoryMenu menu)
        {foreach(var view in Views)if(view!=null&&view._desk!=null){var info=DeskLayout.Information(view._desk);if(info.m_PlayerInventoryMenu==menu)view._dirty=true;}}
        internal static void Advance(Player player)
        {
            if(player==null||player.m_Gamer==null||!player.m_Gamer.IsLocal())return;
            foreach(var view in Views){
                if(view==null||!view.isActiveAndEnabled||view._desk==null||!view._desk.HasPerformedFirstTimeInitialise())continue;
                var info=DeskLayout.Information(view._desk);if(info.m_Player!=player||view._frame==Time.frameCount)continue;
                view._frame=Time.frameCount;view._player=player;
                try{view.Browse(info.m_PlayerInventoryMenu);}catch(System.Exception e){view._stick.Reset(true);Plugin.Log.LogError("[storage controller] "+e);}
            }
        }
        private void Browse(PlayerInventoryMenu menu)
        {
            var input=_player.m_Gamer.m_RewiredPlayer;var root=_desk.GetComponentInParent<InGameRootMenu>();
            if(!Plugin.Focused||input==null||_player.m_Gamer.m_bIsInPlayerSelectMenu||_player.m_Gamer.m_eCharacterSelectionStage!=Gamer.CharacterSelectionStage.EnabledInGame
                ||!InputApi.IsController(input)||!InputApi.IsContext(input,InputPage.Interaction)
                ||menu==null||!menu.gameObject.activeInHierarchy||root==null||root.GetCurrentOpenMenu()!=_desk
                ||_player.IsBrowsingPauseMenu||_player.IsBrowsingMainMap||T17DialogBoxManager.HasDialogsForGamer(_player.m_Gamer)){
                _stick.Reset(input!=null&&InputApi.IsController(input));return;
            }
            var stick=InputApi.ReadRightStick(input);var direction=_stick.Step(stick.x,stick.y,Time.unscaledTime);if(direction==BrowseDirection.None)return;
            // The native and expanded arrays both reserve representation zero for the hand.
            _bag=BackpackItems.GetValue(menu) as InventoryItem[];if(_bag==null||_bag.Length<2)return;
            var target=InputApi.GetUiTarget(input);var selected=target!=null?target.GetComponentInParent<InventoryItem>():null;int current=-1;
            int count=Mathf.Min(_bag.Length-1,Plugin.BackpackCapacity());
            for(int i=0;i<count;i++)if(_bag[i+1]==selected){current=i;break;}
            int next=HudBrowseMath.Move(count,CapacityPolicy.Columns,current,direction,Valid);
            if(next>=0&&Valid(next))InputApi.FocusUi(input,_bag[next+1].gameObject);
        }
        private bool Valid(int index)
        {
            var slot=index>=0&&_bag!=null&&index+1<_bag.Length?_bag[index+1]:null;
            return slot!=null&&slot.gameObject.activeInHierarchy&&slot.InteractableElement!=null&&slot.InteractableElement.IsInteractable()
                &&HudItemUse.Owned(_player,slot.GetLinkedItem());
        }
        private void OnEnable(){_dirty=true;_stick.Reset(true);}
        private void LateUpdate()
        {
            if(!_dirty||_desk==null||!_desk.HasPerformedFirstTimeInitialise())return;
            var info=DeskLayout.Information(_desk);if(info.m_PlayerInventoryMenu==null)return;
            Restore();var left=new List<Selectable>();var bag=new List<Selectable>();var allBag=new List<Selectable>();
            Collect(_desk.m_DrawerParent,left,false);Collect(_desk.m_HiddenCompartementParent,left,false);
            Collect(info.m_PlayerInventoryMenu.gameObject,bag,Plugin.BackpackCapacity()>CapacityPolicy.Columns);
            Collect(info.m_PlayerInventoryMenu.gameObject,allBag,false);
            if(left.Count==0||bag.Count==0){_dirty=false;return;}
            ClearBetween(left,new HashSet<Selectable>(allBag));ClearBetween(allBag,new HashSet<Selectable>(left));
            Canvas.ForceUpdateCanvases();var lp=Points(left,_desk.transform);var bp=Points(bag,_desk.transform);bool horizontal=Plugin.BackpackCapacity()>CapacityPolicy.Columns;
            var le=PanelNavigationMath.Edge(lp,horizontal,horizontal);var be=PanelNavigationMath.Edge(bp,horizontal,!horizontal);
            foreach(int i in le){int other=PanelNavigationMath.Nearest(bp,be,lp[i],horizontal);if(other>=0)Connect(left[i],bag[other],horizontal,true);}
            foreach(int i in be){int other=PanelNavigationMath.Nearest(lp,le,bp[i],horizontal);if(other>=0)Connect(bag[i],left[other],horizontal,false);}
            _dirty=false;
        }
        private static void Collect(GameObject root,List<Selectable> result,bool skipHand)
        {
            if(root==null||!root.activeInHierarchy)return;
            foreach(var item in root.GetComponentsInChildren<InventoryItem>(true)){
                if(!item.gameObject.activeInHierarchy||skipHand&&item.name.ToLowerInvariant().Contains("equip"))continue;
                var button=item.InteractableElement;if(button!=null&&button.IsInteractable())result.Add(button);
            }
        }
        private static Vector2[] Points(List<Selectable> items,Transform space)
        {var points=new Vector2[items.Count];for(int i=0;i<items.Count;i++){var rect=items[i].transform as RectTransform;var world=rect!=null?rect.TransformPoint(rect.rect.center):items[i].transform.position;points[i]=(Vector2)space.InverseTransformPoint(world);}return points;}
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
        private void OnDisable(){Restore();_dirty=true;_stick.Reset(true);_bag=null;_player=null;}
        private void OnDestroy(){Restore();Views.Remove(this);}
    }
}
