using System;
using UnityEngine;
namespace TE2_Qol
{
    internal enum DeskDefaultTab { 工作台, 隐藏隔间 }
    internal struct DeskPageLayout
    {
        internal Rect DrawerHeader,DrawerGrid,HiddenHeader,HiddenGrid;
        internal float Cell;
        internal Vector2 Gap;
        internal static DeskPageLayout AlignCombined(Rect frame,float headerHeight,float cell,Vector2 rowGap,int drawer,int hidden,float bottom)
        {
            int a=(drawer+CapacityPolicy.Columns-1)/CapacityPolicy.Columns,b=(hidden+CapacityPolicy.Columns-1)/CapacityPolicy.Columns;
            if(a==0||b==0||a+b!=3||bottom>=frame.yMax)return Calculate(frame,headerHeight,new Vector2(cell,cell),rowGap,drawer,hidden);
            var r=new DeskPageLayout();r.Cell=Math.Min(cell,frame.width/CapacityPolicy.Columns);
            bottom=Math.Max(frame.yMin,bottom);
            float available=frame.yMax-bottom;
            float content=3*r.Cell+rowGap.y+2*headerHeight;
            if(content>available){r.Cell=Math.Min(r.Cell,(available-rowGap.y-2*headerHeight)/3f);content=3*r.Cell+rowGap.y+2*headerHeight;}
            if(r.Cell<=0)return Calculate(frame,headerHeight,new Vector2(cell,cell),rowGap,drawer,hidden);
            float space=(available-content)/3f;
            r.Gap=new Vector2(Math.Max(0f,(frame.width-CapacityPolicy.Columns*r.Cell)/(CapacityPolicy.Columns-1)),rowGap.y);
            float top=frame.yMax;
            r.DrawerHeader=new Rect(frame.xMin,top-headerHeight,frame.width,headerHeight);top-=headerHeight+space;
            float height=a*r.Cell+(a-1)*r.Gap.y;
            r.DrawerGrid=new Rect(frame.xMin,top-height,frame.width,height);top-=height+space;
            r.HiddenHeader=new Rect(frame.xMin,top-headerHeight,frame.width,headerHeight);top-=headerHeight+space;
            height=b*r.Cell+(b-1)*r.Gap.y;r.HiddenGrid=new Rect(frame.xMin,top-height,frame.width,height);
            return r;
        }
        internal static DeskPageLayout Calculate(Rect frame,float headerHeight,Vector2 nativeCell,Vector2 gap,int drawer,int hidden)
        {
            var result=new DeskPageLayout{Gap=gap};
            int drawerRows=(drawer+CapacityPolicy.Columns-1)/CapacityPolicy.Columns;
            int hiddenRows=(hidden+CapacityPolicy.Columns-1)/CapacityPolicy.Columns;
            int rows=drawerRows+hiddenRows,sections=(drawer>0?1:0)+(hidden>0?1:0);
            if(rows==0)return result;
            result.Cell=Math.Min(nativeCell.x,(frame.width-(CapacityPolicy.Columns-1)*gap.x)/CapacityPolicy.Columns);
            result.Cell=Math.Min(result.Cell,(frame.height-sections*headerHeight-(rows+sections-1)*gap.y)/rows);
            float top=frame.yMax;
            if(drawer>0)
            {
                result.DrawerHeader=new Rect(frame.xMin,top-headerHeight,frame.width,headerHeight);top-=headerHeight+gap.y;
                float height=drawerRows*result.Cell+(drawerRows-1)*gap.y;
                result.DrawerGrid=new Rect(frame.xMin,top-height,frame.width,height);top-=height;
            }
            if(hidden>0)
            {
                if(drawer>0)top-=gap.y;
                result.HiddenHeader=new Rect(frame.xMin,top-headerHeight,frame.width,headerHeight);top-=headerHeight+gap.y;
                float height=hiddenRows*result.Cell+(hiddenRows-1)*gap.y;
                result.HiddenGrid=new Rect(frame.xMin,top-height,frame.width,height);
            }
            return result;
        }
    }
}
