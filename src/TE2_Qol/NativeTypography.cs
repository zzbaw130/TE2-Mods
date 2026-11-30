using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
namespace TE2_Qol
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
    internal static class DeskTitleText
    {
        private static readonly Dictionary<T17Text,TextStyleState> Styles=new Dictionary<T17Text,TextStyleState>();
        internal static void Capture(DeskMenu desk)
        {
            var text=desk.m_MenuBody!=null?desk.m_MenuBody.m_MenuTitle:null;
            if(text!=null&&!Styles.ContainsKey(text))Styles[text]=new TextStyleState(text);
        }
        internal static void Apply(DeskMenu desk,string value)
        {
            Capture(desk);var text=desk.m_MenuBody!=null?desk.m_MenuBody.m_MenuTitle:null;
            if(text==null)return;
            text.SetNonLocalizedText(value);text.alignment=TextAnchor.MiddleCenter;
            NativeTypography.Fit(text,Styles[text].FontSize,false);
        }
        internal static void Restore(DeskMenu desk)
        {
            var text=desk.m_MenuBody!=null?desk.m_MenuBody.m_MenuTitle:null;
            TextStyleState state;if(text!=null&&Styles.TryGetValue(text,out state))state.Restore();
        }
    }
}
