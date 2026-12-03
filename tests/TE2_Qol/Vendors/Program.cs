using System;
using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;
using TE2_Qol;

class Program
{
    static int checks;
    static void Check(bool value,string message){if(!value)throw new Exception(message);checks++;}
    static VendorManager Setup(int slots=6,int target=6,bool host=true)
    {
        VendorRecovery.Reset();T17NetView.Characters.Clear();T17NetManager.IsMasterClient=host;
        GamePause.Active=false;UnityEngine.Time.realtimeSinceStartup=0;
        RoutineManager.Instance=new RoutineManager();
        GlobalStart.Instance=new GlobalStart();
        var manager=VendorManager.Instance=new VendorManager(slots,target);
        if(!host)VendorRecovery.Tick();return manager;
    }
    static void Tick(float now){UnityEngine.Time.realtimeSinceStartup=now;VendorRecovery.Tick();}
    static ulong Snapshot(int vendor,int npc){return (ulong)(uint)vendor|((ulong)(uint)npc<<12)|(40UL<<24);}
    static void Main()
    {
        var m=Setup();Tick(6);Check(m.Occupied==6,"empty host stock recovers");
        Tick(12);Check(m.Calls==6,"existing vendors stay untouched");
        m=Setup(0);Tick(6);Check(m.Calls==0,"transport/tutorial maps stay empty");
        m=Setup(6,1);m.Async=true;Tick(6);Tick(12);Check(m.Calls==1,"async native delivery respects configured limit");
        m=Setup();m.CanAssign=false;Tick(6);Check(m.Occupied==0,"native candidate rejection retained");
        Check(RoutineManager.Instance.Count==1,"missing vendors schedule one game-time fallback");
        m.CanAssign=true;Tick(22);Check(m.Occupied==0,"real time alone does not trigger fallback");
        RoutineManager.Instance.Advance(299);Tick(23);Check(m.Occupied==0,"fallback waits five game minutes");
        RoutineManager.Instance.Advance(1);Tick(24);Check(m.Occupied==6,"five game minutes retry failed candidate search");
        Check(RoutineManager.Instance.Count==0,"full population removes fallback");
        int calls=m.Calls;RoutineManager.Instance.Advance(3000);Tick(100);Check(m.Calls==calls,"full rooms remain idle");
        m=Setup();m.CanAssign=false;Tick(6);m.CanAssign=true;VendorRecovery.RequestCheck();Tick(7);
        Check(m.Occupied==6&&RoutineManager.Instance.Count==0,"quest/candidate event recovers immediately and cancels fallback");
        m=Setup();m.CanAssign=false;Tick(6);VendorRecovery.Reset();
        Check(RoutineManager.Instance.Count==0,"leave or stop removes scheduled game timer");
        m=Setup(host:false);Tick(6);Check(m.Calls==0,"guest never allocates vendors");
        var slot=m.Vendors[0];Check(VendorRecovery.DelaySnapshot(slot,Snapshot(slot.View.viewID,101)),"missing snapshot character deferred");
        T17NetView.Characters[101]=new Character();Tick(12);
        Check(slot.Character==T17NetView.Characters[101]&&slot.Character.Pins==1,"late character restores native snapshot and pins");
        VendorRecovery.DelaySnapshot(slot,Snapshot(slot.View.viewID,102));
        T17NetView.Characters[103]=new Character();
        Check(!VendorRecovery.DelayAssignment(slot,103,40,new PhotonMessageInfo()),"new native assignment takes precedence");
        slot.Character=T17NetView.Characters[103];T17NetView.Characters[102]=new Character();Tick(18);
        Check(slot.Character==T17NetView.Characters[103],"old snapshot cannot overwrite newer assignment");
        VendorRecovery.DelayAssignment(slot,104,40,new PhotonMessageInfo());VendorRecovery.Cancel(slot);
        T17NetView.Characters[104]=new Character();Tick(24);Check(slot.Character==T17NetView.Characters[103],"unassignment cancels pending retry");
        Check(!VendorRecovery.DelaySnapshot(slot,Snapshot(4090,105)),"mismatched vendor retains native validation");
        m=Setup();GamePause.Active=true;Tick(6);Check(m.Calls==0,"paused host does not refill");
        GamePause.Active=false;Tick(12);Check(m.Occupied==6,"refill resumes after pause");
        m=Setup(host:false);slot=m.Vendors[0];VendorRecovery.DelaySnapshot(slot,Snapshot(slot.View.viewID,106));
        GlobalStart.Instance.Mode=GlobalStart.GLOBALSTART_MODE.LOADING;Tick(90);
        GlobalStart.Instance.Mode=GlobalStart.GLOBALSTART_MODE.IN_LEVEL;T17NetView.Characters[106]=new Character();Tick(96);
        Check(slot.Character==T17NetView.Characters[106],"long level loading does not consume retry window");
        m=Setup(host:false);slot=m.Vendors[0];VendorRecovery.DelayAssignment(slot,109,40,new PhotonMessageInfo());
        T17NetView.Characters[109]=new Character();Tick(6);Check(slot.Character==T17NetView.Characters[109],"late native assignment RPC is replayed locally");
        m=Setup();slot=m.Vendors[0];VendorRecovery.DelaySnapshot(slot,Snapshot(slot.View.viewID,110));Tick(6);
        Check(m.Occupied==5,"host reserves unresolved saved assignment before refilling");
        Tick(67);Check(m.Occupied==6,"host replaces permanently unresolved saved assignment after grace period");
        m=Setup(host:false);slot=m.Vendors[0];VendorRecovery.DelayAssignment(slot,107,40,new PhotonMessageInfo());Tick(65);
        T17NetView.Characters[107]=new Character();Tick(71);Check(slot.Character==null,"stale unresolved assignment expires");
        VendorRecovery.DelayAssignment(slot,108,40,new PhotonMessageInfo());VendorRecovery.Reset();
        T17NetView.Characters[108]=new Character();Tick(77);Check(slot.Character==null,"stop/leave clears pending state");
        Console.WriteLine(checks+" focused vendor recovery checks passed.");
    }
}

