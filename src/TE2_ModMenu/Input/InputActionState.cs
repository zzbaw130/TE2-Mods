using System;

namespace TE2_ModMenu
{
    public enum InputPage {Game,Map,Minigame,Self,Interaction,Pause}
    public enum InputValueKind {Button,Axis,Tap}
    public struct InputActionState
    {
        public bool Down {get;internal set;}
        public bool Held {get;internal set;}
        public bool Up {get;internal set;}
        public float Value {get;internal set;}
    }
    internal sealed class InputTransition
    {
        private bool _available,_held,_blocked;private int _revision;
        internal InputActionState Sample(float value,bool physicalDown,bool available,int revision)
        {
            if(!available){_available=false;_held=false;_blocked=false;return new InputActionState();}
            bool held=Math.Abs(value)>=(_held?0.35f:0.5f);
            if(!_available||_revision!=revision){_blocked=held&&!physicalDown;_held=false;}
            _available=true;_revision=revision;
            if(_blocked){if(!held)_blocked=false;return new InputActionState();}
            var state=new InputActionState{Down=held&&!_held,Held=held,Up=!held&&_held,Value=value};_held=held;return state;
        }
    }
}
