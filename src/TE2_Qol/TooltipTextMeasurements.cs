using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace TE2_Qol
{
    internal static class TooltipTextMeasurements
    {
        private const int Capacity=4096;
        private static readonly Dictionary<Key,float> Measurements=new Dictionary<Key,float>();

        private struct Key:IEquatable<Key>
        {
            internal string Text;
            internal TextGenerationSettings Settings;
            internal float PixelsPerUnit;
            internal bool Height;

            public bool Equals(Key other)
            {
                var a=Settings;var b=other.Settings;
                return Height==other.Height&&Text==other.Text&&PixelsPerUnit==other.PixelsPerUnit
                    &&ReferenceEquals(a.font,b.font)&&a.fontSize==b.fontSize&&a.fontStyle==b.fontStyle
                    &&a.scaleFactor==b.scaleFactor&&a.lineSpacing==b.lineSpacing&&a.richText==b.richText
                    &&a.generationExtents.Equals(b.generationExtents)&&a.pivot.Equals(b.pivot)
                    &&a.textAnchor==b.textAnchor&&a.alignByGeometry==b.alignByGeometry&&a.updateBounds==b.updateBounds
                    &&a.horizontalOverflow==b.horizontalOverflow&&a.verticalOverflow==b.verticalOverflow
                    &&a.resizeTextForBestFit==b.resizeTextForBestFit&&a.resizeTextMinSize==b.resizeTextMinSize
                    &&a.resizeTextMaxSize==b.resizeTextMaxSize;
            }
            public override bool Equals(object other){return other is Key&&Equals((Key)other);}
            public override int GetHashCode()
            {
                unchecked
                {
                    int hash=Text==null?0:Text.GetHashCode();
                    hash=hash*397^Settings.generationExtents.GetHashCode();
                    hash=hash*397^Settings.fontSize;
                    return hash*397^Height.GetHashCode();
                }
            }
        }

        internal static float Height(Text text,float width,float height)
        {
            return Measure(text.cachedTextGeneratorForLayout,text.text,text.GetGenerationSettings(new Vector2(width,height)),text.pixelsPerUnit,true);
        }
        internal static float Measure(TextGenerator generator,string text,TextGenerationSettings settings,float pixelsPerUnit,bool height)
        {
            var key=new Key{Text=text,Settings=settings,PixelsPerUnit=pixelsPerUnit,Height=height};
            float measured;
            if(Measurements.TryGetValue(key,out measured))return measured;
            measured=(height?generator.GetPreferredHeight(text,settings):generator.GetPreferredWidth(text,settings))/pixelsPerUnit;
            if(Measurements.Count>=Capacity)Measurements.Clear();
            Measurements.Add(key,measured);
            return measured;
        }
        internal static void Clear(){Measurements.Clear();}
    }
}
