using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
namespace TE2_Qol
{
    // 左侧仅平移整个菜单；保留原生尺寸和内部布局，恢复原生背包时还原位置。
    internal sealed class NativeInventoryPanels
    {
        private static readonly Dictionary<RectTransform,NativeInventoryPanels> Shells=new Dictionary<RectTransform,NativeInventoryPanels>();
        private static readonly List<RectTransform> DeadShells=new List<RectTransform>();
        internal RectTransform MenuPanel, MainPanel, SafeZone;
        internal T17Image Background;
        internal T17Text Caption;
        internal T17GridLayoutGroup NativeGrid;
        internal RectTransform DrawerHeader, DrawerList, HiddenList, Splitter;
        internal float HorizontalInset, CaptionHeight, CaptionTopInset, NativeGap, NativeCell;
        internal float SkinBorderPixels, SkinHeaderPixels;
        private static readonly Vector3[] BoundsCorners=new Vector3[4];
        private static readonly System.Reflection.FieldInfo StarArray=HarmonyLib.AccessTools.Field(typeof(AlertnessStarHUD),"m_StarArray");
        private readonly List<RectTransform> _stars=new List<RectTransform>();
        private readonly List<GameObject> _starOwners=new List<GameObject>();
        private Player _hudPlayer;
        private Transform _hudScope,_menuScope;
        private bool _needsHudBinding;
        private float _nextHudBinding;
        private RelativeUiPlacement _menuPlacement,_mapPlacement;
        private RectTransform _mapRect;
        private float _verticalGap;
        internal bool Stacked{get;private set;}
        internal static NativeInventoryPanels Find(Transform scope)
        {
            RectTransform menu = null, main = null;
            for (Transform t = scope; t != null; t = t.parent)
                if (t.name == "MenuPanel" && t.Find("MainPanel") != null)
                { menu = t as RectTransform; main = t.Find("MainPanel") as RectTransform; break; }
            if (menu == null) return null;
            NativeInventoryPanels cached;if(Shells.TryGetValue(menu,out cached))return cached;
            var b = main.Find("BackingGraphic");
            var body = main.Find("PanelBacker/MenuBody");
            if (b == null || body == null) return null;
            var result = new NativeInventoryPanels { MenuPanel = menu, MainPanel = main, SafeZone = menu.parent as RectTransform,
                Background = b.GetComponent<T17Image>(), Caption = body.Find("PanelTitle").GetComponent<T17Text>(),
                DrawerHeader = body.Find("Desk/Drawer/Backer") as RectTransform,
                DrawerList = body.Find("Desk/Drawer/ItemList") as RectTransform,
                HiddenList = body.Find("Desk/Hidden Compartment/ItemList") as RectTransform,
                Splitter = body.Find("Desk/TabSplitter") as RectTransform };
            result.NativeGrid = result.DrawerList.GetComponent<T17GridLayoutGroup>();
            result._menuPlacement=new RelativeUiPlacement(menu);
            result._verticalGap=Mathf.Max(0f,BoundsIn(menu,main).yMin-BoundsIn(menu,scope as RectTransform).yMax);
            result.NativeCell = result.NativeGrid.cellSize.x;
            result.NativeGap = result.NativeGrid.spacing.x;
            Rect frame = BoundsIn(main, b as RectTransform), title = BoundsIn(main, result.Caption.transform as RectTransform);
            result.HorizontalInset = BoundsIn(main, result.DrawerHeader).xMin - frame.xMin;
            result.CaptionHeight = title.height; result.CaptionTopInset = frame.yMax - title.yMax;
            var sprite = result.Background.sprite;
            float scale = frame.width / sprite.rect.width;
            result.SkinBorderPixels = BoundsIn(main, result.Splitter).height / scale;
            float trim = sprite.rect.height - sprite.textureRect.height - sprite.textureRectOffset.y;
            result.SkinHeaderPixels = (frame.yMax - title.yMin) / scale - trim;
            Shells[menu]=result;return result;
        }
        internal static void TickMinimaps()
        {
            DeadShells.Clear();foreach(var pair in Shells)if(pair.Key==null)DeadShells.Add(pair.Key);
            foreach(var key in DeadShells)Shells.Remove(key);
            var hud=HUDMenuFlow.Instance;var menus=InGameMenuFlow.Instance;
            if(hud==null||menus==null||hud.m_PlayersHUDData==null)return;
            // Run for hidden inventory menus too, before the first open.
            foreach(var data in hud.m_PlayersHUDData){
                var inventory=data!=null?data.PlayerInventory:null;
                var player=inventory!=null?inventory.CurrentGamePlayer:null;if(player==null)continue;
                var menu=menus.GetInventoryMenu(player.m_PlayerCameraManagerBindingID);if(menu==null)continue;
                var shell=Find(menu.transform);if(shell==null)continue;shell.BindHud(player);
                if(Plugin.BackpackCapacity()>CapacityPolicy.Columns&&PlayerViewport.Split(player))shell.PositionMinimap(shell.CalculateSplit(Plugin.BackpackCapacity()));
                else if(shell._mapPlacement!=null)shell._mapPlacement.Restore();
            }
        }
        internal static void PrepareClone(Transform source)
        {foreach(var shell in Shells.Values)if(shell._mapRect!=null&&shell._mapRect.IsChildOf(source)&&shell._mapPlacement!=null)shell._mapPlacement.Restore();}
        internal static void ResetAll()
        {
            foreach(var shell in Shells.Values){
                if(shell.MenuPanel!=null)shell.RestorePosition();
                if(shell._mapRect!=null&&shell._mapPlacement!=null)shell._mapPlacement.Restore();
            }
            Shells.Clear();DeadShells.Clear();
        }
        internal void BindHud(Player player,bool force=false)
        {
            Transform hudScope=null;
            HUDMenuFlow.PlayerHUDData data;
            if(player!=null&&HUDMenuFlow.Instance!=null&&HUDMenuFlow.Instance.GetCorrectHUDData(player.m_PlayerCameraManagerBindingID,out data)
                &&data!=null&&data.m_ParentObject!=null)hudScope=data.m_ParentObject.transform;
            var canvas=SafeZone.GetComponentInParent<Canvas>();
            Transform menuScope=canvas!=null?canvas.transform:SafeZone;
            if(!force&&_hudPlayer==player&&_hudScope==hudScope&&_menuScope==menuScope&&_stars.Count>0)return;
            _hudPlayer=player;_hudScope=hudScope;_menuScope=menuScope;
            var map=player!=null&&HUDMenuFlow.Instance!=null&&HUDMenuFlow.Instance.GetCorrectHUDData(player.m_PlayerCameraManagerBindingID,out data)
                &&data!=null&&data.m_MiniMapParent!=null?data.m_MiniMapParent.transform.parent as RectTransform:null;
            if(map!=_mapRect||(_mapPlacement!=null&&_mapPlacement.Target==null)){
                if(_mapPlacement!=null)_mapPlacement.Restore();_mapRect=map;
                // Native ShowMinimap toggles this parent, which contains both
                // the map/clock and its alertness row. Move them together.
                _mapPlacement=map!=null?new RelativeUiPlacement(map):null;
            }
            _stars.Clear();_starOwners.Clear();ReadStars(hudScope);if(menuScope!=hudScope)ReadStars(menuScope);
            _needsHudBinding=false;_nextHudBinding=Time.unscaledTime+1f;
        }
        private void ReadStars(Transform scope)
        {
            if(scope==null)return;
            foreach(var hud in scope.GetComponentsInChildren<AlertnessStarHUD>(true))
            {
                var stars=StarArray.GetValue(hud) as T17Image[];if(stars==null)continue;
                foreach(var star in stars)
                {
                    if(star==null)continue;
                    var rect=star.rectTransform;if(!_stars.Contains(rect)){_stars.Add(rect);_starOwners.Add(hud.gameObject);}
                }
            }
        }
        private bool PositionPair()
        {
            var viewport=SafeZone.parent as RectTransform;
            if(viewport==null){RestorePosition();return false;}
            Rect left=BoundsIn(viewport,Background.rectTransform);
            float start,end;
            float minimumSpace=NativeGap*left.width/Background.rectTransform.rect.width;
            if(!BackpackLayout.TryPair(PlayerViewport.Bounds(viewport,_hudPlayer),left.width,minimumSpace,out start,out end))
            {RestorePosition();return false;}
            float delta=start-left.xMin;
            if(Mathf.Abs(delta)>.01f)
            {
                _menuPlacement.Place(Background.rectTransform,viewport,new Rect(start,left.yMin,left.width,left.height),1f);
            }
            return true;
        }
        internal void RestorePosition()
        {
            if(_menuPlacement!=null)_menuPlacement.Restore();
            // Closing a panel restores only that panel. The HUD map stays put.
            Stacked=false;
        }
        internal BackpackLayout LayoutBackpack(RectTransform root,int capacity)
        {
            if((_stars.Count==0||_needsHudBinding||_mapRect==null)&&Time.unscaledTime>=_nextHudBinding)BindHud(_hudPlayer,true);
            bool stacked=PlayerViewport.Split(_hudPlayer);
            if(!stacked){if(Stacked)RestorePosition();Stacked=false;return BackpackLayout.Calculate(BackpackArea(root),HorizontalInset,CaptionTopInset,CaptionHeight,capacity,NativeCell,NativeGap);}
            Stacked=true;
            var layout=CalculateSplit(capacity);
            if(layout.Backpack.Cell<=0f)return new BackpackLayout();
            _menuPlacement.PlacePixels(MainPanel,layout.Main,layout.Scale);
            PositionMinimap(layout);
            var bag=layout.Backpack;float factor=PlayerViewport.FromPixels(root,new Rect(0,0,1,1)).width;
            bag.Frame=PlayerViewport.FromPixels(root,bag.Frame);bag.Title=PlayerViewport.FromPixels(root,bag.Title);
            bag.Viewport=PlayerViewport.FromPixels(root,bag.Viewport);bag.Hand=PlayerViewport.FromPixels(root,bag.Hand);
            bag.Cell*=factor;bag.Gap*=factor;return bag;
        }
        private void PositionMinimap(SplitBackpackLayout layout)
        {if(layout.Backpack.Cell>0f&&_mapPlacement!=null&&_mapRect!=null)_mapPlacement.PlacePositionPixels(_mapRect,layout.Map);}
        private SplitBackpackLayout CalculateSplit(int capacity)
        {
            // These objects belong to different screen-space canvases. Their world
            // coordinates are not a common visible coordinate system.
            Rect viewport=PlayerViewport.Pixels(_hudPlayer);
            Rect main=_menuPlacement.PixelBoundsOf(MainPanel);
            if(main.width<=.01f||main.height<=.01f||MainPanel.rect.width<=.01f||MainPanel.rect.height<=.01f)return new SplitBackpackLayout();
            float nativeScale=main.width/MainPanel.rect.width;
            Rect map=_mapPlacement!=null&&_mapRect!=null?_mapPlacement.PixelBoundsOf(_mapRect)
                :new Rect(viewport.xMax-NativeCell*3f*nativeScale,viewport.yMax-NativeCell*3f*nativeScale,NativeCell*3f*nativeScale,NativeCell*3f*nativeScale);
            return SplitBackpackLayout.Calculate(viewport,main.size,map,capacity,_verticalGap*main.height/MainPanel.rect.height,
                HorizontalInset*nativeScale,CaptionTopInset*nativeScale,CaptionHeight*nativeScale,NativeCell*nativeScale,NativeGap*nativeScale);
        }
        internal string ScreenDiagnostic()
        {return "binding="+(_hudPlayer!=null?_hudPlayer.m_PlayerCameraManagerBindingID.ToString():"none")+" viewport="+PlayerViewport.Pixels(_hudPlayer)
            +" main="+PlayerViewport.ScreenBounds(MainPanel)+" map="+(_mapRect!=null?PlayerViewport.ScreenBounds(_mapRect).ToString():"none");}
        internal Rect BackpackArea(RectTransform root)
        {
            // 只在 HUD 尚未准备好或被替换时重绑；正常每帧只读取已缓存控件的几何信息。
            if((_stars.Count==0||_needsHudBinding)&&Time.unscaledTime>=_nextHudBinding)BindHud(_hudPlayer,true);
            bool paired=PositionPair();
            Rect left = BoundsIn(root, Background.transform as RectTransform), safe = ConvertRect(SafeZone,root,PlayerViewport.SafeBounds(SafeZone,_hudPlayer!=null?_hudPlayer.m_Gamer:null));
            float inset = HorizontalInset * left.width / (Background.transform as RectTransform).rect.width;
            float space = inset - NativeGap;
            float top = safe.yMax;
            bool found = false;
            for(int i=0;i<_stars.Count;i++)
            {
                var star=_stars[i];if(star==null){_needsHudBinding=true;continue;}
                var owner=_starOwners[i];if(owner==null){_needsHudBinding=true;continue;}
                if(!owner.activeInHierarchy)continue;
                Rect bounds=BoundsIn(root,star);
                if(bounds.height<=0||!safe.Contains(bounds.center))continue;
                top=Mathf.Min(top,bounds.yMin);found=true;
            }
            if (!found) top = left.center.y;
            Rect area=Rect.MinMaxRect(left.xMax + space, safe.yMin + space, safe.xMax - space, top - space);
            if(paired)
            {
                Rect viewport=PlayerViewport.Bounds(root,_hudPlayer);
                float start,end;
                if(BackpackLayout.TryPair(viewport,left.width,0f,out start,out end))
                    area=Rect.MinMaxRect(end,area.yMin,end+left.width,area.yMax);
            }
            return BackpackLayout.AlignTwoRows(area,left.yMin,Plugin.BackpackCapacity(),HorizontalInset,CaptionTopInset,CaptionHeight,NativeCell,NativeGap);
        }
        internal GameObject CloneBackground(Transform parent)
        {
            var go = UiFactory.Node("TE2_BackpackBackground", parent);
            var surface = go.AddComponent<NativePanelGraphic>();
            surface.color = Background.color; surface.material = Background.material;
            surface.Configure(Background.sprite, SkinBorderPixels, SkinHeaderPixels);
            return go;
        }
        internal T17Text CloneCaption(Transform parent)
        {
            var go = Object.Instantiate(Caption.gameObject, parent);
            go.name = "TE2_BackpackTitle";
            var title = go.GetComponent<T17Text>();
            title.raycastTarget = false; title.m_bNeedsLocalization = false;
            return title;
        }
        internal static Rect BoundsIn(RectTransform root, RectTransform target)
        {
            target.GetWorldCorners(BoundsCorners);
            Vector3 min = root.InverseTransformPoint(BoundsCorners[0]), max = root.InverseTransformPoint(BoundsCorners[2]);
            return Rect.MinMaxRect(min.x, min.y, max.x, max.y);
        }
        internal static Rect ConvertRect(RectTransform from,RectTransform to,Rect rect)
        {
            Vector3 min=to.InverseTransformPoint(from.TransformPoint(new Vector3(rect.xMin,rect.yMin,0)));
            Vector3 max=to.InverseTransformPoint(from.TransformPoint(new Vector3(rect.xMax,rect.yMax,0)));
            return Rect.MinMaxRect(min.x,min.y,max.x,max.y);
        }
        internal static void Place(RectTransform target, RectTransform space, Rect area)
        {
            var parent = target.parent as RectTransform;
            Vector3 tl = parent.InverseTransformPoint(space.TransformPoint(new Vector3(area.xMin, area.yMax)));
            Vector3 br = parent.InverseTransformPoint(space.TransformPoint(new Vector3(area.xMax, area.yMin)));
            var element = target.GetComponent<LayoutElement>();
            if (element == null) element = target.gameObject.AddComponent<LayoutElement>();
            element.ignoreLayout = true;
            target.anchorMin = parent.pivot; target.anchorMax = parent.pivot; target.pivot = Vector2.up;
            target.localScale = Vector3.one;
            target.sizeDelta = new Vector2(br.x - tl.x, tl.y - br.y); target.anchoredPosition = tl;
        }
        internal static bool Same(Rect a, Rect b) { return (a.position-b.position).sqrMagnitude < 0.01f && (a.size-b.size).sqrMagnitude < 0.01f; }
    }
}
