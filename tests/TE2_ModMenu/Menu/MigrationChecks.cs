using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using BepInEx.Configuration;
using TE2_ModMenu;

partial class Program
{
    private static void CheckMigrations()
    {
        string path=Path.Combine(output,"migration.cfg");
        File.WriteAllText(path,"[Old]\nRate = 150\nObsolete = true\n[New]\nRate = 2\n[Unknown]\nLazyController = keep\n");
        var file=new ConfigFile(path,false){SaveOnConfigSet=false};
        var plan=new ConfigMigrationPlan(1).Step(1,c=>{c.Transform("Old","Rate","New","Rate",s=>(int.Parse(s)/100f).ToString(CultureInfo.InvariantCulture));c.Remove("Old","Obsolete");});
        Check(ConfigMigrations.Apply(file,plan),"old configuration migrates once");
        string migrated=File.ReadAllText(path);
        Check(migrated.Contains("Rate = 2")&&!migrated.Contains("[Old]"),"present new value wins and retired entries are removed");
        Check(migrated.Contains("LazyController = keep"),"unknown lazy/mod/controller settings survive migration");
        Check(file.Bind("New","Rate",0).Value==2,"live BepInEx orphan dictionary reads migrated values without reloading old entries");
        byte[] before=File.ReadAllBytes(path);Check(!ConfigMigrations.Apply(file,plan)&&before.SequenceEqual(File.ReadAllBytes(path)),"repeat launch does not rewrite configuration");
        var steps=new List<int>();var jump=new ConfigMigrationPlan(3).Step(1,c=>steps.Add(1)).Step(2,c=>{steps.Add(2);c.Set("New","Added","ok");}).Step(3,c=>steps.Add(3));
        ConfigMigrations.Apply(file,jump);Check(steps.SequenceEqual(new[]{2,3}),"skipped releases execute only missing steps in order");
        before=File.ReadAllBytes(path);Fails(()=>ConfigMigrations.Apply(file,plan),"newer schema cannot be rewritten by an older plan");Check(before.SequenceEqual(File.ReadAllBytes(path)),"schema downgrade refusal leaves file unchanged");
        Fails(()=>ConfigMigrations.Apply(file,new ConfigMigrationPlan(5).Step(5,c=>{})),"missing intermediate migration steps are rejected");

        string failure=Path.Combine(output,"migration-failure.cfg");File.WriteAllText(failure,"[Old]\nRate = broken\n[Other]\nKeep = 42\n");var failed=new ConfigFile(failure,false){SaveOnConfigSet=false};before=File.ReadAllBytes(failure);
        Fails(()=>ConfigMigrations.Apply(failed,new ConfigMigrationPlan(1).Step(1,c=>c.Transform("Old","Rate","New","Rate",s=>int.Parse(s).ToString()))),"invalid conversion aborts migration");
        Check(before.SequenceEqual(File.ReadAllBytes(failure))&&!Directory.GetFiles(output,"*.modmenu-migration.tmp").Any(),"failed conversion preserves original and creates no permanent backup/temp files");
        string same=Path.Combine(output,"migration-same-key.cfg");File.WriteAllText(same,"[Options]\nPercent = 200\n");var sameFile=new ConfigFile(same,false){SaveOnConfigSet=false};
        ConfigMigrations.Apply(sameFile,new ConfigMigrationPlan(1).Step(1,c=>c.Transform("Options","Percent","Options","Percent",s=>(int.Parse(s)/100).ToString())));
        Check(sameFile.Bind("Options","Percent",0).Value==2,"in-place unit conversion applies even though destination key already exists");
        string bound=Path.Combine(output,"migration-bound.cfg");File.WriteAllText(bound,"[Old]\nValue = 5\n");var boundFile=new ConfigFile(bound,false){SaveOnConfigSet=false};var retained=boundFile.Bind("Old","Value",0);before=File.ReadAllBytes(bound);
        Fails(()=>ConfigMigrations.Apply(boundFile,new ConfigMigrationPlan(1).Step(1,c=>c.Remove("Old","Value"))),"migration refuses to invalidate an already-bound business reference");Check(retained.Value==5&&before.SequenceEqual(File.ReadAllBytes(bound)),"late migration refusal preserves disk and referenced values");
        string blocked=Path.Combine(output,"migration-io.cfg");File.WriteAllText(blocked,"[Old]\nValue = 5\n");var ioFile=new ConfigFile(blocked,false){SaveOnConfigSet=false};Directory.CreateDirectory(blocked+".modmenu-migration.tmp");before=File.ReadAllBytes(blocked);
        Fails(()=>ConfigMigrations.Apply(ioFile,new ConfigMigrationPlan(1).Step(1,c=>c.Move("Old","Value","New","Value"))),"write failure aborts migration");Check(before.SequenceEqual(File.ReadAllBytes(blocked)),"failed atomic replacement never changes the original cfg");Directory.Delete(blocked+".modmenu-migration.tmp");

        string manifest=Schema("{\"section\":\"New\",\"key\":\"Rate\",\"type\":\"int\",\"default\":1,\"min\":1,\"max\":3}");
        manifest=manifest.Replace("\"settings\":", "\"configVersion\":1,\"migrations\":[{\"version\":1,\"operations\":[{\"op\":\"move\",\"section\":\"Old\",\"key\":\"Rate\",\"toSection\":\"New\",\"toKey\":\"Rate\"}]}],\"settings\":");
        string declared=Path.Combine(output,"declarative.cfg");File.WriteAllText(declared,"[Old]\nRate = 3\n[Unknown]\nKeep = true\n");var registration=new Registration{Id="fixture",File=new ConfigFile(declared,false){SaveOnConfigSet=false}};
        Parse(manifest).Bind(registration);Check(registration.File.Bind("New","Rate",1).Value==3&&!File.ReadAllText(declared).Contains("[Old]"),"manifest migrates settings before binding typed entries");
        string invalid=Path.Combine(output,"declarative-invalid.cfg");File.WriteAllText(invalid,"[Old]\nRate = 99\n");before=File.ReadAllBytes(invalid);
        Fails(()=>Parse(manifest).Bind(new Registration{Id="fixture",File=new ConfigFile(invalid,false)}),"manifest validates migrated values against the current range");Check(before.SequenceEqual(File.ReadAllBytes(invalid)),"failed manifest validation does not advance schema or discard old settings");
        Fails(()=>Parse(manifest.Replace("\"op\":\"move\"","\"op\":\"deleteEverything\"")),"unknown migration operation is rejected before binding");
        Fails(()=>Parse(manifest.Replace("\"configVersion\":1,","")),"migration declarations require an explicit structure version");
        Fails(()=>Parse(manifest.Replace("\"configVersion\":1","\"configVersion\":1.5")),"fractional migration versions cannot be silently truncated");
        Fails(()=>Parse(Schema("{\"section\":\"_ModMenu\",\"key\":\"ConfigVersion\",\"type\":\"int\",\"default\":1}")),"manifests cannot bind the internal structure version marker");

        string bindings=Path.Combine(output,"migration-bindings.cfg");File.WriteAllText(bindings,"[兼容]\n游戏默认键位版本 = 0\n[界面绑定]\n游戏/0/0/Keyboard/1/Positive/0 = 114:0\n制作/1/0/Keyboard/2/Positive/0 = 113:0\n[手柄绑定]\nUnknownHardware = retain\n");
        var bindingFile=new ConfigFile(bindings,false){SaveOnConfigSet=false};InputMigration.Upgrade(bindingFile);string bindingText=File.ReadAllText(bindings);
        Check(!bindingText.Contains("游戏默认键位版本")&&bindingText.Contains("114:0"),"binding migration removes the old preset marker without resetting explicit preferences");
        Check(bindingText.Contains("随身/1/0/Keyboard/2/Positive/0")&&!bindingText.Contains("制作/1/0"),"legacy interface aliases migrate once to their existing canonical page");
        Check(bindingText.Contains("UnknownHardware = retain"),"binding migration never prunes disconnected controller profiles");

        var qolAssembly=Assembly.LoadFrom(Path.Combine(TestPaths.RepoRoot,"src/TE2_Qol/bin/Release/TE2_Qol.dll"));
        var qol=Manifest.Parse(File.ReadAllText(Path.Combine(TestPaths.RepoRoot,"src/TE2_Qol/TE2_Qol.modmenu.json")),"com.trisoil.esc2tweaks",qolAssembly);
        Action<ConfigFile> migrateQol=f=>qolAssembly.GetType("TE2_Qol.QolConfigMigration",true).GetMethod("BeforeBind",BindingFlags.Static|BindingFlags.NonPublic).Invoke(null,new object[]{f});
        string qolPath=Path.Combine(output,"migration-qol.cfg");File.WriteAllText(qolPath,"[容量]\n制作页显示行数 = 7\n背包格数 = 12\n[调试]\n界面间距 = 18\n格子最大边长 = 120\n[工作台]\n智能存放 = true\n");var qolFile=new ConfigFile(qolPath,false){SaveOnConfigSet=false};migrateQol(qolFile);qol.Bind(new Registration{Id="com.trisoil.esc2tweaks",File=qolFile});string cleaned=File.ReadAllText(qolPath);
        Check(!cleaned.Contains("制作页显示行数")&&!cleaned.Contains("界面间距")&&!cleaned.Contains("格子最大边长"),"QoL retired layout settings are removed instead of being rebound forever");
        Check(qolFile.Bind("容量","背包格数",6).Value==12&&qolFile.Bind("工作台","智能存放",false).Value,"QoL cleanup preserves active capacity and gameplay preferences");
        Check(qolFile.Bind("工作台","标记强度",0).Value==0,"Fresh strength defaults to zero");
        foreach(var test in new[]{new[]{"true","","75"},new[]{"false","","0"},new[]{"true","标记强度 = 0\n","0"},new[]{"false","标记强度 = 40\n","40"}})
        {
            string markPath=Path.Combine(output,"migration-qol-marks.cfg");
            File.WriteAllText(markPath,"[_ModMenu]\nConfigVersion = 1\n[工作台]\n已搜索工作台标记 = "+test[0]+"\n"+test[1]+"[Unknown]\nDisconnectedPad = retain\n");
            var markFile=new ConfigFile(markPath,false){SaveOnConfigSet=false};migrateQol(markFile);qol.Bind(new Registration{Id="com.trisoil.esc2tweaks",File=markFile});
            Check(markFile.Bind("工作台","标记强度",0).Value==int.Parse(test[2]),"Legacy toggle conversion and explicit destination priority");
            string markText=File.ReadAllText(markPath);Check(!markText.Contains("已搜索工作台标记")&&markText.Contains("DisconnectedPad = retain"),"Retired toggle removed; unknown preferences preserved");
            byte[] once=File.ReadAllBytes(markPath);migrateQol(markFile);Check(once.SequenceEqual(File.ReadAllBytes(markPath)),"Strength migration runs once");
        }
        foreach(string bad in new[]{"已搜索工作台标记 = broken","已搜索工作台标记 = true\n标记强度 = 101","标记强度 = 12"})
        {
            string markPath=Path.Combine(output,"migration-qol-invalid-marks.cfg");File.WriteAllText(markPath,"[_ModMenu]\nConfigVersion = 1\n[工作台]\n"+bad+"\n");
            var markFile=new ConfigFile(markPath,false){SaveOnConfigSet=false};byte[] original=File.ReadAllBytes(markPath);
            Fails(()=>migrateQol(markFile),"Invalid legacy/strength data rejects migration");Check(original.SequenceEqual(File.ReadAllBytes(markPath)),"Invalid strength migration preserves original file");
        }
    }
    private static void CheckUnifiedDeclarations()
    {
        string json="{\"schemaVersion\":1,\"pluginId\":\"fixture\",\"actions\":[{\"id\":\"NewAction\",\"page\":\"map\",\"controllerDefault\":\"Tag\",\"kind\":\"axis\",\"activeIn\":[\"map\"]}]}";
        var action=ExternalBindings.Parse(json,"fixture",Assembly.GetExecutingAssembly())[0];
        Check(action.Default.Key==UnityEngine.KeyCode.None&&action.ControllerDefault=="Tag"&&action.Kind==InputValueKind.Axis,"one declaration can omit keyboard defaults and use a portable native controller default");
        Check(action.PlayerPressed==null&&action.PollOnly,"JSON actions use polling without a callback registration");
        Fails(()=>ExternalBindings.Parse(json.Replace("\"axis\"","\"unknown\""),"fixture",Assembly.GetExecutingAssembly()),"unknown logical input kind is rejected");
        Check(ExternalBindings.Parse(json.Replace("\"Tag\"","\"gamepad:LeftShoulder\""),"fixture",Assembly.GetExecutingAssembly())[0].ControllerDefault=="gamepad:LeftShoulder","semantic controller defaults are accepted without per-device button numbers");
        foreach(string role in new[]{"gamepad:LeftStickPress","gamepad:FaceWest"})
            Check(ExternalBindings.Parse(json.Replace("\"Tag\"","\""+role+"\""),"fixture",Assembly.GetExecutingAssembly())[0].ControllerDefault==role,"item action semantic default parses through the public manifest loader: "+role);
        Fails(()=>ExternalBindings.Parse(json.Replace("\"Tag\"","\"gamepad:Typo\""),"fixture",Assembly.GetExecutingAssembly()),"unknown semantic controller defaults are rejected");
        string scoped=json.Replace("\"activeIn\":[\"map\"]","\"activeIn\":[\"game.inventoryHud\",\"self\"]");
        Check(ExternalBindings.Parse(scoped,"fixture",Assembly.GetExecutingAssembly())[0].ActiveIn==(InputArea.InventoryHud|InputArea.Self),"activeIn accepts page options and finer input areas independently of page");
        var catalog=new Dictionary<string,InputArea>{
            {"game.world",InputArea.World},{"game.hud",InputArea.InventoryHud},{"game.tooltip",InputArea.GameTooltip},
            {"self.profile",InputArea.SelfProfile},{"self.crafting",InputArea.SelfCrafting},{"self.journal",InputArea.SelfJournal},{"self.tooltip",InputArea.SelfTooltip},
            {"interaction.npc.profile",InputArea.NpcProfile},{"interaction.npc.gift",InputArea.NpcGift},{"interaction.npc.pockets",InputArea.NpcPockets},{"interaction.npc.shop",InputArea.NpcShop},{"interaction.npc.quest",InputArea.NpcQuest},
            {"interaction.container.desk",InputArea.Desk},{"interaction.container.toilet",InputArea.Toilet},{"interaction.container.bag",InputArea.ContainerBag},{"interaction.container.cutlery",InputArea.Cutlery},{"interaction.tooltip",InputArea.InteractionTooltip},
            {"map",InputArea.Map},{"minigame",InputArea.Minigame},{"pause",InputArea.Pause},{"menu.frontend",InputArea.Frontend},{"menu.dialog",InputArea.Dialog},
            {"game",InputArea.Game},{"self",InputArea.Self},{"self.panel",InputArea.SelfPanels},{"interaction",InputArea.Interaction},{"interaction.panel",InputArea.InteractionPanels},
            {"interaction.npc",InputArea.NpcPanels},{"interaction.container",InputArea.ContainerPanels},{"menu",InputArea.Menus},{"panel",InputArea.Panels},{"tooltip",InputArea.ItemTooltip}
        };
        string sdk=File.ReadAllText(Path.Combine(TestPaths.RepoRoot,"src/TE2_ModMenu/SDK/README-ModMenu.txt"));
        foreach(var entry in catalog){
            var parsed=ExternalBindings.Parse(json.Replace("[\"map\"]","[\""+entry.Key+"\"]"),"fixture",Assembly.GetExecutingAssembly())[0];
            Check(parsed.ActiveIn==entry.Value&&parsed.Id=="fixture/NewAction"&&parsed.Page=="地图"&&sdk.Contains(entry.Key),"documented area works through manifest loading without changing binding identity: "+entry.Key);
        }
        Fails(()=>ExternalBindings.Parse(json.Replace("[\"map\"]","[\"self.Crafting\"]"),"fixture",Assembly.GetExecutingAssembly()),"area names are case-sensitive");
        Fails(()=>ExternalBindings.Parse(json.Replace("[\"map\"]","[\"bindingCapture\"]"),"fixture",Assembly.GetExecutingAssembly()),"recording is framework-owned and cannot be declared by an ordinary action");
        Fails(()=>ExternalBindings.Parse(scoped.Replace("game.inventoryHud","typo"),"fixture",Assembly.GetExecutingAssembly()),"unknown active area is rejected");
        Fails(()=>ExternalBindings.Parse(json.Replace("[\"map\"]","[]"),"fixture",Assembly.GetExecutingAssembly()),"empty activeIn is rejected");
        Fails(()=>ExternalBindings.Parse(json.Replace("[\"map\"]","\"map\""),"fixture",Assembly.GetExecutingAssembly()),"activeIn must be an array");
        Fails(()=>ExternalBindings.Parse(json.Replace(",\"activeIn\":[\"map\"]",""),"fixture",Assembly.GetExecutingAssembly()),"page does not implicitly grant an activity area");
        Check(ExternalBindings.Parse(json.Replace("\"kind\":\"axis\"","\"kind\":\"axis\",\"controllerOnly\":true"),"fixture",Assembly.GetExecutingAssembly())[0].ControllerOnly,"JSON supports an explicitly controller-only action without a keyboard entry");
        Check(PromptApi.Expand("[ACTION=NewAction] action  [IN=Tag] native","fixture")=="[IN=mod:fixture/NewAction] action  [IN=Tag] native","single localized template combines custom and native action markers");
        Check(PromptApi.Expand("plain text","fixture")=="plain text","ordinary localized text is unchanged");
        Fails(()=>PromptApi.Expand("[ACTION=bad/path]","fixture"),"invalid prompt action ids are rejected");
        Check(ExternalBindings.From(default(KeyboardShortcut)).Key==UnityEngine.KeyCode.None,"code registration can omit the keyboard default safely");
        string exampleRoot=Path.Combine(TestPaths.RepoRoot,"src/TE2_ModMenu/SDK/ExampleMod");
        var example=Manifest.Parse(File.ReadAllText(Path.Combine(exampleRoot,"ExampleMod.modmenu.json")),"ExampleMod",Assembly.LoadFrom(Path.Combine(exampleRoot,"bin/Release/ExampleMod.dll")));
        Check(example.Actions.Count==3&&example.Actions[0].PlayerPressed==null&&example.Actions[0].PollOnly&&example.Actions[1].PollOnly&&example.Actions[1].Kind==InputValueKind.Axis&&example.Actions[2].ControllerOnly&&example.Actions[2].ActiveIn==(InputArea.InventoryHud|InputArea.Panels|InputArea.ItemTooltip),"compiled SDK sample declares polling, continuous input and a controller-only activeIn action");
        string samplePath=Path.Combine(output,"migration-example.cfg");File.WriteAllText(samplePath,"[Gameplay]\nRate = 2\nExampleRate = 3\n[Display]\nShowHints = false\nLegacyHints = true\n");var sampleFile=new ConfigFile(samplePath,false){SaveOnConfigSet=false};
        example.Bind(new Registration{Id="ExampleMod",File=sampleFile});
        Check(sampleFile.Bind("Gameplay","Rate",1f).Value==2&&!sampleFile.Bind("Display","ShowHints",true).Value,"SDK migration retains explicit new settings and the user's false preference");
        Check(!File.ReadAllText(samplePath).Contains("ExampleRate")&&!File.ReadAllText(samplePath).Contains("LegacyHints"),"SDK sample cleans only its explicitly retired keys");
        Check(PromptApi.Expand(example.Localization.GetText("Hints.Footer","zh-CN"),"ExampleMod").Contains("[IN=mod:ExampleMod/ToggleHint]"),"sample localized footer uses its declared unified action");
        using(var native=Mono.Cecil.AssemblyDefinition.ReadAssembly(Path.Combine(TestPaths.GameRoot,"TheEscapists2_Data/Managed/Assembly-CSharp.dll"))){
            var localization=native.MainModule.Types.Single(t=>t.FullName=="Localization");
            var icon=localization.Methods.Single(m=>m.Name=="ProcessMatchedIconString");
            Check(icon.IsStatic&&icon.Parameters.Count==8&&icon.Parameters[1].ParameterType.IsByReference&&icon.Parameters[4].ParameterType.IsByReference,"native glyph renderer matches the ref text/count contract used by custom prompts");
            var markup=localization.Methods.Single(m=>m.Name=="CheckForInputActionMarkup");
            Check(new[]{"playerID","trans","imageData","count","foundAny","PCInputTextColour","imageSizeOverride"}.All(n=>markup.Parameters.Any(p=>p.Name==n)),"custom prompt prefix matches the actual native markup parameter names");
            var keyboard=localization.Methods.Single(m=>m.Name=="ProcessMatchedKBMString");
            Check(new[]{"player","matchValue","trans","textColour","prefix","suffix"}.All(n=>keyboard.Parameters.Any(p=>p.Name==n))&&new[]{"matchValue","trans","imageSizeOverride","spriteDelegate","prefx","suffix"}.All(n=>icon.Parameters.Any(p=>p.Name==n)),"keyboard and glyph adapters match the native per-token renderer contracts");
        }
        using(var built=Mono.Cecil.AssemblyDefinition.ReadAssembly(typeof(MenuApi).Assembly.Location)){
            var begin=built.MainModule.Types.Single(t=>t.Name=="ActionPromptPatches").Methods.Single(m=>m.Name=="Begin");
            Check(begin.Parameters.All(p=>p.Name!="trans"&&p.Name!="count"),"mixed native/custom prompts preserve native text order rather than rendering custom quads ahead of the parser");
        }
    }
}
public static class UnifiedActionFixture {public static int Calls;public static void Pressed(InputActionEvent input){Calls++;}}
