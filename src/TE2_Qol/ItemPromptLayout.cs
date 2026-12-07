using System.Reflection;
using HarmonyLib;
using UnityEngine;

namespace TE2_Qol
{
    internal static class ItemPromptLayout
    {
        private static readonly FieldInfo Markup=AccessTools.Field(typeof(T17Text),"m_MarkedUpString");
        internal static float Height(T17Text text,float width)
        {
            // T17Text renders its parsed string, while Text.preferredHeight
            // measures the raw [IN=...] template instead.
            string rendered=Markup.GetValue(text) as string??text.text;
            var settings=text.GetGenerationSettings(new Vector2(width,0));settings.resizeTextForBestFit=false;
            return Mathf.Max(text.fontSize*text.lineSpacing,
                TooltipTextMeasurements.Measure(text.cachedTextGeneratorForLayout,rendered,settings,text.pixelsPerUnit,true));
        }
        internal static void PlaceLabel(RectTransform rect,float width,float height,float top)
        {
            // Native inline images anchor at the label's center. Keep the text
            // pivot there too, even though rows are placed from the top left.
            rect.anchorMin=rect.anchorMax=Vector2.up;rect.pivot=new Vector2(.5f,.5f);
            rect.sizeDelta=new Vector2(width,height);rect.anchoredPosition=new Vector2(width*.5f,-top-height*.5f);
        }
    }
}
