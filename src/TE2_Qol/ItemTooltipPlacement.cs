using System;
using System.Collections.Generic;
using UnityEngine;

namespace TE2_Qol
{
    internal enum ItemTooltipDirection{Automatic,UpperLeft,LowerRight,UpperRight}
    internal static class ItemTooltipPlacement
    {
        internal const float Overlap=.25f;
        private static bool Upper(ItemTooltipDirection direction){return direction==ItemTooltipDirection.UpperLeft||direction==ItemTooltipDirection.UpperRight;}
        internal static Rect Fixed(Rect safe,Rect item,Vector2 size,ItemTooltipDirection direction)
        {
            float x=direction==ItemTooltipDirection.UpperLeft?item.xMin-size.x:item.xMax;
            float y=Upper(direction)?item.yMax-item.height*Overlap:item.yMin+item.height*Overlap-size.y;
            return new Rect(Clamp(x,safe.xMin,safe.xMax-size.x),Clamp(y,safe.yMin,safe.yMax-size.y),size.x,size.y);
        }
        internal static Rect FromCraftIngredient(Rect safe,Rect ingredient,Vector2 size)
        {return Fixed(safe,ingredient,size,ItemTooltipDirection.LowerRight);}
        internal static Rect EntryBand(Rect item,ItemTooltipDirection direction)
        {
            float height=item.height*Overlap;
            return new Rect(item.xMin,Upper(direction)?item.yMax-height:item.yMin,item.width,height);
        }
        internal static Rect TransferRegion(Rect item,Rect tooltip,ItemTooltipDirection direction)
        {return TransferRegion(item,tooltip,direction,item.height*Overlap*Overlap);}
        // 只连接上/下四分之一入口，不覆盖格子与整个提示框之间的大面积区域。
        internal static Rect TransferRegion(Rect item,Rect tooltip,ItemTooltipDirection direction,float padding)
        {
            if(direction==ItemTooltipDirection.Automatic)return Bridge(item,tooltip);
            Rect band=EntryBand(item,direction);
            float edge=direction==ItemTooltipDirection.UpperLeft?item.xMin:item.xMax;
            float target=direction==ItemTooltipDirection.UpperLeft?tooltip.xMax:tooltip.xMin;
            return Rect.MinMaxRect(Math.Min(edge,target)-padding,band.yMin-padding,
                Math.Max(edge,target)+padding,band.yMax+padding);
        }
        internal static bool InTransferRegion(Rect item,Rect tooltip,ItemTooltipDirection direction,Vector2 point)
        {return TransferRegion(item,tooltip,direction).Contains(point);}
        internal static Rect ActualCorridor(Rect item,Rect tooltip,float padding)
        {
            float bottom=Math.Max(item.yMin,tooltip.yMin),top=Math.Min(item.yMax,tooltip.yMax);
            if(top>bottom&&tooltip.center.x!=item.center.x)
            {
                bool left=tooltip.center.x<item.center.x;
                float edge=left?item.xMin:item.xMax,target=left?tooltip.xMax:tooltip.xMin;
                return Rect.MinMaxRect(Math.Min(edge,target)-padding,bottom-padding,Math.Max(edge,target)+padding,top+padding);
            }
            float min=Math.Max(item.xMin,tooltip.xMin),max=Math.Min(item.xMax,tooltip.xMax);
            if(max>min)
            {
                bool above=tooltip.center.y>item.center.y;
                float edge=above?item.yMax:item.yMin,target=above?tooltip.yMin:tooltip.yMax;
                return Rect.MinMaxRect(min-padding,Math.Min(edge,target)-padding,max+padding,Math.Max(edge,target)+padding);
            }
            return new Rect();
        }
        internal static Rect ActualHitBounds(Rect item,Rect tooltip,float padding)
        {
            return Rect.MinMaxRect(Math.Min(item.xMin,tooltip.xMin)-padding,Math.Min(item.yMin,tooltip.yMin)-padding,
                Math.Max(item.xMax,tooltip.xMax)+padding,Math.Max(item.yMax,tooltip.yMax)+padding);
        }
        internal static bool AimsAtActual(Rect item,Rect tooltip,Vector2 previous,Vector2 current,float padding)
        {
            float reach=item.width+item.height+padding;
            float dx=Math.Max(0f,Math.Max(item.xMin-current.x,current.x-item.xMax));
            float dy=Math.Max(0f,Math.Max(item.yMin-current.y,current.y-item.yMax));
            return dx*dx+dy*dy<=reach*reach&&current!=previous&&AimsAt(tooltip,previous,current,reach);
        }
        internal static Rect PredictionRegion(Rect item,Rect tooltip,ItemTooltipDirection direction,float padding)
        {
            if(direction==ItemTooltipDirection.Automatic)return Bridge(item,tooltip);
            float reach=item.width+item.height+padding;
            return direction==ItemTooltipDirection.UpperLeft
                ?Rect.MinMaxRect(item.xMin-reach,item.yMin-padding,item.xMax+padding,item.yMax+reach)
                :direction==ItemTooltipDirection.UpperRight?Rect.MinMaxRect(item.xMin-padding,item.yMin-padding,item.xMax+reach,item.yMax+reach)
                :Rect.MinMaxRect(item.xMin-padding,item.yMin-reach,item.xMax+reach,item.yMax+padding);
        }
        internal static bool HasDirectionalIntent(Rect item,Rect tooltip,ItemTooltipDirection direction,Vector2 previous,Vector2 current,float padding)
        {
            Vector2 movement=current-previous;
            if(direction==ItemTooltipDirection.UpperLeft?movement.x>=0f:movement.x<=0f)return false;
            if(Upper(direction)?movement.y<=0f:movement.y>=0f)return false;
            float x=Math.Abs(movement.x),y=Math.Abs(movement.y);
            // 两个方向分量都要明显，排除下半格单纯左移/上半格单纯右移的物品切换动作。
            if(Math.Min(x,y)<Math.Max(x,y)*Overlap)return false;
            return PredictionRegion(item,tooltip,direction,padding).Contains(current)
                &&AimsAt(tooltip,previous,current,item.width+item.height+padding);
        }
        internal static bool EntersThroughBand(Rect item,ItemTooltipDirection direction,Vector2 previous,Vector2 current)
        {
            if(direction==ItemTooltipDirection.Automatic)return true;
            float dx=current.x-previous.x;
            if(direction==ItemTooltipDirection.UpperLeft?dx>=0f:dx<=0f)return false;
            float edge=direction==ItemTooltipDirection.UpperLeft?item.xMin:item.xMax;
            float t=(edge-previous.x)/dx;
            if(t<0f||t>1f)return false;
            float y=previous.y+(current.y-previous.y)*t;
            Rect band=EntryBand(item,direction);
            return y>=band.yMin&&y<=band.yMax;
        }
        internal static bool AimsAt(Rect tooltip,Vector2 previous,Vector2 current,float reach)
        {
            Vector2 movement=current-previous;
            if(movement.sqrMagnitude==0f)return true;
            movement*=reach/(float)Math.Sqrt(movement.sqrMagnitude);
            float min=0f,max=1f;
            return Constrain(tooltip.xMin-current.x,-movement.x,ref min,ref max)
                &&Constrain(current.x-tooltip.xMax,movement.x,ref min,ref max)
                &&Constrain(tooltip.yMin-current.y,-movement.y,ref min,ref max)
                &&Constrain(current.y-tooltip.yMax,movement.y,ref min,ref max);
        }
        private static bool Constrain(float value,float slope,ref float min,ref float max)
        {
            if(slope==0f)return value<=0f;
            float bound=-value/slope;
            if(slope>0f)max=Math.Min(max,bound);else min=Math.Max(min,bound);
            return min<=max;
        }
        // 将原物品到提示框之间的间隔作为输入区域；只取两者边缘的投影交集，不扩展到其他方向。
        internal static Rect Bridge(Rect item,Rect tooltip)
        {
            float bottom=Math.Max(item.yMin,tooltip.yMin),top=Math.Min(item.yMax,tooltip.yMax);
            if(top>bottom)
            {
                if(item.xMax<tooltip.xMin)return Rect.MinMaxRect(item.xMax,bottom,tooltip.xMin,top);
                if(tooltip.xMax<item.xMin)return Rect.MinMaxRect(tooltip.xMax,bottom,item.xMin,top);
            }
            float left=Math.Max(item.xMin,tooltip.xMin),right=Math.Min(item.xMax,tooltip.xMax);
            if(right>left)
            {
                if(item.yMax<tooltip.yMin)return Rect.MinMaxRect(left,item.yMax,right,tooltip.yMin);
                if(tooltip.yMax<item.yMin)return Rect.MinMaxRect(left,tooltip.yMax,right,item.yMin);
            }
            return new Rect();
        }
        internal static Rect Calculate(Rect safe,Rect item,Vector2 size,Vector2 gap)
        {return Calculate(safe,item,size,gap,null);}
        internal static Rect Calculate(Rect safe,Rect item,Vector2 size,Vector2 gap,IList<Rect> obstacles)
        {
            float right=item.xMax+gap.x,left=item.xMin-gap.x-size.x;
            float y=Clamp(item.yMax-size.y,safe.yMin,safe.yMax-size.y);
            float x=Clamp(item.center.x-size.x*.5f,safe.xMin,safe.xMax-size.x);
            float above=item.yMax+gap.y,below=item.yMin-gap.y-size.y;
            bool found=false;Rect best=new Rect();float score=float.MaxValue;
            Consider(new Rect(right,y,size.x,size.y),safe,obstacles,ref found,ref best,ref score);
            Consider(new Rect(left,y,size.x,size.y),safe,obstacles,ref found,ref best,ref score);
            Consider(new Rect(x,above,size.x,size.y),safe,obstacles,ref found,ref best,ref score);
            Consider(new Rect(x,below,size.x,size.y),safe,obstacles,ref found,ref best,ref score);
            if(found)return best;
            // 极窄画面中可能无法同时满足屏内显示与避开物品，命中检测另行排除原物品区域。
            float rightSpace=safe.xMax-item.xMax-gap.x,leftSpace=item.xMin-gap.x-safe.xMin;
            x=Clamp(rightSpace>=leftSpace?right:left,safe.xMin,safe.xMax-size.x);
            return new Rect(x,y,size.x,size.y);
        }
        private static void Consider(Rect candidate,Rect safe,IList<Rect> obstacles,ref bool found,ref Rect best,ref float bestScore)
        {
            if(candidate.xMin<safe.xMin||candidate.xMax>safe.xMax||candidate.yMin<safe.yMin||candidate.yMax>safe.yMax)return;
            float score=0f;
            if(obstacles!=null)foreach(var obstacle in obstacles)
                score+=Math.Max(0f,Math.Min(candidate.xMax,obstacle.xMax)-Math.Max(candidate.xMin,obstacle.xMin))
                    *Math.Max(0f,Math.Min(candidate.yMax,obstacle.yMax)-Math.Max(candidate.yMin,obstacle.yMin));
            if(found&&score>=bestScore)return;
            found=true;best=candidate;bestScore=score;
        }
        private static float Clamp(float value,float min,float max){return Math.Max(min,Math.Min(max,value));}
    }
}
