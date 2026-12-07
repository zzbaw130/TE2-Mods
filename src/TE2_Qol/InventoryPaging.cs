using System;
using System.Collections.Generic;
using HarmonyLib;
using TE2_ModMenu;
using UnityEngine;
using UnityEngine.UI;
namespace TE2_Qol
{
    internal static class InventoryPaging
    {
        internal const int SlotsPerPage=CapacityPolicy.Columns;
        private sealed class Panel
        {
            internal PlayerInventoryMenu Menu;
            internal NativeInventoryPanels Shell;
            internal RectTransform Frame,Background,Content,HandHost;
            internal T17Text Title;
            internal T17GridLayoutGroup Grid;
            internal InventoryItem Hand;
            internal InventoryItem[] Items, Representations;
            internal Player Player;
            internal BackpackLayout Layout;
            internal bool LastStacked;
            internal int LastCapacity;
            internal int TitleFont;
            internal string PlayerName,Language;
            internal DeskSlotAppearance DeskAppearance;
            internal readonly Dictionary<InventoryItem,DeskSlotAppearance> OriginalAppearance=new Dictionary<InventoryItem,DeskSlotAppearance>();
        }
        private static readonly Dictionary<PlayerInventoryMenu,Panel> Panels=new Dictionary<PlayerInventoryMenu,Panel>();
        private static readonly Dictionary<PlayerInventoryMenu,float> RetryAfter=new Dictionary<PlayerInventoryMenu,float>();
        private static readonly System.Reflection.FieldInfo SelectedIndex=AccessTools.Field(typeof(PlayerInventoryMenu),"m_CurrentSelectedObjectIndex");
        internal static bool UseNative(PlayerInventoryMenu menu,ItemContainer c)
        {
            return Plugin.BackpackCapacity()==CapacityPolicy.Columns;
        }
        internal static bool Custom(PlayerInventoryMenu menu){return menu!=null&&Panels.ContainsKey(menu);}
        internal static bool HandleHandSubmit(T17Button button)
        {
            var slot=button.GetComponentInParent<InventoryItem>();
            var menu=slot!=null?slot.GetComponentInParent<PlayerInventoryMenu>():null;
            Panel panel;
            if(menu==null||!Panels.TryGetValue(menu,out panel)||panel.Hand!=slot||slot.InteractableElement!=button
                ||!InventorySlotNavigation.CanFocus(slot))return false;

            var gamer=menu.CurrentGamer;
            if(gamer==null||!gamer.IsLocal()||!InputApi.IsController(gamer.m_RewiredPlayer))return false;
            var player=menu.CurrentGamePlayer;
            if(player==panel.Player&&!T17DialogBoxManager.HasDialogsForGamer(gamer))
                HeldItemStow.TryStow(player,slot.GetLinkedItem());
            return true;
        }
        internal static void RestoreNative(PlayerInventoryMenu menu)
        {
            StorageNavigation.Mark(menu);
            ResetAll(menu); NativeInventoryState.Restore(menu,"m_InventoryItems");
        }
        internal static void Apply(PlayerInventoryMenu menu,ItemContainer container,Player player)
        {
            if(menu==null || container==null)return;
            if(!menu.HasPerformedFirstTimeInitialise())menu.DoSingleTimeInitialize();
            ContainerCapacity.SetBackpack(container);
            int count=Mathf.Max(1,container.m_MaxSize);
            player=player!=null?player:menu.CurrentGamePlayer;
            Panel panel;
            if(Panels.TryGetValue(menu,out panel)&&panel.Items!=null&&panel.Items.Length==count&&panel.Hand!=null)
            {
                RefreshContents(panel,container,player,false);
                return;
            }
            var shell=panel!=null?panel.Shell:NativeInventoryPanels.Find(menu.transform);
            if(shell==null)return;
            var oldLayout=menu.GetComponent<LayoutGroup>();if(oldLayout!=null)oldLayout.enabled=false;
            var native=Traverse.Create(menu).Field("m_InventoryItems").GetValue<InventoryItem[]>();
            if(native==null || native.Length<2)return;
            InventoryItem hand=native[0];
            foreach(var item in native)if(item!=null && item.name.IndexOf("equiped",StringComparison.OrdinalIgnoreCase)>=0){hand=item;break;}
            InventoryItem template=null;foreach(var item in native)if(item!=hand){template=item;break;}
            SlotExpander.Expand(menu.transform,count+1,"backpack",template);
            var all=new List<InventoryItem>();
            foreach(var item in menu.GetComponentsInChildren<InventoryItem>(true))if(item!=hand)all.Add(item);
            var representations=new List<InventoryItem>{hand};representations.AddRange(all);
            if(panel==null)
            {
                panel=new Panel {Menu=menu,Shell=shell};
                var deskSlot=shell.DrawerList.GetComponentInChildren<InventoryItem>(true);
                if(deskSlot!=null)panel.DeskAppearance=new DeskSlotAppearance(deskSlot);
                var root=UiFactory.Node("QoL_BackpackPanel",menu.transform);root.AddComponent<LayoutElement>().ignoreLayout=true;
                panel.Frame=root.transform as RectTransform;
                panel.Background=shell.CloneBackground(root.transform).transform as RectTransform;
                panel.Title=shell.CloneCaption(root.transform);
                panel.TitleFont=panel.Title.fontSize;
                panel.Content=UiFactory.Node("QoL_Content",root.transform).transform as RectTransform;
                panel.Grid=panel.Content.gameObject.AddComponent<T17GridLayoutGroup>();
                panel.Grid.constraint=T17GridLayoutGroup.Constraint.FixedColumnCount;panel.Grid.constraintCount=SlotsPerPage;
                panel.Grid.startAxis=T17GridLayoutGroup.Axis.Horizontal;panel.Grid.startCorner=T17GridLayoutGroup.Corner.UpperLeft;
                panel.Grid.childAlignment=TextAnchor.UpperCenter;panel.Grid.scalingFactor=Vector2.one;panel.Grid.scaleAspect=true;
                panel.Grid.ourPadding=new RectOffset();panel.Grid.padding=new RectOffset();panel.Grid.resizeToFitChildren=false;
                panel.HandHost=UiFactory.Node("QoL_HandSlot",menu.transform).transform as RectTransform;
                panel.HandHost.gameObject.AddComponent<LayoutElement>().ignoreLayout=true;
                Panels[menu]=panel;
            }
            RetryAfter.Remove(menu);
            panel.Hand=hand;panel.Items=all.GetRange(0,Mathf.Min(count,all.Count)).ToArray();
            panel.Representations=representations.ToArray();
            Traverse.Create(menu).Field("m_InventoryItems").SetValue(panel.Representations);
            for(int i=0;i<all.Count;i++)
            {
                var item=all[i];if(item.transform.parent!=panel.Content)item.transform.SetParent(panel.Content,false);item.gameObject.SetActive(i<count);
                if(i>=count)continue;
                StyleSlot(panel,item);
                var canvas=item.GetComponent<CanvasGroup>();if(canvas!=null){canvas.alpha=1f;canvas.blocksRaycasts=true;}
                Bind(panel,item,i+1,i);
            }
            if(hand.transform.parent!=panel.HandHost)hand.transform.SetParent(panel.HandHost,false);hand.gameObject.SetActive(true);
            StyleSlot(panel,hand);
            Bind(panel,hand,0,-1);
            RefreshContents(panel,container,player,true);
        }
        private static void RefreshContents(Panel panel,ItemContainer container,Player player,bool rebuildNavigation)
        {
            if(panel.Player!=player)
            {
                UnbindPlayer(panel);
                panel.Player=player;
                if(player!=null)player.OnEquipedItemChanged+=panel.Menu.RefreshAllSlotsWithCurrentContainer;
            }
            panel.Shell.BindHud(player);
            for(int i=0;i<panel.Items.Length;i++)Fill(panel.Items[i],container.GetItem(i));
            Fill(panel.Hand,player!=null?player.GetEquippedItem():null);
            // LayoutBackpack also restores the adaptive placement after the native menu was hidden.
            if(!Reflow(panel)&&rebuildNavigation)
            {
                WireNavigation(panel);
                StorageNavigation.Mark(panel.Menu);
            }
        }
        private static void UnbindPlayer(Panel panel)
        {
            if(panel.Player!=null&&panel.Menu!=null)panel.Player.OnEquipedItemChanged-=panel.Menu.RefreshAllSlotsWithCurrentContainer;
            panel.Player=null;
        }
        internal static bool ClearExpandedContents(PlayerInventoryMenu menu)
        {
            Panel panel;
            if(!Panels.TryGetValue(menu,out panel)||panel.Items==null||panel.Hand==null)return false;
            // Keep the native content and focus cleanup; the slot callbacks already
            // resolve the current inventory behaviour when the panel is opened again.
            SelectedIndex.SetValue(menu,-1);
            foreach(var slot in panel.Representations)slot.SetItemContentImage(null,true,false,false,false,true);
            return true;
        }
        private static void WireNavigation(Panel panel)
        {
            UiFactory.WireNavigation(panel.Items,SlotsPerPage);
            var hand=panel.Hand;
            if(hand.InteractableElement!=null)
            {
                var nav=new Navigation();nav.mode=Navigation.Mode.Explicit;
                if(panel.Shell.Stacked){
                    var points=new Vector2[panel.Items.Length];var buttons=new List<int>();
                    for(int i=0;i<points.Length;i++){
                        points[i]=NativeInventoryPanels.BoundsIn(panel.Menu.transform as RectTransform,panel.Items[i].transform as RectTransform).center;
                        if(panel.Items[i].InteractableElement!=null)buttons.Add(i);
                    }
                    var edge=PanelNavigationMath.Edge(points,true,true);
                    foreach(int i in edge){var button=panel.Items[i].InteractableElement;if(button==null)continue;var side=button.navigation;side.selectOnRight=hand.InteractableElement;button.navigation=side;}
                    int next=PanelNavigationMath.Closest(points,buttons,NativeInventoryPanels.BoundsIn(panel.Menu.transform as RectTransform,hand.transform as RectTransform).center);
                    nav.selectOnLeft=next>=0?panel.Items[next].InteractableElement:null;hand.InteractableElement.navigation=nav;return;
                }
                nav.selectOnDown=panel.Items.Length>0?panel.Items[0].InteractableElement:null;hand.InteractableElement.navigation=nav;
                for(int i=0;i<Mathf.Min(SlotsPerPage,panel.Items.Length);i++){
                    var button=panel.Items[i].InteractableElement;if(button==null)continue;
                    var upper=button.navigation;upper.selectOnUp=hand.InteractableElement;button.navigation=upper;
                }
            }
        }
        private static void StyleSlot(Panel panel,InventoryItem slot)
        {
            if(panel.DeskAppearance==null||panel.OriginalAppearance.ContainsKey(slot))return;
            panel.OriginalAppearance[slot]=new DeskSlotAppearance(slot);
            panel.DeskAppearance.ApplyTo(slot);
        }
        private static void Fill(InventoryItem slot,Item item)
        {
            if(item!=null && item.m_ItemData!=null){slot.SetItemContentImage(item.m_ItemData.m_ItemUIImage,true,true,false,false,true);slot.SetItem(item);}
            else{slot.SetItemContentImage(null,true,true,false,false,true);slot.StopSmoke();}
        }
        private static void Bind(Panel p,InventoryItem slot,int representation,int index)
        {
            slot.SetIndexOfRepresentation(representation);
            slot.OnItemSelected=delegate(int i){Traverse.Create(p.Menu).Method("InventoryItemWasSelected",i).GetValue();};
            slot.OnItemDeselected=delegate(int i){Traverse.Create(p.Menu).Method("InventoryItemWasDeselected",i).GetValue();};
            if(slot.InteractableElement==null)return;
            slot.InteractableElement.onClick=new Button.ButtonClickedEvent();
            slot.InteractableElement.onClick.AddListener(delegate{
                if(slot.GetLinkedItem()==null)return;var behaviour=p.Menu.GetInventoryBehaviour();if(behaviour==null)return;
                if(index<0)behaviour.OnEquipedItemClicked();else if(!behaviour.OnItemClicked(index))Traverse.Create(p.Menu).Method("InventoryItemClicked",index).GetValue();
            });
        }
        private static bool Reflow(Panel p)
        {
            var root=p.Menu.transform as RectTransform;var l=p.Shell.LayoutBackpack(root,p.Items.Length);Rect area=l.Frame;
            if(l.Cell<=0f)return false;
            string name=p.Player!=null && p.Player.m_CharacterCustomisation!=null?p.Player.m_CharacterCustomisation.m_DisplayName:QolText.N("Text.Map.Key.Players");
            if(p.LastCapacity==p.Items.Length&&p.LastStacked==p.Shell.Stacked&&p.PlayerName==name&&p.Language==QolText.Language
                &&NativeInventoryPanels.Same(area,p.Layout.Frame)&&NativeInventoryPanels.Same(l.Hand,p.Layout.Hand)
                &&NativeInventoryPanels.Same(l.Title,p.Layout.Title)&&NativeInventoryPanels.Same(l.Viewport,p.Layout.Viewport)
                &&Mathf.Abs(l.Cell-p.Layout.Cell)<.01f&&Mathf.Abs(l.Gap-p.Layout.Gap)<.01f)return false;
            NativeInventoryPanels.Place(p.Frame,root,l.Frame);NativeInventoryPanels.Place(p.Background,root,l.Frame);
            NativeInventoryPanels.Place(p.Title.transform as RectTransform,root,l.Title);NativeInventoryPanels.Place(p.Content,root,l.Viewport);
            NativeInventoryPanels.Place(p.HandHost,root,l.Hand);
            var hand=p.Hand.transform as RectTransform;hand.anchorMin=Vector2.zero;hand.anchorMax=Vector2.one;
            hand.offsetMin=Vector2.zero;hand.offsetMax=Vector2.zero;
            p.Title.SetNonLocalizedText(QolText.Owned("HUD.Tutorial.UseInventoryHeader",name));
            NativeTypography.Fit(p.Title,p.TitleFont,false);
            p.Grid.cellSize=new Vector2(l.Cell,l.Cell);p.Grid.spacing=new Vector2(l.Gap,l.Gap);
            p.Grid.ForceRefresh();LayoutRebuilder.ForceRebuildLayoutImmediate(p.Content);
            p.Layout=l;p.LastStacked=p.Shell.Stacked;p.LastCapacity=p.Items.Length;p.PlayerName=name;p.Language=QolText.Language;
            WireNavigation(p);StorageNavigation.Mark(p.Menu);
            DeskLayout.BackpackChanged(p.Menu);
            Plugin.Log.LogInfo("[inventory] fixed grid rows="+l.Rows+" capacity="+p.Items.Length+" cell="+l.Cell+" frame="+area);
            Plugin.Log.LogInfo("[inventory layout] "+p.Shell.ScreenDiagnostic());
            return true;
        }
        internal static bool TryGrid(PlayerInventoryMenu menu,RectTransform space,out Rect last,out float cell,out Vector2 gap)
        {
            last=new Rect();cell=0;gap=Vector2.zero;Panel p;
            if(menu==null||!Panels.TryGetValue(menu,out p)||p.Shell.Stacked||p.Items==null||p.Items.Length<SlotsPerPage*2||p.Content==null)return false;
            var first=NativeInventoryPanels.BoundsIn(space,p.Items[0].transform as RectTransform);
            var second=NativeInventoryPanels.BoundsIn(space,p.Items[SlotsPerPage].transform as RectTransform);
            // The left panel aligns to the first two rows even with a third row.
            last=second;
            var next=NativeInventoryPanels.BoundsIn(space,p.Items[1].transform as RectTransform);
            cell=first.height;gap=new Vector2(Mathf.Max(0f,next.xMin-first.xMax),Mathf.Max(0f,first.yMin-second.yMax));
            return cell>0f;
        }
        internal static void Tick(PlayerInventoryMenu menu)
        {
            if(!menu.gameObject.activeInHierarchy)return;
            Panel p;if(Panels.TryGetValue(menu,out p))Reflow(p);
            else if(Plugin.BackpackCapacity()>CapacityPolicy.Columns)
            {
                float next;RetryAfter.TryGetValue(menu,out next);
                if(Time.unscaledTime>=next){RetryAfter[menu]=Time.unscaledTime+1f;menu.RefreshAllSlotsWithCurrentContainer();}
            }
        }
        internal static void RefreshGeometry(PlayerInventoryMenu menu)
        {Panel panel;if(Panels.TryGetValue(menu,out panel))Reflow(panel);StorageNavigation.Mark(menu);}
        internal static bool SideHand(PlayerInventoryMenu menu)
        {Panel panel;return menu!=null&&Panels.TryGetValue(menu,out panel)&&panel.Shell.Stacked;}
        internal static bool Horizontal(PlayerInventoryMenu menu)
        {return Custom(menu)&&!SideHand(menu);}
        internal static int SideHandReturn(PlayerInventoryMenu menu,Func<int,bool> valid)
        {
            Panel p;if(menu==null||!Panels.TryGetValue(menu,out p)||p.Hand==null)return -1;
            var points=new Vector2[p.Items.Length];var candidates=new List<int>();var space=menu.transform as RectTransform;
            for(int i=0;i<points.Length;i++){
                points[i]=NativeInventoryPanels.BoundsIn(space,p.Items[i].transform as RectTransform).center;
                if(valid(i))candidates.Add(i);
            }
            return PanelNavigationMath.Closest(points,candidates,NativeInventoryPanels.BoundsIn(space,p.Hand.transform as RectTransform).center);
        }
        internal static void Hidden(PlayerInventoryMenu menu)
        {Panel panel;if(Panels.TryGetValue(menu,out panel))panel.Shell.RestorePosition();}
        internal static void ResetAll(PlayerInventoryMenu menu)
        {
            RetryAfter.Remove(menu);
            Panel p;if(!Panels.TryGetValue(menu,out p))return;
            UnbindPlayer(p);
            p.Shell.RestorePosition();
            foreach(var skin in p.OriginalAppearance.Values)skin.Restore();
            foreach(var slot in menu.GetComponentsInChildren<InventoryItem>(true))slot.transform.SetParent(menu.transform,false);
            if(p.Frame!=null)InventoryUiLifetime.Retire(p.Frame.gameObject);
            if(p.HandHost!=null)InventoryUiLifetime.Retire(p.HandHost.gameObject);
            Panels.Remove(menu);
        }
        internal static void Forget(PlayerInventoryMenu menu)
        {
            Panel panel;if(Panels.TryGetValue(menu,out panel))UnbindPlayer(panel);
            Panels.Remove(menu);
            RetryAfter.Remove(menu);
        }
    }
}
