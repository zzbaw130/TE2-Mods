using System;
using System.Collections.Generic;

namespace TE2_Qol
{
    // Routine objects repeat each day. Keep absolute windows so forgiving one
    // interrupted shift cannot forgive tomorrow's shift or morning roll call.
    internal sealed class SleepRoutineLedger
    {
        private struct Window {internal double Start,End;}
        private readonly Dictionary<object,Window> _windows=new Dictionary<object,Window>();
        internal void Clear(){_windows.Clear();}
        internal static double Start(double now,int startMinutes)
        {
            double day=Math.Floor(now/86400d)*86400d;
            double start=day+startMinutes*60d;
            return start>now?start-86400d:start;
        }
        internal static double End(double start,int startMinutes,int endMinutes)
        {
            // Native TimeHelper includes the entire end minute. Reaching e.g.
            // 08:59:00 is still the old routine; the change is at 09:00:00.
            return start+((endMinutes-startMinutes+1440)%1440)*60d+(endMinutes==1440?0d:60d);
        }
        internal void Record(object routine,double start,double end)
        {if(routine!=null&&end>start)_windows[routine]=new Window{Start=start,End=end};}
        internal bool Contains(object routine,double now)
        {
            Window window;
            // Allow delivery of the native routine-end RPC at the boundary;
            // this is not an extension of the skipped routine's attendance grace.
            return routine!=null&&_windows.TryGetValue(routine,out window)&&now>=window.Start&&now<=window.End+120d;
        }
    }
}
