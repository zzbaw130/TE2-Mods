using System;
namespace TE2_BetterKBM
{
    internal struct BackpackGestureResult {internal bool Use,Drop,ShortRelease;}
    // Use and drop are independent gestures. Equal bindings naturally start both;
    // successful holds consume the short-click candidate before release.
    internal sealed class BackpackGesture
    {
        private readonly DiscardGesture _drop=new DiscardGesture();
        private bool _usePressed,_useCancelled;private float _useElapsed;
        internal bool Pressed {get{return _drop.Pressed||_usePressed;}}
        internal bool ShowProgress {get{return _drop.Pressed&&!_drop.Cancelled&&!_drop.Completed;}}
        internal float Elapsed {get{return _drop.Elapsed;}}
        internal void Begin(bool drop,bool use){Reset();if(drop)_drop.Begin();_usePressed=use;}
        internal void Reset(){_drop.Reset();_usePressed=false;_useCancelled=false;_useElapsed=0;}
        internal BackpackGestureResult Step(bool dropDown,bool dropHeld,bool dropUp,bool useDown,bool useHeld,bool useUp,bool same,float delta,float duration)
        {
            if(dropDown&&!_drop.Pressed)_drop.Begin();
            if(useDown&&!_usePressed){_usePressed=true;_useCancelled=false;_useElapsed=0;}
            var result=new BackpackGestureResult();bool completed=_drop.Completed;
            var drop=_drop.Step(dropHeld,dropUp,same,delta,duration);
            result.Drop=drop==DiscardGestureResult.Drop;result.ShortRelease=drop==DiscardGestureResult.ShortClick;
            if(_usePressed){
                _useCancelled|=!same||completed||result.Drop;
                _useElapsed+=Math.Max(0,delta);
                if(useUp||!useHeld){bool click=useUp&&!_useCancelled&&HudClickPolicy.IsClick(_useElapsed);result.Use=click;result.ShortRelease|=click;_usePressed=false;}
            }
            return result;
        }
    }
}
