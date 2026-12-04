using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
namespace TE2_Qol
{
    // 只借用工作台格子的皮肤及内部锚点，不替换背包的组件、物品和交互绑定。
    internal sealed class DeskSlotAppearance
    {
        private readonly InventoryItem _slot;
        private readonly Sprite _sprite;
        private readonly Sprite[] _variations;
        private readonly Image.Type _type;
        private readonly bool _preserveAspect;
        private readonly SpriteState _buttonSprites;
        private readonly List<RectState> _children=new List<RectState>();
        internal DeskSlotAppearance(InventoryItem slot)
        {
            _slot=slot;var image=slot.GetComponent<T17Image>();
            _sprite=image.sprite;_type=image.type;_preserveAspect=image.preserveAspect;
            _variations=slot.m_ButtonSpriteVariations;
            _buttonSprites=slot.InteractableElement.spriteState;
            foreach(var name in new[]{"Content","DurabilityText","Smoke"})
            {
                var child=slot.transform.Find(name) as RectTransform;
                if(child!=null)_children.Add(new RectState(child));
            }
        }
        internal void ApplyTo(InventoryItem target)
        {
            var image=target.GetComponent<T17Image>();
            image.sprite=_variations!=null&&_variations.Length>0?_variations[0]:_sprite;
            image.overrideSprite=null;image.type=_type;image.preserveAspect=_preserveAspect;
            target.m_ButtonSpriteVariations=_variations;target.InteractableElement.spriteState=_buttonSprites;
            foreach(var state in _children)
            {
                var child=target.transform.Find(state.Target.name) as RectTransform;
                if(child!=null)state.CopyLayoutTo(child);
            }
        }
        internal void Restore()
        {
            if(_slot==null)return;
            var image=_slot.GetComponent<T17Image>();
            image.sprite=_sprite;image.overrideSprite=null;image.type=_type;image.preserveAspect=_preserveAspect;
            _slot.m_ButtonSpriteVariations=_variations;_slot.InteractableElement.spriteState=_buttonSprites;
            foreach(var state in _children)state.Restore();
        }
    }
}
