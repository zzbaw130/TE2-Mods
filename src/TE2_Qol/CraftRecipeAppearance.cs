using System;
using HarmonyLib;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
namespace TE2_Qol
{
    // 淡绿底仅覆盖图标内部的空白区域，像素边框与原生选中反馈仍交给原按钮。
    internal sealed class CraftRecipeTint:MonoBehaviour,IPointerEnterHandler,IPointerExitHandler,ISelectHandler,IDeselectHandler
    {
        private T17Image _overlay;
        private bool _eligible,_hovered,_selected;
        private void OnDestroy(){if(_overlay!=null)UnityEngine.Object.DestroyImmediate(_overlay.gameObject);}
        internal void Initialize(InventoryItem slot)
        {
            if(_overlay!=null||slot.m_ContentObject==null)return;
            var content=slot.m_ContentObject.rectTransform;
            var go=UiFactory.Node("TE2_CraftableBackground",content.parent);go.transform.SetAsFirstSibling();
            new RectState(content).CopyLayoutTo(go.transform as RectTransform);
            _overlay=UiFactory.Image(go,null,new Color32(198,232,185,255),false);
            go.SetActive(false);
        }
        internal void RefreshGeometry()
        {
            var slot=GetComponent<InventoryItem>();
            if(_overlay!=null&&slot!=null&&slot.m_ContentObject!=null)
                new RectState(slot.m_ContentObject.rectTransform).CopyLayoutTo(_overlay.rectTransform);
        }
        internal void SetEligible(bool eligible,T17EventSystem events)
        {
            _eligible=eligible;
            if(events!=null)_selected=events.currentSelectedGameObject==gameObject;
            Refresh();
        }
        private void Refresh(){if(_overlay!=null)_overlay.gameObject.SetActive(_eligible&&!_hovered&&!_selected);}
        public void OnPointerEnter(PointerEventData eventData){_hovered=true;Refresh();}
        public void OnPointerExit(PointerEventData eventData){_hovered=false;Refresh();}
        public void OnSelect(BaseEventData eventData){_selected=true;Refresh();}
        public void OnDeselect(BaseEventData eventData){_selected=false;Refresh();}
        private void OnDisable(){_hovered=false;_selected=false;if(_overlay!=null)_overlay.gameObject.SetActive(false);}
    }
    internal sealed class CraftRecipeAppearance:MonoBehaviour
    {
        private CraftingMenu _menu;
        private readonly System.Collections.Generic.Dictionary<T17Image,Color> _nativeColors=new System.Collections.Generic.Dictionary<T17Image,Color>();
        internal void Stop(){Unbind();foreach(var pair in _nativeColors)if(pair.Key!=null)pair.Key.color=pair.Value;_nativeColors.Clear();}
        private InventoryItem[] _slots;
        private int[] _recipeIndices;
        private CraftRecipeTint[] _tints;
        private Player _player;
        private ItemContainer _container;
        private Item _first,_second,_third;
        private float _intellect;
        private bool _dirty,_highlight;
        private float _opacity;
        private int[] _nativeItemIndices=new int[16];
        private void BindPlayer()
        {
            var player=_menu.CurrentGamePlayer;
            if(player==_player&&(_player==null||_container==_player.m_ItemContainer))return;
            Unbind();_player=player;if(_player==null)return;
            _container=_player.m_ItemContainer;
            if(_container!=null)_container.OnItemsChangedEvent+=(ItemContainer.ItemContainerChangedEvent)Changed;
            _player.OnEquipedItemChanged+=(Character.CharacterEvent)Changed;
            _dirty=true;
        }
        private void Unbind()
        {
            if(_container!=null)_container.OnItemsChangedEvent-=(ItemContainer.ItemContainerChangedEvent)Changed;
            if(_player!=null)_player.OnEquipedItemChanged-=(Character.CharacterEvent)Changed;
            _player=null;_container=null;
        }
        private void Changed(){_dirty=true;}
        internal void Populate(CraftingMenu menu)
        {
            _menu=menu;BindPlayer();
            var slots=Traverse.Create(menu).Field("m_RecipeSlots").GetValue<InventoryItem[]>();
            if(slots==null){_slots=null;return;}
            if(_slots!=slots)
            {
                _slots=slots;_recipeIndices=new int[slots.Length];_tints=new CraftRecipeTint[slots.Length];
            }
            var manager=CraftManager.GetInstance();if(manager==null)return;
            var recipes=manager.GetCurrentRecipes();
            for(int i=0;i<_slots.Length;i++)
            {
                var slot=_slots[i];_recipeIndices[i]=-1;if(slot==null){_tints[i]=null;continue;}
                if(slot.m_ContentObject!=null&&!_nativeColors.ContainsKey(slot.m_ContentObject))_nativeColors[slot.m_ContentObject]=slot.m_ContentObject.color;
                var button=slot.InteractableElement;if(button==null){_tints[i]=null;continue;}
                var tint=_tints[i];
                if(tint==null||tint.gameObject!=button.gameObject)
                {
                    tint=button.GetComponent<CraftRecipeTint>();
                    if(tint==null)tint=button.gameObject.AddComponent<CraftRecipeTint>();
                    _tints[i]=tint;
                }
                tint.Initialize(slot);
                slot.ResetBackgroundColor();
                int recipeIndex=Traverse.Create(slot).Field("m_IndexOfRepresentation").GetValue<int>();
                if(slot.LinkedItemDataID<0||slot.m_ContentObject==null||slot.m_ContentObject.sprite==null
                    ||recipeIndex<0||recipeIndex>=recipes.Count||recipes[recipeIndex]==null
                    ||recipes[recipeIndex].m_Product==null||recipes[recipeIndex].m_Product.m_ItemDataID!=slot.LinkedItemDataID)
                {tint.SetEligible(false,menu.CachedEventSystem);continue;}
                _recipeIndices[i]=recipeIndex;
            }
            _dirty=true;RefreshAvailability();
        }
        private static Item Linked(InventoryItem slot){return slot!=null?slot.GetLinkedItem():null;}
        private void LateUpdate()
        {
            if(_menu==null||_slots==null)return;
            BindPlayer();if(_player==null||_player.m_CharacterStats==null)return;
            Item first=Linked(_menu.m_RecipeItemSlot1),second=Linked(_menu.m_RecipeItemSlot2),third=Linked(_menu.m_RecipeItemSlot3);
            float intellect=_player.m_CharacterStats.Intellect;
            if(first!=_first||second!=_second||third!=_third||intellect!=_intellect
                ||_opacity!=CraftOpacityPolicy.Clamp(Plugin.CraftOpacity.Value)||_highlight!=Plugin.CraftHighlight.Value)_dirty=true;
            _first=first;_second=second;_third=third;_intellect=intellect;
            if(_dirty)RefreshAvailability();
        }
        private void RefreshAvailability()
        {
            _dirty=false;
            var manager=CraftManager.GetInstance();if(manager==null||_tints==null)return;
            _opacity=CraftOpacityPolicy.Clamp(Plugin.CraftOpacity.Value);
            _highlight=Plugin.CraftHighlight.Value;
            bool showHighlight=CraftOpacityPolicy.HighlightEnabled(_opacity,_highlight);
            var recipes=manager.GetCurrentRecipes();
            for(int i=0;i<_tints.Length;i++)
            {
                var tint=_tints[i];if(tint==null)continue;
                int index=_recipeIndices[i];bool ready=false;
                if(_player!=null&&_player.m_CharacterStats!=null&&_container!=null&&index>=0&&index<recipes.Count)
                {
                    var recipe=recipes[index];
                    bool hidden=recipe.m_bHidden&&!recipe.m_bDiscovered;
                    // 保留原生未淡化项目的 alpha=1，仅调整原本淡化的图标。
                    bool nativeReady=manager.HasItemsForRecipe(index,_container,ref _nativeItemIndices,true);
                    Color color=hidden?Color.black:Color.white;
                    color.a=CraftOpacityPolicy.Alpha(_opacity,hidden,nativeReady);
                    _slots[i].m_ContentObject.color=color;
                    if(showHighlight&&recipe!=null&&(!recipe.m_bHidden||recipe.m_bDiscovered)
                        &&_player.m_CharacterStats.Intellect>=manager.GetIntellectRequiredForRecipe(index))
                        ready=Traverse.Create(_menu).Method("CheckHasItemsForRecipe",index).GetValue<bool>();
                }
                tint.SetEligible(CraftOpacityPolicy.Highlight(_opacity,_highlight,ready),_menu.CachedEventSystem);
            }
        }
        private void OnDisable(){Unbind();_dirty=true;}
        private void OnDestroy(){Unbind();}
    }
    internal static class CraftRecipeAppearancePatches
    {
        [HarmonyPostfix,HarmonyPatch(typeof(CraftingMenu),"PopulateRecipeSlots")]
        private static void Populated(CraftingMenu __instance)
        {
            try
            {
                var view=__instance.GetComponent<CraftRecipeAppearance>();
                if(view==null)view=__instance.gameObject.AddComponent<CraftRecipeAppearance>();
                view.Populate(__instance);
            }
            catch(Exception e){Plugin.Log.LogError("[craft appearance] "+e);}
        }
    }
}
