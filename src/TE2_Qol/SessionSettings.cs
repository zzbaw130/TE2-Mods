using System;
using System.Globalization;

namespace TE2_Qol
{
    // Shared gameplay values are independent of each client's UI size and config file.
    internal sealed class SessionSettings
    {
        internal readonly int Backpack, Drawer, Hidden, Potato;
        internal readonly float Search, Movement;
        internal readonly bool SharedDesks, DisableFriendlyFire, SleepAcceleration;
        internal SessionSettings(int backpack,int drawer,int hidden,int potato,float search,float movement,bool sharedDesks=false,bool disableFriendlyFire=false,bool sleepAcceleration=false)
        {Backpack=backpack;Drawer=drawer;Hidden=hidden;Potato=potato;Search=search;Movement=movement;SharedDesks=sharedDesks;DisableFriendlyFire=disableFriendlyFire;SleepAcceleration=sleepAcceleration;}
        internal bool Valid
        {
            get {return Backpack>=6&&Backpack<=18&&Backpack%6==0
                &&Drawer>=0&&Drawer<=24&&Drawer%6==0&&Hidden>=0&&Hidden<=24&&Hidden%6==0
                &&Potato>=10&&Potato<=60&&Potato%10==0
                &&Finite(Search)&&Search>=0&&Search<=1&&Finite(Movement)&&Movement>=1&&Movement<=3;}
        }
        private static bool Finite(float value){return !float.IsNaN(value)&&!float.IsInfinity(value);}
        internal bool Same(SessionSettings other)
        {return other!=null&&Backpack==other.Backpack&&Drawer==other.Drawer&&Hidden==other.Hidden
            &&Potato==other.Potato&&Search==other.Search&&Movement==other.Movement&&SharedDesks==other.SharedDesks&&DisableFriendlyFire==other.DisableFriendlyFire&&SleepAcceleration==other.SleepAcceleration;}
        internal bool SameCapacity(SessionSettings other)
        {return other!=null&&Backpack==other.Backpack&&Drawer==other.Drawer&&Hidden==other.Hidden&&SharedDesks==other.SharedDesks;}
    }

    internal sealed class SessionFrame
    {
        internal const string Version="1.39.0";
        internal const string Property="TE2_Qol.session.v1";
        internal const string Acknowledgement="TE2_Qol.ready.v1";
        internal readonly int Host, Revision;
        internal readonly string Epoch;
        internal readonly SessionSettings Settings;
        internal SessionFrame(int host,string epoch,int revision,SessionSettings settings)
        {Host=host;Epoch=epoch;Revision=revision;Settings=settings;}
        internal string Encode()
        {
            var c=CultureInfo.InvariantCulture;
            return string.Join("|",new[]{"4",Version,Host.ToString(c),Epoch,Revision.ToString(c),
                Settings.Backpack.ToString(c),Settings.Drawer.ToString(c),Settings.Hidden.ToString(c),
                Settings.Potato.ToString(c),Settings.Search.ToString("R",c),Settings.Movement.ToString("R",c),Settings.SharedDesks?"1":"0",Settings.DisableFriendlyFire?"1":"0",Settings.SleepAcceleration?"1":"0"});
        }
        internal static bool TryDecode(string text,out SessionFrame frame,bool saved=false)
        {
            frame=null;if(string.IsNullOrEmpty(text)||text.Length>256)return false;
            string[] p=text.Split('|');int host,revision,pack,drawer,hidden,potato;float search,movement;Guid epoch;
            var c=CultureInfo.InvariantCulture;
            bool legacy=saved&&p.Length==11&&p[0]=="1";
            bool previous=saved&&p.Length==12&&p[0]=="2";
            bool combat=saved&&p.Length==13&&p[0]=="3";
            bool current=p.Length==14&&p[0]=="4";
            if((!legacy&&!previous&&!combat&&!current)||(!legacy&&p[11]!="0"&&p[11]!="1")
                ||((combat||current)&&p[12]!="0"&&p[12]!="1")||(current&&p[13]!="0"&&p[13]!="1")||!GuidTryParse(p[3],out epoch)
                ||!int.TryParse(p[2],NumberStyles.Integer,c,out host)||host<0
                ||!int.TryParse(p[4],NumberStyles.Integer,c,out revision)||revision<1
                ||!int.TryParse(p[5],NumberStyles.Integer,c,out pack)
                ||!int.TryParse(p[6],NumberStyles.Integer,c,out drawer)
                ||!int.TryParse(p[7],NumberStyles.Integer,c,out hidden)
                ||!int.TryParse(p[8],NumberStyles.Integer,c,out potato)
                ||!float.TryParse(p[9],NumberStyles.Float,c,out search)
                ||!float.TryParse(p[10],NumberStyles.Float,c,out movement))return false;
            var settings=new SessionSettings(pack,drawer,hidden,potato,search,movement,!legacy&&p[11]=="1",(combat||current)&&p[12]=="1",current&&p[13]=="1");
            if(!settings.Valid)return false;
            frame=new SessionFrame(host,epoch.ToString("N"),revision,settings);return true;
        }
        private static bool GuidTryParse(string value,out Guid result)
        {try{result=new Guid(value);return value.Length==32;}catch(FormatException){result=Guid.Empty;return false;}catch(OverflowException){result=Guid.Empty;return false;}}
    }

    internal sealed class SessionReplica
    {
        internal SessionFrame Frame {get;private set;}
        internal void Reset(){Frame=null;}
        // RPCs from an earlier level/authority must not restore an obsolete configuration.
        internal bool Accept(SessionFrame incoming,int currentHost,bool fromRoom)
        {
            if(incoming==null||incoming.Host!=currentHost||!incoming.Settings.Valid)return false;
            if(Frame!=null&&Frame.Host==incoming.Host)
            {
                if(Frame.Epoch==incoming.Epoch&&incoming.Revision<=Frame.Revision)return false;
                if(Frame.Epoch!=incoming.Epoch&&!fromRoom)return false;
            }
            Frame=incoming;return true;
        }
    }
}
