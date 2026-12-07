using System;
using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;
using UnityEngine.UI;
namespace TE2_Qol
{
    internal sealed class CraftIngredientNames:MonoBehaviour
    {
        private static readonly List<CraftIngredientNames> Active=new List<CraftIngredientNames>();
        private sealed class NativeChild
        {
            internal RectState State;
            internal Rect Bounds;
        }
        private CraftingTooltip _tooltip;
        private ItemActionHints _hints;
        private RectTransform _root,_footer,_recipeSlot,_safe;
        private RectState _nativeRect;
        private T17Image _nativeBackground;private bool _backgroundEnabled;
        private Transform _nativeParent;
        private int _nativeSibling;
        private static readonly System.Reflection.FieldInfo RecipeSlots=AccessTools.Field(typeof(CraftingMenu),"m_RecipeSlots");
        private static readonly System.Reflection.FieldInfo Representation=AccessTools.Field(typeof(InventoryItem),"m_IndexOfRepresentation");
        private Rect _frame,_footerBounds;
        private InventoryItem[] _slots;
        private Rect[] _icons;
        private Text[] _labels;
        private T17Text _reference;
        private int _fontSize;
        private bool _ready;
        internal bool ControllerPinned;
        private CraftManager.Recipe _recipe;
        private CraftingMenu _menu;
        private ItemTooltipDetails _ingredientTooltip;
        private readonly ItemTooltipTransition _transition=new ItemTooltipTransition();
        private Rect _transitionItem,_transitionTip;
        private float _transitionPadding;
        private bool _hasTransition;
        private int _layoutVersion=-1;
        private int _representationIndex;
        private Vector3 _placementScale;
        private InventoryItem _sourceSlot;
        internal Gamer TrackingGamer {get{return _menu!=null?_menu.CurrentGamer:null;}}
        internal Transform NativeTooltipParent{get{return _nativeParent;}}
        internal static CraftIngredientNames ControllerRoot(InventoryItem slot)
        {foreach(var view in Active)if(view!=null&&view._sourceSlot==slot&&view.gameObject.activeInHierarchy)return view;return null;}
        internal void ControllerCards(List<ItemTooltipCard> result)
        {
            if(!_ready||_recipe==null||_recipe.m_bHidden&&!_recipe.m_bDiscovered||_recipe.m_Ingredients==null)return;
            var style=_sourceSlot!=null?NativeRecipeSlotStyle.Read(_sourceSlot,TrackingGamer,_root,0):null;
            for(int i=0;i<_slots.Length&&i<_recipe.m_Ingredients.Length;i++){
                if(_slots[i]==null||_recipe.m_Ingredients[i]==null||!_slots[i].gameObject.activeInHierarchy)continue;
                var card=_slots[i].GetComponent<ItemTooltipCard>();if(card==null)card=_slots[i].gameObject.AddComponent<ItemTooltipCard>();
                card.Item=_recipe.m_Ingredients[i];card.Craft=this;
                var image=_slots[i].GetComponent<Image>();if(style!=null&&image!=null)card.ConfigureSelection(image,style.Highlighted,style.HighlightColor);
                result.Add(card);
            }
        }
        internal ItemTooltipDetails OpenControllerChild(ItemTooltipCard card)
        {
            var slot=card.GetComponent<InventoryItem>();
            if(_ingredientTooltip!=null&&_ingredientTooltip.gameObject.activeInHierarchy&&_ingredientTooltip.IsOwner(slot)&&_ingredientTooltip.TrackingItem==card.Item)return _ingredientTooltip;
            if(_ingredientTooltip!=null)_ingredientTooltip.CloseIngredient();_ingredientTooltip=ItemTooltipDetails.ShowIngredient(this,slot,card.Item);return _ingredientTooltip;
        }
        internal void CloseControllerChild(){if(_ingredientTooltip!=null)_ingredientTooltip.CloseIngredient();_ingredientTooltip=null;}
        internal RectTransform TooltipRect{get{return _root;}}
        internal void BindMenu(CraftingMenu menu,int representationIndex)
        {
            _menu=menu;_representationIndex=representationIndex;_recipeSlot=null;_sourceSlot=null;_safe=null;
            var slots=RecipeSlots.GetValue(menu) as InventoryItem[];
            if(slots!=null)foreach(var slot in slots)
                if(slot!=null&&(int)Representation.GetValue(slot)==representationIndex){_sourceSlot=slot;_recipeSlot=slot.transform as RectTransform;break;}
            for(Transform node=menu.transform;node!=null;node=node.parent)
                if(node.name=="SafeZone"&&node is RectTransform){_safe=node as RectTransform;break;}
            if(_safe==null){var canvas=menu.GetComponentInParent<Canvas>();if(canvas!=null)_safe=canvas.rootCanvas.transform as RectTransform;}
        }
        private readonly List<NativeChild> _children=new List<NativeChild>();
        internal bool Initialize(CraftingTooltip tooltip)
        {
            if(_ready)return true;
            _tooltip=tooltip;_root=tooltip.m_Rect!=null?tooltip.m_Rect:tooltip.transform as RectTransform;
            _reference=tooltip.m_CraftName!=null?tooltip.m_CraftName:tooltip.m_CraftType;
            if(_root==null||_reference==null||_root.rect.height<=0f||tooltip.m_HoldToCraftBar==null)return false;
            _nativeRect=new RectState(_root);
            _nativeParent=_root.parent;_nativeSibling=_root.GetSiblingIndex();
            Vector3 bottomLeft=_root.TransformPoint(_root.rect.min);
            _root.pivot=Vector2.zero;_root.position+=bottomLeft-_root.TransformPoint(_root.rect.min);
            _frame=_root.rect;_fontSize=_reference.fontSize;
            _slots=new[]{tooltip.m_RecipeItem1,tooltip.m_RecipeItem2,tooltip.m_RecipeItem3};
            _icons=new Rect[_slots.Length];_labels=new Text[_slots.Length];
            for(int i=0;i<_slots.Length;i++)
            {
                if(_slots[i]==null)return false;
                _icons[i]=NativeInventoryPanels.BoundsIn(_root,_slots[i].transform as RectTransform);
            }
            Transform footer=tooltip.m_HoldToCraftBar.transform;
            while(footer.parent!=null&&footer.parent!=_root)footer=footer.parent;
            _footer=footer as RectTransform;_footerBounds=NativeInventoryPanels.BoundsIn(_root,_footer);
            for(int i=0;i<_root.childCount;i++)
            {
                var child=_root.GetChild(i) as RectTransform;if(child==null)continue;
                _children.Add(new NativeChild{State=new RectState(child),Bounds=NativeInventoryPanels.BoundsIn(_root,child)});
            }
            var background=_root.GetComponent<T17Image>();
            _nativeBackground=background;_backgroundEnabled=background!=null&&background.enabled;
            if(background!=null&&background.sprite!=null)
            {
                float headerBottom=NativeInventoryPanels.BoundsIn(_root,_reference.rectTransform).yMin;
                if(tooltip.m_CraftType!=null)headerBottom=Mathf.Min(headerBottom,NativeInventoryPanels.BoundsIn(_root,tooltip.m_CraftType.rectTransform).yMin);
                var insets=new Vector4(_icons[0].xMin-_frame.xMin,_footerBounds.yMin-_frame.yMin,
                    _frame.xMax-_icons[_icons.Length-1].xMax,_frame.yMax-headerBottom);
                var go=UiFactory.Node("TE2_CraftingTooltipSurface",_root);go.transform.SetAsFirstSibling();
                var rect=go.transform as RectTransform;rect.anchorMin=Vector2.zero;rect.anchorMax=Vector2.one;
                rect.offsetMin=Vector2.zero;rect.offsetMax=Vector2.zero;
                var surface=go.AddComponent<CraftTooltipSurface>();surface.Configure(background,insets,_frame.width);
                surface.raycastTarget=true;background.enabled=false;
            }
            for(int i=0;i<_labels.Length;i++)
            {
                var go=UiFactory.Node("TE2_IngredientName_"+i,_root);
                var text=go.AddComponent<Text>();text.font=_reference.font;text.fontSize=_fontSize;
                text.fontStyle=_reference.fontStyle;text.lineSpacing=_reference.lineSpacing;text.color=_reference.color;
                text.alignment=TextAnchor.UpperCenter;text.horizontalOverflow=HorizontalWrapMode.Wrap;
                text.verticalOverflow=VerticalWrapMode.Overflow;text.resizeTextForBestFit=false;
                text.raycastTarget=false;text.supportRichText=false;go.SetActive(false);_labels[i]=text;
            }
            _hints=new ItemActionHints(_root,_reference);
            Localization.OnLanguageChanged+=(Localization.LocalizationEvent)LanguageChanged;
            _ready=true;
            _layoutVersion=QolLayoutRefresh.TooltipVersion;
            Plugin.Log.LogInfo("[craft tooltip] ingredient names ready, native="+_frame+" font="+_fontSize);
            return true;
        }
        internal void SetRecipe(CraftManager.Recipe recipe)
        {
            Clear();
            if(_layoutVersion!=QolLayoutRefresh.TooltipVersion)RefreshNativeGeometry();
            _recipe=recipe;if(recipe==null)return;
            TooltipNativeSpace.Place(_tooltip,_nativeParent,_safe,TrackingGamer!=null?TrackingGamer.m_PlayerObject:null);
            if(!Active.Contains(this))Active.Add(this);
            float height=0f;bool known=!recipe.m_bHidden||recipe.m_bDiscovered;
            for(int i=0;i<_labels.Length;i++)
            {
                ItemData item=recipe.m_Ingredients!=null&&i<recipe.m_Ingredients.Length?recipe.m_Ingredients[i]:null;
                var card=_slots[i].GetComponent<ItemTooltipCard>();if(card!=null){card.Item=known?item:null;card.Craft=this;card.SelectController(false);}
                var text=_labels[i];text.gameObject.SetActive(item!=null);
                if(item==null)
                {
                    text.text=string.Empty;_slots[i].SetItemContentImage(null,true,true,false,false,true);continue;
                }
                string name="?";
                if(known)
                {
                    Localization.Get(item.m_ItemLocalizationTag,out name,Localization.GameSupportedLanguages.Unset);
                    if(string.IsNullOrEmpty(name)||name==item.m_ItemLocalizationTag)name=item.name;
                }
                text.font=_reference.font;text.text=name;
                float measured=TooltipTextMeasurements.Height(text,_icons[i].width,_frame.height);
                height=Mathf.Max(height,measured);
            }
            var layout=CraftTooltipLayout.Calculate(_frame,_icons,_footerBounds,height);
            float hintsHeight=_hints.Measure(TrackingGamer,_footerBounds.width,_fontSize*.25f)+_fontSize*.5f;
            ResizeKeepingBottomLeft(_frame.height+layout.AddedHeight+hintsHeight);
            _hints.Place(_footerBounds.xMin-_root.rect.xMin,_root.rect.height-(_footerBounds.yMin-_frame.yMin)-hintsHeight+_fontSize*.25f);
            float shift=_root.rect.yMin-_frame.yMin;
            foreach(var child in _children)
            {
                Rect bounds=child.State.Target==_footer?layout.Footer:child.Bounds;
                bounds.y+=shift+hintsHeight+(child.State.Target==_footer?0f:layout.AddedHeight);NativeInventoryPanels.Place(child.State.Target,_root,bounds);
            }
            for(int i=0;i<_labels.Length;i++)
            {
                Rect bounds=layout.Labels[i];bounds.y+=shift+hintsHeight;
                NativeInventoryPanels.Place(_labels[i].rectTransform,_root,bounds);
            }
            if(_safe!=null)
            {
                // 与整个菜单并列的浮层，覆盖背包和手持格；材料子提示框随后仍位于它上面。
                if(_root.parent!=_safe)_root.SetParent(_safe,true);
                var element=_root.GetComponent<LayoutElement>();if(element==null)element=_root.gameObject.AddComponent<LayoutElement>();
                element.ignoreLayout=true;_root.SetAsLastSibling();
            }
            _placementScale=_root.localScale;PositionAtRecipe();
        }
        private void ResizeKeepingBottomLeft(float height)
        {
            Vector3 before=_root.TransformPoint(_root.rect.min);
            _root.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical,height);
            _root.position+=before-_root.TransformPoint(_root.rect.min);
        }
        internal void Clear()
        {
            if(_slots!=null)foreach(var slot in _slots)if(slot!=null){var card=slot.GetComponent<ItemTooltipCard>();if(card!=null){card.SelectController(false);card.Item=null;}}
            var ingredient=_ingredientTooltip;_ingredientTooltip=null;if(ingredient!=null)ingredient.CloseIngredient();
            _recipe=null;_hasTransition=false;if(_hints!=null)_hints.Hide();Active.Remove(this);if(!_ready||_root==null)return;
            ResizeKeepingBottomLeft(_frame.height);
            foreach(var child in _children)if(child.State.Target!=null)child.State.CopyLayoutTo(child.State.Target);
            foreach(var text in _labels)if(text!=null){text.text=string.Empty;text.gameObject.SetActive(false);}
        }
        private void PositionAtRecipe()
        {
            if(_root==null||_safe==null||_recipeSlot==null||_recipe==null)return;
            PlayerViewport.FitTooltip(_root,_safe,TrackingGamer,_placementScale);
            Rect current=NativeInventoryPanels.BoundsIn(_safe,_root),item=PlayerViewport.InSpace(_safe,_recipeSlot);
            Rect desired=CraftTooltipLayout.Place(PlayerViewport.SafeBounds(_safe,TrackingGamer),item,current.size);
            Vector2 offset=desired.position-current.position;
            if(offset.sqrMagnitude>0f)_root.position+=_safe.TransformVector(new Vector3(offset.x,offset.y,0f));
            if(!_hasTransition||_transitionItem!=item||_transitionTip!=desired)
            {
                _transitionItem=item;_transitionTip=desired;_transitionPadding=item.height*ItemTooltipPlacement.Overlap*ItemTooltipPlacement.Overlap;
                Vector2 pointer;
                if(RectTransformUtility.ScreenPointToLocalPointInRectangle(_safe,ItemTooltipDetails.Pointer,ItemTooltipDetails.EventCameraFor(_safe),out pointer))_transition.Reset(pointer);
                _hasTransition=true;
            }
        }
        private void LanguageChanged(){if(_ready&&gameObject.activeInHierarchy&&_recipe!=null)SetRecipe(_recipe);}
        internal bool ContainsPointer(Vector2 pointer)
        {
            if(!_ready||_recipe==null||!_hasTransition||!gameObject.activeInHierarchy)return false;
            if(_ingredientTooltip!=null&&_ingredientTooltip.KeepsIngredientOpen(pointer))return true;
            Vector2 local;
            return RectTransformUtility.ScreenPointToLocalPointInRectangle(_safe,pointer,ItemTooltipDetails.EventCameraFor(_safe),out local)
                &&_transition.Keep(_transitionItem,_transitionTip,ItemTooltipDirection.UpperRight,local,_transitionPadding,Time.frameCount);
        }
        private bool UsesMouse(){return TrackingGamer!=null&&!T17RewiredStandaloneInputModule.IsControllerDrivingInput(TrackingGamer);}
        internal bool BlocksRecipeSelection(int representationIndex)
        {return representationIndex!=_representationIndex&&UsesMouse()&&ContainsPointer(ItemTooltipDetails.Pointer);}
        internal static bool BlocksInventoryHit(InventoryItem slot,Vector2 pointer)
        {
            foreach(var view in Active)
            {
                if(view==null||!view.UsesMouse()||view._sourceSlot==slot)continue;
                bool material=false;foreach(var ingredient in view._slots)if(ingredient==slot){material=true;break;}
                if(!material&&view.ContainsPointer(pointer))return true;
            }
            return false;
        }
        private int IngredientIndexAt(Vector2 pointer)
        {
            if(!_ready||_recipe==null||_recipe.m_Ingredients==null||(_recipe.m_bHidden&&!_recipe.m_bDiscovered))return -1;
            var camera=ItemTooltipDetails.EventCameraFor(_root);
            for(int i=0;i<_slots.Length&&i<_recipe.m_Ingredients.Length;i++)
                if(_recipe.m_Ingredients[i]!=null&&RectTransformUtility.RectangleContainsScreenPoint(_slots[i].transform as RectTransform,pointer,camera))return i;
            return -1;
        }
        internal ItemData TrackingItemAt(Vector2 pointer)
        {
            int index=IngredientIndexAt(pointer);return index>=0?_recipe.m_Ingredients[index]:null;
        }
        internal void IngredientClosed(ItemTooltipDetails tooltip){if(_ingredientTooltip==tooltip)_ingredientTooltip=null;}
        internal bool KeepOnNativeClose(int representationIndex)
        {
            if(ControllerPinned&&representationIndex==_representationIndex&&gameObject.activeInHierarchy)return true;
            var gamer=TrackingGamer;
            if(representationIndex<0||_recipe==null||gamer==null||gamer.m_RewiredPlayer==null||gamer.m_RewiredPlayer.controllers==null
                ||gamer.m_RewiredPlayer.controllers.Mouse==null||!gameObject.activeInHierarchy||!UsesMouse())return false;
            // 离开制作格即取消长按，只按入口几何及移动方向保留提示，不使用关闭计时器。
            var menu=Traverse.Create(_menu);
            if(menu.Field("m_CurrentClickedRecipeID").GetValue<int>()==representationIndex)
            {menu.Field("m_CurrentClickedRecipeID").SetValue(-1);menu.Field("m_HoldToCraftTime").SetValue(0f);}
            return ContainsPointer(ItemTooltipDetails.Pointer);
        }
        private void LateUpdate()
        {
            if(!_ready)return;
            if(QolLayoutRefresh.Pending)return;
            if(_recipe!=null&&_hints.DeviceChanged(TrackingGamer)){SetRecipe(_recipe);return;}
            if(_recipe!=null&&_layoutVersion!=QolLayoutRefresh.TooltipVersion)RefreshGeometry();
            PositionAtRecipe();
            var gamer=TrackingGamer;
            Vector2 pointer=ItemTooltipDetails.Pointer;
            if(UsesMouse())
            {
                int index=IngredientIndexAt(pointer);
                if(index>=0&&!ItemTooltipDetails.BlocksInventoryHit(_slots[index],pointer)
                    &&(_ingredientTooltip==null||!_ingredientTooltip.IsOwner(_slots[index])))
                {
                    var old=_ingredientTooltip;_ingredientTooltip=null;if(old!=null)old.CloseIngredient();
                    _ingredientTooltip=ItemTooltipDetails.ShowIngredient(this,_slots[index],_recipe.m_Ingredients[index]);
                }
            }
            if(_recipe==null||!UsesMouse()||ContainsPointer(pointer))return;
            if(_menu!=null)Traverse.Create(_menu).Method("CloseToolTip",-1).GetValue();
        }
        private void RefreshNativeGeometry()
        {
            _nativeRect.CopyLayoutTo(_root);_frame=_root.rect;
            for(int i=0;i<_slots.Length;i++)_icons[i]=NativeInventoryPanels.BoundsIn(_root,_slots[i].transform as RectTransform);
            _footerBounds=NativeInventoryPanels.BoundsIn(_root,_footer);
            foreach(var child in _children)if(child.State.Target!=null)
            {child.Bounds=NativeInventoryPanels.BoundsIn(_root,child.State.Target);child.State=new RectState(child.State.Target);}
            var surface=_root.Find("TE2_CraftingTooltipSurface");
            if(surface!=null&&_nativeBackground!=null&&_icons.Length>0)
            {
                float bottom=NativeInventoryPanels.BoundsIn(_root,_reference.rectTransform).yMin;
                if(_tooltip.m_CraftType!=null)bottom=Mathf.Min(bottom,NativeInventoryPanels.BoundsIn(_root,_tooltip.m_CraftType.rectTransform).yMin);
                surface.GetComponent<CraftTooltipSurface>().Configure(_nativeBackground,
                    new Vector4(_icons[0].xMin-_frame.xMin,_footerBounds.yMin-_frame.yMin,
                        _frame.xMax-_icons[_icons.Length-1].xMax,_frame.yMax-bottom),_frame.width);
            }
            _layoutVersion=QolLayoutRefresh.TooltipVersion;
        }
        internal void RefreshGeometry()
        {
            if(!_ready||_recipe==null)return;
            var recipe=_recipe;var detail=_ingredientTooltip;_ingredientTooltip=null;
            Clear();RefreshNativeGeometry();SetRecipe(recipe);_ingredientTooltip=detail;
            if(detail!=null)detail.RefreshGeometry();
        }
        internal static void RefreshOpenGeometry()
        {
            foreach(var view in new List<CraftIngredientNames>(Active))
                if(view!=null&&view.gameObject.activeInHierarchy&&view._layoutVersion!=QolLayoutRefresh.TooltipVersion)
                {try{view.RefreshGeometry();}catch(System.Exception e){Plugin.Log.LogWarning("[craft layout] "+e);}}
        }
        internal void RestoreParent()
        {
            // 隐藏后归还原层级，使关闭或销毁菜单时原生生命周期仍能管理该对象。
            if(_root!=null&&_nativeParent!=null&&_root.parent!=_nativeParent)
            {_root.SetParent(_nativeParent,true);_root.SetSiblingIndex(_nativeSibling);}
        }
        internal void Stop()
        {
            ControllerPinned=false;Clear();RestoreParent();
            if(_hints!=null)_hints.Destroy();
            if(_nativeRect!=null)_nativeRect.Restore();
            foreach(var child in _children)child.State.Restore();
            if(_nativeBackground!=null)_nativeBackground.enabled=_backgroundEnabled;
            if(_labels!=null)foreach(var label in _labels)if(label!=null)UnityEngine.Object.DestroyImmediate(label.gameObject);
            var surface=_root!=null?_root.Find("TE2_CraftingTooltipSurface"):null;if(surface!=null)UnityEngine.Object.DestroyImmediate(surface.gameObject);
        }
        private void OnDisable(){ControllerPinned=false;Clear();}
        private void OnDestroy(){Active.Remove(this);if(_ready)Localization.OnLanguageChanged-=(Localization.LocalizationEvent)LanguageChanged;}
    }
    internal static class CraftTooltipPatches
    {
        private static CraftingTooltip Tooltip(CraftingMenu menu)
        {return Traverse.Create(menu).Field("m_TooltipToShow").GetValue<CraftingTooltip>();}
        [HarmonyPrefix,HarmonyPatch(typeof(CraftingMenu),"InventoryItemWasSelected")]
        private static bool BeforeSelected(CraftingMenu __instance,int representationIndex,out bool __state)
        {
            __state=!ItemTooltipDetails.ClaimsPointerFor(__instance.CurrentGamer);if(!__state)return false;
            var tooltip=Tooltip(__instance);if(tooltip==null)return true;
            var labels=tooltip.GetComponent<CraftIngredientNames>();
            if(labels!=null&&labels.BlocksRecipeSelection(representationIndex)){__state=false;return false;}
            if(labels!=null)labels.Clear();
            return true;
        }
        [HarmonyPostfix,HarmonyPatch(typeof(CraftingMenu),"InventoryItemWasSelected")]
        private static void AfterSelected(CraftingMenu __instance,int representationIndex,bool __state)
        {
            if(!__state)return;
            try
            {
                var tooltip=Tooltip(__instance);var manager=CraftManager.GetInstance();
                if(tooltip==null||!tooltip.gameObject.activeInHierarchy||manager==null)return;
                var recipes=manager.GetCurrentRecipes();if(representationIndex<0||representationIndex>=recipes.Count)return;
                var labels=tooltip.GetComponent<CraftIngredientNames>();
                if(labels==null)labels=tooltip.gameObject.AddComponent<CraftIngredientNames>();
                labels.BindMenu(__instance,representationIndex);
                if(labels.Initialize(tooltip))labels.SetRecipe(recipes[representationIndex]);
            }
            catch(Exception e){Plugin.Log.LogError("[craft tooltip] ingredient labels failed: "+e);}
        }
        [HarmonyPrefix,HarmonyPatch(typeof(CraftingMenu),"CloseToolTip")]
        private static bool BeforeClosed(CraftingMenu __instance,int representationIndex,out bool __state)
        {
            var tooltip=Tooltip(__instance);var labels=tooltip!=null?tooltip.GetComponent<CraftIngredientNames>():null;
            __state=labels!=null&&labels.KeepOnNativeClose(representationIndex);return !__state;
        }
        [HarmonyPostfix,HarmonyPatch(typeof(CraftingMenu),"CloseToolTip")]
        private static void Closed(CraftingMenu __instance,bool __state)
        {
            if(__state)return;
            var tooltip=Tooltip(__instance);if(tooltip==null)return;
            var labels=tooltip.GetComponent<CraftIngredientNames>();if(labels!=null){labels.Clear();labels.RestoreParent();}
        }
    }
}
