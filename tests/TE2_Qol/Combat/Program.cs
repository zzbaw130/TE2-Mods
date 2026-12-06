using System.Globalization;
using System.Reflection;
using System.Reflection.Emit;
using System.Text.Json;
using HarmonyLib;
using Mono.Cecil;
using TE2_Qol;

static class Program
{
    static int checks;
    static void Check(bool ok,string message){if(!ok)throw new Exception(message);checks++;}
    static SessionSettings Settings(bool enabled)=>new(12,6,12,60,.1f,1.25f,true,enabled);
    static void Runtime()
    {
        var a=new Player();var b=new Player();var c=new Player();var npc=new Character();
        MultiplayerSession.Settings=Settings(false);
        Check(!FriendlyFirePatches.Protected(a,b),"default/off preserves native player combat");
        MultiplayerSession.Settings=Settings(true);
        foreach(var attacker in new[]{a,b,c})foreach(var teammate in new[]{a,b,c})
            Check(FriendlyFirePatches.Protected(attacker,teammate)==(attacker!=teammate),"all local/remote player directions use the same protection");
        foreach(var pair in new[]{(a,npc),(npc,a),(npc,npc),(a,(Character)null),((Character)null,b),(a,a)})
            Check(!FriendlyFirePatches.Protected(pair.Item1,pair.Item2),"NPC, self and environmental damage remain native");
        ConfigManager.Instance.gameType=PrisonConfig.ConfigType.Versus;
        Check(!FriendlyFirePatches.Protected(a,b),"versus opponents are not teammates");
        ConfigManager.Instance.gameType=PrisonConfig.ConfigType.Singleplayer;
        Check(FriendlyFirePatches.Protected(a,b),"local players also protected in offline/singleplayer config");
        ConfigManager.Instance=null;Check(!FriendlyFirePatches.Protected(a,b),"uninitialized game config is safe");ConfigManager.Instance=new();
        MultiplayerSession.Ready=false;Check(!FriendlyFirePatches.Protected(a,b),"guest's personal preference is not used while awaiting host");MultiplayerSession.Ready=true;
        var candidates=new List<Character>();
        FriendlyFirePatches.AddTarget(candidates,b,a);FriendlyFirePatches.AddTarget(candidates,npc,a);
        Check(candidates.SequenceEqual(new[]{npc}),"controller candidates/history exclude teammate but retain NPC");
        var reporter=new TrackableUIElementsReporter{CharacterOwner=b};
        Check(FriendlyFirePatches.MouseTarget(reporter,a)==null,"mouse direct target excludes teammate before attaching UI");
        reporter.CharacterOwner=npc;Check(FriendlyFirePatches.MouseTarget(reporter,a)==npc,"mouse NPC target is unchanged");
        Character target=b;FriendlyFirePatches.SetTarget(a,ref target);Check(target==null,"direct target assignment cannot lock teammate");
        target=npc;FriendlyFirePatches.SetTarget(a,ref target);Check(target==npc,"direct NPC target remains");
        a.m_CharacterTarget=b;a.Marker=true;FriendlyFirePatches.ClearProtectedTarget(a);
        Check(a.m_CharacterTarget==null&&!a.Marker&&a.Clears==1,"enabling releases an existing ally lock and native UI");
        a.m_CharacterTarget=npc;a.Marker=true;FriendlyFirePatches.ClearProtectedTarget(a);
        Check(a.m_CharacterTarget==npc&&a.Marker&&a.Clears==1,"enemy lock is preserved");
        var hit=new UnityEngine.GameObject{Character=b};
        Check(FriendlyFirePatches.HitCandidate(hit,a)==null,"ally is removed before hit cache/flag and durability");
        hit.Character=npc;Check(FriendlyFirePatches.HitCandidate(hit,a)==npc,"NPC in the same attack area still hits");
        hit.Character=null;Check(FriendlyFirePatches.HitCandidate(hit,a)==null,"non-character collision is safe");
        Check(!FriendlyFirePatches.PlayerDamage(a,b)&&!FriendlyFirePatches.CharacterDamage(a,b)&&!FriendlyFirePatches.ReceivedDamage(a,b),"local send, player rumble and received combat event are blocked");
        Check(FriendlyFirePatches.PlayerDamage(a,npc)&&FriendlyFirePatches.CharacterDamage(npc,a)&&FriendlyFirePatches.ReceivedDamage(npc,a),"NPC attacks/damage/events remain native");
        MultiplayerSession.Settings=Settings(false);
        Check(FriendlyFirePatches.HitCandidate(new UnityEngine.GameObject{Character=b},a)==b&&FriendlyFirePatches.PlayerDamage(a,b)&&FriendlyFirePatches.ReceivedDamage(a,b),"turning off immediately restores all native hit paths");
    }
    static void Frames()
    {
        string epoch=Guid.NewGuid().ToString("N");
        var enabled=Settings(true);var disabled=Settings(false);
        Check(!enabled.Same(disabled)&&enabled.SameCapacity(disabled),"combat toggle changes settings revision without resizing containers");
        var frame=new SessionFrame(7,epoch,2,enabled);
        var culture=CultureInfo.CurrentCulture;CultureInfo.CurrentCulture=CultureInfo.GetCultureInfo("fr-FR");
        string encoded=frame.Encode();CultureInfo.CurrentCulture=culture;
        Check(SessionFrame.TryDecode(encoded,out var decoded)&&decoded.Settings.Same(enabled)&&decoded.Host==7,"new host setting roundtrips independent of locale");
        var replica=new SessionReplica();Check(!replica.Accept(decoded,8,true)&&replica.Accept(decoded,7,true),"replica enforces current host authority");
        Check(!replica.Accept(decoded,7,true),"stale revision cannot reinstate prior friendly fire");
        Check(replica.Accept(new SessionFrame(7,epoch,3,disabled),7,true)&&!replica.Frame.Settings.DisableFriendlyFire,"newer off revision applies");
        var p=encoded.Split('|');
        foreach(var bad in new[]{"true","-1","2",""}){var copy=(string[])p.Clone();copy[12]=bad;Check(!SessionFrame.TryDecode(string.Join("|",copy),out _),"invalid friendly fire boolean rejected");}
        var old=p.Take(12).ToArray();old[0]="2";old[1]="1.37.0";
        string saved=string.Join("|",old);
        Check(SessionFrame.TryDecode(saved,out var v2,true)&&!v2.Settings.DisableFriendlyFire&&v2.Settings.SharedDesks,"old v2 save preserves shared desk flag and defaults new setting off");
        Check(!SessionFrame.TryDecode(saved,out _),"old live payload cannot acknowledge unsupported new behavior");
        old=old.Take(11).ToArray();old[0]="1";saved=string.Join("|",old);
        Check(SessionFrame.TryDecode(saved,out var v1,true)&&!v1.Settings.DisableFriendlyFire&&!v1.Settings.SharedDesks,"v1 saves remain loadable");
        foreach(var malformed in new[]{"3","1|x","","3|x|7",encoded+"|1"})Check(!SessionFrame.TryDecode(malformed,out _,true),"malformed payload safely rejected");
        Check(!HostProfilePolicy.Effective(enabled,true,false,true).DisableFriendlyFire,"stop/resume hold restores native combat");
        Check(HostProfilePolicy.Effective(enabled,false,true,false).DisableFriendlyFire,"capacity-only fallback retains host preference");
        Check(HostProfilePolicy.Effective(enabled,true,false,false).DisableFriendlyFire,"restart restores saved host preference");
    }
    static List<CodeInstruction> NativeInstructions(MethodDefinition method)
    {
        var opcodes=typeof(OpCodes).GetFields(BindingFlags.Public|BindingFlags.Static).Where(f=>f.FieldType==typeof(OpCode)).Select(f=>(OpCode)f.GetValue(null)).ToDictionary(o=>o.Value);
        return method.Body.Instructions.Select(i=>{
            object operand=i.Operand;
            if(operand is MethodReference m)
            {
                if(m.Name=="Add"&&m.DeclaringType.FullName.Contains("List`1<Character>"))operand=AccessTools.Method(typeof(List<Character>),"Add");
                if(m.Name=="get_CharacterOwner")operand=AccessTools.PropertyGetter(typeof(TrackableUIElementsReporter),"CharacterOwner");
                if(m is GenericInstanceMethod generic&&m.Name=="GetComponentInParent"&&m.DeclaringType.Name=="GameObject"&&generic.GenericArguments.Single().Name=="Character")
                    operand=AccessTools.Method(typeof(UnityEngine.GameObject),"GetComponentInParent",Type.EmptyTypes).MakeGenericMethod(typeof(Character));
            }
            return new CodeInstruction(opcodes[i.OpCode.Value],operand);
        }).ToList();
    }
    static void Native()
    {
        using var game=AssemblyDefinition.ReadAssembly(Path.Combine(TestPaths.GameRoot,"TheEscapists2_Data","Managed","Assembly-CSharp.dll"));
        using var mod=AssemblyDefinition.ReadAssembly(Path.Combine(TestPaths.RepoRoot,"src","TE2_Qol","bin","Release","TE2_Qol.dll"));
        TypeDefinition Game(string name)=>game.MainModule.Types.Single(t=>t.FullName==name);
        TypeDefinition Mod(string name)=>mod.MainModule.Types.Single(t=>t.Name==name);
        foreach(var method in typeof(FriendlyFirePatches).GetMethods(BindingFlags.NonPublic|BindingFlags.Static))
        foreach(var patch in method.GetCustomAttributes<HarmonyPatch>())
        {
            var native=Game(patch.info.declaringType.Name).Methods.Single(m=>m.Name==patch.info.methodName);
            foreach(var arg in method.GetParameters().Where(p=>!p.Name.StartsWith("__")&&p.Name!="instructions"))
                Check(native.Parameters.Any(p=>p.Name==arg.Name),"Harmony native argument name matches: "+method.Name+"/"+arg.Name);
            Check(Mod("FriendlyFirePatches").Methods.Single(m=>m.Name==method.Name).CustomAttributes.Any(a=>a.AttributeType.Name=="HarmonyPatch"),"built DLL contains patch "+method.Name);
        }
        var target=Game("Player").Methods.Single(m=>m.Name=="OwnerFixedUpdate");
        var original=NativeInstructions(target);
        var transformed=FriendlyFirePatches.TargetCandidates(original).ToList();
        Check(transformed.Count==original.Count+4,"real native controller lists and both mouse reads all transformed");
        Check(transformed.Count(i=>i.operand is MethodInfo m&&m.Name=="AddTarget")==2&&transformed.Count(i=>i.operand is MethodInfo m&&m.Name=="MouseTarget")==2,"native target selection filters before list choice and target UI");
        var attack=Game("Character").Methods.Single(m=>m.Name=="AttackAnimationDoDamageEvent");
        original=NativeInstructions(attack);transformed=FriendlyFirePatches.HitCandidates(original).ToList();
        Check(transformed.Count==original.Count+1&&transformed.Count(i=>i.operand is MethodInfo m&&m.Name=="HitCandidate")==1,"real native attack lookup transformed before hit decision");
        Check(attack.Body.Instructions.Count(i=>i.Operand is MethodReference m&&m.Name=="DamageCharacter")==3,"normal/heavy common native animation retains locked, area and audio damage branches");
        var receive=Game("CharacterNetEvents").Methods.Where(m=>m.HasBody).SelectMany(m=>m.Body.Instructions);
        Check(receive.Any(i=>i.Operand is MethodReference m&&m.Name=="DamageCharacterEvent"),"network receives use the protected event entry");
        var disable=Game("Player").Methods.Single(m=>m.Name=="DisableTargetElement");
        Check(disable.ReturnType.FullName=="System.Void"&&disable.Parameters.Count==0&&disable.Body.Instructions.Any(i=>i.Operand is MethodReference m&&m.Name=="ResetCharacterTargetElement"),"cached native lock-clear delegate also removes UI");
        var dynamic=new DynamicMethod("labels",typeof(void),Type.EmptyTypes);var label=dynamic.GetILGenerator().DefineLabel();
        var call=new CodeInstruction(OpCodes.Callvirt,AccessTools.Method(typeof(UnityEngine.GameObject),"GetComponentInParent",Type.EmptyTypes).MakeGenericMethod(typeof(Character)));
        call.labels.Add(label);call.blocks.Add(new ExceptionBlock(ExceptionBlockType.BeginExceptionBlock));
        var tagged=FriendlyFirePatches.HitCandidates(new[]{call}).ToList();
        Check(tagged[0].opcode==OpCodes.Ldarg_0&&tagged[0].labels.Contains(label)&&tagged[0].blocks.Count==1&&tagged[1].labels.Count==0&&tagged[1].blocks.Count==0,"inserted argument preserves branch/exception entry boundaries");
        bool rejected=false;try{FriendlyFirePatches.TargetCandidates(Array.Empty<CodeInstruction>()).ToList();}catch(InvalidOperationException){rejected=true;}Check(rejected,"unexpected targeting shape fails explicitly");
        rejected=false;try{FriendlyFirePatches.HitCandidates(Array.Empty<CodeInstruction>()).ToList();}catch(InvalidOperationException){rejected=true;}Check(rejected,"unexpected hit shape fails explicitly");
        var start=Mod("Plugin").Methods.Single(m=>m.Name.EndsWith("IModLifecycle.Start"));
        Check(start.Body.Instructions.Any(i=>i.Operand is TypeReference t&&t.Name=="FriendlyFirePatches"),"runtime lifecycle registers the combat patch class");
        var peers=Mod("QolPeers").Fields.Single(f=>f.Name=="Protocol");Check((string)peers.Constant=="qol-gameplay-v5","new payload has a distinct peer capability protocol");
        foreach(var name in new[]{"Initialize","Shutdown","IsHostControlled","SettingValue","ReadLocal"})
            Check(Mod("MultiplayerSession").Methods.Single(m=>m.Name==name||m.Name=="get_"+name).Body.Instructions.Any(i=>i.Operand is FieldReference f&&f.Name=="DisableFriendlyFire"),"session setting wired through "+name);
        using var json=JsonDocument.Parse(File.ReadAllText(Path.Combine(TestPaths.RepoRoot,"src","TE2_Qol","TE2_Qol.modmenu.json")));
        var setting=json.RootElement.GetProperty("settings").EnumerateArray().Single(s=>s.GetProperty("key").GetString()=="关闭友伤");
        Check(setting.GetProperty("type").GetString()=="bool"&&!setting.GetProperty("default").GetBoolean()&&setting.GetProperty("scope").GetString()=="host"&&setting.GetProperty("visible").GetBoolean(),"menu declares a visible host-only toggle defaulting off");
    }
    static void Main(){Runtime();Frames();Native();Console.WriteLine(checks+" combat/session/native checks passed (engine stubs and actual game IL; no Unity runtime).");}
}
