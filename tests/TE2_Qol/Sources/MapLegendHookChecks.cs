using System.Reflection;
using TE2_Qol;

internal static class MapLegendHookChecks
{
    internal static void Run(Action<bool,string> check)
    {
        var flags=BindingFlags.Static|BindingFlags.NonPublic;
        var before=typeof(MapLegendPatches).GetMethod("Before",flags);
        var after=typeof(MapLegendPatches).GetMethod("After",flags);
        var target=(MethodBase)typeof(MapLegendPatches).GetMethod("Target",flags).Invoke(null,null);
        check(target.Name=="CheckMarkup"&&target.GetParameters().Single().ParameterType==typeof(string),"production footer hook targets the native string overload");
        void Prefix(T17Text text)=>before.Invoke(null,new object[]{text});
        void Postfix(T17Text text)=>after.Invoke(null,new object[]{text});
        Prefix(null);Postfix(null);
        check(T17Text.ComponentReads==0&&MapLegendFit.Gets==0,"a null native text never enters Unity component lookup in either hook");
        var stale=new T17Text{Destroyed=true,m_LocalizationTag="Text.Menu.Legend02"};
        check(!ReferenceEquals(stale,null)&&stale==null,"fixture models a real managed reference whose Unity native object was destroyed");
        // Replay the reported RootMenu.Show -> SetGamerForEventSystem ->
        // CheckMarkup path, including native's early return and its postfix.
        Prefix(stale);target.Invoke(stale,new object[]{"original footer"});Postfix(stale);
        check(stale.NativeCalls==1&&T17Text.ComponentReads==0,"stale frontend label preserves native early return and lets menu initialization continue");
        var staleMap=new T17Text{Destroyed=true,m_LocalizationTag="Text.Menu.Legend08"};
        Prefix(staleMap);Postfix(staleMap);
        check(MapLegendFit.Gets==0,"destroyed map labels do not add or retrieve a fitter");
        var ordinary=new T17Text{m_LocalizationTag="Text.Menu.Legend02"};
        Prefix(ordinary);target.Invoke(ordinary,new object[]{"normal frontend"});Postfix(ordinary);
        check(ordinary.Text=="normal frontend"&&ordinary.NativeCalls==1&&MapLegendFit.Gets==0,"a live frontend label still renders through the original method without adding map behavior");
        foreach(string tag in new[]{"Text.Menu.Legend08","Text.Menu.Legend08_PC"}){
            var map=new T17Text{m_LocalizationTag=tag};Prefix(map);target.Invoke(map,new object[]{"live map"});Postfix(map);
            check(map.Fit.Before==1&&map.Fit.After==1&&map.Text=="live map","live map fitting remains active for "+tag);
            map.m_LocalizationTag="Text.Menu.Legend02";Prefix(map);Postfix(map);
            check(map.Fit.Restored==1&&map.Fit.After==1,"shared footer restores its map typography when returning to frontend "+tag);
        }
        var removedDuringCall=new T17Text{m_LocalizationTag="Text.Menu.Legend08"};Prefix(removedDuringCall);removedDuringCall.Destroyed=true;Postfix(removedDuringCall);
        check(removedDuringCall.Fit.Before==1&&removedDuringCall.Fit.After==0,"postfix skips a text destroyed after the prefix");
    }
}

// Only the Unity lifetime boundary is replaced. The tested prefix/postfix are
// compiled directly from production MapLegendPatches.cs, not copied into tests.
public sealed class T17Text
{
    public bool Destroyed;public string m_LocalizationTag,Text;public int NativeCalls;
    public static int ComponentReads;internal MapLegendFit Fit;
    public T GetComponent<T>() where T:class {ComponentReads++;if(Destroyed)throw new NullReferenceException("GetComponentFastPath on destroyed native component");return Fit as T;}
    private void CheckMarkup(string text){NativeCalls++;if(this==null)return;Text=text;}
    public static bool operator ==(T17Text left,T17Text right)
    {
        if(ReferenceEquals(left,right))return true;
        if(ReferenceEquals(left,null))return right.Destroyed;
        if(ReferenceEquals(right,null))return left.Destroyed;
        return false;
    }
    public static bool operator !=(T17Text left,T17Text right)=>!(left==right);
    public override bool Equals(object other)=>ReferenceEquals(this,other);
    public override int GetHashCode()=>System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(this);
}
namespace TE2_Qol
{
    internal sealed class MapLegendFit
    {
        internal static int Gets;internal int Before,After,Restored;
        internal static MapLegendFit Get(T17Text text){Gets++;if(text.Destroyed)throw new NullReferenceException("Destroyed map text");return text.Fit??=new MapLegendFit();}
        internal void BeforeParse(){Before++;}internal void Parsed(){After++;}internal void Restore(){Restored++;}
    }
    internal static class MapLegendLayout
    {
        internal static bool Relevant(string tag)=>tag=="Text.Menu.Legend08"||tag=="Text.Menu.Legend08_PC";
    }
}
