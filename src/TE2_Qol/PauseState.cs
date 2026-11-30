using System;
using System.Globalization;

namespace TE2_Qol
{
    // Transient room state, deliberately separate from saved capacity/settings.
    internal sealed class PauseState
    {
        internal const string Property="te2qol.pause";
        internal int Host {get;private set;}
        internal bool Guest {get;private set;}
        internal bool Paused {get;private set;}
        private string _epoch;
        private int _revision;
        internal void Reset(int host,bool guest)
        {Host=host;Guest=guest;Paused=false;_epoch=guest?null:Guid.NewGuid().ToString("N");_revision=0;}
        internal bool Set(bool paused)
        {
            if(Guest||Paused==paused)return false;
            Paused=paused;_revision++;return true;
        }
        internal string Encode()
        {return Host.ToString(CultureInfo.InvariantCulture)+"|"+_epoch+"|"+_revision.ToString(CultureInfo.InvariantCulture)+"|"+(Paused?"1":"0");}
        internal bool Accept(string value)
        {
            if(!Guest||string.IsNullOrEmpty(value))return false;
            var p=value.Split('|');int host,revision;Guid epoch;
            if(p.Length!=4||!int.TryParse(p[0],out host)||host!=Host||!int.TryParse(p[2],out revision)||revision<0
                ||(p[3]!="0"&&p[3]!="1"))return false;
            try{epoch=new Guid(p[1]);}catch(FormatException){return false;}catch(OverflowException){return false;}
            if(epoch==Guid.Empty||(_epoch==p[1]&&revision<=_revision))return false;
            _epoch=p[1];_revision=revision;Paused=p[3]=="1";return true;
        }
    }
}
