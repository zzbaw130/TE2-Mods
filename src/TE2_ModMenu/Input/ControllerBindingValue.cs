using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace TE2_ModMenu
{
    // The native value Text spans the row and is right aligned. A glyph must
    // anchor to its right edge, and replace the key name rather than overlay it.
    internal sealed class ControllerBindingValue:MonoBehaviour
    {
        internal sealed class Part {internal string Text;internal Sprite Glyph;}
        private readonly List<Image> _images=new List<Image>();
        internal static void Show(T17Text text,IList<Part> parts)
        {
            var view=text.GetComponent<ControllerBindingValue>();if(view==null)view=text.gameObject.AddComponent<ControllerBindingValue>();
            var labels=new List<string>();foreach(var part in parts)if(part.Glyph==null&&!labels.Contains(part.Text))labels.Add(part.Text);
            text.alignment=TextAnchor.MiddleRight;text.SetNonLocalizedText(string.Join(" / ",labels.ToArray()),false);
            float gap=text.fontSize*0.3f,offset=labels.Count>0?text.preferredWidth+gap:0,size=text.fontSize*1.35f;int count=0;
            for(int i=parts.Count-1;i>=0;i--){
                var part=parts[i];if(part.Glyph==null)continue;
                if(count==view._images.Count){var go=new GameObject("ControllerBindingGlyph",typeof(RectTransform),typeof(Image));go.transform.SetParent(text.transform,false);var image=go.GetComponent<Image>();image.raycastTarget=false;image.preserveAspect=true;view._images.Add(image);}
                var glyph=view._images[count++];glyph.sprite=part.Glyph;glyph.gameObject.SetActive(true);
                float width=size*part.Glyph.rect.width/Mathf.Max(1,part.Glyph.rect.height);var rect=glyph.rectTransform;
                rect.anchorMin=rect.anchorMax=new Vector2(1,0.5f);rect.pivot=new Vector2(1,0.5f);rect.anchoredPosition=new Vector2(-offset,0);rect.sizeDelta=new Vector2(width,size);offset+=width+gap;
            }
            for(int i=count;i<view._images.Count;i++)view._images[i].gameObject.SetActive(false);
        }
    }
}
