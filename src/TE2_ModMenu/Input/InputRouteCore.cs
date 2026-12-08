using System;
using System.Collections.Generic;

namespace TE2_ModMenu
{
    // No Unity or mod callbacks: one deterministic owner for each physical gesture.
    internal sealed class InputRouteCore
    {
        internal sealed class Candidate
        {
            internal string Key, Action;
            internal float Value;
            internal bool PhysicalHeld, Down, Eligible, Analog;
            internal int Priority;
        }
        private sealed class Gesture
        {
            internal string Owner;
            internal int Epoch, Frame=-1;
            internal bool Held, Blocked, Released;
        }
        private readonly Dictionary<string,Gesture> gestures=new Dictionary<string,Gesture>();
        private readonly Dictionary<string,Candidate> winners=new Dictionary<string,Candidate>();
        private readonly Dictionary<string,Candidate> previews=new Dictionary<string,Candidate>();
        private readonly Dictionary<string,bool> held=new Dictionary<string,bool>(),down=new Dictionary<string,bool>();
        internal void Prepare(int frame,int epoch,IList<Candidate> candidates)
        {
            winners.Clear();previews.Clear();
            held.Clear();down.Clear();
            foreach(var c in candidates)
            {
                bool old;held.TryGetValue(c.Key,out old);held[c.Key]=old||c.PhysicalHeld;
                down.TryGetValue(c.Key,out old);down[c.Key]=old||c.Down;
                if(c.Eligible&&c.Analog&&Math.Abs(c.Value)<.5f){
                    Candidate preview;
                    if(!previews.TryGetValue(c.Key,out preview)||c.Priority>preview.Priority
                        ||c.Priority==preview.Priority&&string.CompareOrdinal(c.Action,preview.Action)<0)previews[c.Key]=c;
                }
                if(!c.Eligible||!c.PhysicalHeld)continue;
                Candidate previous;
                if(!winners.TryGetValue(c.Key,out previous)||c.Priority>previous.Priority
                    ||c.Priority==previous.Priority&&string.CompareOrdinal(c.Action,previous.Action)<0)
                    winners[c.Key]=c;
            }
            foreach(var pair in held)
            {
                Gesture g;if(!gestures.TryGetValue(pair.Key,out g)){g=new Gesture();gestures.Add(pair.Key,g);}
                bool sameFrame=g.Frame==frame;
                if(g.Released&&!sameFrame){g.Owner=null;g.Blocked=false;g.Released=false;}
                if(g.Epoch!=epoch&&(g.Held||g.Owner!=null)){g.Blocked=true;}
                if(pair.Value&&!g.Held&&!g.Blocked)
                {
                    Candidate winner;
                    if(down[pair.Key]&&winners.TryGetValue(pair.Key,out winner))g.Owner=winner.Action;
                    else{g.Owner=null;g.Blocked=true;}
                }
                if(g.Held&&g.Owner!=null)
                {
                    bool stillAvailable=false;
                    foreach(var c in candidates)if(c.Key==pair.Key&&c.Action==g.Owner&&c.Eligible){stillAvailable=true;break;}
                    if(!stillAvailable)g.Blocked=true;
                }
                if(!pair.Value&&(g.Held||g.Blocked))g.Released=true;
                g.Held=pair.Value;g.Epoch=epoch;g.Frame=frame;
            }
        }
        internal bool Allows(string key,string action)
        {Gesture g;return gestures.TryGetValue(key,out g)&&!g.Blocked&&g.Owner==action;}
        internal bool AllowsValue(string key,string action)
        {
            if(Allows(key,action))return true;
            Gesture g;Candidate preview;
            return gestures.TryGetValue(key,out g)&&!g.Blocked&&g.Owner==null
                &&previews.TryGetValue(key,out preview)&&preview.Action==action;
        }
        internal bool Held(string key){Gesture g;return gestures.TryGetValue(key,out g)&&g.Held;}
        internal bool Blocks(string key)
        {Gesture g;return gestures.TryGetValue(key,out g)&&g.Owner!=null&&(g.Blocked||g.Held||g.Released);}
        internal bool Cancelled(string key)
        {Gesture g;return gestures.TryGetValue(key,out g)&&g.Blocked;}
        internal void Forget(string key){gestures.Remove(key);winners.Remove(key);previews.Remove(key);}
        internal void Clear(){gestures.Clear();winners.Clear();previews.Clear();held.Clear();down.Clear();}
    }
}
