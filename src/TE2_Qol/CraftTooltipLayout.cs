using System;
using UnityEngine;
namespace TE2_Qol
{
    internal struct CraftTooltipLayout
    {
        internal Rect Frame,Footer;
        internal Rect[] Labels;
        internal float AddedHeight;
        internal static CraftTooltipLayout Calculate(Rect frame,Rect[] icons,Rect footer,float labelHeight)
        {
            float bottom=icons[0].yMin;
            for(int i=1;i<icons.Length;i++)bottom=Math.Min(bottom,icons[i].yMin);
            float gap=Math.Max(0f,bottom-footer.yMax);
            var r=new CraftTooltipLayout{Labels=new Rect[icons.Length]};
            r.AddedHeight=labelHeight>0f?labelHeight+gap:0f;
            r.Frame=Rect.MinMaxRect(frame.xMin,frame.yMin,frame.xMax,frame.yMax+r.AddedHeight);
            r.Footer=footer;
            for(int i=0;i<icons.Length;i++)
                r.Labels[i]=new Rect(icons[i].xMin,bottom-gap-labelHeight+r.AddedHeight,icons[i].width,labelHeight);
            return r;
        }
        internal static Rect Place(Rect safe,Rect item,Vector2 tooltipSize)
        {
            var area=new Rect(item.xMax,item.yMax-item.height*ItemTooltipPlacement.Overlap,tooltipSize.x,tooltipSize.y);
            return new Rect(area.position+ClampOffset(area,safe),area.size);
        }
        internal static Vector2 ClampOffset(Rect bounds,Rect safe)
        {
            float x=bounds.xMin<safe.xMin?safe.xMin-bounds.xMin:bounds.xMax>safe.xMax?safe.xMax-bounds.xMax:0f;
            float y=bounds.yMax>safe.yMax?safe.yMax-bounds.yMax:bounds.yMin<safe.yMin?safe.yMin-bounds.yMin:0f;
            return new Vector2(x,y);
        }
    }
}
