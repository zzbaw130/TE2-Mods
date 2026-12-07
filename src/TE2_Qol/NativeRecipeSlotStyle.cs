using UnityEngine;
using UnityEngine.UI;

namespace TE2_Qol
{
    // 仅复制图形属性和几何信息，不克隆 InventoryItem / 按钮及其事件。
    internal sealed class NativeRecipeSlotStyle
    {
        internal Image Background,Content;
        internal Sprite Border;
        internal Sprite Highlighted;
        internal Color HighlightColor;
        internal Rect ContentArea;
        internal Vector2 Size,Gap;
        private T17GridLayoutGroup _nativeGrid;
        private GridLayoutGroup _grid;

        internal static NativeRecipeSlotStyle Read(InventoryItem owner,Gamer gamer,RectTransform target,float fallbackGap)
        {
            var slot=Find(owner,gamer);
            var background=BackgroundFor(slot);
            if(background==null)return null;
            var rect=background.rectTransform;
            var result=new NativeRecipeSlotStyle{Background=background,Content=slot.m_ContentObject};
            var button=slot.InteractableElement;result.Highlighted=button!=null?button.spriteState.highlightedSprite:null;
            result.HighlightColor=button!=null&&button.transition==Selectable.Transition.ColorTint?button.colors.highlightedColor*button.colors.colorMultiplier:Color.white;
            if(result.Highlighted==null&&result.HighlightColor==Color.white)result.HighlightColor=Color.yellow;
            result.Border=slot.m_ButtonSpriteVariations!=null&&slot.m_ButtonSpriteVariations.Length>0
                ?slot.m_ButtonSpriteVariations[0]:background.sprite;
            result.Size=NativeInventoryPanels.BoundsIn(target,rect).size;
            Rect icon=NativeInventoryPanels.BoundsIn(rect,slot.m_ContentObject.rectTransform),bounds=rect.rect;
            result.ContentArea=new Rect((icon.xMin-bounds.xMin)/bounds.width,(icon.yMin-bounds.yMin)/bounds.height,
                icon.width/bounds.width,icon.height/bounds.height);
            Vector2 spacing=new Vector2(fallbackGap,fallbackGap);Transform gridTransform=null;
            for(var node=slot.transform.parent;node!=null;node=node.parent)
            {
                var t17=node.GetComponent<T17GridLayoutGroup>();
                if(t17!=null){result._nativeGrid=t17;spacing=t17.spacing;gridTransform=t17.transform;break;}
                var grid=node.GetComponent<GridLayoutGroup>();
                if(grid!=null){result._grid=grid;spacing=grid.spacing;gridTransform=grid.transform;break;}
            }
            result.Gap=gridTransform!=null?new Vector2(
                Mathf.Abs(target.InverseTransformVector(gridTransform.TransformVector(new Vector3(spacing.x,0,0))).x),
                Mathf.Abs(target.InverseTransformVector(gridTransform.TransformVector(new Vector3(0,spacing.y,0))).y)):spacing;
            return result;
        }

        internal void CaptureGeometry(ref TooltipLayoutGeometry geometry)
        {
            if(Background==null)return;
            var rect=Background.rectTransform;
            geometry.RecipeSlot=rect;
            geometry.RecipeRect=rect.rect;
            geometry.RecipeScale=rect.lossyScale;
            Vector2 gap;Vector3 scale;
            if(_nativeGrid!=null){gap=_nativeGrid.spacing;scale=_nativeGrid.transform.lossyScale;}
            else if(_grid!=null){gap=_grid.spacing;scale=_grid.transform.lossyScale;}
            else return;
            geometry.RecipeGap=new Vector2(gap.x*scale.x,gap.y*scale.y);
        }

        internal static bool CanRead(InventoryItem slot){return BackgroundFor(slot)!=null;}
        private static T17Image BackgroundFor(InventoryItem slot)
        {
            if(slot==null||slot.m_ContentObject==null)return null;
            var rect=slot.transform as RectTransform;
            return rect!=null&&rect.rect.width>0f&&rect.rect.height>0f?slot.GetComponent<T17Image>():null;
        }
        internal static InventoryItem Find(InventoryItem owner,Gamer gamer)
        {
            var slot=Find(owner.transform);
            if(slot!=null||gamer==null||gamer.m_PlayerObject==null||InGameMenuFlow.Instance==null)return slot;
            var inventory=InGameMenuFlow.Instance.GetInventoryMenu(gamer.m_PlayerObject.m_PlayerCameraManagerBindingID);
            return inventory!=null?Find(inventory.transform):null;
        }
        private static InventoryItem Find(Transform scope)
        {
            for(var node=scope;node!=null;node=node.parent)
            {
                var crafting=node.Find("MainPanel/PanelBacker/MenuBody/Crafting");
                if(crafting==null)continue;
                var menu=crafting.GetComponent<CraftingMenu>();
                if(menu!=null&&menu.m_RecipeSlotsParent!=null)return menu.m_RecipeSlotsParent.GetComponentInChildren<InventoryItem>(true);
            }
            return null;
        }
        internal void Apply(Image frame,Image icon)
        {
            frame.sprite=Border;frame.overrideSprite=null;frame.material=Background.material;frame.type=Background.type;
            frame.color=Color.white;frame.preserveAspect=Background.preserveAspect;frame.fillCenter=Background.fillCenter;
            icon.material=Content.material;icon.type=Content.type;icon.preserveAspect=Content.preserveAspect;
            var rect=icon.rectTransform;rect.anchorMin=new Vector2(ContentArea.xMin,ContentArea.yMin);
            rect.anchorMax=new Vector2(ContentArea.xMax,ContentArea.yMax);rect.offsetMin=rect.offsetMax=Vector2.zero;
        }
    }
}
