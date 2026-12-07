using System;
using System.Globalization;

namespace TE2_Qol
{
    // Shared gameplay values are independent of each client's UI size and config file.
    internal sealed class SessionSettings
    {
        internal readonly int Backpack, Drawer, Hidden, Potato, Training, HeatDecay;
        internal readonly float Search, Movement;
        internal readonly bool SharedDesks, DisableFriendlyFire, SleepAcceleration;
        internal SessionSettings(int backpack,int drawer,int hidden,int potato,float search,float movement,bool sharedDesks=false,bool disableFriendlyFire=false,bool sleepAcceleration=false,
            int training=1,int heatDecay=1)
        {
            Backpack=backpack;Drawer=drawer;Hidden=hidden;Potato=potato;Search=search;Movement=movement;
            SharedDesks=sharedDesks;DisableFriendlyFire=disableFriendlyFire;SleepAcceleration=sleepAcceleration;
            Training=training;HeatDecay=heatDecay;
        }
        internal bool Valid
        {
            get {return Backpack>=6&&Backpack<=18&&Backpack%6==0
                &&Drawer>=0&&Drawer<=24&&Drawer%6==0&&Hidden>=0&&Hidden<=24&&Hidden%6==0
                &&Potato>=10&&Potato<=60&&Potato%10==0
                &&Finite(Search)&&Search>=0&&Search<=1&&Finite(Movement)&&Movement>=1&&Movement<=3
                &&Training==NormalizePlayerRate(Training)&&HeatDecay==NormalizePlayerRate(HeatDecay);}
        }
        internal bool HasCustomPlayerRates {get{return Training!=1||HeatDecay!=1;}}
        internal static int NormalizePlayerRate(int multiplier){return Math.Max(1,Math.Min(5,multiplier));}
        private static bool Finite(float value){return !float.IsNaN(value)&&!float.IsInfinity(value);}
        internal bool Same(SessionSettings other)
        {return other!=null&&Backpack==other.Backpack&&Drawer==other.Drawer&&Hidden==other.Hidden
            &&Potato==other.Potato&&Search==other.Search&&Movement==other.Movement&&SharedDesks==other.SharedDesks
            &&DisableFriendlyFire==other.DisableFriendlyFire&&SleepAcceleration==other.SleepAcceleration&&Training==other.Training&&HeatDecay==other.HeatDecay;}
        internal bool SameCapacity(SessionSettings other)
        {return other!=null&&Backpack==other.Backpack&&Drawer==other.Drawer&&Hidden==other.Hidden&&SharedDesks==other.SharedDesks;}
    }

    internal sealed class SessionFrame
    {
        internal const string Version="1.46.0";
        private static readonly Version PlayerRatesVersion=new Version(1,45,0);
        internal const string Property="TE2_Qol.session.v1";
        internal const string Acknowledgement="TE2_Qol.ready.v1";
        internal readonly int Host, Revision;
        internal readonly string Epoch;
        internal readonly SessionSettings Settings;
        internal SessionFrame(int host,string epoch,int revision,SessionSettings settings)
        {Host=host;Epoch=epoch;Revision=revision;Settings=settings;}
        internal string Encode(bool includePlayerRates=true)
        {
            var c=CultureInfo.InvariantCulture;
            string payload=string.Join("|",new[]{includePlayerRates?"5":"4",Version,Host.ToString(c),Epoch,Revision.ToString(c),
                Settings.Backpack.ToString(c),Settings.Drawer.ToString(c),Settings.Hidden.ToString(c),
                Settings.Potato.ToString(c),Settings.Search.ToString("R",c),Settings.Movement.ToString("R",c),Settings.SharedDesks?"1":"0",Settings.DisableFriendlyFire?"1":"0",Settings.SleepAcceleration?"1":"0"});
            return includePlayerRates?payload+"|"+Settings.Training.ToString(c)+"|"+Settings.HeatDecay.ToString(c):payload;
        }
        internal static bool SupportsPlayerRates(string version)
        {
            if(string.IsNullOrEmpty(version))return false;
            try{return new Version(version).CompareTo(PlayerRatesVersion)>=0;}
            catch(ArgumentException){return false;}
            catch(FormatException){return false;}
            catch(OverflowException){return false;}
        }
        internal static bool TryDecode(string text,out SessionFrame frame,bool saved=false)
        {
            frame=null;if(string.IsNullOrEmpty(text)||text.Length>256)return false;
            string[] p=text.Split('|');int host,revision,pack,drawer,hidden,potato;float search,movement;Guid epoch;
            var c=CultureInfo.InvariantCulture;
            bool legacy=saved&&p.Length==11&&p[0]=="1";
            bool previous=saved&&p.Length==12&&p[0]=="2";
            bool combat=saved&&p.Length==13&&p[0]=="3";
            bool rates=p.Length==16&&p[0]=="5";
            bool sleep=rates||(p.Length==14&&p[0]=="4");
            int training=1,heatDecay=1;
            if((!legacy&&!previous&&!combat&&!sleep)||(!legacy&&p[11]!="0"&&p[11]!="1")
                ||((combat||sleep)&&p[12]!="0"&&p[12]!="1")||(sleep&&p[13]!="0"&&p[13]!="1")||!GuidTryParse(p[3],out epoch)
                ||!int.TryParse(p[2],NumberStyles.Integer,c,out host)||host<0
                ||!int.TryParse(p[4],NumberStyles.Integer,c,out revision)||revision<1
                ||!int.TryParse(p[5],NumberStyles.Integer,c,out pack)
                ||!int.TryParse(p[6],NumberStyles.Integer,c,out drawer)
                ||!int.TryParse(p[7],NumberStyles.Integer,c,out hidden)
                ||!int.TryParse(p[8],NumberStyles.Integer,c,out potato)
                ||!float.TryParse(p[9],NumberStyles.Float,c,out search)
                ||!float.TryParse(p[10],NumberStyles.Float,c,out movement)
                ||(rates&&(!int.TryParse(p[14],NumberStyles.Integer,c,out training)||!int.TryParse(p[15],NumberStyles.Integer,c,out heatDecay))))return false;
            var settings=new SessionSettings(pack,drawer,hidden,potato,search,movement,!legacy&&p[11]=="1",(combat||sleep)&&p[12]=="1",sleep&&p[13]=="1",training,heatDecay);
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
