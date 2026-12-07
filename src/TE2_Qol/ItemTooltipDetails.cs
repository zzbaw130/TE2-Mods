using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace TE2_Qol
{
    internal sealed class ItemTooltipDetails:MonoBehaviour,ICanvasRaycastFilter
    {
        private sealed class Child{internal RectState State;internal Rect Area;}
        private sealed class Product{internal RectTransform Root;internal Image Frame,Icon;internal Text Name;internal ItemTooltipCard Link;}
        private static readonly List<ItemTooltipDetails> Roots=new List<ItemTooltipDetails>();
        private static int _geometryRevision,_claimRevision=-1,_claimFrame=-1,_pointerFrame=-1;
        private static Vector2 _claimPoint,_pointer;
        private static ItemTooltipDetails _claimedRoot;
        private T17ItemTooltip _tooltip;
        private RectState _nativeRoot;
        private int _layoutVersion=-1;
        private ItemTooltipFooter _footerLayout;
        private RectTransform _root,_footer,_viewport,_content,_bridge,_productViewport,_productContent,_scope;
        private Rect _frame,_typeArea,_footerArea,_transferAnchor;
        private float _gap,_transferPadding;
        private float _reclaimedTypeHeight;
        private bool _typeWasActive;
        private readonly ItemTooltipTransition _transition=new ItemTooltipTransition();
        private readonly TooltipLayoutGate _initialLayout=new TooltipLayoutGate();
        private TooltipLayoutGeometry _boundLayout;
        private Rect _boundAnchor;
        private Vector3 _nativeScale;
        private NativeRecipeSlotStyle _recipeStyle;
        private T17Image _background;
        private CraftTooltipSurface _surface;
        private T17Text _reference;
        private ScrollRect _scroll,_productScroll;
        private Image _hitArea;
        private Text _heading,_sources,_materials;
        private ItemPropertyPanel _properties;
        private readonly List<Child> _children=new List<Child>();
        private readonly List<Product> _products=new List<Product>();
        private readonly List<Product> _ingredients=new List<Product>();
        private readonly List<Text> _recipeLabels=new List<Text>();
        private readonly List<Rect> _obstacles=new List<Rect>();
        private ItemTooltipDetails _parent,_child;
        private CraftIngredientNames _craftOwner;
        private ItemTooltipDirection _direction;
        private ItemTooltipCard _childLink;
        private RectTransform _anchorRect;
        private InventoryItem _owner;
        private RectTransform _ownerRect;
        private Camera _ownerCamera,_anchorCamera,_tooltipCamera;
        private ItemData _item;
        private Gamer _gamer;
        private Item _nativeItem;
        private string _nativeName,_nativeType,_nativePrimary,_nativeSecondary,_nativeCancel;
        private T17ItemTooltip.DisplaySetups _nativeSetup;
        private bool _hasNativeSetup;
        private Matrix4x4 _nativeOwnerMatrix;
        private Rect _nativeOwnerBounds;
        private bool _ready,_scrollable,_forceClose,_footerWasActive;
        internal bool Suspended;
        internal bool ControllerPinned;
        internal ItemTooltipDetails ControllerChild{get{return _child;}}
        internal static ItemTooltipDetails ControllerRoot(InventoryItem slot)
        {foreach(var view in Roots)if(view!=null&&view.IsOwner(slot)&&view.gameObject.activeInHierarchy)return view;return null;}
        internal void ControllerCards(List<ItemTooltipCard> result)
        {foreach(var card in _products)if(card.Root.gameObject.activeInHierarchy&&card.Link.Item!=null)result.Add(card.Link);foreach(var card in _ingredients)if(card.Root.gameObject.activeInHierarchy&&card.Link.Item!=null)result.Add(card.Link);}
        internal Vector2 ControllerPosition(ItemTooltipCard card){return NativeInventoryPanels.BoundsIn(_root,card.transform as RectTransform).center;}
        internal void ControllerCloseChild(){CloseChild();}
        internal void RevealControllerCard(ItemTooltipCard card)
        {
            if(card.transform.IsChildOf(_productContent)){Reveal(_productScroll,card.transform as RectTransform);Reveal(_scroll,_productViewport);}
            else Reveal(_scroll,card.transform as RectTransform);
        }
        private static void Reveal(ScrollRect scroll,RectTransform target)
        {
            if(scroll==null||target==null||scroll.viewport==null||scroll.content==null)return;
            var area=NativeInventoryPanels.BoundsIn(scroll.viewport,target);var frame=scroll.viewport.rect;float shift=area.yMax>frame.yMax?frame.yMax-area.yMax:area.yMin<frame.yMin?frame.yMin-area.yMin:0;
            var position=scroll.content.anchoredPosition;position.y=Mathf.Clamp(position.y+shift,0,Mathf.Max(0,scroll.content.rect.height-frame.height));scroll.content.anchoredPosition=position;
        }
        internal Gamer TrackingGamer{get{return _gamer;}}
        internal ItemData TrackingItem{get{return _item;}}
        internal static Vector2 Pointer{get{return CurrentPointer();}}

        internal static ItemTooltipDetails ShowIngredient(CraftIngredientNames craft,InventoryItem slot,ItemData item)
        {
            var manager=T17TooltipManager.Instance;if(manager==null)return null;
            var tooltip=manager.GetTooltip();if(tooltip==null)return null;
            try
            {
                var source=craft.TooltipRect;var gamer=craft.TrackingGamer;
                tooltip.transform.SetParent(source.parent,false);tooltip.transform.localPosition=Vector3.zero;
                tooltip.transform.localScale=source.localScale;
                if(gamer!=null&&gamer.m_PlayerObject!=null)tooltip.SetCameraBinding(gamer.m_PlayerObject.m_PlayerCameraManagerBindingID);
                tooltip.gameObject.SetActive(true);
                var view=tooltip.GetComponent<ItemTooltipDetails>();if(view==null)view=tooltip.gameObject.AddComponent<ItemTooltipDetails>();
                view.BindCore(tooltip,slot,item,gamer,null,slot.transform as RectTransform,craft);
                if(view._item==null){ReturnToPool(tooltip);return null;}
                return view;
            }
            catch(System.Exception e){ReturnToPool(tooltip);Plugin.Log.LogError("[craft ingredient tooltip] "+e);return null;}
        }
        internal bool KeepsIngredientOpen(Vector2 pointer){return _item!=null&&KeepForPointer(pointer);}
        internal void CloseIngredient(){Close();}

        private bool Initialize(T17ItemTooltip tooltip)
        {
            if(_ready)return true;
            _tooltip=tooltip;_root=transform as RectTransform;_reference=tooltip.m_ItemType!=null?tooltip.m_ItemType:tooltip.m_ItemName;
            ResolveNativeLayout();
            if(_reference==null||_root.rect.height<=0f||tooltip.m_PrimaryInputContainer==null)return false;
            _nativeRoot=new RectState(_root);_layoutVersion=QolLayoutRefresh.TooltipVersion;
            _frame=_root.rect;_typeArea=NativeInventoryPanels.BoundsIn(_root,_reference.rectTransform);
            Transform footer=tooltip.m_PrimaryInputContainer.transform;while(footer.parent!=_root&&footer.parent!=null)footer=footer.parent;
            _footer=footer as RectTransform;_footerArea=NativeInventoryPanels.BoundsIn(_root,_footer);
            _footerWasActive=_footer.gameObject.activeSelf;
            _footerLayout=new ItemTooltipFooter(tooltip,_footer);
            Rect title=NativeInventoryPanels.BoundsIn(_root,tooltip.m_ItemName.rectTransform);
            _reclaimedTypeHeight=Mathf.Max(0f,title.yMin-_typeArea.yMin);
            _typeArea=new Rect(_typeArea.xMin,title.yMin,_typeArea.width,title.height);
            _typeWasActive=tooltip.m_ItemType!=null&&tooltip.m_ItemType.gameObject.activeSelf;
            _gap=Mathf.Max(0f,_frame.yMax-title.yMax);
            for(int i=0;i<_root.childCount;i++)
            {var child=_root.GetChild(i) as RectTransform;if(child!=null)_children.Add(new Child{State=new RectState(child),Area=NativeInventoryPanels.BoundsIn(_root,child)});}
            _background=tooltip.m_ToolTipImage;
            var surface=UiFactory.Node("TE2_ItemTooltipSurface",_root);surface.transform.SetAsFirstSibling();
            var rect=surface.transform as RectTransform;rect.anchorMin=Vector2.zero;rect.anchorMax=Vector2.one;rect.offsetMin=rect.offsetMax=Vector2.zero;
            _surface=surface.AddComponent<CraftTooltipSurface>();
            _bridge=UiFactory.Node("TE2_ItemTooltipBridge",_root).transform as RectTransform;
            _bridge.SetAsFirstSibling();
            var bridgeHit=_bridge.gameObject.AddComponent<Image>();bridgeHit.color=Color.clear;bridgeHit.raycastTarget=true;
            _bridge.gameObject.SetActive(false);
            _viewport=UiFactory.Node("TE2_ItemDetails",_root).transform as RectTransform;
            _hitArea=_viewport.gameObject.AddComponent<Image>();_hitArea.color=Color.clear;
            _viewport.gameObject.AddComponent<RectMask2D>();
            _content=UiFactory.Node("Content",_viewport).transform as RectTransform;
            _content.anchorMin=new Vector2(0,1);_content.anchorMax=Vector2.one;_content.pivot=new Vector2(0,1);
            _content.anchoredPosition=Vector2.zero;
            _scroll=_viewport.gameObject.AddComponent<ScrollRect>();_scroll.viewport=_viewport;_scroll.content=_content;
            _scroll.horizontal=false;_scroll.vertical=true;_scroll.inertia=false;_scroll.movementType=ScrollRect.MovementType.Clamped;
            _scroll.scrollSensitivity=_reference.fontSize*_reference.lineSpacing;
            _scroll.onValueChanged.AddListener(Scrolled);
            _productViewport=UiFactory.Node("TE2_CraftableViewport",_content).transform as RectTransform;
            var productHit=_productViewport.gameObject.AddComponent<Image>();productHit.color=Color.clear;productHit.raycastTarget=true;
            _productViewport.gameObject.AddComponent<RectMask2D>();
            _productContent=UiFactory.Node("Products",_productViewport).transform as RectTransform;
            _productContent.anchorMin=new Vector2(0,1);_productContent.anchorMax=Vector2.one;_productContent.pivot=new Vector2(0,1);
            _productContent.anchoredPosition=Vector2.zero;
            _productScroll=_productViewport.gameObject.AddComponent<ScrollRect>();_productScroll.viewport=_productViewport;_productScroll.content=_productContent;
            _productScroll.horizontal=false;_productScroll.vertical=true;_productScroll.inertia=false;_productScroll.movementType=ScrollRect.MovementType.Clamped;
            _productScroll.onValueChanged.AddListener(Scrolled);
            _heading=Label("Craftable");_sources=Label("Sources");_materials=Label("Materials");
            _properties=UiFactory.Node("ItemProperties",_content).AddComponent<ItemPropertyPanel>();
            Localization.OnLanguageChanged+=(Localization.LocalizationEvent)LanguageChanged;
            _ready=true;return true;
        }
        private void Scrolled(Vector2 value){if(!ControllerPinned)CloseChild();}
        private Text Label(string name,Transform parent=null)
        {
            var text=UiFactory.Node(name,parent!=null?parent:_content).AddComponent<Text>();
            text.alignment=TextAnchor.UpperLeft;text.horizontalOverflow=HorizontalWrapMode.Wrap;
            text.verticalOverflow=VerticalWrapMode.Overflow;text.resizeTextForBestFit=false;text.supportRichText=false;text.raycastTarget=false;
            Style(text);return text;
        }
        private void Style(Text text)
        {text.font=_reference.font;text.fontSize=_reference.fontSize;text.fontStyle=_reference.fontStyle;text.lineSpacing=_reference.lineSpacing;text.color=_reference.color;}
        private float Height(Text text,float width)
        {return TooltipTextMeasurements.Height(text,width,_frame.height);}
        internal void Bind(T17ItemTooltip tooltip,InventoryItem owner,ItemData item,Gamer gamer)
        {
            BindCore(tooltip,owner,item,gamer,null,owner.transform as RectTransform);
            if(!IsOwner(owner)||_ownerRect==null)return;
            _nativeItem=owner.GetLinkedItem();
            var info=owner.m_TooltipInfo;var setup=owner.m_TooltipSetup;
            _nativeName=info!=null?info.Name:null;_nativeType=info!=null?info.TypeDef:null;
            _hasNativeSetup=setup!=null;
            if(setup!=null)
            {
                _nativeSetup=setup.m_DefaultContainerSetup;_nativePrimary=setup.m_PrimaryInputText;
                _nativeSecondary=setup.m_SecondaryInputText;_nativeCancel=setup.m_CancelInputText;
            }
            _nativeOwnerMatrix=owner.transform.localToWorldMatrix;_nativeOwnerBounds=_ownerRect.rect;
        }
        // Native selection refreshes must not rebuild an unchanged root and discard its descendants.
        internal bool CanReuseNative(InventoryItem owner)
        {
            if(!IsOwner(owner)||_item==null||_craftOwner!=null||!gameObject.activeInHierarchy
                ||owner.GetLinkedItem()!=_nativeItem||ItemTooltipContext.Resolve(owner)!=_gamer
                ||(!QolLayoutRefresh.Pending&&(_ownerRect.rect!=_nativeOwnerBounds||!owner.transform.localToWorldMatrix.Equals(_nativeOwnerMatrix))))return false;
            var item=owner.GetItemDataForItem();
            if(item!=_item&&(item!=null||owner.LinkedItemDataID!=_item.m_ItemDataID))return false;
            var info=owner.m_TooltipInfo;var setup=owner.m_TooltipSetup;
            return info!=null&&info.Name==_nativeName&&info.TypeDef==_nativeType
                &&(setup!=null)==_hasNativeSetup&&(setup==null||(_nativeSetup==setup.m_DefaultContainerSetup
                    &&_nativePrimary==setup.m_PrimaryInputText&&_nativeSecondary==setup.m_SecondaryInputText
                    &&_nativeCancel==setup.m_CancelInputText));
        }
        private void BindCore(T17ItemTooltip tooltip,InventoryItem owner,ItemData item,Gamer gamer,ItemTooltipDetails parent,RectTransform anchor,CraftIngredientNames craft=null)
        {
            Suspended=false;if(!Initialize(tooltip))return;
            CloseChild();RestoreLayout();
            if(_layoutVersion!=QolLayoutRefresh.TooltipVersion)RefreshNativeGeometry();
            _owner=owner;_item=item;_gamer=gamer;_parent=parent;_anchorRect=anchor;
            _initialLayout.Open(owner,item);
            _craftOwner=parent!=null?parent._craftOwner:craft;
            _ownerRect=owner.transform as RectTransform;_ownerCamera=EventCameraFor(_ownerRect);
            _anchorCamera=EventCameraFor(_anchorRect);
            _direction=_craftOwner!=null?ItemTooltipDirection.LowerRight:parent!=null?parent._direction:owner.GetComponentInParent<PlayerInventoryMenu>()!=null?ItemTooltipDirection.UpperLeft
                :owner.GetComponentInParent<DeskMenu>()!=null?ItemTooltipDirection.LowerRight:ItemTooltipDirection.Automatic;
            _scope=parent!=null?parent._scope:Safe();
            PrepareLayoutSpace();
            tooltip.SetDelegateToHoldersRewiredId(OwnerRewiredId);
            if(parent==null)
            {
                for(int i=Roots.Count-1;i>=0;i--)if(Roots[i]!=this&&(SameGamer(Roots[i]._gamer,gamer)
                    ||(Roots[i]._scope==_scope&&(Roots[i]._gamer==null||gamer==null))))Roots[i].Close();
                if(!Roots.Contains(this))Roots.Add(this);
            }
            if(parent!=null||_craftOwner!=null)
            {
                tooltip.m_ItemName.gameObject.SetActive(true);tooltip.m_ItemName.SetLocalisedTextCatchAll(item.m_ItemLocalizationTag);
                tooltip.SetTooltipBackground(item.IsContraband());
            }
            // 分类名称在正文中与对应内容一起展示，回收原先堆叠标签的高度。
            if(tooltip.m_ItemType!=null)tooltip.m_ItemType.gameObject.SetActive(false);
            var info=ItemKnowledgeCatalog.Get(item.m_ItemDataID);
            Style(_heading);Style(_sources);Style(_materials);
            _heading.text=ItemSpecificDetails.CraftHeading(item.IsComponent(),info.Products.Length);_sources.text=QolText.T("Details.SourceHeading")+info.Sources;
            var style=NativeRecipeSlotStyle.Read(owner,gamer,_root,_gap);
            _recipeStyle=style;
            float width=_typeArea.width,gapX=style!=null?style.Gap.x:_gap,gapY=style!=null?style.Gap.y:_gap;
            var size=style!=null?ItemTooltipLayout.ProductSize(style.Size,width,gapX)
                :Vector2.one*((width-_gap*(ItemTooltipLayout.Columns-1))/ItemTooltipLayout.Columns);
            float cell=size.x;
            float specificHeight=_properties.Bind(item,_reference,width),blankLine=_properties.BlankLine;
            float craftTop=specificHeight>0f?specificHeight+blankLine:0f;
            float headingHeight=Height(_heading,width),nameHeight=0f;
            for(int i=0;i<info.Products.Length;i++)
            {
                if(i>=_products.Count)
                {
                    _products.Add(CreateCard("Product_"+i,_productContent));
                }
                var product=_products[i];ConfigureCard(product,info.Products[i],info.Names[i],style);
                nameHeight=Mathf.Max(nameHeight,Height(product.Name,cell));
            }
            for(int i=info.Products.Length;i<_products.Count;i++)_products[i].Root.gameObject.SetActive(false);
            int rows=(info.Products.Length+ItemTooltipLayout.Columns-1)/ItemTooltipLayout.Columns;
            float rowHeight=size.y+_gap*.5f+nameHeight+gapY;
            float productHeight=ItemTooltipLayout.ProductHeight(info.Products.Length,rowHeight-gapY,gapY,false);
            float productVisible=ItemTooltipLayout.ProductHeight(info.Products.Length,rowHeight-gapY,gapY,true);
            float sourceTop=craftTop+headingHeight+(rows>0?_gap+productVisible:0f)+blankLine;
            float sourceHeight=Height(_sources,width),total=sourceTop+sourceHeight;
            int ingredientCount=0;_materials.text=QolText.F("Details.Materials",QolText.N("Text.UI.Craft"));_materials.gameObject.SetActive(info.Recipes.Length>0);
            float materialHeadingHeight=Height(_materials,width),materialTop=total+blankLine;
            if(info.Recipes.Length>0)total=materialTop+materialHeadingHeight+_gap;
            for(int r=0;r<info.Recipes.Length;r++)
            {
                if(r>=_recipeLabels.Count)_recipeLabels.Add(Label("Recipe_"+r));
                var caption=_recipeLabels[r];caption.gameObject.SetActive(info.Recipes.Length>1);Style(caption);caption.text=QolText.F("Details.Recipe",r+1);
                if(info.Recipes.Length>1){float h=Height(caption,width);Put(caption.rectTransform,0,-total,width,h);total+=h+_gap;}
                int start=ingredientCount;float labelHeight=0f;
                for(int i=0;i<info.Recipes[r].Length;i++)
                {
                    if(ingredientCount>=_ingredients.Count)_ingredients.Add(CreateCard("Ingredient_"+ingredientCount));
                    var card=_ingredients[ingredientCount++];ConfigureCard(card,info.Recipes[r][i],info.IngredientNames[r][i],style);
                    labelHeight=Mathf.Max(labelHeight,Height(card.Name,cell));
                }
                float ingredientRow=size.y+_gap*.5f+labelHeight+gapY;
                for(int i=0;i<ingredientCount-start;i++)PlaceCard(_ingredients[start+i],i,-total,width,size,gapX,ingredientRow,labelHeight);
                total+=((ingredientCount-start+ItemTooltipLayout.Columns-1)/ItemTooltipLayout.Columns)*ingredientRow;
            }
            for(int i=ingredientCount;i<_ingredients.Count;i++)_ingredients[i].Root.gameObject.SetActive(false);
            for(int i=info.Recipes.Length;i<_recipeLabels.Count;i++)_recipeLabels[i].gameObject.SetActive(false);
            var safe=Safe();Rect bounds=NativeInventoryPanels.ConvertRect(safe,_root,PlayerViewport.SafeBounds(safe,gamer));
            if(parent==null)_boundLayout=CaptureLayout(safe);
            _footer.gameObject.SetActive(true);
            float footerHeight=_footerLayout.Measure(_footerArea.width,_gap*.5f,_footerArea.height,gamer,parent==null&&_craftOwner==null);
            float footerExtra=footerHeight-_footerArea.height;
            float maximum=bounds.height-_frame.height+_reclaimedTypeHeight-_gap*4f-footerExtra;
            var layout=ItemTooltipLayout.Calculate(_frame,_typeArea,_footerArea,_gap,total,maximum,_reclaimedTypeHeight);
            layout.Footer.y-=footerExtra;layout.Footer.height=footerHeight;
            ResizeBottom(_frame.height+layout.AddedHeight+footerExtra);
            float shift=_root.rect.yMax-_frame.yMax;
            foreach(var child in _children)
            {Rect area=child.State.Target==_footer?layout.Footer:child.Area;area.y+=shift;NativeInventoryPanels.Place(child.State.Target,_root,area);}
            Rect details=layout.Details;details.y+=shift;NativeInventoryPanels.Place(_viewport,_root,details);
            _content.sizeDelta=new Vector2(0,total);_content.anchoredPosition=Vector2.zero;
            if(specificHeight>0f)Put(_properties.transform as RectTransform,0,0,width,specificHeight);
            Put(_heading.rectTransform,0,-craftTop,width,headingHeight);
            Put(_productViewport,0,-craftTop-headingHeight-_gap,width,productVisible);
            _productViewport.gameObject.SetActive(rows>0);
            _productContent.sizeDelta=new Vector2(0,productHeight);_productContent.anchoredPosition=Vector2.zero;
            _productScroll.enabled=rows>ItemTooltipLayout.ProductRows;_productScroll.scrollSensitivity=rowHeight;
            for(int i=0;i<info.Products.Length;i++)
            {
                PlaceCard(_products[i],i,0,width,size,gapX,rowHeight,nameHeight,_productContent);
            }
            Put(_sources.rectTransform,0,-sourceTop,width,sourceHeight);
            if(info.Recipes.Length>0)Put(_materials.rectTransform,0,-materialTop,width,materialHeadingHeight);
            _scrollable=total>layout.VisibleHeight;_hitArea.raycastTarget=true;_scroll.enabled=_scrollable;
            _viewport.gameObject.SetActive(true);
            if(_background!=null&&_background.sprite!=null)
            {
                _surface.Configure(_background,new Vector4(_typeArea.xMin-_frame.xMin,_footerArea.yMin-_frame.yMin,
                    _frame.xMax-_typeArea.xMax,_frame.yMax-_typeArea.yMin),_frame.width);
                _surface.gameObject.SetActive(true);_surface.raycastTarget=true;_background.enabled=false;
            }
            Position(safe);
            if(parent==null)_boundAnchor=PlayerViewport.InSpace(safe,_anchorRect);
        }
        private void RefreshNativeGeometry()
        {
            _nativeRoot.CopyLayoutTo(_root);
            ResolveNativeLayout();
            _frame=_root.rect;
            Rect type=NativeInventoryPanels.BoundsIn(_root,_reference.rectTransform);
            Rect title=NativeInventoryPanels.BoundsIn(_root,_tooltip.m_ItemName.rectTransform);
            _footerArea=NativeInventoryPanels.BoundsIn(_root,_footer);
            _footerLayout=new ItemTooltipFooter(_tooltip,_footer);
            _reclaimedTypeHeight=Mathf.Max(0f,title.yMin-type.yMin);
            _typeArea=new Rect(type.xMin,title.yMin,type.width,title.height);
            _gap=Mathf.Max(0f,_frame.yMax-title.yMax);
            foreach(var child in _children)if(child.State.Target!=null)
            {child.Area=NativeInventoryPanels.BoundsIn(_root,child.State.Target);child.State=new RectState(child.State.Target);}
            _layoutVersion=QolLayoutRefresh.TooltipVersion;
        }
        private void ResolveNativeLayout()
        {
            Canvas.ForceUpdateCanvases();
            LayoutRebuilder.ForceRebuildLayoutImmediate(_root);
        }
        private Transform NativeParent()
        {
            return _craftOwner!=null?_craftOwner.NativeTooltipParent:_owner.transform.parent;
        }
        private void PrepareLayoutSpace()
        {
            _nativeScale=TooltipNativeSpace.Place(_tooltip,NativeParent(),_scope,_gamer!=null?_gamer.m_PlayerObject:null);
        }
        private TooltipLayoutGeometry CaptureLayout(RectTransform safe)
        {
            var parent=NativeParent();var parentRect=parent as RectTransform;
            var layout=new TooltipLayoutGeometry{
                Parent=parent,Scope=safe,Player=_gamer,Version=QolLayoutRefresh.TooltipVersion,Font=_reference.font,
                FontSize=_reference.fontSize,LineSpacing=_reference.lineSpacing,RootWidth=_root.rect.width,
                ParentRect=parentRect!=null?parentRect.rect:new Rect(),ParentScale=parent!=null?parent.lossyScale:Vector3.one,
                SafeBounds=PlayerViewport.SafeBounds(safe,_gamer),ScopeScale=safe.lossyScale,Language=QolText.Language,
                Primary=PromptText(_tooltip.m_PrimaryInputLabel),Secondary=PromptText(_tooltip.m_SecondaryInputLabel),
                Cancel=PromptText(_tooltip.m_CancelInputLabel),Craft=_craftOwner!=null
            };
            if(_recipeStyle!=null)_recipeStyle.CaptureGeometry(ref layout);
            return layout;
        }
        private static string PromptText(T17Text label)
        {
            return label!=null&&label.gameObject.activeSelf?label.text:null;
        }
        private void SettleInitialLayout()
        {
            var safe=Safe();
            var current=CaptureLayout(safe);
            bool recipeBecameAvailable=_recipeStyle==null&&NativeRecipeSlotStyle.CanRead(NativeRecipeSlotStyle.Find(_owner,_gamer));
            if(recipeBecameAvailable||_initialLayout.NeedsLayout(_boundLayout,current))
            {
                // A new layout still needs the original native measurement and correction.
                _layoutVersion=-1;
                RefreshGeometry();
                return;
            }
            // Automatic placement still accounts for other visible slots that may have settled this frame.
            if(_direction==ItemTooltipDirection.Automatic||!_boundAnchor.Equals(PlayerViewport.InSpace(safe,_anchorRect))
                ||!_boundLayout.SafeBounds.Equals(current.SafeBounds))
                Position(safe);
        }
        private sealed class OpenLevel{internal int Item,Index=-1;internal bool Ingredient;internal float Scroll,Products;}
        internal void RefreshGeometry()
        {
            if(_item==null||_owner==null||_parent!=null)return;
            var path=new List<OpenLevel>();
            for(var view=this;view!=null&&view._item!=null;view=view._child)
            {
                var level=new OpenLevel{Item=view._item.m_ItemDataID,Scroll=view._scroll.verticalNormalizedPosition,Products=view._productScroll.verticalNormalizedPosition};
                if(view._parent!=null)
                {
                    level.Index=view._parent._products.FindIndex(p=>p.Link==view._parent._childLink);
                    if(level.Index<0){level.Ingredient=true;level.Index=view._parent._ingredients.FindIndex(p=>p.Link==view._parent._childLink);}
                }
                path.Add(level);
            }
            var owner=_owner;var item=_item;var gamer=_gamer;var craft=_craftOwner;var anchor=_anchorRect;
            bool nativeLayoutChanged=_layoutVersion!=QolLayoutRefresh.TooltipVersion;
            if(craft==null)Bind(_tooltip,owner,item,gamer);else BindCore(_tooltip,owner,item,gamer,null,anchor,craft);
            if(nativeLayoutChanged)_initialLayout.RememberLayout(_boundLayout);
            var current=this;
            for(int i=0;i<path.Count&&current!=null;i++)
            {
                current._scroll.verticalNormalizedPosition=path[i].Scroll;
                current._productScroll.verticalNormalizedPosition=path[i].Products;
                if(i+1==path.Count)break;
                ItemTooltipCard link=null;
                var next=path[i+1];var cards=next.Ingredient?current._ingredients:current._products;
                if(next.Index>=0&&next.Index<cards.Count&&cards[next.Index].Root.gameObject.activeSelf
                    &&cards[next.Index].Link.Item!=null&&cards[next.Index].Link.Item.m_ItemDataID==next.Item)link=cards[next.Index].Link;
                if(link==null)foreach(var card in current._products)if(card.Root.gameObject.activeSelf&&card.Link.Item!=null&&card.Link.Item.m_ItemDataID==path[i+1].Item){link=card.Link;break;}
                if(link==null)foreach(var card in current._ingredients)if(card.Root.gameObject.activeSelf&&card.Link.Item!=null&&card.Link.Item.m_ItemDataID==path[i+1].Item){link=card.Link;break;}
                if(link==null)break;current.OpenChild(link);current=current._child;
            }
        }
        internal static void RefreshOpenGeometry()
        {
            foreach(var view in new List<ItemTooltipDetails>(Roots))
                if(view!=null&&view.gameObject.activeInHierarchy&&view._layoutVersion!=QolLayoutRefresh.TooltipVersion)
                {try{view.RefreshGeometry();}catch(System.Exception e){Plugin.Log.LogWarning("[item layout] "+e);}}
        }
        private Product CreateCard(string name,Transform parent=null)
        {
            var root=UiFactory.Node(name,parent!=null?parent:_content).transform as RectTransform;
            var frame=UiFactory.Node("Frame",root).AddComponent<Image>();frame.raycastTarget=true;
            var link=frame.gameObject.AddComponent<ItemTooltipCard>();link.Owner=this;
            var icon=UiFactory.Node("Icon",frame.transform).AddComponent<Image>();icon.raycastTarget=false;icon.preserveAspect=true;
            var label=Label("Name",root);label.alignment=TextAnchor.UpperCenter;
            return new Product{Root=root,Frame=frame,Icon=icon,Name=label,Link=link};
        }
        private void ConfigureCard(Product card,ItemData item,string name,NativeRecipeSlotStyle style)
        {
            card.Link.SelectController(false);
            card.Root.gameObject.SetActive(true);card.Link.Item=item;
            if(style!=null)style.Apply(card.Frame,card.Icon);
            else
            {
                card.Frame.sprite=null;card.Frame.color=Color.clear;
                var rect=card.Icon.rectTransform;rect.anchorMin=Vector2.zero;rect.anchorMax=Vector2.one;rect.offsetMin=rect.offsetMax=Vector2.zero;
            }
            card.Link.ConfigureSelection(card.Frame,style!=null?style.Highlighted:null,style!=null?style.HighlightColor:Color.yellow);
            card.Icon.sprite=item.m_ItemUIImage;Style(card.Name);card.Name.text=name;
        }
        private void PlaceCard(Product card,int index,float top,float width,Vector2 size,float gapX,float rowHeight,float nameHeight,RectTransform space=null)
        {
            float inset=(width-(ItemTooltipLayout.Columns*size.x+(ItemTooltipLayout.Columns-1)*gapX))*.5f;
            float x=inset+(index%ItemTooltipLayout.Columns)*(size.x+gapX),y=top-(index/ItemTooltipLayout.Columns)*rowHeight;
            float height=size.y+_gap*.5f+nameHeight;
            NativeInventoryPanels.Place(card.Root,space!=null?space:_content,new Rect(x,y-height,size.x,height));
            NativeInventoryPanels.Place(card.Frame.rectTransform,card.Root,new Rect(0,-size.y,size.x,size.y));
            NativeInventoryPanels.Place(card.Name.rectTransform,card.Root,new Rect(0,-size.y-_gap*.5f-nameHeight,size.x,nameHeight));
        }
        internal void OpenChild(ItemTooltipCard link)
        {
            if(_item==null||link.Item==null||_owner==null)return;
            if(_child!=null&&_childLink==link)return;
            CloseChild();var manager=T17TooltipManager.Instance;if(manager==null)return;
            var tooltip=manager.GetTooltip();if(tooltip==null)return;
            try
            {
                tooltip.transform.SetParent(_root.parent,false);tooltip.transform.localPosition=Vector3.zero;tooltip.transform.localScale=_root.localScale;
                tooltip.SetDelegateToHoldersRewiredId(_owner.GetOwnersRewiredId);
                if(_gamer!=null&&_gamer.m_PlayerObject!=null)tooltip.SetCameraBinding(_gamer.m_PlayerObject.m_PlayerCameraManagerBindingID);
                tooltip.gameObject.SetActive(true);
                var view=tooltip.GetComponent<ItemTooltipDetails>();if(view==null)view=tooltip.gameObject.AddComponent<ItemTooltipDetails>();
                _child=view;_childLink=link;
                view.BindCore(tooltip,_owner,link.Item,_gamer,this,link.transform as RectTransform);
            }
            catch(System.Exception e)
            {
                ReturnToPool(tooltip);_child=null;_childLink=null;
                Plugin.Log.LogError("[nested item tooltip] "+e);
            }
        }
        private void CloseChild()
        {
            var child=_child;_child=null;_childLink=null;if(child==null)return;
            ReturnToPool(child._tooltip);
        }
        internal void CloseChildIfOutside(ItemTooltipCard link,Vector2 pointer)
        {ObservePointer(pointer);if(!ControllerPinned&&_childLink==link&&_child!=null&&!_child.KeepForPointer(pointer))CloseChild();}
        private static void ReturnToPool(T17ItemTooltip tooltip)
        {
            if(tooltip==null)return;
            var manager=T17TooltipManager.Instance;
            if(manager!=null)manager.ReleaseTooltip(tooltip);
            else{var view=tooltip.GetComponent<ItemTooltipDetails>();if(view!=null)view.Release();}
            tooltip.gameObject.SetActive(false);
            // 原生管理器只在 LateUpdate 回收仍激活的对象。主动关闭的子提示框需同时归还父节点，
            // 避免跟随菜单销毁，造成原生固定大小的提示框池逐渐耗尽。
            if(manager!=null)tooltip.transform.SetParent(manager.transform,true);
        }
        private void Put(RectTransform rect,float x,float top,float width,float height)
        {NativeInventoryPanels.Place(rect,_content,new Rect(x,top-height,width,height));}
        private RectTransform Safe()
        {
            for(Transform t=_root.parent;t!=null;t=t.parent)if(t.name=="SafeZone"&&t is RectTransform)return t as RectTransform;
            var canvas=_root.GetComponentInParent<Canvas>();return canvas!=null?canvas.rootCanvas.transform as RectTransform:_root.parent as RectTransform;
        }
        internal static Camera EventCameraFor(RectTransform rect)
        {
            var canvas=rect.GetComponentInParent<Canvas>();if(canvas==null)return null;
            var raycaster=canvas.GetComponent<GraphicRaycaster>();
            if(raycaster==null&&canvas!=canvas.rootCanvas)raycaster=canvas.rootCanvas.GetComponent<GraphicRaycaster>();
            return raycaster!=null?raycaster.eventCamera:ItemTrackingInput.CameraFor(rect);
        }
        private void Position(RectTransform safe)
        {
            // 移出工作台/背包内部层级，成为同一 SafeZone 下位于菜单之后的浮层。
            // 保留世界缩放，避免分屏或不同 Canvas 缩放下改变文字、格子的实际尺寸。
            if(_root.parent!=safe)_root.SetParent(safe,true);
            _tooltipCamera=EventCameraFor(_root);
            var element=_root.GetComponent<LayoutElement>();if(element!=null)element.ignoreLayout=true;
            _root.SetAsLastSibling();
            PlayerViewport.FitTooltip(_root,safe,_gamer,_nativeScale);
            Rect safeBounds=PlayerViewport.SafeBounds(safe,_gamer);
            Rect tip=NativeInventoryPanels.BoundsIn(safe,_root),item=PlayerViewport.InSpace(safe,_anchorRect);
            _obstacles.Clear();
            if(_direction==ItemTooltipDirection.Automatic&&_parent!=null)
            {
                _obstacles.AddRange(_parent._obstacles);
                _obstacles.Add(NativeInventoryPanels.BoundsIn(safe,_parent._root));
                _obstacles.Add(PlayerViewport.InSpace(safe,_ownerRect));
            }
            else if(_direction==ItemTooltipDirection.Automatic&&_craftOwner!=null)
                _obstacles.Add(NativeInventoryPanels.BoundsIn(safe,_craftOwner.TooltipRect));
            else if(_direction==ItemTooltipDirection.Automatic)foreach(var slot in safe.GetComponentsInChildren<InventoryItem>(false))
            {
                if(slot==_owner||!slot.isActiveAndEnabled)continue;
                Rect areaOfSlot=NativeInventoryPanels.BoundsIn(safe,slot.transform as RectTransform);
                if(areaOfSlot.width>0f&&areaOfSlot.height>0f&&areaOfSlot.Overlaps(safeBounds))_obstacles.Add(areaOfSlot);
            }
            var area=_craftOwner!=null&&_parent==null?ItemTooltipPlacement.FromCraftIngredient(safeBounds,item,tip.size)
                :_direction==ItemTooltipDirection.Automatic?ItemTooltipPlacement.Calculate(safeBounds,item,tip.size,Vector2.zero,_obstacles)
                :ItemTooltipPlacement.Fixed(safeBounds,item,tip.size,_direction);
            var offset=area.position-tip.position;
            if(offset.sqrMagnitude>0f)_root.position+=safe.TransformVector(new Vector3(offset.x,offset.y,0));
            _transferAnchor=PlayerViewport.InSpace(_root,_anchorRect);
            _transferPadding=Mathf.Min(_gap,_transferAnchor.height*ItemTooltipPlacement.Overlap*ItemTooltipPlacement.Overlap);
            Rect bridge=_parent!=null||_craftOwner!=null?ItemTooltipPlacement.ActualHitBounds(_transferAnchor,_root.rect,_transferPadding)
                :ItemTooltipPlacement.PredictionRegion(_transferAnchor,_root.rect,_direction,_transferPadding);
            bool connect=bridge.width>0f&&bridge.height>0f;
            _bridge.gameObject.SetActive(connect);
            if(connect)NativeInventoryPanels.Place(_bridge,_root,bridge);
            Vector2 pointer;
            if(RectTransformUtility.ScreenPointToLocalPointInRectangle(_root,CurrentPointer(),_tooltipCamera,out pointer))_transition.Reset(pointer);
            InvalidateClaim();
        }
        public bool IsRaycastLocationValid(Vector2 screenPoint,Camera eventCamera)
        {
            ObservePointer(screenPoint);
            // 提示框接收悬停和滚动，但原物品与父级材料格始终穿透，避免进入/离开反复触发。
            return _ownerRect!=null&&!RectTransformUtility.RectangleContainsScreenPoint(_ownerRect,screenPoint,_ownerCamera)
                &&(_anchorRect==null||!RectTransformUtility.RectangleContainsScreenPoint(_anchorRect,screenPoint,_anchorCamera))
                &&Contains(screenPoint);
        }
        private void ResizeBottom(float height)
        {
            var before=_root.TransformPoint(new Vector3(0,_root.rect.yMin,0));
            _root.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical,height);
            _root.position+=before-_root.TransformPoint(new Vector3(0,_root.rect.yMin,0));
        }
        internal void RestoreLayout()
        {
            if(!_ready)return;_footerLayout.Restore();ResizeBottom(_frame.height);
            foreach(var child in _children)if(child.State.Target!=null)child.State.CopyLayoutTo(child.State.Target);
            _viewport.gameObject.SetActive(false);_surface.gameObject.SetActive(false);if(_background!=null)_background.enabled=true;
            _bridge.gameObject.SetActive(false);
            _footer.gameObject.SetActive(_footerWasActive);
            if(_tooltip.m_ItemType!=null)_tooltip.m_ItemType.gameObject.SetActive(_typeWasActive);
            InvalidateClaim();
        }
        internal void Release()
        {
            _initialLayout.Reset();
            CloseChild();Roots.Remove(this);RestoreLayout();
            if(_craftOwner!=null)_craftOwner.IngredientClosed(this);
            if(_parent!=null&&_parent._child==this){_parent._child=null;_parent._childLink=null;}
            _parent=null;_scope=null;_anchorRect=null;_owner=null;_ownerRect=null;_ownerCamera=null;_anchorCamera=null;_tooltipCamera=null;_item=null;_gamer=null;_nativeItem=null;_obstacles.Clear();Suspended=false;
            _craftOwner=null;_recipeStyle=null;ControllerPinned=false;
            InvalidateClaim();
        }
        internal void Stop()
        {
            Release();
            if(_footerLayout!=null)_footerLayout.Destroy();
            if(_surface!=null)UnityEngine.Object.DestroyImmediate(_surface.gameObject);
            if(_viewport!=null)UnityEngine.Object.DestroyImmediate(_viewport.gameObject);
            if(_productViewport!=null)UnityEngine.Object.DestroyImmediate(_productViewport.gameObject);
            if(_bridge!=null)UnityEngine.Object.DestroyImmediate(_bridge.gameObject);
        }
        internal bool IsOwner(InventoryItem owner){return _parent==null&&_owner==owner&&!Suspended;}
        private bool UsesMouse()
        {
            return _gamer!=null?!T17RewiredStandaloneInputModule.IsControllerDrivingInput(_gamer):Cursor.visible;
        }
        private int OwnerRewiredId(){return _gamer!=null&&_gamer.m_RewiredPlayer!=null?_gamer.m_RewiredPlayer.id:0;}
        internal bool KeepOnNativeHide()
        {
            if(ControllerPinned&&!_forceClose&&_owner!=null&&_owner.isActiveAndEnabled)return true;
            if(_forceClose||_parent!=null||_owner==null||!_owner.isActiveAndEnabled
                ||(!UsesMouse()&&_pointerFrame!=Time.frameCount))return false;
            var data=_owner.GetItemDataForItem();
            if(data!=_item&&_owner.LinkedItemDataID!=_item.m_ItemDataID)return false;
            return KeepForPointer(CurrentPointer());
        }
        private bool Contains(Vector2 pointer)
        {
            if(_root==null||!gameObject.activeInHierarchy)return false;
            Vector2 local;
            return RectTransformUtility.ScreenPointToLocalPointInRectangle(_root,pointer,_tooltipCamera,out local)
                &&_transition.Keep(_transferAnchor,_root.rect,_direction,local,_transferPadding,Time.frameCount,_parent!=null||_craftOwner!=null)
                &&!_transferAnchor.Contains(local);
        }
        private bool ContainsBranch(Vector2 pointer)
        {return Contains(pointer)||(_child!=null&&_child.ContainsBranch(pointer));}
        private bool KeepForPointer(Vector2 pointer)
        {return ContainsBranch(pointer)||(_anchorRect!=null&&RectTransformUtility.RectangleContainsScreenPoint(_anchorRect,pointer,_anchorCamera));}
        private void Prune(Vector2 pointer)
        {
            if(!KeepForPointer(pointer)){Close();return;}
            if(_child!=null)_child.Prune(pointer);
        }
        internal static bool BlocksInventoryHover(InventoryItem candidate)
        {
            var root=ClaimAt(CurrentPointer());
            return (root!=null&&root._owner!=candidate&&root.UsesMouse())||CraftIngredientNames.BlocksInventoryHit(candidate,CurrentPointer());
        }
        internal static bool ClaimsPointerFor(Gamer gamer)
        {var root=ClaimAt(CurrentPointer());return root!=null&&root.UsesMouse()&&SameGamer(root._gamer,gamer);}
        internal static bool BlocksInventoryHit(InventoryItem candidate,Vector2 pointer)
        {
            ObservePointer(pointer);var root=ClaimAt(pointer);
            return (root!=null&&root._owner!=candidate)||CraftIngredientNames.BlocksInventoryHit(candidate,pointer);
        }
        internal static void ObservePointer(Vector2 pointer)
        {_pointer=pointer;_pointerFrame=Time.frameCount;}
        private static Vector2 CurrentPointer()
        {return _pointerFrame==Time.frameCount?_pointer:(Vector2)Input.mousePosition;}
        private static void InvalidateClaim()
        {unchecked{_geometryRevision++;}_claimedRoot=null;}
        private static bool SameGamer(Gamer a,Gamer b)
        {return a==b||(a!=null&&b!=null&&a.m_RewiredPlayer!=null&&b.m_RewiredPlayer!=null&&a.m_RewiredPlayer.id==b.m_RewiredPlayer.id);}
        private static ItemTooltipDetails ClaimAt(Vector2 pointer)
        {
            // 同帧、同鼠标位置与同一提示链只计算一次，供所有被覆盖的格子共用。
            int frame=Time.frameCount;
            if(_claimFrame==frame&&_claimRevision==_geometryRevision&&_claimPoint==pointer)return _claimedRoot;
            _claimFrame=frame;_claimRevision=_geometryRevision;_claimPoint=pointer;_claimedRoot=null;
            for(int i=Roots.Count-1;i>=0;i--)
                if(Roots[i]!=null&&Roots[i].ContainsBranch(pointer)){_claimedRoot=Roots[i];break;}
            return _claimedRoot;
        }
        private void Close()
        {
            if(_parent!=null){_parent.CloseChild();return;}
            if(_owner!=null&&ItemTooltipPatches.Owns(_owner,_tooltip))
            {_forceClose=true;try{_owner.HideToolTip(null);}finally{_forceClose=false;}}
            else ReturnToPool(_tooltip);
        }
        private void LateUpdate()
        {
            if(_item==null)return;
            if(QolLayoutRefresh.Pending)return;
            if(_owner==null||!_owner.isActiveAndEnabled){Close();return;}
            if(_parent==null&&_initialLayout.Reconcile(SettleInitialLayout))return;
            if(_footerLayout.DeviceChanged(_gamer)){BindCore(_tooltip,_owner,_item,_gamer,_parent,_anchorRect,_craftOwner);return;}
            if(_parent!=null)return;
            if(_layoutVersion!=QolLayoutRefresh.TooltipVersion)RefreshGeometry();
            if(!UsesMouse()){if(!ControllerPinned)CloseChild();return;}
            Vector2 pointer=CurrentPointer();
            Prune(pointer);
        }
        private void LanguageChanged(){if(_item!=null&&gameObject.activeInHierarchy)BindCore(_tooltip,_owner,_item,_gamer,_parent,_anchorRect,_craftOwner);}
        private void OnDestroy(){CloseChild();Roots.Remove(this);Localization.OnLanguageChanged-=(Localization.LocalizationEvent)LanguageChanged;}
    }
}
