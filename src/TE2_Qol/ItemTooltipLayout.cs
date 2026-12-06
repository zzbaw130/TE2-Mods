using System;
using UnityEngine;

namespace TE2_Qol
{
    internal struct ItemTooltipLayout
    {
        internal const int Columns=3;
        internal const int ProductRows=2;
        internal Rect Details,Footer;
        internal float AddedHeight,VisibleHeight;
        internal static float ProductHeight(int count,float cardHeight,float spacing,bool visible)
        {
            int rows=(count+Columns-1)/Columns;
            if(visible)rows=Math.Min(rows,ProductRows);
            return rows>0?rows*cardHeight+(rows-1)*spacing:0f;
        }
        internal static Vector2 ProductSize(Vector2 native,float width,float gap)
        {
            float available=Math.Max(0f,(width-gap*(Columns-1))/Columns);
            // The native slot supplies aspect ratio/appearance, not a size cap.
            // Each column (including its wrapped name) fills a third of the body.
            float scale=native.x>0f?available/native.x:0f;
            return native*scale;
        }
        internal static ItemTooltipLayout Calculate(Rect frame,Rect type,Rect footer,float gap,float contentHeight,float maximum,float reclaimedHeight=0f)
        {
            float visible=Math.Min(contentHeight,Math.Max(type.height,maximum));
            float added=visible+gap*2f-reclaimedHeight;
            return new ItemTooltipLayout{
                AddedHeight=added,VisibleHeight=visible,
                Details=new Rect(type.xMin,type.yMin-gap-visible,type.width,visible),
                Footer=new Rect(footer.xMin,footer.yMin-added,footer.width,footer.height)
            };
        }
    }
}
