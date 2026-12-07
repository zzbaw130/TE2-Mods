using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using UnityEngine;
using UnityEngine.UI;
namespace TE2_Qol
{
    // Clone the native looting page, retaining its artwork, tooltip slots and menu lifecycle.
    // Inspection is read-only: native looting/crafting input is disabled for this clone only.
    public sealed class NativePocketPreview:MonoBehaviour
    {
        private static readonly FieldInfo Information=AccessTools.Field(typeof(GameMenuBehaviour),"m_GameMenuInformation");
        private static readonly FieldInfo PocketItems=AccessTools.Field(typeof(LootingMenu),"m_PocketItems");
        private static readonly FieldInfo ItemContainerField=AccessTools.Field(typeof(LootingMenu),"m_ItemContainer");
        private static readonly FieldInfo CraftingSources=AccessTools.Field(typeof(LootingMenu),"m_CraftingContainerSources");
        private static readonly FieldInfo[] PackFields={AccessTools.Field(typeof(BaseInventoryBehaviour),"m_CurrentItemClickAction"),
            AccessTools.Field(typeof(BaseInventoryBehaviour),"m_ItemContainer"),AccessTools.Field(typeof(BaseInventoryBehaviour),"m_OtherItemContainer"),
            AccessTools.Field(typeof(BaseInventoryBehaviour),"m_InteractingPlayer")};
        private static readonly Dictionary<Player,NativePocketPreview> Open=new Dictionary<Player,NativePocketPreview>();
        private readonly List<Item> _items=new List<Item>();
        private LootingMenu _menu;
        private Player _player;
        private ItemContainer _container;
        private BaseInventoryBehaviour _pack;
        private readonly object[] _previousPackState=new object[PackFields.Length];
        private InventoryItem[] _slots,_visible;
        private T17GridLayoutGroup _grid;
        internal void RefreshGeometry()
        {
            if(_grid!=null)_grid.resizeToFitChildren=true;
            if(_menu==null||!gameObject.activeInHierarchy)return;
            NpcTalkPages.MatchTabFrame(_menu);
            foreach(var grid in _menu.GetComponentsInChildren<T17GridLayoutGroup>(true))grid.ForceRefresh();
            LayoutRebuilder.ForceRebuildLayoutImmediate(_menu.transform as RectTransform);
        }
        internal void BeforeShow(LootingMenu menu)
        {
            _menu=menu;var info=(GameMenuBehaviour.GameMenuInformation)Information.GetValue(menu);
            _pack=info.m_PlayerInventoryBehaviour;
            if(_pack!=null)for(int i=0;i<PackFields.Length;i++)_previousPackState[i]=PackFields[i].GetValue(_pack);
        }
        internal void Shown(LootingMenu menu)
        {
            _menu=menu;var info=(GameMenuBehaviour.GameMenuInformation)Information.GetValue(menu);
            NpcTalkPages.MatchTabFrame(menu);
            _player=info.m_Player;_container=info.m_MenuRepresentativeContainer;
            if(_pack!=null)for(int i=0;i<PackFields.Length;i++)PackFields[i].SetValue(_pack,_previousPackState[i]);
            if(_player!=null)Open[_player]=this;
            var inventory=menu.GetPocketInventoryBehaviour();
            if(inventory!=null){inventory.SetItemClickToNothing();inventory.SetItemContainerLinks(_container,null,_player);}
            var owner=_container!=null?_container.GetCharacterOwner():null;
            menu.SetMenuName(QolText.Owned("Text.Looting.Pockets",owner!=null&&owner.m_CharacterCustomisation!=null?owner.m_CharacterCustomisation.m_DisplayName:"NPC"),false);
            if(_player!=null&&owner!=null)NpcPocketKnowledge.Reveal(_player,owner);
        }
        internal void Paint(LootingMenu menu,ItemContainer container)
        {
            _menu=menu;
            ItemContainerField.SetValue(menu,container);
            var sources=(List<ItemContainer>)CraftingSources.GetValue(menu);
            sources.Clear();
            if(menu.CurrentGamePlayer!=null)sources.Add(menu.CurrentGamePlayer.m_ItemContainer);
            if(menu.m_PocketsParent==null)return;
            NpcPocketContents.Read(container,_items);
            int count=Math.Max(CapacityPolicy.Columns,_items.Count);
            bool changed=PrepareSlots(menu.m_PocketsParent.transform,count);
            for(int i=0;i<_visible.Length;i++)
            {
                var slot=_visible[i];var button=slot.InteractableElement;
                bool selectable=button!=null&&button.IsInteractable();
                var item=i<_items.Count?_items[i]:null;
                slot.SetItemContentImage(item!=null&&item.m_ItemData!=null?item.m_ItemData.m_ItemUIImage:null,true,true,false,false,true);
                if(item!=null)slot.SetItem(item);
                slot.SetIndexOfRepresentation(i);slot.StopSmoke();
                changed|=button!=null&&selectable!=button.IsInteractable();
            }
            if(changed)StorageNavigation.Mark(menu);
        }
        private bool PrepareSlots(Transform root,int count)
        {
            if(_slots==null)_slots=root.GetComponentsInChildren<InventoryItem>(true);
            int initialized=_visible!=null?_slots.Length:0;
            if(_slots.Length<count&&_slots.Length>0)
            {
                SlotExpander.Expand(root,count,"npc pocket preview",_slots[_slots.Length-1]);
                _slots=root.GetComponentsInChildren<InventoryItem>(true);
            }
            int visible=Math.Min(count,_slots.Length);
            if(_visible!=null&&_visible.Length==visible)return false;
            var setup=new InventoryItem.ContainerSetup{m_DefaultContainerSetup=T17ItemTooltip.DisplaySetups.NoButtons,
                m_PrimaryInputText=string.Empty,m_SecondaryInputText=string.Empty,m_CancelInputText=string.Empty};
            for(int i=0;i<_slots.Length;i++)
            {
                var slot=_slots[i];bool shown=i<visible;
                if(i>=initialized)
                {
                    slot.ChangeDisplaySetup(setup);
                    if(slot.InteractableElement!=null)slot.InteractableElement.onClick.RemoveAllListeners();
                }
                if(slot.gameObject.activeSelf!=shown)slot.gameObject.SetActive(shown);
                if(!shown)slot.SetItemContentImage(null,true,true,false,false,true);
            }
            _visible=new InventoryItem[visible];Array.Copy(_slots,_visible,visible);
            PocketItems.SetValue(_menu,_visible);UiFactory.WireNavigation(_visible,CapacityPolicy.Columns);
            if(_grid==null)_grid=root.GetComponentInChildren<T17GridLayoutGroup>(true);
            if(_grid!=null)
            {
                _grid.constraint=T17GridLayoutGroup.Constraint.FixedColumnCount;_grid.constraintCount=CapacityPolicy.Columns;
                _grid.resizeToFitChildren=true;_grid.ForceRefresh();
            }
            return true;
        }
        internal static bool IsOpen(Player player)
        {NativePocketPreview view;return player!=null&&Open.TryGetValue(player,out view)&&view!=null&&view.gameObject.activeInHierarchy;}
        internal static bool Blocks(BaseInventoryBehaviour inventory)
        {
            if(inventory.GetComponentInParent<NativePocketPreview>()!=null)return true;
            foreach(var view in Open.Values)
                if(view!=null&&view.gameObject.activeInHierarchy&&view._pack==inventory)return true;
            return false;
        }
        private void OnDisable()
        {NativePocketPreview view;if(!object.ReferenceEquals(_player,null)&&Open.TryGetValue(_player,out view)&&view==this)Open.Remove(_player);}
        private void OnDestroy(){OnDisable();NpcTalkPages.Forget(this);}
    }

