using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using UnityEngine;

namespace TE2_Qol
{
    // A scoped footer fitter. Measure the already resolved key names/inline quads,
    // not the longer [IN=...] template, and shrink glyphs with the surrounding text.
    internal sealed class MapLegendFit:MonoBehaviour
    {
        private static readonly FieldInfo Markup=AccessTools.Field(typeof(T17Text),"m_MarkedUpString"),PcSize=AccessTools.Field(typeof(T17Text),"m_bCurrentSizePCKey");
        private sealed class Glyph {internal int Native,Applied;}
        private readonly Dictionary<T17Text.ImageData,Glyph> _glyphs=new Dictionary<T17Text.ImageData,Glyph>();
        private readonly List<T17Text.ImageData> _stale=new List<T17Text.ImageData>();
        private T17Text _text;private TextStyleState _style;private int _nativeFont;
        private string _source,_scaled;private Vector2 _area;private Font _font;private float _pixelsPerUnit;private bool _richText;
        private int _baseFont,_chosen,_width,_height;private bool _dirty=true,_restoring,_active;
        internal static MapLegendFit Get(T17Text text)
        {
            var view=text.GetComponent<MapLegendFit>();if(view!=null)return view;
            view=text.gameObject.AddComponent<MapLegendFit>();view._text=text;view._style=new TextStyleState(text);
            view._nativeFont=text.resizeTextForBestFit?Mathf.Max(1,text.resizeTextMaxSize):Mathf.Max(1,text.fontSize);return view;
        }
        private int PreferredFont {get{return _text.m_UsePCKeySizeOverride&&(bool)PcSize.GetValue(_text)?Mathf.Max(1,_text.m_PCKeySizeOverride):_nativeFont;}}
        internal void BeforeParse()
        {
            if(_restoring)return;_active=true;RestoreGlyphs();
            // Avoid compounding the previous shrink when native markup refreshes.
            _text.resizeTextForBestFit=false;_text.fontSize=PreferredFont;
        }
        private void RestoreGlyphs()
        {foreach(var pair in _glyphs)if(pair.Key.Size==pair.Value.Applied)pair.Key.Size=pair.Value.Native;}
        internal void Parsed()
        {
            if(_restoring||_text==null)return;string source=Markup.GetValue(_text) as string;if(source==null)return;
            var area=Available();if(area.x<=0||area.y<=0)return;int native=PreferredFont;
            float pixels=_text.pixelsPerUnit;
            if(_dirty||_source!=source||_baseFont!=native||(_area-area).sqrMagnitude>.01f||_font!=_text.font||!Mathf.Approximately(_pixelsPerUnit,pixels)||_richText!=_text.supportRichText){
                _source=source;_baseFont=native;_area=area;_font=_text.font;_pixelsPerUnit=pixels;_richText=_text.supportRichText;
                _text.horizontalOverflow=HorizontalWrapMode.Overflow;_text.verticalOverflow=VerticalWrapMode.Overflow;
                _chosen=MapLegendLayout.Fit(native,area,delegate(int size){_text.fontSize=size;},delegate(int size){
                    var settings=_text.GetGenerationSettings(area);settings.resizeTextForBestFit=false;
                    string rendered=MapLegendLayout.ScaleMarkup(source,native,size);
                    return new Vector2(_text.cachedTextGeneratorForLayout.GetPreferredWidth(rendered,settings)/_text.pixelsPerUnit,
                        _text.cachedTextGeneratorForLayout.GetPreferredHeight(rendered,settings)/_text.pixelsPerUnit);
                });
                _scaled=MapLegendLayout.ScaleMarkup(source,native,_chosen);_dirty=false;
            }
            _width=Screen.width;_height=Screen.height;_text.resizeTextForBestFit=false;_text.fontSize=_chosen;
            _text.horizontalOverflow=HorizontalWrapMode.Overflow;_text.verticalOverflow=VerticalWrapMode.Overflow;
            foreach(var image in _text.m_ImagesAttached){if(image.NeedsToBeDeleted)continue;int size=image.Size;
                Glyph glyph;if(!_glyphs.TryGetValue(image,out glyph)){glyph=new Glyph();_glyphs.Add(image,glyph);}
                glyph.Native=size;glyph.Applied=MapLegendLayout.ScaleSize(size,native,_chosen);image.Size=glyph.Applied;
            }
            _stale.Clear();foreach(var pair in _glyphs)if(pair.Key.NeedsToBeDeleted||!_text.m_ImagesAttached.Contains(pair.Key))_stale.Add(pair.Key);
            foreach(var image in _stale)_glyphs.Remove(image);_stale.Clear();
            Markup.SetValue(_text,_scaled);_text.UpdateQuadImage();_text.SetVerticesDirty();
        }
        private Vector2 Available()
        {
            var rect=_text.rectTransform.rect;var canvas=_text.canvas;
            var camera=canvas!=null&&canvas.renderMode!=RenderMode.ScreenSpaceOverlay?canvas.worldCamera:null;
            var screen=camera!=null?camera.pixelRect:new Rect(0,0,Screen.width,Screen.height);Vector2 min,max;
            if(RectTransformUtility.ScreenPointToLocalPointInRectangle(_text.rectTransform,screen.min,camera,out min)
                &&RectTransformUtility.ScreenPointToLocalPointInRectangle(_text.rectTransform,screen.max,camera,out max))
                rect=Rect.MinMaxRect(Mathf.Max(rect.xMin,min.x),Mathf.Max(rect.yMin,min.y),Mathf.Min(rect.xMax,max.x),Mathf.Min(rect.yMax,max.y));
            return rect.size;
        }
        private void OnEnable(){_dirty=true;}
        private void OnRectTransformDimensionsChange(){_dirty=true;}
        private void LateUpdate()
        {
            if(_text==null||_restoring||!_active)return;
            if(!MapLegendLayout.Relevant(_text.m_LocalizationTag)){Restore();return;}
            if(_dirty||_width!=Screen.width||_height!=Screen.height){
                _dirty=true;BeforeParse();if(_source!=null)Markup.SetValue(_text,_source);Parsed();
            }
        }
        internal void Restore()
        {
            if(_text==null||!_active)return;_restoring=true;
            RestoreGlyphs();if(_source!=null)Markup.SetValue(_text,_source);_style.Restore();_glyphs.Clear();_source=_scaled=null;_dirty=true;_active=false;_restoring=false;
        }
        private void OnDisable(){Restore();}
        private void OnDestroy(){bool active=_active;Restore();if(active&&_text!=null&&_text.m_ImagesAttached!=null&&MapLegendLayout.Relevant(_text.m_LocalizationTag)){_restoring=true;_text.Convert();}}
    }
    [HarmonyPatch]
    internal static class MapLegendPatches
    {
        [HarmonyTargetMethod]private static MethodBase Target(){return AccessTools.Method(typeof(T17Text),"CheckMarkup",new[]{typeof(string)});}
        [HarmonyPrefix]private static void Before(T17Text __instance)
        {
            if(MapLegendLayout.Relevant(__instance.m_LocalizationTag))MapLegendFit.Get(__instance).BeforeParse();
            else{var fit=__instance.GetComponent<MapLegendFit>();if(fit!=null)fit.Restore();}
        }
        [HarmonyPostfix]private static void After(T17Text __instance){if(MapLegendLayout.Relevant(__instance.m_LocalizationTag))MapLegendFit.Get(__instance).Parsed();}
    }
}
