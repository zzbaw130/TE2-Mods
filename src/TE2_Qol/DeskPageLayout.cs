using System;
using UnityEngine;
namespace TE2_Qol
{
    internal enum DeskDefaultTab { 工作台, 隐藏隔间 }
    internal struct DeskClickRoute
    {
        internal bool FromHidden,IntoHidden;
        internal static bool Enabled(bool split,bool configured,bool left){return split&&configured&&left;}
        internal static DeskClickRoute Calculate(bool fromBackpack,bool hiddenTab)
        {return new DeskClickRoute{FromHidden=!fromBackpack&&hiddenTab,IntoHidden=fromBackpack&&hiddenTab};}
    }
    internal struct DeskPageLayout
    {
        internal Rect DrawerHeader,DrawerGrid,HiddenHeader,HiddenGrid;
        internal float Cell;
        internal static DeskPageLayout Calculate(Rect frame,float headerHeight,Vector2 nativeCell,Vector2 gap,int drawer,int hidden)
        {
            var result=new DeskPageLayout();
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
