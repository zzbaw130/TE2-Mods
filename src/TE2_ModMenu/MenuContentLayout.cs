using System;
using UnityEngine;

namespace TE2_ModMenu
{
    internal struct MenuContentLayout
    {
        internal Rect Viewport,Status;

        internal static Rect FirstVerticalRow(Rect content, float height, int left, int right, int top)
        {
            return new Rect(content.xMin + left, content.yMax - top - height,
                Math.Max(0f, content.width - left - right), height);
        }

        // All inputs are in the page's local coordinates, including native clipping bounds.
        internal static MenuContentLayout Calculate(Rect page,Rect native,Rect row,Rect apply,float rowHeight)
        {
            float left=Math.Min(page.xMax,Math.Max(page.xMin,Math.Max(native.xMin,row.xMin)));
            float right=Math.Max(left,Math.Min(page.xMax,Math.Min(native.xMax,row.xMax)));
            float top=Math.Max(page.yMin,Math.Min(page.yMax,Math.Min(native.yMax,row.yMax)));
            float applyBottom=Math.Max(page.yMin,Math.Min(page.yMax,apply.yMin));
            float applyHeight=Math.Max(0f,Math.Min(apply.height,page.yMax-applyBottom));
            float gap=Math.Max(0f,row.height-applyHeight);
            float statusBottom=Math.Min(top,applyBottom+applyHeight+gap);
            float statusTop=Math.Min(top,statusBottom+rowHeight);
            float viewBottom=Math.Min(top,statusTop+gap);
            return new MenuContentLayout{
                Viewport=Rect.MinMaxRect(left,viewBottom,right,top),
                Status=Rect.MinMaxRect(left,statusBottom,right,statusTop)};
        }
        internal static Vector2 Anchor(Rect page,Vector2 point)
        {return new Vector2((point.x-page.xMin)/page.width,(point.y-page.yMin)/page.height);}
        internal static void Buttons(Rect page,float left,Rect apply,Rect defaults,out Rect original,out Rect recommended,out Rect commit)
        {
            float right=Math.Max(page.xMin,Math.Min(page.xMax,apply.xMax));
            left=Math.Min(right,Math.Max(page.xMin,left));
            float gap=Math.Min(Math.Max(0f,apply.xMin-defaults.xMax),(right-left)/4f);
            float width=Math.Max(0f,Math.Min(Math.Min(defaults.width,apply.width),(right-left-gap*2f)/3f));
            float bottom=Math.Max(page.yMin,Math.Min(page.yMax,apply.yMin));
            float height=Math.Max(0f,Math.Min(apply.height,page.yMax-bottom));
            commit=new Rect(right-width,bottom,width,height);
            recommended=new Rect(right-width*2f-gap,bottom,width,height);
            original=new Rect(right-width*3f-gap*2f,bottom,width,height);
        }
    }
}
