using System;
using UnityEngine;

namespace TE2_ModMenu
{
    internal static class BindingDialogLayout
    {
        internal static Rect[] Columns(Rect area,int count)
        {
            if(count<1)throw new ArgumentOutOfRangeException("count");
            float gap=Mathf.Min(24f,area.width*.025f),width=(area.width-gap*(count-1))/count;
            var columns=new Rect[count];for(int i=0;i<count;i++)columns[i]=new Rect(area.xMin+i*(width+gap),area.yMin,width,area.height);return columns;
        }
    }
}
