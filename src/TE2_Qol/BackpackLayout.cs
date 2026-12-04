using System;
using UnityEngine;
namespace TE2_Qol
{
    internal struct BackpackLayout
    {
        internal const int Columns = CapacityPolicy.Columns;
        internal Rect Frame, Title, Viewport, Hand;
        internal float Cell, Gap;
        internal int Rows, AvailableRows;
        internal static bool TryPair(Rect viewport,float panelWidth,float minimumSpace,out float left,out float right)
        {
            left=right=0f;
            if(panelWidth<=0f||viewport.width<=0f)return false;
            // 左右各两份，中间一份，整体仍以视区中心对称。
            float space=(viewport.width-2f*panelWidth)/5f;
            if(space<Math.Max(0f,minimumSpace))return false;
            left=viewport.xMin+2f*space;right=left+panelWidth+space;
            return true;
        }
        internal static Rect AlignTwoRows(Rect available,float leftBottom,int capacity,float inset,float captionInset,float captionHeight,float nativeCell,float gap)
        {
            if(capacity==Columns*2 && leftBottom>available.yMin && leftBottom<available.yMax)
            {
                var aligned=Rect.MinMaxRect(available.xMin,leftBottom,available.xMax,available.yMax);
                if(Calculate(aligned,inset,captionInset,captionHeight,capacity,nativeCell,gap).Cell>=nativeCell-.01f)return aligned;
            }
            return available;
        }
        internal static BackpackLayout Calculate(Rect frame, float inset, float captionInset, float captionHeight,
            int capacity, float nativeCell, float gap)
        {
            var r = new BackpackLayout { Frame = frame };
            r.Title = new Rect(frame.xMin+inset, frame.yMax-captionInset-captionHeight, frame.width-inset*2f, captionHeight);
            r.Viewport = Rect.MinMaxRect(frame.xMin+inset,frame.yMin+inset,frame.xMax-inset,r.Title.yMin-gap);
            r.Rows = Math.Max(1,(capacity+Columns-1)/Columns);
            // 与原生网格一致：单元格和间距使用同一个缩放系数。
            float scale=Math.Min(1f,r.Viewport.width/(Columns*nativeCell+(Columns-1)*gap));
            scale=Math.Min(scale,r.Viewport.height/(r.Rows*nativeCell+(r.Rows-1)*gap));
            r.Cell=nativeCell*scale;r.Gap=gap*scale;
            r.AvailableRows=Math.Max(1,(int)Math.Floor((r.Viewport.height+r.Gap)/(r.Cell+r.Gap)));
            float height = r.Rows*(r.Cell+r.Gap)-r.Gap;
            r.Viewport = new Rect(r.Viewport.xMin,r.Viewport.yMax-height,r.Viewport.width,height);
            // 可用区域是上限；底板始终按当前行数收紧，不能沿用三行时的空白高度。
            r.Frame=Rect.MinMaxRect(frame.xMin,r.Viewport.yMin-inset,frame.xMax,frame.yMax);
            float width = Columns*r.Cell+(Columns-1)*r.Gap;
            r.Hand = new Rect(r.Viewport.xMin+(r.Viewport.width-width)*0.5f,frame.yMax+r.Gap,r.Cell,r.Cell);
            return r;
        }
    }
}