    internal static class NpcTalkPages
    {
        private sealed class State
        {
            internal LootingMenu Preview;
            internal LootingMenu Template;
            internal int NativeTabCount;
            internal NativePocketPreview Marker;
            internal readonly Dictionary<int,Sprite> Splitters=new Dictionary<int,Sprite>();
            internal readonly Dictionary<InGameRootMenu.InGameMenuTypeToOpen,List<BaseMenuBehaviour>> Original=new Dictionary<InGameRootMenu.InGameMenuTypeToOpen,List<BaseMenuBehaviour>>();
            internal readonly Dictionary<InGameRootMenu.InGameMenuTypeToOpen,int> Defaults=new Dictionary<InGameRootMenu.InGameMenuTypeToOpen,int>();
        }
        private static readonly Dictionary<InGameRootMenu,State> States=new Dictionary<InGameRootMenu,State>();
        internal static bool Human(Character npc)
        {return NpcInspectionPolicy.Human(npc);}
        internal static bool Prepare(Player player,Character npc)
        {
            try{return Build(player,npc);}
            catch(Exception e)
            {
                if(player!=null&&InGameMenuFlow.Instance!=null)
                {
                    InGameMenuFlow.PlayerIGMData data;InGameMenuFlow.Instance.GetCorrectIGMData(player.m_PlayerCameraManagerBindingID,out data);
                    var root=data!=null?data.m_PlayerRootMenu:null;State state;
                    if(root!=null&&States.TryGetValue(root,out state))foreach(var pair in state.Original)
                    {var group=root.m_InGameTabableMenuTypes[pair.Key];group.m_Menus=new List<BaseMenuBehaviour>(pair.Value);group.m_DefaultTab=state.Defaults[pair.Key];}
                }
                Plugin.Log.LogError("[npc pockets] native conversation retained after preview setup failed: "+e);return false;
            }
        }
        private static bool Build(Player player,Character npc)
        {
            if(player==null||player.m_Gamer==null||!player.m_Gamer.IsLocal()||!Human(npc)||InGameMenuFlow.Instance==null)return false;
            InGameMenuFlow.PlayerIGMData data;InGameMenuFlow.Instance.GetCorrectIGMData(player.m_PlayerCameraManagerBindingID,out data);
            var root=data!=null?data.m_PlayerRootMenu:null;if(root==null||root.m_InGameTabableMenuTypes==null)return false;
            State state;if(!States.TryGetValue(root,out state))
            {
                LootingMenu template=null;
                foreach(var kind in new[]{InGameRootMenu.InGameMenuTypeToOpen.DownedInmate,InGameRootMenu.InGameMenuTypeToOpen.DownedGuard})
                {
                    RootMenu.MenuList_Container group;if(!root.m_InGameTabableMenuTypes.TryGetValue(kind,out group))continue;
                    foreach(var page in group.m_Menus)if(page is LootingMenu){template=(LootingMenu)page;break;}
                    if(template!=null)break;
                }
                if(template==null)foreach(var group in root.m_InGameTabableMenuTypes.Values)
                {foreach(var page in group.m_Menus)if(page is LootingMenu){template=(LootingMenu)page;break;}if(template!=null)break;}
                if(template==null)return false;
                var staging=UiFactory.Node("TE2_PocketStaging",template.transform.parent);staging.SetActive(false);
                var stagingRect=(RectTransform)staging.transform;
                stagingRect.anchorMin=Vector2.zero;stagingRect.anchorMax=Vector2.one;
                stagingRect.offsetMin=Vector2.zero;stagingRect.offsetMax=Vector2.zero;
                var go=UnityEngine.Object.Instantiate(template.gameObject,staging.transform);go.SetActive(false);
                go.name="TE2_NpcPocketPreview";go.transform.SetParent(template.transform.parent,false);go.transform.SetSiblingIndex(template.transform.GetSiblingIndex()+1);
                CopyNativeLayout(template.transform,go.transform);
                UnityEngine.Object.DestroyImmediate(staging);var marker=go.AddComponent<NativePocketPreview>();
                state=new State{Preview=go.GetComponent<LootingMenu>(),Template=template,Marker=marker,NativeTabCount=root.m_MainTabPanel.m_Buttons.Length};
                foreach(var group in root.m_InGameTabableMenuTypes.Values)RememberSplitters(state,group.m_Menus);
                RootMenu.MenuList_Container self;
                if(root.m_InGameTabableMenuTypes.TryGetValue(InGameRootMenu.InGameMenuTypeToOpen.MainSelf,out self))RememberSplitters(state,self.m_Menus);
                States[root]=state;
                Plugin.Log.LogInfo("[npc pockets] native read-only pocket page created");
            }
            var kinds=new[]{InGameRootMenu.InGameMenuTypeToOpen.Inmate,InGameRootMenu.InGameMenuTypeToOpen.Guard,InGameRootMenu.InGameMenuTypeToOpen.ShopInmate,
                InGameRootMenu.InGameMenuTypeToOpen.FavourInmate,InGameRootMenu.InGameMenuTypeToOpen.RobinsonFavour,
                InGameRootMenu.InGameMenuTypeToOpen.RobinsonContinueFavour};
            foreach(var kind in kinds)
            {
                RootMenu.MenuList_Container group;if(!root.m_InGameTabableMenuTypes.TryGetValue(kind,out group))continue;
                if(!state.Original.ContainsKey(kind))
                {state.Original[kind]=new List<BaseMenuBehaviour>(group.m_Menus);state.Defaults[kind]=group.m_DefaultTab;}
            }
            int capacity=1;
            var profileKind=npc.m_CharacterRole==CharacterRole.Guard?InGameRootMenu.InGameMenuTypeToOpen.Guard:InGameRootMenu.InGameMenuTypeToOpen.Inmate;
            List<BaseMenuBehaviour> profile;state.Original.TryGetValue(profileKind,out profile);
            List<BaseMenuBehaviour> shop;state.Original.TryGetValue(InGameRootMenu.InGameMenuTypeToOpen.ShopInmate,out shop);
            bool vendor=VendorManager.GetInstance()!=null&&VendorManager.GetInstance().IsVendor(npc);
            profile=NpcPagePolicy.Related(profile,shop,vendor);
            foreach(var kind in kinds)
            {
                RootMenu.MenuList_Container group;if(!root.m_InGameTabableMenuTypes.TryGetValue(kind,out group))continue;
                bool favour=kind==InGameRootMenu.InGameMenuTypeToOpen.FavourInmate||kind==InGameRootMenu.InGameMenuTypeToOpen.RobinsonFavour
                    ||kind==InGameRootMenu.InGameMenuTypeToOpen.RobinsonContinueFavour;
                group.m_Menus=NpcPagePolicy.Compose(state.Original[kind],favour?profile:null,(BaseMenuBehaviour)state.Preview);
                bool ordinary=kind==InGameRootMenu.InGameMenuTypeToOpen.Inmate||kind==InGameRootMenu.InGameMenuTypeToOpen.Guard;
                group.m_DefaultTab=NpcPagePolicy.DefaultIndex(ordinary,state.Defaults[kind],group.m_Menus.IndexOf(state.Preview));capacity=Math.Max(capacity,group.m_Menus.Count);
            }
            EnsureTabCapacity(root.m_MainTabPanel,capacity);
            NpcPocketKnowledge.Reveal(player,npc);return true;
        }
        // Match the actual native hierarchy before activating the cloned page.
        // Bounds and padding come from the source controls, not screen offsets.
        private static void CopyNativeLayout(Transform source,Transform target)
        {
            var rect=source as RectTransform;var targetRect=target as RectTransform;
            if(rect!=null&&targetRect!=null)new RectState(rect).CopyLayoutTo(targetRect);
            var grid=source.GetComponent<T17GridLayoutGroup>();
            if(grid!=null)new GridState(grid).CopyTo(target.GetComponent<T17GridLayoutGroup>());
            for(int i=0;i<source.childCount;i++)
            {var child=source.GetChild(i);var match=target.Find(child.name);if(match!=null)CopyNativeLayout(child,match);}
        }
        internal static void RefreshGeometry(InGameRootMenu root)
        {
            State state;if(!States.TryGetValue(root,out state)||state.Preview==null||state.Template==null)return;
            CopyNativeLayout(state.Template.transform,state.Preview.transform);
            var panel=root.m_MainTabPanel;
            for(int i=state.NativeTabCount;i<panel.m_Buttons.Length;i++)ModTab.RepositionTab(panel,i);
            state.Marker.RefreshGeometry();
        }
        private static void RememberSplitters(State state,List<BaseMenuBehaviour> pages)
        {
            for(int i=0;i<pages.Count;i++)
            {
                if(pages[i]==null||pages[i]==state.Preview)continue;
                var split=pages[i].transform.Find("TabSplitter");var image=split!=null?split.GetComponent<T17Image>():null;
                if(image!=null&&image.sprite!=null)state.Splitters[i]=image.sprite;
            }
        }
        internal static void MatchTabFrame(LootingMenu menu)
        {
            foreach(var pair in States)
            {
                if(pair.Value.Preview!=menu)continue;
                var panel=pair.Key.m_MainTabPanel;if(panel==null)return;
                Sprite sprite;if(!pair.Value.Splitters.TryGetValue(panel.CurrentTabIndex,out sprite))return;
                var split=menu.transform.Find("TabSplitter");var image=split!=null?split.GetComponent<T17Image>():null;
                if(image!=null)image.sprite=sprite;
                return;
            }
        }
        private static void EnsureTabCapacity(T17TabPanel panel,int capacity)
        {
            if(panel==null||panel.m_Buttons==null||panel.m_Buttons.Length==0)return;
            while(panel.m_Buttons.Length<capacity)
            {
                int index=panel.m_Buttons.Length,last=index-1;
                var button=ModTab.CloneTab(panel,panel.m_Buttons[last],last);button.name="TE2_PocketTab";
                Array.Resize(ref panel.m_Buttons,index+1);panel.m_Buttons[index]=button;
                Array.Resize(ref panel.m_MenuBodies,index+1);
                if(panel.m_MenuDelegates!=null)Array.Resize(ref panel.m_MenuDelegates,index+1);
                if(panel.m_TabSplitterSprites!=null&&panel.m_TabSplitterSprites.Length>0)
                {var sprite=panel.m_TabSplitterSprites[Math.Min(last,panel.m_TabSplitterSprites.Length-1)];Array.Resize(ref panel.m_TabSplitterSprites,index+1);panel.m_TabSplitterSprites[index]=sprite;}
                if(panel.m_TabTitleTags!=null&&panel.m_TabTitleTags.Length>0)
                {var tag=panel.m_TabTitleTags[Math.Min(last,panel.m_TabTitleTags.Length-1)];Array.Resize(ref panel.m_TabTitleTags,index+1);panel.m_TabTitleTags[index]=tag;}
                var icons=Traverse.Create(panel).Field("m_ButtonChildImages").GetValue<T17Image[]>();
                Array.Resize(ref icons,index+1);icons[index]=button.transform.childCount>0?button.transform.GetChild(0).GetComponent<T17Image>():null;
                Traverse.Create(panel).Field("m_ButtonChildImages").SetValue(icons);
            }
        }
        internal static void Forget(NativePocketPreview marker)
        {
            InGameRootMenu remove=null;foreach(var pair in States)if(object.ReferenceEquals(pair.Value.Marker,marker)){remove=pair.Key;break;}
            if(!object.ReferenceEquals(remove,null))States.Remove(remove);
        }
        internal static void Stop()
        {
            foreach(var pair in new List<KeyValuePair<InGameRootMenu,State>>(States))
            {
                var root=pair.Key;var state=pair.Value;if(root==null)continue;
                foreach(var original in state.Original)
                {
                    RootMenu.MenuList_Container group;
                    if(root.m_InGameTabableMenuTypes.TryGetValue(original.Key,out group))
                    {group.m_Menus=new List<BaseMenuBehaviour>(original.Value);group.m_DefaultTab=state.Defaults[original.Key];}
                }
                var panel=root.m_MainTabPanel;
                if(panel!=null&&state.NativeTabCount>0&&panel.m_Buttons.Length>state.NativeTabCount)
                {
                    for(int i=state.NativeTabCount;i<panel.m_Buttons.Length;i++)if(panel.m_Buttons[i]!=null)UnityEngine.Object.DestroyImmediate(panel.m_Buttons[i].gameObject);
                    Array.Resize(ref panel.m_Buttons,state.NativeTabCount);Array.Resize(ref panel.m_MenuBodies,state.NativeTabCount);
                    if(panel.m_MenuDelegates!=null)Array.Resize(ref panel.m_MenuDelegates,state.NativeTabCount);
                    if(panel.m_TabSplitterSprites!=null)Array.Resize(ref panel.m_TabSplitterSprites,state.NativeTabCount);
                    var icons=Traverse.Create(panel).Field("m_ButtonChildImages").GetValue<T17Image[]>();
                    if(icons!=null){Array.Resize(ref icons,state.NativeTabCount);Traverse.Create(panel).Field("m_ButtonChildImages").SetValue(icons);}
                }
                if(state.Preview!=null)UnityEngine.Object.DestroyImmediate(state.Preview.gameObject);
            }
            States.Clear();
        }
    }
}
