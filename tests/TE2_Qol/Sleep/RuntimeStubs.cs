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
public class Gamer
{
    public enum CharacterSelectionStage {Loading,EnabledInGame}
    public CharacterSelectionStage m_eCharacterSelectionStage=CharacterSelectionStage.EnabledInGame;
    public bool Local=true;
    public bool IsLocal()=>Local;
}
public class Player:Character
{
    public static List<Player> Players=new();
    public Gamer m_Gamer=new();public bool Sleeping=true,Disabled,KnockedOut,m_bIsWantedForSolitary;
    public object m_CharacterStats=new();
    public static List<Player> GetAllPlayers()=>Players;
    public bool GetIsDisabled()=>Disabled;public bool GetIsKnockedOut()=>KnockedOut;public bool GetIsSleepingInOwnBed()=>Sleeping;
}
public class Room {}
public class PhotonPlayer {public int ID=1;}
public static class PhotonNetwork {public static Room room;public static PhotonPlayer masterClient=new();}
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
    internal static class MultiplayerSession {internal static bool Ready=true;internal static SessionSettings Settings=new(6,12,6,10,1,1,false,false,true);}
    internal static class QolPeers {internal static bool Online,AllSupported=true;}
    internal static class CoordinatedStop {internal static bool Active;}
    internal static class HostProfileResume {internal static bool Active;}
}
namespace TE2_ModMenu {public enum PeerSupport {Pending,Supported,Unsupported}}
