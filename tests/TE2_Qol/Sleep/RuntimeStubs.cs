public enum Routines {FreeTime,RollCall,JobTime,LightsOut,Lockdown,MealTime}
public class RoutinesData
{
    public bool m_bIsTimedPrison;
    public List<Routine> m_Routines=new();
    public class Routine
    {
        public Routines m_BaseRoutineType;
        public int StartInMinutes,EndInMinutes;
        public bool IsTimeWithinRoutine(int hour,int minute)
        {
            int time=hour*60+minute;
            return StartInMinutes<=EndInMinutes?time>=StartInMinutes&&time<=EndInMinutes:time>=StartInMinutes||time<=EndInMinutes;
        }
    }
}
public class RoutineManager
{
    public static RoutineManager Instance;
    private RoutinesData m_RoutinesData;
    public RoutinesData Data=>m_RoutinesData;
    public RoutinesData.Routine Current;
    public float Seconds;
    public bool m_bFastForward,Frozen,Lockdown,Ready=true;
    public int SyncCalls;
    public RoutineManager(RoutinesData data){m_RoutinesData=data;Instance=this;}
    public static RoutineManager GetInstance()=>Instance;
    public RoutinesData.Routine GetCurrentRoutine()=>Current;
    public RoutinesData.Routine GetFirstRoutineOfType(Routines type)=>Data.m_Routines.FirstOrDefault(r=>r.m_BaseRoutineType==type);
    public float GetElapsedSeconds()=>Seconds;
    public bool IsTimeFrozen()=>Frozen;
    public void SetTimeFrozenRPC(bool frozen){Frozen=frozen;SyncCalls++;}
    public bool IsLockdownActive()=>Lockdown;
    public bool RoutineManagerReady()=>Ready;
    public void Set(float seconds)
    {
        Seconds=seconds;var time=TimeSpan.FromSeconds(seconds);
        Current=Data.m_Routines.Single(r=>r.IsTimeWithinRoutine(time.Hours,time.Minutes));
    }
    public float NativeFactor()
    {
        bool night=Current.m_BaseRoutineType==Routines.LightsOut&&Player.Players.Count>0&&Player.Players.All(p=>p.Sleeping);
        TE2_Qol.SleepAccelerationPatches.NativeSleep(ref night);
        return TE2_Qol.SleepAccelerationRuntime.FastForwardEnabled(this)||night?100:1;
    }
    public void Step(float realSeconds)
    {
        UpdateManager.deltaTime=realSeconds;
        TE2_Qol.SleepAccelerationPatches.BeforeTime(this,out float before);
        float rate=30f*NativeFactor();TE2_Qol.SleepAccelerationPatches.Rate(this,ref rate);
        Seconds+=rate*realSeconds;
        TE2_Qol.SleepAccelerationPatches.AfterTime(this,before);
        Set(Seconds);
    }
}
public class Character {public int GraceResets;public virtual void ResetGetToRoutineTimer(bool force){GraceResets++;}}
public class StudyInteraction {}
public class GymInteraction {}
public struct HiddenFloat {public float Value;public static implicit operator float(HiddenFloat value)=>value.Value;}
public class CharacterStats
{
    public bool m_bIsPlayer=true;
    public HiddenFloat m_HeatDecayRate=new(){Value=.5f};
    public float Intellect,Strength,Cardio;
    public void IncreaseIntellectRPC(float amount){Intellect+=amount;}
    public void IncreaseStrengthRPC(float amount){Strength+=amount;}
    public void IncreaseCardioRPC(float amount){Cardio+=amount;}
}
public class Gamer
{
    public enum CharacterSelectionStage {Loading,EnabledInGame}
    public CharacterSelectionStage m_eCharacterSelectionStage=CharacterSelectionStage.EnabledInGame;
    public bool Local=true;
    public Rewired.Player m_RewiredPlayer=new();
    public bool IsLocal()=>Local;
}
public class Player:Character
{
    public static List<Player> Players=new();
    public Gamer m_Gamer=new();public bool Sleeping=true,Disabled,KnockedOut,m_bIsWantedForSolitary;
    public object m_CharacterStats=new();
    public int Blocks,Swallows;
    public void SetBlockInteraction(){Blocks++;}public void SwallowStopInteraction(){Swallows++;}
    public static List<Player> GetAllPlayers()=>Players;
    public bool GetIsDisabled()=>Disabled;public bool GetIsKnockedOut()=>KnockedOut;public bool GetIsSleepingInOwnBed()=>Sleeping;
}
public class Room {}
public class PhotonPlayer {public int ID=1;}
public static class PhotonNetwork {public static Room room;public static PhotonPlayer masterClient=new();public static PhotonPlayer[] otherPlayers=Array.Empty<PhotonPlayer>();}
public static class T17NetManager {public static bool IsMasterClient=true;}
public static class UpdateManager {public static float deltaTime=.1f;}
public class GlobalStart
{
    public enum GLOBALSTART_MODE {IN_LEVEL,FRONTEND}
    public static GlobalStart Instance=new();public GLOBALSTART_MODE Mode=GLOBALSTART_MODE.IN_LEVEL;
    public static GlobalStart GetInstance()=>Instance;public GLOBALSTART_MODE GetMode()=>Mode;
}
public class PrisonConfig {public enum ConfigType {Cooperative,Versus,Singleplayer}}
public class ConfigManager {public static ConfigManager Instance=new();public PrisonConfig.ConfigType gameType;public static ConfigManager GetInstance()=>Instance;}
public class LevelScript
{
    public enum PRISON_TYPE {Classic,Transport}
    public enum PRISON_ENUM {CentrePerks,Tutorial}
    public class Info {public PRISON_TYPE m_PrisonType;public PRISON_ENUM m_PrisonEnum;}
    public static Info Level=new();public static Info GetCurrentLevelInfo()=>Level;
}
public static class CutsceneManagerBase {public static bool Playing;public static bool IsACutscenePlaying()=>Playing;}
public class JobsManager {}
public class DeskInteraction {}
public class AICharacter_Guard {}
public class AICharacter_JobOfficer {public static bool OnTime;public static bool CharacterOnTime()=>OnTime;}
public class ObjectiveManager {}
namespace TE2_Qol
{
    internal static class QolText {internal static string T(string key)=>key;}
    internal static class Plugin {internal static TestLog Log=new();}
    internal class TestLog {internal int Warnings;internal void LogWarning(string text){Warnings++;}}
    internal static class MultiplayerSession {internal static bool Ready=true,PlayerRatesAvailable=true;internal static SessionSettings Settings=new(6,12,6,10,1,1,false,false,true);}
    internal static class QolPeers {internal static bool Online,AllSupported=true;}
    internal static class CoordinatedStop {internal static bool Active;}
    internal static class HostProfileResume {internal static bool Active;}
}
namespace TE2_ModMenu {public enum PeerSupport {Pending,Supported,Unsupported}}
namespace UnityEngine {public static class Time {public static int frameCount;}}
namespace Rewired
{
    public class Player
    {
        public HashSet<string> Held=new(),Up=new();
        public bool GetButton(string action)=>Held.Contains(action);public bool GetButtonUp(string action)=>Up.Contains(action);
    }
}
public class T17DialogBox
{
    public delegate void DialogEvent(T17DialogBox box);
    public enum Symbols {Warning}
    public DialogEvent OnConfirm,OnDecline,OnCancel,OnUpdate;
    public bool IsActive;
    public void Initialize(bool confirm,bool decline,bool cancel,string title,string message,string yes,string no,string back,Symbols symbol,bool localTitle,bool localMessage)
    {OnConfirm=OnDecline=OnCancel=OnUpdate=null;if(T17DialogBoxManager.ThrowInitialize)throw new Exception("UI initialization failed");}
    public void Show(){T17DialogBoxManager.Queue.Add(this);if(T17DialogBoxManager.AutoShow)T17DialogBoxManager.Flush();}
    public void Hide(){IsActive=false;T17DialogBoxManager.ReleaseMe(this);}
    // Matches native ordering: Hide releases the pool entry before reading the callback.
    public void Confirm(){Hide();OnConfirm?.Invoke(this);}public void Decline(){Hide();OnDecline?.Invoke(this);}public void Cancel(){Hide();OnCancel?.Invoke(this);}
}
public class T17DialogBoxManager
{
    public static T17DialogBoxManager Instance=new();
    public static T17DialogBox Box=new();
    public static List<T17DialogBox> Queue=new();
    public static bool Other,AutoShow=true,ThrowInitialize,Unavailable,Bound;
    public static int Requests,Releases;public static Player Target;public static bool Single;
    public static void Reset(){Instance=new();Box=new();Queue.Clear();Other=ThrowInitialize=Unavailable=Bound=false;AutoShow=true;Requests=Releases=0;Target=null;Single=false;}
    public static bool HasAnyOpenDialogs()=>Other||Box.IsActive;
    public static bool HasDialogsForGamer(Gamer gamer)=>gamer!=null&&(Other||Bound);
    public static T17DialogBox GetDialog(bool single,Player target,bool abovePause)
    {Requests++;if(Unavailable||Box.IsActive||Queue.Contains(Box))return null;Single=single;Target=target;Bound=true;return Box;}
    public static void ReleaseMe(T17DialogBox box){Queue.Remove(box);Bound=false;Releases++;}
    public static void Flush(){foreach(var box in Queue)box.IsActive=true;Queue.Clear();}
}
