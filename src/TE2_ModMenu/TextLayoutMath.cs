using System;
using UnityEngine;
namespace TE2_ModMenu
{
    internal static class TextLayoutMath
    {
        internal static int FitFont(int nativeSize,Vector2 area,bool wrap,Func<int,Vector2> measure)
        {
            for(int size=Math.Max(1,nativeSize);size>1;size--)
            {
                Vector2 measured=measure(size);
                if((wrap||measured.x<=area.x)&&measured.y<=area.y)return size;
            }
            return 1;
        }
        internal static Rect DialogArea(Rect message,Rect title,Rect yes,Rect no,Rect? icon)
        {
            float gap=icon.HasValue?Math.Max(0f,message.xMin-icon.Value.xMax):0f;
            var area=Rect.MinMaxRect(message.xMin,Math.Max(yes.yMax,no.yMax)+gap,
                Math.Max(message.xMax,no.xMax),title.yMin-gap);
            return area.height>0f?area:message;
        }
    }
}
