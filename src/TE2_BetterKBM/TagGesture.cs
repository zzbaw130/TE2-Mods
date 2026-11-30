using TE2_ModMenu;
namespace TE2_BetterKBM
{
    internal enum TagAction{None,Toggle,Clear}
    internal sealed class TagGesture
    {
        private readonly ButtonReleaseGate _release=new ButtonReleaseGate();
        private bool _pressing,_active,_cleared,_ignoreUntilRelease;
        private float _started;
        internal TagAction Step(bool down,bool held,bool up,float now)
        {
            if(_ignoreUntilRelease){if(!down&&!held)_ignoreUntilRelease=false;return TagAction.None;}
            bool pressing=down||held;
            if(pressing&&!_pressing){_active=true;_cleared=false;_started=now;}
            _pressing=pressing;
            bool released=_release.Step(down,held,up);
            if(_active&&!_cleared&&(held||released)&&now-_started>=1.5f)
            {_cleared=true;if(released)_active=false;return TagAction.Clear;}
            if(released){bool toggle=_active&&!_cleared;_active=false;return toggle?TagAction.Toggle:TagAction.None;}
            if(_active&&!pressing&&!up)_active=false;
            return TagAction.None;
        }
        internal void Reset(){_ignoreUntilRelease|=_active||_pressing;_release.Reset();_pressing=_active=_cleared=false;}
    }
}