// Native/Unity boundary substitutes; the recovery controller itself is compiled from production source.
namespace UnityEngine { public static class Time { public static float realtimeSinceStartup; } }
namespace NetworkLoadable { public enum LOADSTATE { Finished_OK } }
namespace SaveHelpers
{
    public class BitField { ulong data;int used;public BitField(ulong d){data=d;}public uint GetUInt(int n){uint v=(uint)((data>>used)&((1UL<<n)-1));used+=n;return v;} }
}
public struct PhotonMessageInfo { }
public class Character { public int Pins;public void ProcessPins(){Pins++;} }
public class T17NetView
{
    public int viewID;
    public static readonly Dictionary<int,Character> Characters=new Dictionary<int,Character>();
    public static T Find<T>(int id) where T:class {Character c;return Characters.TryGetValue(id,out c)?c as T:null;}
}
public static class T17NetManager { public static bool IsMasterClient; }
public class GlobalStart
{
    public enum GLOBALSTART_MODE { IN_LEVEL,LOADING }
    public static GlobalStart Instance;public GLOBALSTART_MODE Mode;
    public static GlobalStart GetInstance(){return Instance;}public GLOBALSTART_MODE GetMode(){return Mode;}
    public void EndLevel(){ }
}
public class RoutineManager
{
    public class CallbackInGameTimer { public delegate void CallBackTimerEvent();public CallBackTimerEvent Callback;public float Left; }
    public static RoutineManager Instance=new RoutineManager();
    readonly List<CallbackInGameTimer> timers=new List<CallbackInGameTimer>();
    public int Count {get{return timers.Count;}}
    public static RoutineManager GetInstance(){return Instance;}
    public CallbackInGameTimer CreateCallbackTimer(int days,int hours,int minutes,CallbackInGameTimer.CallBackTimerEvent callback,bool relativeToStart)
    {var timer=new CallbackInGameTimer{Left=minutes*60,Callback=callback};timers.Add(timer);return timer;}
    public void RemoveCallbackTimer(CallbackInGameTimer timer){timers.Remove(timer);}
    public void Advance(float gameSeconds){foreach(var timer in timers.ToArray()){timer.Left-=gameSeconds;if(timer.Left<=0){timers.Remove(timer);timer.Callback();}}}
}
public class QuestManager { }
public class Vendor
{
    public Character Character;public readonly T17NetView View;
    private bool m_BlockUnassign;private object m_PendingAssignment,m_PendingItemRefresh,m_ExpireTimer;
    public Vendor(int id){View=new T17NetView{viewID=id};}
    public T GetComponent<T>() where T:class {return View as T;}
    public Character GetCharacter(){return Character;}
    public static int DeserializeVendorID(ulong data){return (int)(data&4095);}
    public bool Deserialize(ulong data,ref string error){Character=T17NetView.Find<Character>((int)((data>>12)&4095));return true;}
    private void RPC_AssignCharacter(int id,int duration,PhotonMessageInfo info){Character=T17NetView.Find<Character>(id);}
    private void RPC_UnassignCharacter(){Character=null;}
}
public class VendorManager
{
    public static VendorManager Instance;private readonly Vendor[] m_Vendors;
    public int m_MaxVendors,Calls;public bool CanAssign=true,Async;
    public Vendor[] Vendors {get{return m_Vendors;}}
    public int Occupied {get{int n=0;foreach(var v in m_Vendors)if(v.Character!=null)n++;return n;}}
    public VendorManager(int slots,int target){m_MaxVendors=target;m_Vendors=new Vendor[slots];for(int n=0;n<slots;n++)m_Vendors[n]=new Vendor(n+1);}
    public static VendorManager GetInstance(){return Instance;}
    public NetworkLoadable.LOADSTATE GetLoadState(){return NetworkLoadable.LOADSTATE.Finished_OK;}
    private void AssignRandomCharacter(Vendor vendor){Calls++;if(CanAssign){VendorRecovery.Requested(vendor);if(!Async)vendor.Character=new Character();}}
    public bool DeserializeBinary(){return true;}
}
namespace TE2_Qol
{
    static class GamePause { internal static bool Active; }
    static class Plugin { internal static readonly Logger Log=new Logger(); }
    class Logger { internal void LogWarning(string message){throw new Exception(message);} }
}
namespace HarmonyLib
{
    [AttributeUsage(AttributeTargets.Method)]class HarmonyPrefix:Attribute { }
    [AttributeUsage(AttributeTargets.Method)]class HarmonyPostfix:Attribute { }
    [AttributeUsage(AttributeTargets.Method)]class HarmonyTranspiler:Attribute { }
    [AttributeUsage(AttributeTargets.Method)]class HarmonyPatch:Attribute { public HarmonyPatch(Type type,string name){ } }
    static class AccessTools
    {
        public static FieldInfo Field(Type type,string name){return type.GetField(name,BindingFlags.Instance|BindingFlags.NonPublic);}
        public static MethodInfo Method(Type type,string name){return type.GetMethod(name,BindingFlags.Instance|BindingFlags.Static|BindingFlags.Public|BindingFlags.NonPublic);}
    }
    class CodeInstruction { public object operand;public OpCode opcode; }
}
