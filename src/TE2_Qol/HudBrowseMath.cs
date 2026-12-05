using System;
namespace TE2_Qol
{
    internal enum BrowseDirection {None,Left,Right,Up,Down}
    internal static class HudBrowseMath
    {
        internal const int Hand=-1,Outside=-2;
        internal static int WithSideHand(int count,int columns,int index,BrowseDirection direction,bool hand,Func<int,bool> valid,int handReturn=-1)
        {
            if(index==Hand&&!hand)index=Outside;
            if(index==Hand){
                if(direction!=BrowseDirection.Left)return Hand;
                if(handReturn>=0&&valid(handReturn))return handReturn;
                // The hand is just outside the upper-right corner; return to the
                // highest occupied row, then its rightmost occupied cell.
                for(int row=0;row<(count+columns-1)/columns;row++)
                    for(int i=Math.Min(count,(row+1)*columns)-1;i>=row*columns;i--)if(valid(i))return i;
                return Hand;
            }
            int next=Move(count,columns,index,direction,valid);
            if(hand&&index>=0&&next==index&&direction==BrowseDirection.Right)return Hand;
            return next>=0?next:hand?Hand:Outside;
        }
        internal static int WithHand(int count,int columns,int index,BrowseDirection direction,bool panel,bool hand,Func<int,bool> valid,bool lower=false)
        {
            if(index==Hand&&!hand)index=Outside;
            if(index==Hand){
                if(direction==(panel&&!lower?BrowseDirection.Down:BrowseDirection.Right)){int first=Entry(count,columns,BrowseDirection.Right,valid);return first>=0?first:Hand;}
                return Hand;
            }
            int next=Move(count,columns,index,direction,valid);
            if(hand&&index>=0&&next==index&&(!panel||lower||index<columns)&&direction==(panel&&!lower?BrowseDirection.Up:BrowseDirection.Left))return Hand;
            return next>=0?next:hand?Hand:Outside;
        }
        internal static int Entry(int count,int columns,BrowseDirection direction,Func<int,bool> valid)
        {
            int last=-1;for(int i=0;i<count;i++)if(valid(i))last=i;if(last<0)return -1;
            if(direction==BrowseDirection.Left)return last;
            int first=direction==BrowseDirection.Up?last/columns*columns:0;
            for(int i=first;i<count;i++)if(valid(i))return i;return -1;
        }
        internal static int Move(int count,int columns,int index,BrowseDirection direction,Func<int,bool> valid)
        {
            if(index<0||index>=count)return Entry(count,columns,direction,valid);
            int x=index%columns,y=index/columns,rows=(count+columns-1)/columns;
            while(true){if(direction==BrowseDirection.Left)x--;else if(direction==BrowseDirection.Right)x++;else if(direction==BrowseDirection.Up)y--;else if(direction==BrowseDirection.Down)y++;else return index;
                if(x<0||x>=columns||y<0||y>=rows)return index;int next=y*columns+x;if(next<count&&valid(next))return next;}
        }
        internal static int Cycle(int count,int index,bool left,Func<int,bool> valid)
        {if(index<0)return Entry(count,count,left?BrowseDirection.Left:BrowseDirection.Right,valid);for(int step=1;step<=count;step++){int next=(index+(left?-step:step)+count*2)%count;if(valid(next))return next;}return -1;}
    }
    internal sealed class HudStickRepeat
    {
        private BrowseDirection _held;private float _next;private bool _neutral;
        internal void Reset(bool waitForNeutral){_held=BrowseDirection.None;_neutral=waitForNeutral;}
        internal BrowseDirection Step(float x,float y,float now)
        {
            float magnitude=Math.Max(Math.Abs(x),Math.Abs(y));
            if(magnitude<.35f){_neutral=false;_held=BrowseDirection.None;return BrowseDirection.None;}
            if(_neutral||magnitude<.5f)return BrowseDirection.None;
            var direction=Math.Abs(x)>=Math.Abs(y)?(x<0?BrowseDirection.Left:BrowseDirection.Right):(y<0?BrowseDirection.Down:BrowseDirection.Up);
            if(direction!=_held){_held=direction;_next=now+.3f;return direction;}
            if(now<_next)return BrowseDirection.None;_next=now+.14f;return direction;
        }
    }
    internal enum BrowseCancel {None,Exit,Drop}
    internal sealed class HudCancelGesture
    {
        private bool _pressed,_long;private float _elapsed;
        internal void Reset(){_pressed=_long=false;_elapsed=0;}
        internal BrowseCancel Step(bool down,bool held,bool up,float delta,float duration)
        {
            if(down&&!_pressed){_pressed=true;_long=false;_elapsed=0;}
            if(!_pressed)return BrowseCancel.None;
            if(held){_elapsed+=Math.Max(0,delta);if(!_long&&_elapsed>=duration){_long=true;return BrowseCancel.Drop;}}
            if(up||!held){bool exit=up&&!_long;Reset();return exit?BrowseCancel.Exit:BrowseCancel.None;}
            return BrowseCancel.None;
        }
        internal float Elapsed {get{return _elapsed;}}
        internal bool Held {get{return _pressed&&!_long;}}
        internal bool Pressed {get{return _pressed;}}
    }
}
