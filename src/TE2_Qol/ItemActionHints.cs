using TE2_ModMenu;
using UnityEngine;

namespace TE2_Qol
{
    // Additional rows live separately from the game's action legends.
    internal sealed class ItemActionHints
    {
        private readonly RectTransform _root;
        private readonly T17Text _reference;
        private readonly T17Text[] _labels=new T17Text[2];
        private Gamer _gamer;private bool _controller;
        internal ItemActionHints(RectTransform parent,T17Text reference)
        {
            _reference=reference;
            var existing=parent.Find("TE2_ItemActionHints");
            _root=existing!=null?existing as RectTransform:UiFactory.Node("TE2_ItemActionHints",parent).transform as RectTransform;
            for(int i=0;i<_labels.Length;i++){
                var child=_root.Find(i.ToString());var go=child!=null?child.gameObject:UiFactory.Node(i.ToString(),_root);
                // Native serialized texts have this list; fresh runtime labels
                // must initialize it before T17Text.OnEnable reads Count.
                go.SetActive(false);
                var text=UiFactory.Text(go,reference.font,string.Empty,reference.fontSize,reference.color,TextAnchor.UpperLeft);
                if(text.m_PlatformOverrides==null)text.m_PlatformOverrides=new System.Collections.Generic.List<T17Text.PlatformOverride>();
                text.fontStyle=reference.fontStyle;text.lineSpacing=reference.lineSpacing;
                text.horizontalOverflow=HorizontalWrapMode.Wrap;text.verticalOverflow=VerticalWrapMode.Overflow;
                text.SetGetRewiredIndexDelegate(delegate{return _gamer!=null&&_gamer.m_RewiredPlayer!=null?_gamer.m_RewiredPlayer.id:0;});
                _labels[i]=text;
            }
            Hide();
        }
        internal bool DeviceChanged(Gamer gamer)
        {return _controller!=Controller(gamer);}
        private static bool Controller(Gamer gamer)
        {return gamer!=null&&gamer.m_RewiredPlayer!=null&&InputApi.IsController(gamer.m_RewiredPlayer);}
        internal float Measure(Gamer gamer,float width,float gap)
        {
            _gamer=gamer;_controller=Controller(gamer);_root.gameObject.SetActive(true);
            float top=0;
            for(int i=0;i<_labels.Length;i++){
                var text=_labels[i];bool show=i==0||_controller;text.gameObject.SetActive(show);if(!show)continue;
                text.font=_reference.font;text.fontSize=_reference.fontSize;text.fontStyle=_reference.fontStyle;
                text.lineSpacing=_reference.lineSpacing;text.color=_reference.color;
                PromptApi.SetText(text,PromptApi.Action(Plugin.Id,i==0?"TrackItem":"EnterTooltip")+" "+(i==0?QolText.T("Hints.TrackItem"):"Tooltip"));
                foreach(var image in text.m_ImagesAttached)if(image.ImageObj!=null)image.ImageObj.raycastTarget=false;
                float height=ItemPromptLayout.Height(text,width);
                ItemPromptLayout.PlaceLabel(text.rectTransform,width,height,top);top+=height+gap;
            }
            float total=top>0?top-gap:0;_root.sizeDelta=new Vector2(width,total);return total;
        }
        internal void Place(float x,float top)
        {_root.anchorMin=_root.anchorMax=_root.pivot=Vector2.up;_root.anchoredPosition=new Vector2(x,-top);}
        internal void Hide(){if(_root!=null)_root.gameObject.SetActive(false);}
        internal void Destroy(){if(_root!=null)Object.DestroyImmediate(_root.gameObject);}
    }
}
