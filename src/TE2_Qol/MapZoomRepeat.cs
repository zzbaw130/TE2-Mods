using System;

namespace TE2_Qol
{
    // A stick produces wheel-sized steps, with neutral gating and UI-style repeat.
    internal sealed class MapZoomRepeat
    {
        private bool _ready;private int _direction;private float _next;
        internal int Step(float value,float now)
        {
            if(float.IsNaN(value)||float.IsInfinity(value)){Reset();return 0;}
            if(!_ready){if(Math.Abs(value)<=.35f)_ready=true;return 0;}
            if(Math.Abs(value)<(_direction==0?.5f:.35f)){_direction=0;return 0;}
            int direction=value>0?1:-1;
            if(direction!=_direction){_direction=direction;_next=now+.3f;return direction;}
            if(now<_next)return 0;_next=now+.14f;return direction;
        }
        internal void Reset(){_ready=false;_direction=0;_next=0;}
    }
}
