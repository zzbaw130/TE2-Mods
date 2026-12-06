using System;
using System.Reflection;
using HarmonyLib;

namespace TE2_Qol
{
    internal static class SleepAccelerationRuntime
    {
        private static readonly FieldInfo RoutineData=AccessTools.Field(typeof(RoutineManager),"m_RoutinesData");
        private static readonly SleepRoutineLedger Ledger=new SleepRoutineLedger();
        private static RoutineManager _clock;
        private static RoutinesData _data;
        private static RoutinesData.Routine _morning;
        private static Room _room;
        private static int _host;
        private static bool _active,_owned,_suspended,_remoteManaged,_morningBlocked;
        private static double _target,_lastTime;
        internal static bool Active {get{return _active;}}
        internal static bool MorningBlocked {get{return _morningBlocked;}}
        internal static void Initialize(){Shutdown();_suspended=false;}
        private static void Release()
        {
            // Only release the native flag acquired by this feature. The native
            // night-sleep multiplier and unrelated fast-forward owners stay intact.
            bool sync=_owned&&_clock!=null;
            if(sync)_clock.m_bFastForward=false;
            _active=false;_owned=false;
            if(sync)SyncClock();
        }
        private static void SyncClock()
        {
            if(_clock==null||!T17NetManager.IsMasterClient||!QolPeers.Online||!object.ReferenceEquals(_room,PhotonNetwork.room)
                ||PhotonNetwork.masterClient==null||PhotonNetwork.masterClient.ID!=_host)return;
            // This existing public method broadcasts the native reliable
            // RPC_SyncTime. Reapply the SAME freeze value; do not freeze/unfreeze
            // the world or ask clients to push their clocks back to the host.
            _clock.SetTimeFrozenRPC(_clock.IsTimeFrozen());
        }
        internal static void Shutdown()
        {
            SoloSleepConfirmation.Reset();
            bool wasActive=_active;
            if(_remoteManaged&&_clock!=null&&!T17NetManager.IsMasterClient)_clock.m_bFastForward=false;
            Release();if(wasActive)ResetAttendance();
            Ledger.Clear();_clock=null;_data=null;_morning=null;_room=null;_host=0;_lastTime=0;_suspended=true;_remoteManaged=false;_morningBlocked=false;
        }
        internal static void Destroyed(RoutineManager clock)
        {if(object.ReferenceEquals(clock,_clock)){Shutdown();_suspended=false;}}
        private static bool Supported()
        {return MultiplayerSession.Ready&&MultiplayerSession.Settings.SleepAcceleration&&(!QolPeers.Online||QolPeers.AllSupported);}
        private static bool AllInBed()
        {
            var players=Player.GetAllPlayers();int count=0;
            for(int i=0;i<players.Count;i++)
            {
                var player=players[i];if(player==null||player.m_Gamer==null)continue;
                count++;
                if(player.m_CharacterStats==null||player.m_Gamer.m_eCharacterSelectionStage!=Gamer.CharacterSelectionStage.EnabledInGame
                    ||player.GetIsDisabled()||player.GetIsKnockedOut()||player.m_bIsWantedForSolitary||!player.GetIsSleepingInOwnBed())return false;
            }
            return count>0;
        }
        private static Player SoloPlayerInBed()
        {
            if(QolPeers.Online&&PhotonNetwork.otherPlayers.Length!=0)return null;
            var players=Player.GetAllPlayers();Player solo=null;
            for(int i=0;i<players.Count;i++)
            {
                var player=players[i];if(player==null||player.m_Gamer==null)continue;
                if(solo!=null)return null;solo=player;
            }
            return solo!=null&&solo.m_Gamer.IsLocal()&&solo.m_CharacterStats!=null&&solo.GetIsSleepingInOwnBed()?solo:null;
        }
        private static bool Allowed(bool supported)
        {
            var start=GlobalStart.GetInstance();var config=ConfigManager.GetInstance();var level=LevelScript.GetCurrentLevelInfo();
            return !_suspended&&!CoordinatedStop.Active&&!HostProfileResume.Active&&supported
                &&start!=null&&start.GetMode()==GlobalStart.GLOBALSTART_MODE.IN_LEVEL&&_clock.RoutineManagerReady()
                &&config!=null&&config.gameType!=PrisonConfig.ConfigType.Versus
                &&level!=null&&level.m_PrisonType!=LevelScript.PRISON_TYPE.Transport&&level.m_PrisonEnum!=LevelScript.PRISON_ENUM.Tutorial
                &&_data!=null&&!_data.m_bIsTimedPrison&&_morning!=null&&!_clock.IsTimeFrozen()
                &&!_clock.IsLockdownActive()&&!CutsceneManagerBase.IsACutscenePlaying();
        }
        internal static void Tick(){var clock=RoutineManager.GetInstance();if(clock!=null)Tick(clock);else if(_clock!=null)Destroyed(_clock);}
        internal static void Tick(RoutineManager clock)
        {
            // Awake precedes the native routine asset being assigned in StartInit.
            // Do not dereference or cache that uninitialized asset.
            if(!clock.RoutineManagerReady())
            {SoloSleepConfirmation.Reset();bool wasActive=_active;Release();if(wasActive)ResetAttendance();_morningBlocked=false;return;}
            double now=clock.GetElapsedSeconds();
            int host=QolPeers.Online&&PhotonNetwork.masterClient!=null?PhotonNetwork.masterClient.ID:0;
            if(!object.ReferenceEquals(_clock,clock)||!object.ReferenceEquals(_room,PhotonNetwork.room)||host!=_host||now+1d<_lastTime)
            {
                // A promoted guest must not inherit a stale sleep flag forever.
                bool inherited=(_active||_remoteManaged)&&object.ReferenceEquals(_clock,clock);
                SoloSleepConfirmation.Reset();
                Release();if(inherited)clock.m_bFastForward=false;
                Ledger.Clear();_clock=clock;_room=PhotonNetwork.room;_host=host;_remoteManaged=false;_morningBlocked=false;
                _data=(RoutinesData)RoutineData.GetValue(clock);
                _morning=_data==null?null:clock.GetFirstRoutineOfType(Routines.RollCall);
            }
            _lastTime=now;
            bool supported=Supported();
            bool master=T17NetManager.IsMasterClient;
            if(!master)
            {
                if(supported)_remoteManaged=true;
                else if(!clock.m_bFastForward)_remoteManaged=false;
            }
            var routine=clock.GetCurrentRoutine();
            var time=TimeSpan.FromSeconds(now);
            bool morning=routine==_morning||(_morning!=null&&_morning.IsTimeWithinRoutine(time.Hours,time.Minutes));
            bool allowed=Allowed(supported);_morningBlocked=allowed&&morning;
            bool desired=allowed&&routine!=null&&!morning&&AllInBed();
            // Starting during ordinary LightsOut belongs entirely to the native
            // code; a daytime session may continue across LightsOut until morning.
            if(!_active&&routine!=null&&routine.m_BaseRoutineType==Routines.LightsOut&&!clock.m_bFastForward)desired=false;
            if(master&&desired&&!_owned&&clock.m_bFastForward)desired=false;
            var solo=supported?SoloPlayerInBed():null;
            if(!supported)SoloSleepConfirmation.Reset();
            bool daytime=routine!=null&&routine.m_BaseRoutineType!=Routines.LightsOut;
            bool consent=SoloSleepConfirmation.Allow(solo,desired&&daytime);
            if(desired&&daytime&&!consent)desired=false;
            if(!desired)
            {
                bool wasActive=_active;Release();
                if(wasActive)ResetAttendance();
                return;
            }
            if(!_active)
            {
                _target=Math.Floor(now/86400d)*86400d+_morning.StartInMinutes*60d;
                if(_target<=now)_target+=86400d;
            }
            _active=true;
            if(master)
            {bool acquired=!_owned;clock.m_bFastForward=true;_owned=true;if(acquired)SyncClock();}
            Record(routine,now);
        }
        private static void ResetAttendance()
        {
            var players=Player.GetAllPlayers();
            for(int i=0;i<players.Count;i++)
            {
                var p=players[i];
                if(p!=null&&p.m_Gamer!=null&&p.m_Gamer.IsLocal())p.ResetGetToRoutineTimer(false);
            }
        }
        private static void Record(RoutinesData.Routine routine,double now)
        {
            if(routine==null||routine==_morning)return;
            double start=SleepRoutineLedger.Start(now,routine.StartInMinutes);
            Ledger.Record(routine,start,SleepRoutineLedger.End(start,routine.StartInMinutes,routine.EndInMinutes));
        }
        internal static bool Protected(RoutinesData.Routine routine)
        {return _clock!=null&&Ledger.Contains(routine,_clock.GetElapsedSeconds());}
        internal static bool AttendanceProtected(Character player)
        {return _active&&player is Player&&_clock!=null&&Protected(_clock.GetCurrentRoutine());}
        internal static bool SkipRoutinePenalty(Character player,RoutinesData.Routine routine)
        {return player is Player&&Protected(routine);}
        internal static bool FastForwardEnabled(RoutineManager clock)
        {
            // The native flag is unreliable-on-change. A guest must not keep
            // accelerating through morning/wake/compatibility loss while the
            // host's stop snapshot is still in flight. Never transmit a guest flag.
            return clock.m_bFastForward&&(!object.ReferenceEquals(clock,_clock)||T17NetManager.IsMasterClient||!_remoteManaged||_active);
        }
        internal static float LimitRate(RoutineManager clock,float rate)
        {
            if(!_active||!object.ReferenceEquals(clock,_clock)||UpdateManager.deltaTime<=0f)return rate;
            var routine=clock.GetCurrentRoutine();if(routine==null)return rate;
            double now=clock.GetElapsedSeconds();
            double start=SleepRoutineLedger.Start(now,routine.StartInMinutes);
            double end=SleepRoutineLedger.End(start,routine.StartInMinutes,routine.EndInMinutes);
            // Never leap over a short work/roll-call interval in one large frame.
            // Existing native routine events, doors, daily refresh and sync still run.
            return (float)Math.Min(rate,Math.Max(0d,Math.Min(end,_target)-now)/UpdateManager.deltaTime);
        }
        internal static void AfterTime(RoutineManager clock,float before)
        {
            if(before>=0&&_active&&clock.GetElapsedSeconds()>=_target)
            {_morningBlocked=true;Release();ResetAttendance();}
        }
        internal static void BeforeSync(RoutineManager clock,float incoming)
        {
            // Reliable native clock/routine RPCs may overtake an unreliable flag
            // update. Local bed state + the existing capability/setting handshake
            // establish protection before the native sync invokes local callbacks.
            Tick(clock);
            if(!_active||_data==null)return;
            double from=clock.GetElapsedSeconds(),to=incoming;
            if(to<from||to-from>86400d)return;
            for(int i=0;i<_data.m_Routines.Count;i++)
            {
                var routine=_data.m_Routines[i];if(routine==null||routine==_morning)continue;
                double start=SleepRoutineLedger.Start(from,routine.StartInMinutes);
                double end=SleepRoutineLedger.End(start,routine.StartInMinutes,routine.EndInMinutes);
                if(end<from){start+=86400d;end+=86400d;}
                if(start<to&&end>=from)Ledger.Record(routine,start,end);
            }
        }
    }
}
