using System;
using UnityEngine;

namespace TE2_Qol
{
    // 每个提示框独立记录是否从正确入口移入；不使用关闭计时器。
    internal sealed class ItemTooltipTransition
    {
        private Vector2 _previous;
        private bool _seen,_entered,_evaluated,_result,_speculative;
        private int _sample;
        internal void Reset(Vector2 pointer)
        {_previous=pointer;_seen=true;_entered=false;_evaluated=false;_result=false;_speculative=false;_sample=-1;}
        internal bool Keep(Rect item,Rect tooltip,ItemTooltipDirection direction,Vector2 point,float padding,int sample=0,bool actualPlacement=false)
        {
            if(_evaluated&&_previous==point)
            {
                if(_sample!=sample&&_speculative){_result=false;_speculative=false;}
                _sample=sample;return _result;
            }
            Vector2 previous=_previous;bool seen=_seen;
            _previous=point;_seen=true;_evaluated=true;_sample=sample;_speculative=false;
            if(item.Contains(point)){_entered=false;return _result=true;}
            if(actualPlacement)
            {
                // 子提示框经过屏幕边缘修正后，实际共享边可能覆盖整个图标高度/宽度。
                // 以最终矩形建立入口，不继承背包/工作台的四分之一入口限制。
                if(tooltip.Contains(point))return _result=true;
                var portal=ItemTooltipPlacement.ActualCorridor(item,tooltip,padding);
                if(portal.Contains(point)&&ItemTooltipPlacement.AimsAt(tooltip,previous,point,item.width+item.height+padding))return _result=true;
                _speculative=ItemTooltipPlacement.AimsAtActual(item,tooltip,previous,point,padding);
                return _result=_speculative;
            }
            if(direction==ItemTooltipDirection.Automatic)
                return _result=tooltip.Contains(point)||ItemTooltipPlacement.Bridge(item,tooltip).Contains(point);
            if(!_entered)
            {
                if(!seen||(!ItemTooltipPlacement.EntersThroughBand(item,direction,previous,point)
                    &&!ItemTooltipPlacement.HasDirectionalIntent(item,tooltip,direction,previous,point,padding)))return _result=false;
                _entered=true;
            }
            if(tooltip.Contains(point))return _result=true;
            var corridor=ItemTooltipPlacement.TransferRegion(item,tooltip,direction,padding);
            float edge=direction==ItemTooltipDirection.UpperLeft?item.xMin:item.xMax;
            float target=direction==ItemTooltipDirection.UpperLeft?tooltip.xMax:tooltip.xMin;
            if(corridor.Contains(point)&&ItemTooltipPlacement.AimsAt(tooltip,previous,point,Math.Abs(target-edge)+padding*2f))return _result=true;
            _speculative=ItemTooltipPlacement.HasDirectionalIntent(item,tooltip,direction,previous,point,padding);
            return _result=_speculative;
        }
    }
}
