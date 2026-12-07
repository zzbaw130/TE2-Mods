using System.Reflection;
using System.Reflection.Emit;
using System.Text.Json;
using HarmonyLib;
using Mono.Cecil;
using TE2_Qol;

static partial class Program
{
    static int checks;
    static void Check(bool ok,string message){if(!ok)throw new Exception(message);checks++;}
    static SessionSettings Settings(bool enabled)=>new(18,6,12,60,.1f,1.25f,true,true,enabled);
    static RoutineManager Reset(float seconds=8*3600+15*60,int players=3)
    {
        SleepAccelerationRuntime.Initialize();T17NetManager.IsMasterClient=true;QolPeers.Online=false;QolPeers.AllSupported=true;
        T17DialogBoxManager.Reset();UnityEngine.Time.frameCount++;PhotonNetwork.otherPlayers=Array.Empty<PhotonPlayer>();
        PhotonNetwork.room=null;PhotonNetwork.masterClient=new();MultiplayerSession.Ready=true;MultiplayerSession.Settings=Settings(true);
        GlobalStart.Instance=new();ConfigManager.Instance=new();LevelScript.Level=new();CutsceneManagerBase.Playing=false;
        CoordinatedStop.Active=false;HostProfileResume.Active=false;AICharacter_JobOfficer.OnTime=false;UpdateManager.deltaTime=.1f;
        Player.Players=Enumerable.Range(0,players).Select(_=>new Player()).ToList();
        var data=new RoutinesData();
        foreach(var r in new[]{(Routines.LightsOut,0,419),(Routines.RollCall,420,479),(Routines.MealTime,480,539),(Routines.JobTime,540,659),(Routines.FreeTime,660,1139),(Routines.RollCall,1140,1199),(Routines.FreeTime,1200,1379),(Routines.LightsOut,1380,1439)})
            data.m_Routines.Add(new(){m_BaseRoutineType=r.Item1,StartInMinutes=r.Item2,EndInMinutes=r.Item3});
        var clock=new RoutineManager(data);clock.Set(seconds);return clock;
    }
    static void Runtime()
    {
        var clock=Reset();MultiplayerSession.Settings=Settings(false);SleepAccelerationRuntime.Tick();
        Check(!SleepAccelerationRuntime.Active&&!clock.m_bFastForward,"disabled daytime uses native clock");
        clock.Set(23*3600);SleepAccelerationRuntime.Tick();Check(!SleepAccelerationRuntime.Active&&clock.NativeFactor()==100,"disabled option retains native night sleep");
        clock=Reset(23*3600);SleepAccelerationRuntime.Tick();Check(!SleepAccelerationRuntime.Active&&!clock.m_bFastForward&&clock.NativeFactor()==100,"enabled feature also leaves an ordinary night start native");
        clock=Reset(players:0);SleepAccelerationRuntime.Tick();Check(!SleepAccelerationRuntime.Active,"zero players cannot start sleep");
        clock=Reset();Player.Players[2].Sleeping=false;SleepAccelerationRuntime.Tick();Check(!SleepAccelerationRuntime.Active,"every local or remote player must be in own bed");
        Player.Players[2].Sleeping=true;SleepAccelerationPatches.BedChanged(clock);
        Check(SleepAccelerationRuntime.Active&&clock.m_bFastForward,"last player entering bed directly starts native synchronized acceleration");
        Check(!SleepAccelerationPatches.Tardy(Player.Players[0],true)&&!SleepAccelerationPatches.Missing(Player.Players[1],true),"new tardy/missing events are blocked");
        Check(SleepAccelerationPatches.Tardy(Player.Players[0],false)&&SleepAccelerationPatches.Tardy(new Character(),true),"clearing flags and NPC event updates remain native");
        Check(SleepAccelerationPatches.JobOfficerOnTime(Player.Players[0]),"job-office independent heat penalty is bypassed");
        Check(!SleepAccelerationPatches.Quests(),"active quest evaluation is suspended");
        bool nativeSleep=true;SleepAccelerationPatches.NativeSleep(ref nativeSleep);Check(!nativeSleep,"daytime session avoids native night-only end-minute jump");
        Player.Players[1].m_Gamer.Local=false;Player.Players[2].Sleeping=false;SleepAccelerationPatches.BedChanged(clock);
        Check(!SleepAccelerationRuntime.Active&&!clock.m_bFastForward,"any player leaving immediately releases only the owned flag");
        Check(Player.Players[0].GraceResets==1&&Player.Players[1].GraceResets==0,"native attendance grace reset only on each local owner");
        Check(SleepAccelerationPatches.Quests()&&!SleepAccelerationPatches.JobOfficerOnTime(Player.Players[0]),"quest and job officer processing resume after wake");
        Player.Players[2].Sleeping=true;SleepAccelerationRuntime.Tick();Check(SleepAccelerationRuntime.Active,"all beds can immediately restart without confirmation or a latch");
        QolPeers.Online=true;QolPeers.AllSupported=false;SleepAccelerationRuntime.Tick();
        Check(!SleepAccelerationRuntime.Active&&!clock.m_bFastForward&&MultiplayerSession.Settings.SleepAcceleration,"pending/vanilla peer disables room behavior without overwriting saved preference");
        QolPeers.AllSupported=true;SleepAccelerationRuntime.Tick();Check(SleepAccelerationRuntime.Active,"compatible room recovers without new bed transitions");
        MultiplayerSession.Settings=Settings(false);SleepAccelerationRuntime.Tick();Check(!SleepAccelerationRuntime.Active&&!clock.m_bFastForward,"live host setting off stops acceleration");
        clock=Reset();clock.m_bFastForward=true;SleepAccelerationRuntime.Tick();SleepAccelerationRuntime.Shutdown();Check(clock.m_bFastForward,"unrelated native fast-forward flag is never acquired or cleared");
        clock=Reset();SleepAccelerationRuntime.Tick();SleepAccelerationRuntime.Shutdown();Check(!clock.m_bFastForward&&!SleepAccelerationRuntime.Active,"stop releases owned flag before unpatch");
        clock=Reset();QolPeers.Online=true;PhotonNetwork.room=new();SleepAccelerationRuntime.Tick();
        Check(clock.SyncCalls==1&&!clock.Frozen,"online start reliably aligns clocks through existing RPC without changing freeze state");
        Player.Players[0].Sleeping=false;SleepAccelerationPatches.BedChanged(clock);
        Check(clock.SyncCalls==2&&!clock.Frozen,"online wake reliably resynchronizes slowed clocks exactly once");
    }
    static void Boundaries()
    {
        var clock=Reset(8*3600+59*60+58);clock.Step(10);
        Check(clock.Seconds==9*3600&&clock.Current.m_BaseRoutineType==Routines.JobTime,"large delta lands exactly after inclusive end minute; no short routine is skipped");
        var job=clock.Current;SleepAccelerationRuntime.Tick();bool forgive=false;SleepAccelerationPatches.JobEnded(job,ref forgive);
        Check(forgive,"native quota forgiveness preserves job failures while retaining native rewards/cleanup");
        Player.Players[1].Sleeping=false;SleepAccelerationPatches.BedChanged(clock);
        clock.Set(11*3600);forgive=false;SleepAccelerationPatches.JobEnded(job,ref forgive);
        Check(forgive&&SleepAccelerationRuntime.SkipRoutinePenalty(Player.Players[0],job),"interrupted shift remains exempt when its later end is settled");
        Check(!SleepAccelerationRuntime.SkipRoutinePenalty(new Character(),job),"attendance exemptions target players only");
        clock.Set(86400+9*3600);forgive=false;SleepAccelerationPatches.JobEnded(job,ref forgive);Check(!forgive,"same routine object tomorrow does not inherit yesterday's exemption");
        clock=Reset();SleepAccelerationRuntime.Tick();clock.Set(86400+6*3600+59*60+59);clock.Step(100);
        Check(clock.Seconds==86400+7*3600&&!clock.m_bFastForward&&!SleepAccelerationRuntime.Active,"morning boundary stops exactly at start even during a daytime session crossing night");
        var morning=clock.Current;Check(!SleepAccelerationRuntime.Protected(morning)&&SleepAccelerationPatches.Tardy(Player.Players[0],true)&&SleepAccelerationPatches.Quests(),"morning attendance and quest processing are native");
        clock.Current=clock.Data.m_Routines[0];SleepAccelerationRuntime.Tick();Check(clock.NativeFactor()==1,"stale native LightsOut cannot carry sleeping acceleration into morning");clock.Set(clock.Seconds);
        clock.Set(86400+7*3600+59*60+59);SleepAccelerationRuntime.Tick();Check(!SleepAccelerationRuntime.Active,"entire inclusive final minute of morning roll call forbids acceleration");
        clock.Set(86400+8*3600);clock.Current=morning;SleepAccelerationRuntime.Tick();Check(!SleepAccelerationRuntime.Active,"stale native morning routine cannot be recorded as exempt at transition");
        clock.Set(clock.Seconds);SleepAccelerationRuntime.Tick();Check(SleepAccelerationRuntime.Active&&clock.m_bFastForward,"after morning roll call still-sleeping players automatically start another day");
        clock.Set(86400+19*3600);SleepAccelerationRuntime.Tick();var evening=clock.Current;
        Check(SleepAccelerationRuntime.Active&&SleepAccelerationRuntime.Protected(evening),"evening roll call is eligible and protected");
        var desks=new List<DeskInteraction>{new()};Check(!SleepAccelerationPatches.SearchDesks(evening,desks)&&desks.Count==0,"skipped roll call clears pending searches instead of moving them to morning");
        Check(SleepAccelerationPatches.SearchDesks(morning,desks),"ordinary morning desk search remains native");
    }
    static void Guards()
    {
        Action<RoutineManager>[] blocked={c=>c.Data.m_bIsTimedPrison=true,c=>c.Frozen=true,c=>c.Lockdown=true,c=>c.Ready=false,
            c=>ConfigManager.Instance.gameType=PrisonConfig.ConfigType.Versus,c=>LevelScript.Level.m_PrisonType=LevelScript.PRISON_TYPE.Transport,
            c=>LevelScript.Level.m_PrisonEnum=LevelScript.PRISON_ENUM.Tutorial,c=>CutsceneManagerBase.Playing=true,
            c=>GlobalStart.Instance.Mode=GlobalStart.GLOBALSTART_MODE.FRONTEND,c=>CoordinatedStop.Active=true,c=>HostProfileResume.Active=true,
            c=>MultiplayerSession.Ready=false,c=>Player.Players[1].m_CharacterStats=null,c=>Player.Players[1].Disabled=true,c=>Player.Players[1].KnockedOut=true,
            c=>Player.Players[1].m_bIsWantedForSolitary=true,c=>Player.Players[1].m_Gamer.m_eCharacterSelectionStage=Gamer.CharacterSelectionStage.Loading};
        foreach(var guard in blocked){var clock=Reset();SleepAccelerationRuntime.Tick();guard(clock);SleepAccelerationRuntime.Tick();Check(!SleepAccelerationRuntime.Active&&!clock.m_bFastForward,"guard stops an existing accelerated session: "+guard.Method.Name);}
        var missing=Reset();missing.Data.m_Routines.RemoveAll(r=>r.m_BaseRoutineType==Routines.RollCall);SleepAccelerationRuntime.Tick();Check(!SleepAccelerationRuntime.Active,"a prison without morning roll call cannot start an unbounded session");
        var clock2=Reset();T17NetManager.IsMasterClient=false;QolPeers.Online=true;PhotonNetwork.room=new();SleepAccelerationRuntime.Tick();
        Check(SleepAccelerationRuntime.Active&&!clock2.m_bFastForward,"guest prepares local protection but never writes host's acceleration flag");
        clock2.m_bFastForward=true;clock2.Set(86400+7*3600);SleepAccelerationRuntime.Tick();
        Check(!SleepAccelerationRuntime.Active&&clock2.m_bFastForward&&!SleepAccelerationRuntime.FastForwardEnabled(clock2)&&clock2.NativeFactor()==1,"stale native guest flag cannot accelerate morning before the stop packet arrives");
        clock2.Set(86400+8*3600+15*60);SleepAccelerationRuntime.Tick();Player.Players[0].Sleeping=false;SleepAccelerationPatches.BedChanged(clock2);
        Check(clock2.m_bFastForward&&!SleepAccelerationRuntime.FastForwardEnabled(clock2),"guest stops locally on wake even if native stop flag is delayed");
        Player.Players[0].Sleeping=true;SleepAccelerationRuntime.Tick();QolPeers.AllSupported=false;SleepAccelerationRuntime.Tick();
        Check(!SleepAccelerationRuntime.FastForwardEnabled(clock2),"compatibility loss also masks a stale remote flag");QolPeers.AllSupported=true;SleepAccelerationRuntime.Tick();
        var job=clock2.Data.m_Routines.Single(r=>r.m_BaseRoutineType==Routines.JobTime);
        SleepAccelerationPatches.Sync(clock2,86400+11*3600);clock2.Set(86400+11*3600);
        Check(SleepAccelerationRuntime.Protected(job),"native clock RPC overtaking local progress records crossed routines before callbacks");
        PhotonNetwork.masterClient=new(){ID=2};T17NetManager.IsMasterClient=true;clock2.m_bFastForward=true;SleepAccelerationRuntime.Tick();
        Check(clock2.m_bFastForward&&SleepAccelerationRuntime.Active,"new host releases inherited flag and can acquire a fresh session");
        clock2.Set(8*3600);SleepAccelerationRuntime.Tick();Check(!SleepAccelerationRuntime.Protected(job),"clock rewind clears stale exemptions");
        SleepAccelerationPatches.Destroyed(clock2);Check(!clock2.m_bFastForward&&!SleepAccelerationRuntime.Active,"scene teardown releases native acceleration and protection");
    }
    static void SettingsChecks()
    {
        var on=Settings(true);var off=Settings(false);Check(!on.Same(off)&&on.SameCapacity(off),"sleep toggle changes coherent settings without resizing containers");
        var frame=new SessionFrame(1,Guid.NewGuid().ToString("N"),1,on);string text=frame.Encode();
        Check(SessionFrame.TryDecode(text,out var copy)&&copy.Settings.Same(on),"sleep preference roundtrips with existing settings channel");
        var p=text.Split('|');foreach(var bad in new[]{"-1","true","2",""}){p[13]=bad;Check(!SessionFrame.TryDecode(string.Join("|",p),out _),"malformed sleep flag rejected");}
        p=text.Split('|').Take(13).ToArray();p[0]="3";p[1]="1.38.0";string old=string.Join("|",p);
        Check(SessionFrame.TryDecode(old,out var prior,true)&&prior.Settings.DisableFriendlyFire&&!prior.Settings.SleepAcceleration,"combat-era saves preserve friendly fire and default sleep off");
        Check(!SessionFrame.TryDecode(old,out _),"old live messages cannot acknowledge new sleep protection");
        Check(!HostProfilePolicy.Native.SleepAcceleration&&!HostProfilePolicy.Effective(on,true,false,true).SleepAcceleration,"stop/resume uses native sleep settings");
        Check(HostProfilePolicy.Effective(on,false,true,false).SleepAcceleration,"mixed capacity projection preserves saved sleep preference; runtime enforces compatibility separately");
        var ledger=new SleepRoutineLedger();var key=new object();double start=SleepRoutineLedger.Start(86400+3*3600,23*60);
        double end=SleepRoutineLedger.End(start,23*60,6*60+59);Check(start==23*3600&&end==86400+7*3600,"overnight ledger uses absolute calendar days and inclusive native end minutes");
        ledger.Record(key,start,end);Check(ledger.Contains(key,86400+7*3600)&&!ledger.Contains(key,2*86400+3*3600),"ledger allows boundary delivery but never another day's same routine");
        ledger.Clear();Check(!ledger.Contains(key,end),"clearing session state removes exemptions");
    }
    static void PlayerRates()
    {
        var custom=new SessionSettings(12,18,12,10,1,1,true,true,true,5,2);
        var frame=new SessionFrame(1,Guid.NewGuid().ToString("N"),1,custom);
        string payload=frame.Encode();
        Check(SessionFrame.TryDecode(payload,out var decoded)&&decoded.Settings.Same(custom),"current rates round-trip with the host frame");
        var legacy=frame.Encode(false);
        Check(legacy.StartsWith("4|")&&legacy.Split('|').Length==14,"mixed versions can receive the original wire shape");
        Check(SessionFrame.TryDecode(legacy,out var old)&&old.Settings.Training==1&&old.Settings.HeatDecay==1
            &&old.Settings.SameCapacity(custom)&&old.Settings.SleepAcceleration,"legacy rooms keep the prior settings with native player rates");
        Check(SessionFrame.TryDecode(legacy,out var saved,true)&&!saved.Settings.HasCustomPlayerRates,"old saves default both player rates to one");
        for(int field=14;field<=15;field++)foreach(var value in new[]{"0","6","1.5",""}){
            var parts=payload.Split('|');parts[field]=value;
            Check(!SessionFrame.TryDecode(string.Join("|",parts),out _),"invalid configured player rate is rejected");
        }
        Check(!SessionFrame.SupportsPlayerRates("1.44.0")&&SessionFrame.SupportsPlayerRates("1.45.0")
            &&SessionFrame.SupportsPlayerRates("1.46.0")&&!SessionFrame.SupportsPlayerRates("unknown"),"room compatibility checks advertised version");
        Check(!HostProfilePolicy.Native.HasCustomPlayerRates&&HostProfilePolicy.Effective(custom,false,true,false).Training==5,
            "shutdown uses native rates while preserving the host's preference in a mixed room");
        var settingsBefore=MultiplayerSession.Settings;
        MultiplayerSession.Settings=custom;
        var player=new CharacterStats();var npc=new CharacterStats{m_bIsPlayer=false};
        PlayerStatRatePatches.AwardIntellect(player,1);PlayerStatRatePatches.AwardStrength(player,2);PlayerStatRatePatches.AwardCardio(player,1.5f);
        Check(player.Intellect==5&&player.Strength==10&&player.Cardio==7.5f,"training multiplies the equipment's actual native reward");
        PlayerStatRatePatches.AwardIntellect(npc,1);PlayerStatRatePatches.AwardStrength(npc,2);PlayerStatRatePatches.AwardCardio(npc,1.5f);
        Check(npc.Intellect==1&&npc.Strength==2&&npc.Cardio==1.5f,"training leaves NPC rewards native");
        Check(PlayerStatRatePatches.ScaleHeatDecay(.5f,player)==1f&&PlayerStatRatePatches.ScaleHeatDecay(.25f,npc)==.25f,
            "passive heat scaling is relative to the level's rate and only affects players");
        MultiplayerSession.PlayerRatesAvailable=false;
        PlayerStatRatePatches.AwardIntellect(player,1);
        Check(player.Intellect==6&&PlayerStatRatePatches.ScaleHeatDecay(.5f,player)==.5f,"when compatibility is unresolved both actions stay native");
        MultiplayerSession.PlayerRatesAvailable=true;
        MultiplayerSession.Settings=settingsBefore;
    }
    static List<CodeInstruction> Instructions(MethodDefinition native)
    {
        var codes=typeof(OpCodes).GetFields(BindingFlags.Public|BindingFlags.Static).Where(f=>f.FieldType==typeof(OpCode)).Select(f=>(OpCode)f.GetValue(null)).ToDictionary(c=>c.Value);
        return native.Body.Instructions.Select(i=>{
            object operand=i.Operand;
            if(operand is MethodReference m&&m.DeclaringType.Name=="AICharacter_JobOfficer"&&m.Name=="CharacterOnTime")operand=AccessTools.Method(typeof(AICharacter_JobOfficer),"CharacterOnTime");
            if(operand is FieldReference f&&f.DeclaringType.Name=="RoutineManager"&&f.Name=="m_bFastForward")operand=AccessTools.Field(typeof(RoutineManager),"m_bFastForward");
            return new CodeInstruction(codes[i.OpCode.Value],operand);
        }).ToList();
    }
    static void Native()
    {
        using var game=AssemblyDefinition.ReadAssembly(Path.Combine(TestPaths.GameRoot,"TheEscapists2_Data","Managed","Assembly-CSharp.dll"));
        using var mod=AssemblyDefinition.ReadAssembly(Path.Combine(TestPaths.RepoRoot,"src","TE2_Qol","bin","Release","TE2_Qol.dll"));
        TypeDefinition Game(string name)=>game.MainModule.Types.Single(t=>t.FullName==name);
        TypeDefinition Mod(string name)=>mod.MainModule.Types.Single(t=>t.Name==name);
        int hooks=0;var targets=new HashSet<string>();
        foreach(var method in typeof(SleepAccelerationPatches).GetMethods(BindingFlags.NonPublic|BindingFlags.Static))foreach(var patch in method.GetCustomAttributes<HarmonyPatch>())
        {
            hooks++;targets.Add(patch.info.declaringType.Name+"."+patch.info.methodName);
            var native=Game(patch.info.declaringType.Name).Methods.Single(m=>m.Name==patch.info.methodName);
            foreach(var arg in method.GetParameters().Where(p=>!p.Name.StartsWith("__")&&p.Name!="instructions"))Check(native.Parameters.Any(p=>p.Name==arg.Name),"native Harmony argument exists: "+method.Name+"/"+arg.Name);
            Check(Mod("SleepAccelerationPatches").Methods.Single(m=>m.Name==method.Name).CustomAttributes.Any(a=>a.AttributeType.Name=="HarmonyPatch"),"built DLL includes hook "+method.Name);
        }
        Check(hooks==17&&targets.Count==16,"all sleep hooks and unique native targets are declared");
        var character=Game("Character").Methods.Single(m=>m.Name=="RoutineChanged");var before=Instructions(character);var after=SleepAccelerationPatches.RoutinePenalty(before).ToList();
        Check(after.Count==before.Count+4&&after.Count(i=>i.operand is MethodInfo m&&m.Name=="SkipRoutinePenalty")==1,"production penalty transpiler accepts actual game IL");
        var player=Game("Player").Methods.Single(m=>m.Name=="OwnerUpdate");before=Instructions(player);after=SleepAccelerationPatches.JobOfficer(before).ToList();
        Check(after.Count==before.Count+1&&after.Count(i=>i.operand is MethodInfo m&&m.Name=="JobOfficerOnTime")==1,"production job-officer transpiler accepts actual game IL");
        var job=Game("JobsManager").Methods.Single(m=>m.Name=="HandleJobTimeEnded");
        Check(job.Body.Instructions.Any(i=>i.Operand is MethodReference m&&m.Name=="OnJobTimeEnded")&&job.Body.Instructions.Any(i=>i.Operand is MethodReference m&&m.Name=="get_QuotaAchieved"),"native job cleanup and earned reward branch stay in the original method");
        Check(Game("AICharacter_Guard").Fields.Single(f=>f.Name=="m_DesksToSearchThisRoutine").IsStatic,"desk-search field injection refers to native static pending list");
        var clock=Game("RoutineManager");Check(clock.Fields.Single(f=>f.Name=="m_RoutinesData").FieldType.Name=="RoutinesData","runtime caches the actual native routine asset");
        foreach(string name in new[]{"GetFastForwardFactor","IsTimeSpedUp"})
        {
            before=Instructions(clock.Methods.Single(m=>m.Name==name));after=SleepAccelerationPatches.NativeFlag(before).ToList();
            Check(after.Count==before.Count&&after.Count(i=>i.operand is MethodInfo m&&m.Name=="FastForwardEnabled")==1,"actual native flag reader masks delayed guest stop: "+name);
        }
        var network=clock.Methods.Single(m=>m.Name=="OnPhotonSerializeView").Body.Instructions;
        Check(network.Any(i=>i.Operand is FieldReference f&&f.Name=="m_bFastForward"),"original serialization already carries fast-forward flag");
        foreach(string type in new[]{"SleepAccelerationRuntime","SleepAccelerationPatches"})
            Check(!Mod(type).Methods.Where(m=>m.HasBody).SelectMany(m=>m.Body.Instructions).Any(i=>i.Operand is MethodReference m&&(m.DeclaringType.Name=="QolPeers"&&m.Name=="Send"||m.Name=="RaiseEvent")),"sleep logic adds no network message type: "+type);
        var start=Mod("Plugin").Methods.Single(m=>m.Name.EndsWith("IModLifecycle.Start"));Check(start.Body.Instructions.Any(i=>i.Operand is TypeReference t&&t.Name=="SleepAccelerationPatches"),"lifecycle registers sleep patches");
        foreach(var name in new[]{"Initialize","Shutdown","IsHostControlled","SettingValue","ReadLocal","ForceNativeCapacity"})
            Check(Mod("MultiplayerSession").Methods.Single(m=>m.Name==name).Body.Instructions.Any(i=>i.Operand is FieldReference f&&f.Name=="SleepAcceleration"),"shared sleep setting wired through "+name);
        using var json=JsonDocument.Parse(File.ReadAllText(Path.Combine(TestPaths.RepoRoot,"src","TE2_Qol","TE2_Qol.modmenu.json")));
        var setting=json.RootElement.GetProperty("settings").EnumerateArray().Single(s=>s.GetProperty("key").GetString()=="睡觉加速");
        Check(setting.GetProperty("scope").GetString()=="host"&&!setting.GetProperty("default").GetBoolean()&&setting.GetProperty("recommended").GetBoolean(),"menu declares host-controlled sleep default off and recommended on");
        var strings=json.RootElement.GetProperty("localization").GetProperty("strings");
        foreach(var rate in new[]{(Name:"锻炼倍率",Recommended:1),(Name:"关注度下降速率",Recommended:2)})
        {
            var option=json.RootElement.GetProperty("settings").EnumerateArray().Single(s=>s.GetProperty("key").GetString()==rate.Name);
            Check(option.GetProperty("scope").GetString()=="host"&&option.GetProperty("type").GetString()=="int"
                &&option.GetProperty("min").GetInt32()==1&&option.GetProperty("max").GetInt32()==5&&option.GetProperty("step").GetInt32()==1
                &&option.GetProperty("default").GetInt32()==1&&option.GetProperty("recommended").GetInt32()==rate.Recommended,"menu metadata matches "+rate.Name);
        }
        Check(start.Body.Instructions.Any(i=>i.Operand is TypeReference t&&t.Name=="PlayerStatRatePatches")
            &&Mod("MultiplayerSession").Methods.Single(m=>m.Name=="SendSettings").Body.Instructions.Any(i=>i.Operand is MethodReference m&&m.Name=="AllSupportPlayerRates"),
            "stat patches are registered and host transmission checks room compatibility");
        foreach(string key in new[]{"Sleep.ConfirmTitle","Sleep.ConfirmMessage"})foreach(string language in new[]{"zh-CN","en"})
            Check(!string.IsNullOrEmpty(strings.GetProperty(key).GetProperty(language).GetString()),"solo native prompt has localized text: "+key+"/"+language);
        var confirm=Game("T17DialogBox").Methods.Single(m=>m.Name=="Confirm").Body.Instructions;
        int hide=confirm.ToList().FindIndex(i=>i.Operand is MethodReference m&&m.Name=="Hide");
        int callback=confirm.ToList().FindIndex(i=>i.Operand is FieldReference f&&f.Name=="OnConfirm");
        Check(hide>=0&&callback>hide,"actual native Confirm hides/releases the pool entry before invoking our callback");
        var release=Game("T17DialogBoxManager").Methods.Single(m=>m.Name=="ReleaseMe").Body.Instructions;
        Check(release.Any(i=>i.Operand is MethodReference m&&m.Name=="RemoveAt"),"actual native ReleaseMe removes pending dialog queue entries");
        Check(Game("Player").Fields.Any(f=>f.Name=="m_StopInteractionTimePressed"&&f.FieldType.FullName=="System.Single"),"modal stop-input guard binds the real native hold timer");
    }
    static void Main(){Runtime();Boundaries();Guards();SettingsChecks();PlayerRates();SoloConfirmation();Native();Console.WriteLine(checks+" sleep/player rates/session/native checks passed (engine/Harmony boundary stubs; no Unity gameplay).");}
}
