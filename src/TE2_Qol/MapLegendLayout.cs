using System;
using System.Globalization;
using System.Text.RegularExpressions;
using UnityEngine;

namespace TE2_Qol
{
    internal static class MapLegendLayout
    {
        private static readonly Regex QuadSize=new Regex(@"(<quad\b[^>]*\bsize=)([0-9]+)",RegexOptions.CultureInvariant);
        internal static bool Relevant(string tag){return tag=="Text.Menu.Legend08"||tag=="Text.Menu.Legend08_PC";}
        internal static int ScaleSize(int size,int nativeFont,int chosenFont)
        {return Math.Max(1,(int)Math.Round(size*(double)chosenFont/Math.Max(1,nativeFont),MidpointRounding.AwayFromZero));}
        internal static string ScaleMarkup(string markup,int nativeFont,int chosenFont)
        {
            if(chosenFont==nativeFont||string.IsNullOrEmpty(markup))return markup;
            return QuadSize.Replace(markup,delegate(Match match){return match.Groups[1].Value+ScaleSize(int.Parse(match.Groups[2].Value,CultureInfo.InvariantCulture),nativeFont,chosenFont).ToString(CultureInfo.InvariantCulture);});
        }
        internal static int Fit(int nativeFont,Vector2 area,Action<int> applyFont,Func<int,Vector2> measure)
        {
            // Bitmap fonts ignore TextGenerationSettings.fontSize. Text's own
            // fontSize controls pixelsPerUnit, so set it BEFORE taking metrics.
            return TextLayoutMath.FitFont(nativeFont,area,false,delegate(int size){applyFont(size);return measure(size);});
        }
    }
}
