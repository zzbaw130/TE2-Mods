using System;
using System.Collections.Generic;
namespace TE2_Qol
{
    // 不依赖帧率；等待双击窗口结束后再提交单击，避免双击先切换某个 NPC。
    internal sealed class MapNameState
    {
        internal const double DoubleClickSeconds=0.3;
        internal bool AllVisible {get;private set;}
        private readonly Dictionary<int,bool> _overrides=new Dictionary<int,bool>();
        private bool _pending;
        private int _target;
        private double _time,_x,_y;
        internal bool Visible(int target)
        {bool value;return _overrides.TryGetValue(target,out value)?value:AllVisible;}
        internal void Click(double now,int target,double x,double y,double tolerance)
        {
            Tick(now);
            if(_pending)
            {
                double dx=x-_x,dy=y-_y;
                if(now-_time<=DoubleClickSeconds&&dx*dx+dy*dy<=tolerance*tolerance)
                {AllVisible=!AllVisible;_overrides.Clear();CancelPending();return;}
                CommitSingle();
            }
            _pending=true;_target=target;_time=now;_x=x;_y=y;
        }
        internal void Tick(double now){if(_pending&&now-_time>DoubleClickSeconds)CommitSingle();}
        internal void CancelPending(){_pending=false;_target=0;}
        internal void Reset(){CancelPending();_overrides.Clear();AllVisible=false;}
        private void CommitSingle()
        {if(_target!=0)_overrides[_target]=!Visible(_target);CancelPending();}
    }
    internal static class MapZoomMath
    {
        internal static float Apply(float current,float minimum,float maximum,float wheel,float step)
        {return Math.Max(minimum,Math.Min(maximum,current+wheel*step));}
    }
}
