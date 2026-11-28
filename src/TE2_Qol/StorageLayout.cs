using System;
using UnityEngine;
namespace TE2_Qol
{
    internal struct StorageLayout
    {
        internal Rect Grid;
        internal float Cell;
        internal int Maximum;
        internal static StorageLayout Calculate(Rect area,Vector2 nativeCell,Vector2 gap,int count)
        {
            var r=new StorageLayout();int columns=CapacityPolicy.Columns;
            r.Cell=Math.Min(nativeCell.x,(area.width-(columns-1)*gap.x)/columns);
            int maxRows=Math.Max(2,(int)Math.Floor((area.height+gap.y)/(r.Cell+gap.y)));
            r.Maximum=maxRows*columns;
            int rows=Math.Max(1,(count+columns-1)/columns);
            r.Cell=Math.Min(r.Cell,(area.height-(rows-1)*gap.y)/rows);
            float height=rows*(r.Cell+gap.y)-gap.y;
            r.Grid=new Rect(area.xMin,area.yMax-height,area.width,height);
            return r;
        }
    }
}
