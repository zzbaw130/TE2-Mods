using System;
using UnityEngine;
namespace TE2_Qol
{
    internal struct BackpackLayout
    {
        internal const int Columns = CapacityPolicy.Columns;
        internal Rect Frame, Title, Viewport, Hand;
        internal float Cell;
        internal int Rows, AvailableRows;
        internal static Rect AlignTwoRows(Rect available,float leftBottom,int capacity)
        {
            if(capacity==Columns*2 && leftBottom>available.yMin && leftBottom<available.yMax)
                return Rect.MinMaxRect(available.xMin,leftBottom,available.xMax,available.yMax);
            return available;
        }
        internal static BackpackLayout Calculate(Rect frame, float inset, float captionInset, float captionHeight,
            int capacity, float nativeCell, float gap)
        {
            var r = new BackpackLayout { Frame = frame };
            r.Title = new Rect(frame.xMin+inset, frame.yMax-captionInset-captionHeight, frame.width-inset*2f, captionHeight);
            r.Viewport = Rect.MinMaxRect(frame.xMin+inset,frame.yMin+inset,frame.xMax-inset,r.Title.yMin-gap);
            r.Cell = Math.Min(nativeCell,(r.Viewport.width-(Columns-1)*gap)/Columns);
            r.AvailableRows = Math.Max(1,(int)Math.Floor((r.Viewport.height+gap)/(r.Cell+gap)));
            r.Rows = Math.Max(1,(capacity+Columns-1)/Columns);
            // 使用实际行数分配可用高度，不建立滚动容器。
            if (r.Rows > r.AvailableRows) r.Cell = Math.Min(r.Cell,(r.Viewport.height-(r.Rows-1)*gap)/r.Rows);
            float height = r.Rows*(r.Cell+gap)-gap;
            r.Viewport = new Rect(r.Viewport.xMin,r.Viewport.yMax-height,r.Viewport.width,height);
            float width = Columns*r.Cell+(Columns-1)*gap;
            r.Hand = new Rect(r.Viewport.xMin+(r.Viewport.width-width)*0.5f,frame.yMax+gap,r.Cell,r.Cell);
            return r;
        }
    }
}
