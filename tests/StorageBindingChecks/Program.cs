using TE2_Qol;
using TE2_ModMenu;
using UnityEngine;
using System.Text.Json;
int passed=0;
void Check(bool ok,string message){if(!ok)throw new Exception(message);passed++;}
var normal=DeskClickRoute.Calculate(true,false,false);
var contraband=DeskClickRoute.Calculate(true,false,true);
var drawer=DeskClickRoute.Calculate(false,false,true);
var hidden=DeskClickRoute.Calculate(false,true,false);
Check(!normal.FromHidden&&!normal.IntoHidden,"ordinary item into drawer");
Check(!contraband.FromHidden&&contraband.IntoHidden,"contraband into hidden");
Check(!drawer.FromHidden&&!drawer.IntoHidden,"drawer into backpack");
Check(hidden.FromHidden&&!hidden.IntoHidden,"hidden into backpack");
Check(!DeskClickRoute.Enabled(false,true,true)&&!DeskClickRoute.Enabled(true,false,true),"native fallback");
Check(!DeskClickRoute.Enabled(true,true,false)&&DeskClickRoute.Enabled(true,true,true),"left only");
var memory=new DeskTabMemory();
Check(memory.Default(1,true)==1,"first open hidden");
memory.Remember(1,true,false);Check(memory.Default(1,true)==0,"remember drawer");
memory.Remember(1,false,true);Check(memory.Default(1,true)==0,"single page preserves memory");
Check(memory.Default(2,true)==1&&memory.Default(1,false)==0,"player isolation and combined page");
memory.Remember(1,true,true);Check(memory.Default(1,true)==1,"remember hidden");
memory.Reset();Check(memory.Default(1,true)==1,"new game reset");
Check(!HudDisplayPolicy.Flat(6)&&HudDisplayPolicy.Flat(12)&&HudDisplayPolicy.Columns(12)==6,"native six and flat twelve");
Check(HudDisplayPolicy.Columns(18)==9&&HudDisplayPolicy.Columns(24)==12,"two flat rows");
Check(HudDisplayPolicy.Index(-1,18)==-1&&HudDisplayPolicy.Index(17,18)==17&&HudDisplayPolicy.Index(18,18)==-2,"absolute HUD indices");
var file=Path.Combine(args[0],"te2-storage-check-"+Guid.NewGuid()+".cfg");
try {
 File.WriteAllText(file,"[界面]\n背包HUD展示方式 = Paged\n背包HUD始终显示 = false\n其他 = 保留\n[工作台]\n默认工作台tab = Hidden\n多tab左键优化 = true\n智能存放 = false\n[容量]\n背包容量 = 12\n");
 RetiredStorageSettings.Remove(file);var cfg=File.ReadAllText(file);
 Check(!cfg.Contains("背包HUD")&&!cfg.Contains("默认工作台tab")&&!cfg.Contains("多tab左键优化"),"retired values removed");
 Check(cfg.Contains("其他 = 保留")&&cfg.Contains("智能存放 = false")&&cfg.Contains("背包容量 = 12"),"existing settings retained");
} finally {File.Delete(file);}
using var json=JsonDocument.Parse(File.ReadAllText(Path.Combine(args[0],"TE2_Qol.modmenu.json")));
var settings=json.RootElement.GetProperty("settings").EnumerateArray().ToArray();
Check(!settings.Any(s=>new[]{"背包HUD展示方式","背包HUD始终显示","默认工作台tab","多tab左键优化"}.Contains(s.GetProperty("key").GetString())),"manifest retired settings");
var smart=settings.Single(s=>s.GetProperty("key").GetString()=="智能存放");
Check(!smart.GetProperty("default").GetBoolean()&&smart.GetProperty("recommended").GetBoolean(),"smart storage presets");
foreach(var action in new[]{"MoveMap_Horizontal","MoveMap_Vertical","ZoomIn","ZoomOut","ToggleKey"})
 Check(BindingRecommendations.TryGet("地图",action,out var key)&&key==KeyCode.None,"clear recommended map input "+action);
foreach(var pair in new[]{("UpAFloor",KeyCode.W),("DownAFloor",KeyCode.S),("CycleFilter2",KeyCode.Q),("CycleFilter1",KeyCode.E),("MoveMap0",KeyCode.Mouse0)})
 Check(BindingRecommendations.TryGet("地图",pair.Item1,out var key)&&key==pair.Item2,"recommended map key "+pair.Item1);
foreach(var context in new[]{"随身","交互"})foreach(var action in new[]{"UI_Horizontal","UI_Vertical","CycleLeft","CycleRight","UI_CycleLeft","UI_CycleRight"})
 Check(BindingRecommendations.TryGet(context,action,out var key)&&key==KeyCode.None,"clear page selection "+context+" "+action);
Check(!BindingRecommendations.TryGet("游戏","Move_Horizontal",out _)&&!BindingRecommendations.TryGet("小游戏","Alternate_Key1",out _)&&!BindingRecommendations.TryGet("地图","MapNpcNames",out _),"unmentioned bindings unchanged");
Check(!BindingPolicy.DefaultUnbound("随身","UI_Horizontal"),"defaults preserve original navigation");
Console.WriteLine($"{passed} focused storage and binding checks passed.");
