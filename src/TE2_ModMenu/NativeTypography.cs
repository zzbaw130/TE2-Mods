using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
namespace TE2_ModMenu
{
    internal sealed class TextStyleState
    {
        private readonly T17Text _text;
        internal readonly int FontSize;
        private readonly int _min,_max;
        private readonly bool _fit;
        private readonly HorizontalWrapMode _horizontal;
        private readonly VerticalWrapMode _vertical;
        private readonly TextAnchor _alignment;
        internal TextStyleState(T17Text text)
        {
            _text=text;FontSize=text.fontSize;_min=text.resizeTextMinSize;_max=text.resizeTextMaxSize;
            _fit=text.resizeTextForBestFit;_horizontal=text.horizontalOverflow;_vertical=text.verticalOverflow;_alignment=text.alignment;
        }
        internal void Restore()
        {
            if(_text==null)return;
            _text.resizeTextForBestFit=_fit;_text.resizeTextMinSize=_min;_text.resizeTextMaxSize=_max;
            _text.fontSize=FontSize;_text.horizontalOverflow=_horizontal;_text.verticalOverflow=_vertical;_text.alignment=_alignment;
        }
    }
    internal static class NativeTypography
    {
        internal static void Fit(T17Text text,int nativeSize,bool wrap)
        {
            if(text==null||text.font==null)return;
            var area=text.rectTransform.rect.size;if(area.x<=0||area.y<=0)return;
            // T17Text 的自动 best-fit 会继续减小字体，甚至低于它声明的最小字号。
            text.resizeTextForBestFit=false;
            text.horizontalOverflow=wrap?HorizontalWrapMode.Wrap:HorizontalWrapMode.Overflow;
            text.verticalOverflow=VerticalWrapMode.Overflow;
            int chosen=TextLayoutMath.FitFont(nativeSize,area,wrap,delegate(int size)
            {
                text.fontSize=size;
                var settings=text.GetGenerationSettings(area);settings.resizeTextForBestFit=false;
                float width=text.cachedTextGeneratorForLayout.GetPreferredWidth(text.text,settings)/text.pixelsPerUnit;
                float height=text.cachedTextGeneratorForLayout.GetPreferredHeight(text.text,settings)/text.pixelsPerUnit;
                return new Vector2(width,height);
            });
            text.fontSize=chosen;
            text.SetVerticesDirty();
        }
    }
    internal static class ShrinkDialogText
    {
        private sealed class State
        {
            internal RectState Rect;
            internal TextStyleState Style;
            internal int Font;
            internal Rect Area;
            internal Rect LastParent;
            internal int LastFont;
            internal string LastText;
        }
        private static readonly Dictionary<T17DialogBox,State> States=new Dictionary<T17DialogBox,State>();
        internal static void Configure(T17DialogBox dialog,int referenceFont)
        {
            var text=dialog.m_Message;if(text==null)return;
            var root=text.rectTransform.parent as RectTransform;
            Rect message=MenuGeometry.BoundsIn(root,text.rectTransform);
            Rect title=MenuGeometry.BoundsIn(root,dialog.m_Title.rectTransform);
            Rect yes=MenuGeometry.BoundsIn(root,dialog.m_ConfirmButton.transform as RectTransform);
            Rect no=MenuGeometry.BoundsIn(root,dialog.m_DeclineButton.transform as RectTransform);
            Rect? icon=dialog.m_ImageObject!=null?(Rect?)MenuGeometry.BoundsIn(root,dialog.m_ImageObject.rectTransform):null;
            var area=TextLayoutMath.DialogArea(message,title,yes,no,icon);
            var bounds=root.rect;
            area=new Rect((area.xMin-bounds.xMin)/bounds.width,(area.yMin-bounds.yMin)/bounds.height,
                area.width/bounds.width,area.height/bounds.height);
            States[dialog]=new State{Rect=new RectState(text.rectTransform),Style=new TextStyleState(text),Font=referenceFont,Area=area};
            Refresh(dialog);
        }
        internal static void Refresh(T17DialogBox dialog)
        {
            State state;if(!States.TryGetValue(dialog,out state))return;
            var text=dialog.m_Message;var root=text.rectTransform.parent as RectTransform;
            var bounds=root.rect;
            if(state.LastFont==text.fontSize&&state.LastText==text.text&&!text.resizeTextForBestFit
                &&MenuGeometry.Same(bounds,state.LastParent))return;
            var area=new Rect(bounds.xMin+state.Area.xMin*bounds.width,bounds.yMin+state.Area.yMin*bounds.height,
                state.Area.width*bounds.width,state.Area.height*bounds.height);
            MenuGeometry.Place(text.rectTransform,root,area);
            text.alignment=TextAnchor.MiddleLeft;
            NativeTypography.Fit(text,state.Font,true);
            state.LastFont=text.fontSize;state.LastText=text.text;state.LastParent=bounds;
        }
        internal static void Restore(T17DialogBox dialog)
        {
            State state;if(!States.TryGetValue(dialog,out state))return;
            state.Rect.Restore();state.Style.Restore();States.Remove(dialog);
        }
    }
}
