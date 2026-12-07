using System;
using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;
using UnityEngine.UI;
namespace TE2_Qol
{
    internal static class DeskLayout
    {
        private sealed class State
        {
            internal readonly List<RectState> Rects=new List<RectState>();
            internal readonly List<GridState> Grids=new List<GridState>();
            internal readonly Dictionary<Selectable,Navigation> Navigation=new Dictionary<Selectable,Navigation>();
            internal InventoryItem[] Drawer,Hidden;
            internal InventoryItem[] VisibleDrawer,VisibleHidden;
            internal int DrawerCount=-1,HiddenCount=-1,LaidOutDrawer=-1,LaidOutHidden=-1;
            internal DeskPageLayout Layout;
            internal Vector2 Cell,Gap;
            internal Vector2 Gutters;
            internal Rect Header,Title,Area;
            internal Sprite Splitter;
            internal Selectable Top,Left,Right,Bottom;
            internal bool Modified;
        }
        private static readonly Dictionary<DeskMenu,State> States=new Dictionary<DeskMenu,State>();
        internal static void Forget(DeskMenu desk){States.Remove(desk);}
        internal static GameMenuBehaviour.GameMenuInformation Information(DeskMenu desk)
        {return Traverse.Create(desk).Field("m_GameMenuInformation").GetValue<GameMenuBehaviour.GameMenuInformation>();}
        internal static bool IsOwn(DeskMenu desk)
        {
            var info=Information(desk);var own=info.m_Player!=null?info.m_Player.GetMyDesk():null;
            return own!=null && own.m_LinkedItemContainer==info.m_MenuRepresentativeContainer;
        }
        internal static bool Split(DeskMenu desk)
        {
            if(!CanViewHidden(desk))return false;
            return CapacityPolicy.SplitDesk(Plugin.DrawerCapacity(),Plugin.HiddenCapacity());
        }
        private static bool Customized(DeskMenu desk)
        {
            if(CanViewHidden(desk))return !CapacityPolicy.NativeDesk(Plugin.DrawerCapacity(),Plugin.HiddenCapacity())||AlignsBackpack();
            // Unshared visitors only see expanded ordinary slots.
            return ContainerCapacity.IsPlayerDesk(Information(desk).m_MenuRepresentativeContainer)&&Plugin.DrawerCapacity()!=12;
        }
        private static bool AlignsBackpack()
        {return Plugin.BackpackCapacity()>CapacityPolicy.Columns&&Plugin.DrawerCapacity()>0&&Plugin.HiddenCapacity()>0&&Plugin.DrawerCapacity()+Plugin.HiddenCapacity()==CapacityPolicy.Columns*3;}
        internal static void BackpackChanged(PlayerInventoryMenu menu)
        {
            foreach(var pair in States)
                if(pair.Key!=null&&pair.Key.gameObject.activeInHierarchy&&Information(pair.Key).m_PlayerInventoryMenu==menu&&AlignsBackpack())Apply(pair.Key,"backpack geometry");
        }
        internal static bool CanViewHidden(DeskMenu desk)
        {return PlayerDeskPolicy.HiddenVisible(IsOwn(desk),ContainerCapacity.IsPlayerDesk(Information(desk).m_MenuRepresentativeContainer),MultiplayerSession.Settings.SharedDesks);}
        private static Rect Normalized(Rect r,Rect parent)
        {return new Rect((r.xMin-parent.xMin)/parent.width,(r.yMin-parent.yMin)/parent.height,r.width/parent.width,r.height/parent.height);}
        private static Rect Expanded(Rect r,Rect parent)
        {return new Rect(parent.xMin+r.xMin*parent.width,parent.yMin+r.yMin*parent.height,r.width*parent.width,r.height*parent.height);}
        internal static void Capture(DeskMenu desk)
        {
            if(States.ContainsKey(desk)||desk.m_DrawerParent==null||desk.m_HiddenCompartementParent==null)return;
            var root=desk.transform as RectTransform;var grid=desk.m_DrawerParent.GetComponentInChildren<T17GridLayoutGroup>(true);
            if(root.rect.width<=0f||root.rect.height<=0f)return;
            var s=new State{Drawer=desk.m_DrawerParent.GetComponentsInChildren<InventoryItem>(true),Hidden=desk.m_HiddenCompartementParent.GetComponentsInChildren<InventoryItem>(true),Cell=grid.cellSize,Gap=grid.spacing};
            s.Top=desk.m_TopSelectable;s.Left=desk.m_LeftSelectable;s.Right=desk.m_RightSelectable;s.Bottom=desk.m_BottomSelectable;
            foreach(var rect in desk.m_DrawerParent.GetComponentsInChildren<RectTransform>(true))s.Rects.Add(new RectState(rect));
            foreach(var rect in desk.m_HiddenCompartementParent.GetComponentsInChildren<RectTransform>(true))s.Rects.Add(new RectState(rect));
            foreach(var nativeGrid in desk.GetComponentsInChildren<T17GridLayoutGroup>(true))s.Grids.Add(new GridState(nativeGrid));
            foreach(var selectable in desk.GetComponentsInChildren<Selectable>(true))s.Navigation[selectable]=selectable.navigation;
            Rect header=NativeInventoryPanels.BoundsIn(root,desk.m_DrawerParent.transform.Find("Backer") as RectTransform);
            Rect title=NativeInventoryPanels.BoundsIn(root,desk.m_DrawerParent.transform.Find("Title") as RectTransform);
            Rect bottom=NativeInventoryPanels.BoundsIn(root,desk.m_HiddenCompartementParent.transform.Find("ItemList") as RectTransform);
            Rect drawerGrid=NativeInventoryPanels.BoundsIn(root,grid.transform as RectTransform);
            Rect hiddenHeader=NativeInventoryPanels.BoundsIn(root,desk.m_HiddenCompartementParent.transform.Find("Backer") as RectTransform);
            s.Gutters=new Vector2((Mathf.Max(0f,header.yMin-drawerGrid.yMax)+Mathf.Max(0f,hiddenHeader.yMin-bottom.yMax))*.5f,
                Mathf.Max(0f,drawerGrid.yMin-hiddenHeader.yMax))/root.rect.height;
            s.Header=Normalized(header,root.rect);s.Title=Normalized(title,root.rect);
            s.Area=Normalized(Rect.MinMaxRect(header.xMin,bottom.yMin,header.xMax,header.yMin-grid.spacing.y),root.rect);
            var splitter=desk.transform.Find("TabSplitter");if(splitter!=null)s.Splitter=splitter.GetComponent<T17Image>().sprite;
            States[desk]=s;
            DeskTitleText.Capture(desk);
            UpdateMaximum(desk,s);
            Plugin.Log.LogInfo("[desk] native frame="+root.rect+" usable="+Expanded(s.Area,root.rect)+" maximum="+CapacityPolicy.DeskMaximum);
        }
        private static void UpdateMaximum(DeskMenu desk,State s)
        {
            CapacityPolicy.DeskMaximum=24;
        }
        // 从原生快照恢复副本，不继承源页可能已经扩容、重排过的矩形和网格。
        internal static void InitializeClone(DeskMenu source,DeskMenu clone)
        {
            Capture(source);
            var sourceRoot=source.transform as RectTransform;
            var cloneRoot=clone.transform as RectTransform;
            new RectState(sourceRoot).CopyLayoutTo(cloneRoot);
            State native;
            if(!States.TryGetValue(source,out native))throw new InvalidOperationException("Native desk layout is not initialized.");
            foreach(var rect in native.Rects)
            {
                var target=Corresponding(sourceRoot,cloneRoot,rect.Target) as RectTransform;
                rect.CopyLayoutTo(target);
            }
            foreach(var grid in native.Grids)
                grid.CopyTo(Corresponding(sourceRoot,cloneRoot,grid.Target.transform).GetComponent<T17GridLayoutGroup>());
            TrimCloneSlots(clone.m_DrawerParent,native.Drawer.Length);
            TrimCloneSlots(clone.m_HiddenCompartementParent,native.Hidden.Length);
            Plugin.Log.LogInfo("[desk tabs] clone frame="+cloneRoot.rect+" source="+sourceRoot.rect);
        }
        private static Transform Corresponding(Transform sourceRoot,Transform cloneRoot,Transform source)
        {
            var indices=new List<int>();
            for(var node=source;node!=sourceRoot;node=node.parent)
            {
                if(node==null)throw new InvalidOperationException("Desk child is outside the source page.");
                indices.Add(node.GetSiblingIndex());
            }
            var target=cloneRoot;
            for(int i=indices.Count-1;i>=0;i--)target=target.GetChild(indices[i]);
            return target;
        }
        private static void TrimCloneSlots(GameObject section,int nativeCount)
        {
            var slots=section.GetComponentsInChildren<InventoryItem>(true);
            for(int i=slots.Length-1;i>=nativeCount;i--)InventoryUiLifetime.Retire(slots[i].gameObject);
        }
        internal static void PrepareClone(DeskMenu desk)
        {
            State s;if(!States.TryGetValue(desk,out s))return;
            Restore(desk);DeskTitleText.Restore(desk);
            TrimCloneSlots(desk.m_DrawerParent,s.Drawer.Length);
            TrimCloneSlots(desk.m_HiddenCompartementParent,s.Hidden.Length);
        }
        private static InventoryItem[] Resize(GameObject section,int count)
        {
            var all=section.GetComponentsInChildren<InventoryItem>(true);
            if(all.Length==0)return new InventoryItem[0];
            SlotExpander.Expand(section.transform,count,"desk",all[0]);
            all=section.GetComponentsInChildren<InventoryItem>(true);
            for(int i=0;i<all.Length;i++)all[i].gameObject.SetActive(i<count);
            var items=new InventoryItem[Mathf.Min(count,all.Length)];Array.Copy(all,items,items.Length);return items;
        }
        private static void PrepareSlots(DeskMenu desk,State state,int drawer,int hidden)
        {
            if(state.DrawerCount==drawer&&state.HiddenCount==hidden)return;
            if(state.DrawerCount!=drawer)
            {
                state.VisibleDrawer=Resize(desk.m_DrawerParent,drawer);
                Traverse.Create(desk).Field("m_DrawerItems").SetValue(state.VisibleDrawer);
                state.DrawerCount=drawer;
                state.LaidOutDrawer=-1;
            }
            if(state.HiddenCount!=hidden)
            {
                state.VisibleHidden=Resize(desk.m_HiddenCompartementParent,hidden);
                Traverse.Create(desk).Field("m_HiddenItems").SetValue(state.VisibleHidden);
                Traverse.Create(desk).Field("m_HiddenPassThroughNavigations").SetValue(desk.m_HiddenCompartementParent.GetComponentsInChildren<T17_PassThroughNavigation>(true));
                state.HiddenCount=hidden;
                state.LaidOutHidden=-1;
            }
            StorageNavigation.Mark(desk);
        }
        internal static void Prepare(DeskMenu desk)
        {
            Capture(desk);State state;if(!States.TryGetValue(desk,out state))return;
            if(!CanViewHidden(desk))
            {
                var old=Traverse.Create(desk).Field("m_HiddenCompContainer").GetValue<ItemContainer>();
                if(old!=null)
                {
                    desk.ClearHidden();Traverse.Create(desk).Field("m_HiddenCompContainer").SetValue(null);
                    desk.m_HiddenCompartementParent.SetActive(false);
                    ItemContainer none=null;var inventory=Information(desk).m_PlayerInventoryMenu;
                    if(inventory!=null)inventory.SetAlternateHiddenContainer(ref none);
                }
            }
            if(!Customized(desk)){Restore(desk);DeskTitleText.Restore(desk);return;}
            PrepareSlots(desk,state,Plugin.DrawerCapacity(),CanViewHidden(desk)?Plugin.HiddenCapacity():0);
        }
        internal static void Restore(DeskMenu desk)
        {
            State s;if(!States.TryGetValue(desk,out s))return;
            if(s.Modified)
            {
                foreach(var rect in s.Rects)rect.Restore();
                foreach(var grid in s.Grids)grid.Restore();
                foreach(var item in s.Navigation)if(item.Key!=null)item.Key.navigation=item.Value;
                s.Modified=false;
                s.LaidOutDrawer=s.LaidOutHidden=-1;
                StorageNavigation.Mark(desk);
            }
            PrepareSlots(desk,s,s.Drawer.Length,s.Hidden.Length);
            bool visibilityChanged=SetVisible(desk.m_DrawerParent,true);
            visibilityChanged|=SetVisible(desk.m_HiddenCompartementParent,IsOwn(desk));
            if(visibilityChanged)StorageNavigation.Mark(desk);
            desk.m_TopSelectable=s.Top;desk.m_LeftSelectable=s.Left;desk.m_RightSelectable=s.Right;desk.m_BottomSelectable=s.Bottom;
            var splitter=desk.transform.Find("TabSplitter");if(splitter!=null)splitter.GetComponent<T17Image>().sprite=s.Splitter;
        }
        internal static void Apply(DeskMenu desk,string reason)
        {
            if(desk==null)return;Capture(desk);State s;if(!States.TryGetValue(desk,out s))return;
            UpdateMaximum(desk,s);
            if(!Customized(desk)){Restore(desk);DeskTitleText.Restore(desk);return;}
            Prepare(desk);
            bool splitPages=Split(desk),hidden=splitPages&&DeskTabs.HiddenSelected(desk);s.Modified=true;
            int drawer=Plugin.DrawerCapacity(),concealed=CanViewHidden(desk)?Plugin.HiddenCapacity():0;
            int shownDrawer=hidden?0:drawer,shownHidden=splitPages&&!hidden?0:concealed;
            var root=desk.transform as RectTransform;Rect header=Expanded(s.Header,root.rect),area=Expanded(s.Area,root.rect);
            var gutters=s.Gutters*root.rect.height;
            var layout=DeskPageLayout.Calculate(Rect.MinMaxRect(header.xMin,area.yMin,header.xMax,header.yMax),header.height,s.Cell,s.Gap,shownDrawer,shownHidden,gutters.x,gutters.y);
            Rect last;float bagCell;Vector2 bagGap;
            if(!splitPages&&AlignsBackpack()&&InventoryPaging.TryGrid(Information(desk).m_PlayerInventoryMenu,root,out last,out bagCell,out bagGap))
                layout=DeskPageLayout.AlignCombined(Rect.MinMaxRect(header.xMin,area.yMin,header.xMax,header.yMax),header.height,s.Cell,s.Gap,bagCell,bagGap,shownDrawer,shownHidden,last.yMin,gutters.x,gutters.y);
            if(CapacityPolicy.NativeDesk(drawer,concealed)&&!layout.Aligned)
            {Restore(desk);DeskTitleText.Restore(desk);return;}
            SetVisible(desk.m_DrawerParent,shownDrawer>0);SetVisible(desk.m_HiddenCompartementParent,shownHidden>0);
            if(s.LaidOutDrawer!=shownDrawer||s.LaidOutHidden!=shownHidden||!s.Layout.SameGeometry(layout))
            {
                if(shownDrawer>0)LayoutSection(desk,desk.m_DrawerParent,s,layout.DrawerHeader,layout.DrawerGrid,layout.Cell,layout.Gap);
                if(shownHidden>0)LayoutSection(desk,desk.m_HiddenCompartementParent,s,layout.HiddenHeader,layout.HiddenGrid,layout.Cell,layout.Gap);
                s.Layout=layout;s.LaidOutDrawer=shownDrawer;s.LaidOutHidden=shownHidden;
                StorageNavigation.Mark(desk);
            }
            SetNavigationEdges(desk,s,shownDrawer,shownHidden);
            var split=desk.transform.Find("TabSplitter");
            if(split!=null)
            {
                var image=split.GetComponent<T17Image>();image.sprite=s.Splitter;
                if(hidden)
                {
                    var other=desk.transform.parent.Find("Crafting/TabSplitter");
                    if(other!=null)image.sprite=other.GetComponent<T17Image>().sprite;
                }
            }
            if((hidden||(drawer==0&&concealed>0)) && desk.m_MenuBody!=null && desk.m_MenuBody.m_MenuTitle!=null)
            {
                var info=Information(desk);var player=info.m_MenuRepresentativeContainer.GetCharacterOwner() as Player;
                if(player==null)player=info.m_Player;
                DeskTitleText.Apply(desk,QolText.Owned("Text.Desk.HiddenCompartment",player.m_CharacterCustomisation.m_DisplayName));
            }
            else if(desk.m_MenuBody!=null)DeskTitleText.Apply(desk,desk.MenuName);
        }
        private static bool SetVisible(GameObject section,bool visible)
        {
            if(section.activeSelf==visible)return false;
            section.SetActive(visible);return true;
        }
        private static void SetNavigationEdges(DeskMenu desk,State state,int drawer,int hidden)
        {
            var first=drawer>0?state.VisibleDrawer:state.VisibleHidden;
            var last=hidden>0?state.VisibleHidden:state.VisibleDrawer;
            desk.m_TopSelectable=desk.m_LeftSelectable=first.Length>0&&(drawer>0||hidden>0)?first[0].InteractableElement:null;
            desk.m_RightSelectable=desk.m_TopSelectable!=null?first[Mathf.Min(CapacityPolicy.Columns,first.Length)-1].InteractableElement:null;
            desk.m_BottomSelectable=desk.m_TopSelectable!=null&&last.Length>0?last[Mathf.Max(0,last.Length-CapacityPolicy.Columns)].InteractableElement:null;
            if(drawer>0&&hidden>0)ConnectSections(state.VisibleDrawer,state.VisibleHidden);
        }
        private static void ConnectSections(InventoryItem[] drawer,InventoryItem[] hidden)
        {
            int bottom=Mathf.Max(0,drawer.Length-CapacityPolicy.Columns);
            for(int i=0;i<CapacityPolicy.Columns&&i<hidden.Length&&bottom+i<drawer.Length;i++)
            {
                var above=drawer[bottom+i].InteractableElement;var below=hidden[i].InteractableElement;
                if(above==null||below==null)continue;
                var nav=above.navigation;if(nav.selectOnDown!=below){nav.selectOnDown=below;above.navigation=nav;}
                nav=below.navigation;if(nav.selectOnUp!=above){nav.selectOnUp=above;below.navigation=nav;}
            }
        }
        private static void LayoutSection(DeskMenu desk,GameObject section,State s,Rect header,Rect gridArea,float cell,Vector2 gap)
        {
            var root=desk.transform as RectTransform;Rect originalHeader=Expanded(s.Header,root.rect),title=Expanded(s.Title,root.rect);
            title.y+=header.yMax-originalHeader.yMax;
            NativeInventoryPanels.Place(section.transform.Find("Backer") as RectTransform,root,header);
            NativeInventoryPanels.Place(section.transform.Find("Title") as RectTransform,root,title);
            var grid=section.GetComponentInChildren<T17GridLayoutGroup>(true);
            var items=section==desk.m_DrawerParent?Traverse.Create(desk).Field("m_DrawerItems").GetValue<InventoryItem[]>():Traverse.Create(desk).Field("m_HiddenItems").GetValue<InventoryItem[]>();
            NativeInventoryPanels.Place(grid.transform as RectTransform,root,gridArea);
            grid.constraint=T17GridLayoutGroup.Constraint.FixedColumnCount;grid.constraintCount=CapacityPolicy.Columns;
            grid.cellSize=new Vector2(cell,cell);grid.spacing=gap;grid.scalingFactor=Vector2.one;grid.scaleAspect=true;
            grid.padding=new RectOffset();grid.ourPadding=new RectOffset();grid.childAlignment=TextAnchor.UpperCenter;grid.resizeToFitChildren=false;
            grid.ForceRefresh();LayoutRebuilder.ForceRebuildLayoutImmediate(grid.transform as RectTransform);UiFactory.WireNavigation(items,CapacityPolicy.Columns);
        }
    }
    internal static class DeskTabs
    {
        private static bool Rebinding;
        private static readonly DeskTabMemory Memory=new DeskTabMemory();
        internal static void ResetRemembered(){Memory.Reset();}
        internal static void RememberSelection(DeskMenu desk)
        {
            var info=DeskLayout.Information(desk);var root=FindRoot(desk);
            if(info.m_Player!=null&&root!=null&&root.m_CurrentInGameMenuType==InGameRootMenu.InGameMenuTypeToOpen.Desk)
                Memory.Remember(info.m_Player.GetInstanceID(),DeskLayout.Split(desk),HiddenSelected(desk));
        }
        private static readonly Dictionary<DeskMenu,DeskMenu> HiddenPages=new Dictionary<DeskMenu,DeskMenu>();
        private static readonly HashSet<DeskMenu> Secondary=new HashSet<DeskMenu>();
        internal static void Forget(DeskMenu desk)
        {
            HiddenPages.Remove(desk);
            Secondary.Remove(desk);
        }
        internal static void PrepareClone(GameObject source)
        {
            // The extra desk page is registered per root; copying it would create an
            // unregistered secondary page in the next local player's menu hierarchy.
            foreach(var pair in new List<KeyValuePair<DeskMenu,DeskMenu>>(HiddenPages))
            {
                if(pair.Key==null||!pair.Key.transform.IsChildOf(source.transform))continue;
                var root=FindRoot(pair.Key);
                if(root!=null&&root.m_InGameTabableMenuTypes!=null){
                    var list=root.m_InGameTabableMenuTypes[InGameRootMenu.InGameMenuTypeToOpen.Desk].m_Menus;
                    list.Remove(pair.Value);
                    var bodies=root.m_MainTabPanel!=null?root.m_MainTabPanel.m_MenuBodies:null;
                    if(bodies!=null)for(int i=0;i<bodies.Length;i++)if(bodies[i]==pair.Value)bodies[i]=null;
                }
                Secondary.Remove(pair.Value);HiddenPages.Remove(pair.Key);
                if(pair.Value!=null)InventoryUiLifetime.Retire(pair.Value.gameObject);
            }
        }
        // 注册发生在菜单 Show 之前；GetComponentInParent 会漏掉未激活的父对象。
        private static InGameRootMenu FindRoot(DeskMenu desk)
        {
            for(Transform node=desk.transform;node!=null;node=node.parent)
            {
                var root=node.GetComponent<InGameRootMenu>();
                if(root!=null)return root;
            }
            return null;
        }
        internal static void BeforeRootShow(InGameRootMenu root)
        {
            if(root.m_CurrentInGameMenuType!=InGameRootMenu.InGameMenuTypeToOpen.Desk || root.m_InGameTabableMenuTypes==null)return;
            var menus=root.m_InGameTabableMenuTypes[InGameRootMenu.InGameMenuTypeToOpen.Desk].m_Menus;
            if(menus.Count>0 && menus[0] is DeskMenu)Register((DeskMenu)menus[0]);
        }
        internal static bool HiddenSelected(DeskMenu desk)
        {
            if(Secondary.Contains(desk))return true;
            var root=FindRoot(desk);
            return root!=null && root.m_MainTabPanel!=null && root.m_CurrentInGameMenuType==InGameRootMenu.InGameMenuTypeToOpen.Desk && root.m_MainTabPanel.CurrentTabIndex==1;
        }
        internal static void RefreshGeometry()
        {
            foreach(var pair in HiddenPages)
            {
                if(pair.Key==null||pair.Value==null)continue;
                new RectState(pair.Key.transform as RectTransform).CopyLayoutTo(pair.Value.transform as RectTransform);
            }
        }
        internal static void Register(DeskMenu desk)
        {
            if(Secondary.Contains(desk))return;
            var root=FindRoot(desk);
            if(root==null||root.m_InGameTabableMenuTypes==null)return;
            var list=root.m_InGameTabableMenuTypes[InGameRootMenu.InGameMenuTypeToOpen.Desk].m_Menus;
            bool split=DeskLayout.Split(desk);
            root.m_InGameTabableMenuTypes[InGameRootMenu.InGameMenuTypeToOpen.Desk].m_DefaultTab=
                Memory.Default(DeskLayout.Information(desk).m_Player!=null?DeskLayout.Information(desk).m_Player.GetInstanceID():0,split);
            DeskMenu hidden;
            if(split)
            {
                if(!HiddenPages.TryGetValue(desk,out hidden)||hidden==null)
                {
                    var staging=UiFactory.Node("TE2_DeskStaging",desk.transform.parent);staging.SetActive(false);
                    var stagingRect=staging.transform as RectTransform;
                    stagingRect.anchorMin=Vector2.zero;stagingRect.anchorMax=Vector2.one;
                    stagingRect.offsetMin=Vector2.zero;stagingRect.offsetMax=Vector2.zero;
                    var go=UnityEngine.Object.Instantiate(desk.gameObject,staging.transform);
                    go.SetActive(false);go.name="TE2_HiddenDesk";go.transform.SetParent(desk.transform.parent,false);
                    // 原生页位于公共 PanelTitle / Tooltip 之前；追加到末尾会让 TabSplitter 盖住标题上沿。
                    go.transform.SetSiblingIndex(desk.transform.GetSiblingIndex()+1);
                    UnityEngine.Object.DestroyImmediate(staging);
                    hidden=go.GetComponent<DeskMenu>();Secondary.Add(hidden);HiddenPages[desk]=hidden;
                    DeskLayout.InitializeClone(desk,hidden);
                    hidden.DoSingleTimeInitialize();
                }
                hidden.SetGameMenuInformation(DeskLayout.Information(desk));
                if(list.Count==1 && list[0]==desk)
                {
                    list.Add(hidden);
                    Plugin.Log.LogInfo("[desk tabs] registered drawer + hidden pages, rootActive="+root.gameObject.activeInHierarchy);
                }
            }
            else if(list.Count==2 && list[0]==desk && Secondary.Contains(list[1] as DeskMenu))
            {
                if(root.m_CurrentInGameMenuType==InGameRootMenu.InGameMenuTypeToOpen.Desk && root.m_MainTabPanel.CurrentTabIndex==1)
                {
                    if(root.m_MainTabPanel.CurrentGamer!=null)root.m_MainTabPanel.SetTabIndex(0,null,false);
                    else Traverse.Create(root.m_MainTabPanel).Field("m_CurrentTabIndex").SetValue(0);
                }
                list.RemoveAt(1);
            }
        }
        internal static void Shown(DeskMenu desk)
        {
            if(!DeskLayout.CanViewHidden(desk)){DeskLayout.Apply(desk,"other desk");return;}
            var info=DeskLayout.Information(desk);var container=info.m_MenuRepresentativeContainer;
            container.m_MaxSize=Plugin.DrawerCapacity();
            container.m_MaxHiddenSize=Plugin.HiddenCapacity();
            desk.SetDeskOwner(container.GetCharacterOwner()??info.m_Player);
            desk.PopulateHiddenCompartementWithItemContainer(ref container,true);
            desk.GetHiddenCompInventoryBehaviour().SetItemContainerLinks(container,info.m_PlayerItemContainer,info.m_Player);
            if(info.m_PlayerInventoryMenu!=null)info.m_PlayerInventoryMenu.SetAlternateHiddenContainer(ref container);
            // The populate postfix has already applied the layout for this page.
            // 克隆的 Animator 也可能在激活时进入 Smoke 默认状态，切页时直接展示内容。
            foreach(var slot in desk.GetComponentsInChildren<InventoryItem>(true))slot.StopSmoke();
        }
        internal static void Rebind(DeskMenu desk)
        {
            if(Rebinding||Secondary.Contains(desk))return;Rebinding=true;
            try
            {
                var root=FindRoot(desk);Register(desk);
                // 暂停设置页会暂时隐藏游戏菜单；仍需更新页签，返回游戏后才能立即显示。
                if(root==null||root.m_CurrentInGameMenuType!=InGameRootMenu.InGameMenuTypeToOpen.Desk
                    ||root.m_MainTabPanel==null||root.m_MainTabPanel.CurrentGamer==null)return;
                var list=root.m_InGameTabableMenuTypes[InGameRootMenu.InGameMenuTypeToOpen.Desk].m_Menus;
                // 原生页签控制器已有足够按钮，第二页沿用完整 DeskMenu 交互组件。
                root.m_MainTabPanel.SetMenuBodies(list);
                int selected=root.m_InGameTabableMenuTypes[InGameRootMenu.InGameMenuTypeToOpen.Desk].m_DefaultTab;
                root.m_MainTabPanel.AttemptToSetTabIndex(selected,null);
                foreach(string name in new[]{"TabLeft","TabRight"})
                {var node=root.transform.Find("MainPanel/PanelBacker/MenuBody/"+name);if(node!=null)node.gameObject.SetActive(list.Count>1);}
            }
            finally{Rebinding=false;}
        }
    }
}
