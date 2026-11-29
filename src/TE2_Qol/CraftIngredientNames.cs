using System;
using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;
using UnityEngine.UI;
namespace TE2_Qol
{
    internal sealed class CraftIngredientNames:MonoBehaviour
    {
        private sealed class NativeChild
        {
            internal RectState State;
            internal Rect Bounds;
        }
        private CraftingTooltip _tooltip;
        private RectTransform _root,_footer;
        private Rect _frame,_footerBounds;
        private InventoryItem[] _slots;
        private Rect[] _icons;
        private Text[] _labels;
        private T17Text _reference;
        private int _fontSize;
        private bool _ready;
        private CraftManager.Recipe _recipe;
        private CraftingMenu _menu;
        private bool _closePending;
        private float _closeAt;
        internal Gamer TrackingGamer {get{return _menu!=null?_menu.CurrentGamer:null;}}
        internal void BindMenu(CraftingMenu menu){_menu=menu;}
        private readonly List<NativeChild> _children=new List<NativeChild>();
        internal bool Initialize(CraftingTooltip tooltip)
        {
            if(_ready)return true;
            _tooltip=tooltip;_root=tooltip.m_Rect!=null?tooltip.m_Rect:tooltip.transform as RectTransform;
            _reference=tooltip.m_CraftName!=null?tooltip.m_CraftName:tooltip.m_CraftType;
            if(_root==null||_reference==null||_root.rect.height<=0f||tooltip.m_HoldToCraftBar==null)return false;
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
            Localization.OnLanguageChanged+=(Localization.LocalizationEvent)LanguageChanged;
            _ready=true;
            Plugin.Log.LogInfo("[craft tooltip] ingredient names ready, native="+_frame+" font="+_fontSize);
            return true;
        }
        internal void SetRecipe(CraftManager.Recipe recipe)
        {
            Clear();_recipe=recipe;if(recipe==null)return;
            float height=0f;bool known=!recipe.m_bHidden||recipe.m_bDiscovered;
            for(int i=0;i<_labels.Length;i++)
            {
                ItemData item=recipe.m_Ingredients!=null&&i<recipe.m_Ingredients.Length?recipe.m_Ingredients[i]:null;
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
                var settings=text.GetGenerationSettings(new Vector2(_icons[i].width,_frame.height));
                float measured=text.cachedTextGeneratorForLayout.GetPreferredHeight(name,settings)/text.pixelsPerUnit;
                height=Mathf.Max(height,measured);
            }
            var layout=CraftTooltipLayout.Calculate(_frame,_icons,_footerBounds,height);
            ResizeKeepingTop(_frame.height+layout.AddedHeight);
            float shift=_root.rect.yMax-_frame.yMax;
            foreach(var child in _children)
            {
                Rect bounds=child.State.Target==_footer?layout.Footer:child.Bounds;
                bounds.y+=shift;NativeInventoryPanels.Place(child.State.Target,_root,bounds);
            }
            for(int i=0;i<_labels.Length;i++)
            {
                Rect bounds=layout.Labels[i];bounds.y+=shift;
                NativeInventoryPanels.Place(_labels[i].rectTransform,_root,bounds);
            }
            ClampToCanvas();
        }
        private void ResizeKeepingTop(float height)
        {
            Vector3 before=_root.TransformPoint(new Vector3(0f,_root.rect.yMax,0f));
            _root.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical,height);
            _root.position+=before-_root.TransformPoint(new Vector3(0f,_root.rect.yMax,0f));
        }
        internal void Clear()
        {
            _recipe=null;_closePending=false;if(!_ready||_root==null)return;
            ResizeKeepingTop(_frame.height);
            foreach(var child in _children)if(child.State.Target!=null)child.State.CopyLayoutTo(child.State.Target);
            foreach(var text in _labels)if(text!=null){text.text=string.Empty;text.gameObject.SetActive(false);}
        }
        private void ClampToCanvas()
        {
            if(_root==null)return;
            var canvas=_root.GetComponentInParent<Canvas>();if(canvas==null)return;
            var safe=canvas.rootCanvas.transform as RectTransform;if(safe==null)return;
            Vector2 offset=CraftTooltipLayout.ClampOffset(NativeInventoryPanels.BoundsIn(safe,_root),safe.rect);
            if(offset.sqrMagnitude>0f)_root.position+=safe.TransformVector(new Vector3(offset.x,offset.y,0f));
        }
        private void LanguageChanged(){if(_ready&&gameObject.activeInHierarchy&&_recipe!=null)SetRecipe(_recipe);}
        internal bool ContainsPointer(Vector2 pointer)
        {return _ready&&_root!=null&&gameObject.activeInHierarchy&&RectTransformUtility.RectangleContainsScreenPoint(_root,pointer,ItemTrackingInput.CameraFor(_root));}
        internal ItemData TrackingItemAt(Vector2 pointer)
        {
            if(_recipe==null||_recipe.m_Ingredients==null||(_recipe.m_bHidden&&!_recipe.m_bDiscovered))return null;
            var camera=ItemTrackingInput.CameraFor(_root);
            for(int i=0;i<_slots.Length&&i<_recipe.m_Ingredients.Length;i++)
            {
                if(_recipe.m_Ingredients[i]==null)continue;
                if(RectTransformUtility.RectangleContainsScreenPoint(_slots[i].transform as RectTransform,pointer,camera)
                    ||RectTransformUtility.RectangleContainsScreenPoint(_labels[i].rectTransform,pointer,camera))return _recipe.m_Ingredients[i];
            }
            return null;
        }
        internal bool DeferClose(int representationIndex)
        {
            var gamer=TrackingGamer;
            if(representationIndex<0||_recipe==null||gamer==null||gamer.m_RewiredPlayer==null||gamer.m_RewiredPlayer.controllers==null
                ||gamer.m_RewiredPlayer.controllers.Mouse==null||!gameObject.activeInHierarchy)return false;
            _closePending=true;_closeAt=Time.unscaledTime+0.2f;
            // 离开配方格仍立即取消长按制作，只为鼠标移入材料提示保留短暂窗口。
            var menu=Traverse.Create(_menu);
            if(menu.Field("m_CurrentClickedRecipeID").GetValue<int>()==representationIndex)
            {menu.Field("m_CurrentClickedRecipeID").SetValue(-1);menu.Field("m_HoldToCraftTime").SetValue(0f);}
            return true;
        }
        private void LateUpdate()
        {
            if(!_ready)return;ClampToCanvas();
            if(!_closePending||Time.unscaledTime<_closeAt)return;
            var gamer=TrackingGamer;
            if(gamer!=null&&gamer.m_RewiredPlayer!=null&&gamer.m_RewiredPlayer.controllers!=null&&gamer.m_RewiredPlayer.controllers.Mouse!=null
                &&ContainsPointer(gamer.m_RewiredPlayer.controllers.Mouse.screenPosition))return;
            _closePending=false;
            if(_menu!=null)Traverse.Create(_menu).Method("CloseToolTip",-1).GetValue();
        }
        private void OnDisable(){Clear();}
        private void OnDestroy(){if(_ready)Localization.OnLanguageChanged-=(Localization.LocalizationEvent)LanguageChanged;}
    }
    internal static class CraftTooltipPatches
    {
        private static CraftingTooltip Tooltip(CraftingMenu menu)
        {return Traverse.Create(menu).Field("m_TooltipToShow").GetValue<CraftingTooltip>();}
        [HarmonyPrefix,HarmonyPatch(typeof(CraftingMenu),"InventoryItemWasSelected")]
        private static void BeforeSelected(CraftingMenu __instance)
        {
            var tooltip=Tooltip(__instance);if(tooltip==null)return;
            var labels=tooltip.GetComponent<CraftIngredientNames>();if(labels!=null)labels.Clear();
        }
        [HarmonyPostfix,HarmonyPatch(typeof(CraftingMenu),"InventoryItemWasSelected")]
        private static void AfterSelected(CraftingMenu __instance,int representationIndex)
        {
            try
            {
                var tooltip=Tooltip(__instance);var manager=CraftManager.GetInstance();
                if(tooltip==null||!tooltip.gameObject.activeInHierarchy||manager==null)return;
                var recipes=manager.GetCurrentRecipes();if(representationIndex<0||representationIndex>=recipes.Count)return;
                var labels=tooltip.GetComponent<CraftIngredientNames>();
                if(labels==null)labels=tooltip.gameObject.AddComponent<CraftIngredientNames>();
                labels.BindMenu(__instance);
                if(labels.Initialize(tooltip))labels.SetRecipe(recipes[representationIndex]);
            }
            catch(Exception e){Plugin.Log.LogError("[craft tooltip] ingredient labels failed: "+e);}
        }
        [HarmonyPrefix,HarmonyPatch(typeof(CraftingMenu),"CloseToolTip")]
        private static bool BeforeClosed(CraftingMenu __instance,int representationIndex,out bool __state)
        {
            var tooltip=Tooltip(__instance);var labels=tooltip!=null?tooltip.GetComponent<CraftIngredientNames>():null;
            __state=labels!=null&&labels.DeferClose(representationIndex);return !__state;
        }
        [HarmonyPostfix,HarmonyPatch(typeof(CraftingMenu),"CloseToolTip")]
        private static void Closed(CraftingMenu __instance,bool __state)
        {
            if(__state)return;
            var tooltip=Tooltip(__instance);if(tooltip==null)return;
            var labels=tooltip.GetComponent<CraftIngredientNames>();if(labels!=null)labels.Clear();
        }
    }
}
