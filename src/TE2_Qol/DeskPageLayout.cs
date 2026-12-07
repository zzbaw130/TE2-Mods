using System;
using UnityEngine;
namespace TE2_Qol
{
    internal struct DeskPageLayout
    {
        internal Rect DrawerHeader,DrawerGrid,HiddenHeader,HiddenGrid;
        internal float Cell;
        internal Vector2 Gap;
        internal bool Aligned;
        internal bool SameGeometry(DeskPageLayout other)
        {
            return Aligned==other.Aligned&&Math.Abs(Cell-other.Cell)<.01f&&(Gap-other.Gap).sqrMagnitude<.01f
                &&NativeInventoryPanels.Same(DrawerHeader,other.DrawerHeader)&&NativeInventoryPanels.Same(DrawerGrid,other.DrawerGrid)
                &&NativeInventoryPanels.Same(HiddenHeader,other.HiddenHeader)&&NativeInventoryPanels.Same(HiddenGrid,other.HiddenGrid);
        }
        internal static DeskPageLayout AlignCombined(Rect frame,float headerHeight,Vector2 nativeCell,Vector2 nativeGap,float bagCell,Vector2 rowGap,int drawer,int hidden,float bottom,float headerGap=-1f,float sectionGap=-1f)
        {
            headerGap=headerGap<0f?nativeGap.y:headerGap;sectionGap=sectionGap<0f?nativeGap.y:sectionGap;
            var original=Calculate(frame,headerHeight,nativeCell,nativeGap,drawer,hidden,headerGap,sectionGap);
            int a=(drawer+CapacityPolicy.Columns-1)/CapacityPolicy.Columns,b=(hidden+CapacityPolicy.Columns-1)/CapacityPolicy.Columns;
            // 右侧缩小时不能带着左侧缩小；对齐也不能挤压左侧原生格子或间距。
            if(a==0||b==0||a+b!=3||bottom>=frame.yMax||bagCell<nativeCell.x-.01f||original.Cell<nativeCell.x-.01f)return original;
            var r=new DeskPageLayout{Cell=original.Cell,Gap=new Vector2(nativeGap.x,rowGap.y)};
            bottom=Math.Max(frame.yMin,bottom);
            float available=frame.yMax-bottom;
            float content=3*r.Cell+rowGap.y+2*headerHeight;
            float gutters=2*headerGap+sectionGap;
            if(content+gutters>available)return original;
            float factor=gutters>0f?(available-content)/gutters:1f;
            float labelSpace=headerGap*factor,sectionSpace=sectionGap*factor;
            r.Aligned=true;
            float top=frame.yMax;
            r.DrawerHeader=new Rect(frame.xMin,top-headerHeight,frame.width,headerHeight);top-=headerHeight+labelSpace;
            float height=a*r.Cell+(a-1)*r.Gap.y;
            r.DrawerGrid=new Rect(frame.xMin,top-height,frame.width,height);top-=height+sectionSpace;
            r.HiddenHeader=new Rect(frame.xMin,top-headerHeight,frame.width,headerHeight);top-=headerHeight+labelSpace;
            height=b*r.Cell+(b-1)*r.Gap.y;r.HiddenGrid=new Rect(frame.xMin,top-height,frame.width,height);
            return r;
        }
        internal static DeskPageLayout Calculate(Rect frame,float headerHeight,Vector2 nativeCell,Vector2 gap,int drawer,int hidden,float headerGap=-1f,float sectionGap=-1f)
        {
            headerGap=headerGap<0f?gap.y:headerGap;sectionGap=sectionGap<0f?gap.y:sectionGap;
            var result=new DeskPageLayout{Gap=gap};
            int drawerRows=(drawer+CapacityPolicy.Columns-1)/CapacityPolicy.Columns;
            int hiddenRows=(hidden+CapacityPolicy.Columns-1)/CapacityPolicy.Columns;
            int rows=drawerRows+hiddenRows,sections=(drawer>0?1:0)+(hidden>0?1:0);
            if(rows==0)return result;
            result.Cell=Math.Min(nativeCell.x,(frame.width-(CapacityPolicy.Columns-1)*gap.x)/CapacityPolicy.Columns);
            result.Cell=Math.Min(result.Cell,(frame.height-sections*(headerHeight+headerGap)-(sections-1)*sectionGap-(rows-sections)*gap.y)/rows);
            float top=frame.yMax;
            if(drawer>0)
            {
                result.DrawerHeader=new Rect(frame.xMin,top-headerHeight,frame.width,headerHeight);top-=headerHeight+headerGap;
                float height=drawerRows*result.Cell+(drawerRows-1)*gap.y;
                result.DrawerGrid=new Rect(frame.xMin,top-height,frame.width,height);top-=height;
            }
            if(hidden>0)
            {
                if(drawer>0)top-=sectionGap;
                result.HiddenHeader=new Rect(frame.xMin,top-headerHeight,frame.width,headerHeight);top-=headerHeight+headerGap;
                float height=hiddenRows*result.Cell+(hiddenRows-1)*gap.y;
                result.HiddenGrid=new Rect(frame.xMin,top-height,frame.width,height);
            }
            return result;
        }
    }
}
