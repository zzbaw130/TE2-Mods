using BepInEx.Configuration;
using TE2_ModMenu;
using TE2_BetterKBM;
using Mono.Cecil;
using System.Reflection;
int passed=0;
void Check(bool ok,string message){if(!ok)throw new Exception(message);passed++;}
var temp=Path.Combine(args[0],"_mod_work","BetterKBMChecks",Guid.NewGuid().ToString("N"));Directory.CreateDirectory(temp);
var fixture=Path.Combine(temp,"TE2_ModMenu.bindings.cfg");File.WriteAllText(fixture,"[界面绑定]\n地图/mouse/MapNpcNames = 0:0\n地图/mouse/MapPlaceNames = 103:4\n游戏/mouse/HudUseDrop = 324:0\n");
BindingStore.Initialize(new ConfigFile(fixture,false));
var actions=ExternalBindings.Parse(File.ReadAllText(args[1]),"TE2_BetterKBM",Assembly.GetExecutingAssembly());
Check(actions.Count==4&&actions.All(a=>a.PollOnly&&a.Pressed==null),"polling gestures need no callback");
foreach(var a in actions){ExternalBindings.ImportLegacy(a);ExternalBindings.Add(a);}
var npc=actions.Single(a=>a.Id.EndsWith("/MapNpcNames"));var place=actions.Single(a=>a.Id.EndsWith("/MapPlaceNames"));var hud=actions.Single(a=>a.Id.EndsWith("/HudUseDrop"));
Check(npc.Binding.Key==UnityEngine.KeyCode.None,"explicit old unbinding preserved");
Check(BindingStore.Raw(place.StoreId)=="103:4","custom key and modifiers preserved");
Check(BindingStore.Raw(hud.StoreId)=="324:0","RMB binding preserved");
BindingStore.Set(npc.StoreId,"inherit");ExternalBindings.ImportLegacy(npc);Check(BindingStore.Raw(npc.StoreId)=="inherit","later reset to default never reimports legacy");
Check(ExternalBindings.Shared(hud.Id,"UI_Drop")&&ExternalBindings.Shared("UI_Submit","TE2_BetterKBM/ItemPrimary"),"related native actions may share a gesture");
Check(!ExternalBindings.Shared(place.Id,"ZoomIn"),"unrelated action conflicts stay enforced");
var own=Path.Combine(temp,"TE2_BetterKBM.cfg");var qol=Path.Combine(temp,"te2qol.cfg");var core=Path.Combine(temp,"TE2_ModMenu.cfg");
File.WriteAllText(qol,"[兼容]\n操作体验配置迁移版本 = 1\n[地图]\n滚轮缩放步长 = 0.6\n");File.WriteAllText(core,"[地图]\n滚轮缩放步长 = 0.8\n");Check(ZoomMigration.Capture(temp)==.6f,"already-migrated QoL zoom wins");
File.WriteAllText(qol,"[地图]\n滚轮缩放步长 = 0.6\n");Check(ZoomMigration.Capture(temp)==.8f,"pre-migration core zoom wins");
File.WriteAllText(own,"[地图]\n滚轮缩放步长 = 0.3\n");Check(ZoomMigration.Capture(temp)==null,"new business config wins on later starts");
File.Delete(own);File.WriteAllText(core,"[地图]\n滚轮缩放步长 = NaN\n");Check(ZoomMigration.Capture(temp)==.6f,"invalid legacy value skipped");
Check(File.ReadAllText(qol).Contains("0.6")&&BindingStore.Raw("地图/mouse/MapNpcNames")=="0:0","legacy files and bindings retained");
using var framework=ModuleDefinition.ReadModule(typeof(MenuApi).Assembly.Location);using var business=ModuleDefinition.ReadModule(args[2]);
Check(!framework.Types.Any(t=>t.Name=="HudItemActions"||t.Name=="MapNameControls"||t.Name=="SaveModeDiagnostics"||t.Name=="ProfileHotkeyPatches"),"framework has no extracted behaviors");
Check(!business.AssemblyReferences.Any(r=>r.Name=="TE2_Qol"),"BetterKBM has no QoL dependency");
Check(business.Types.Any(t=>t.Name=="HudItemActions")&&business.Types.Any(t=>t.Name=="MapControlPatches"),"business patches in standalone assembly");
File.WriteAllText(qol,"[兼容]\n操作体验配置迁移版本 = 1\n[操作]\n随身界面允许移动 = false\n");File.WriteAllText(core,"[操作]\n随身界面允许移动 = true\n");
Check(MovementMigration.Capture(temp)==false,"migrated QoL walking off value is preserved");
File.WriteAllText(own,"[操作]\n随身界面允许移动 = true\n");Check(MovementMigration.Capture(temp)==null,"BetterKBM walking edits never overwritten");
File.Delete(own);File.WriteAllText(qol,"[操作]\n随身界面允许移动 = false\n");Check(MovementMigration.Capture(temp)==true,"pre-migration framework value preserved");
Check(!framework.Types.Any(t=>t.Name=="SelfMenuMovement"),"no walking business in framework");
Check(business.Types.Any(t=>t.Name=="SelfMenuMovement"),"walking provider now belongs to BetterKBM");
var geometry=typeof(MapTagGeometry);UnityEngine.Vector2 world;
var area=new UnityEngine.Rect(-500,-300,1000,600);var origin=new UnityEngine.Vector2(.5f,.5f);var stepX=new UnityEngine.Vector2(.51f,.5f);var stepY=new UnityEngine.Vector2(.5f,.51f);
Check(MapTagGeometry.TryWorldPosition(area,new UnityEngine.Rect(0,0,1,1),UnityEngine.Vector2.zero,origin,stepX,stepY,out world)&&Math.Abs(world.x)<.001&&Math.Abs(world.y)<.001,"map centre maps to world centre");
Check(MapTagGeometry.TryWorldPosition(area,new UnityEngine.Rect(.6f,.2f,.2f,.2f),UnityEngine.Vector2.zero,origin,stepX,stepY,out world)&&Math.Abs(world.x-20)<.001&&Math.Abs(world.y+20)<.001,"panned and zoomed UV crop maps correctly");
Check(!MapTagGeometry.TryWorldPosition(area,new UnityEngine.Rect(0,0,1,1),new UnityEngine.Vector2(600,0),origin,stepX,stepY,out world),"outside map never creates a tag");
Check(!MapTagGeometry.TryWorldPosition(area,new UnityEngine.Rect(0,0,1,1),UnityEngine.Vector2.zero,origin,origin,origin,out world),"uninitialised projection never creates a tag");
var handler=business.Types.Single(t=>t.Name=="MultiTagStore").Methods.Single(m=>m.Name=="Toggle");
Check(handler.Body.Instructions.Any(i=>i.Operand is MethodReference m&&m.DeclaringType.Name=="TagManager"&&m.Name=="PlaceTagForPlayer")&&handler.Body.Instructions.Any(i=>i.Operand is MethodReference m&&m.DeclaringType.Name=="TagManager"&&m.Name=="RemoveTag"),"map tag uses native placement and deletion RPC entry points");
using var native=ModuleDefinition.ReadModule(Path.Combine(args[0],"TheEscapists2_Data/Managed/Assembly-CSharp.dll"));var manager=native.Types.Single(t=>t.Name=="TagManager");
Check(manager.Methods.Single(m=>m.Name=="PlaceTagForPlayer").Body.Instructions.Any(i=>Equals(i.Operand,"RPC_Master_SetTag"))&&manager.Methods.Single(m=>m.Name=="RPC_Master_SetTag").Body.Instructions.Any(i=>Equals(i.Operand,"RPC_Others_SetTag")),"native tag path broadcasts to other clients");
foreach(int renderFrames in new[]{1,2,6,20,60})
{
 var release=new ButtonReleaseGate();int toggles=0;
 for(int press=0;press<3;press++)
 {
  for(int frame=0;frame<renderFrames;frame++)if(release.Step(true,true,false))toggles++;
  for(int frame=0;frame<renderFrames;frame++)if(release.Step(false,false,true))toggles++;
  for(int frame=0;frame<renderFrames;frame++)if(release.Step(false,false,false))toggles++;
 }
 Check(toggles==3,"three presses cause exactly three toggles at render/input ratio "+renderFrames);
}
var edge=new ButtonReleaseGate();Check(!edge.Step(false,false,true),"opening a map during a stale release creates no marker");
edge.Step(true,true,false);edge.Reset();Check(!edge.Step(false,false,true),"focus/context loss cancels an unfinished gesture");
edge.Reset();Check(edge.Step(true,false,true)&&!edge.Step(true,false,true),"a compressed press-and-release sample still fires once");
var shortTag=new TagGesture();Check(shortTag.Step(true,true,false,0)==TagAction.None&&shortTag.Step(false,false,true,.2f)==TagAction.Toggle,"short T toggles once");
for(int i=0;i<20;i++)Check(shortTag.Step(false,false,true,.2f+i*.001f)==TagAction.None,"repeated sampled up never toggles twice");
var longTag=new TagGesture();longTag.Step(true,true,false,0);Check(longTag.Step(false,true,false,1.49f)==TagAction.None,"hold below 1.5 seconds never clears");
Check(longTag.Step(false,true,false,1.5f)==TagAction.Clear,"hold clears at 1.5 seconds without waiting for release");
Check(longTag.Step(false,true,false,3)==TagAction.None&&longTag.Step(false,false,true,3.1f)==TagAction.None,"long hold never repeats or creates a marker on release");
longTag.Step(false,false,false,3.2f);longTag.Step(true,true,false,4);Check(longTag.Step(false,false,true,5.5f)==TagAction.Clear,"release at threshold clears instead of toggling");
var resetTag=new TagGesture();resetTag.Step(true,true,false,0);resetTag.Reset();Check(resetTag.Step(false,false,true,2)==TagAction.None,"changing contexts cancels a hold");
Check(TagSlotPolicy.Choose(-1,new[]{11,12,13},new[]{true,false,true})==1,"master reuses inactive slot without shifting others");
Check(TagSlotPolicy.Choose(-1,new[]{11,12,13},new[]{true,true,true})==3,"adding a fourth marker preserves all active markers");
Check(TagSlotPolicy.Choose(12,new[]{11,12,13},new[]{true,false,true})==1,"remote update resolves stable native view ID");
Check(TagSlotPolicy.Choose(14,new[]{11,12,13},new[]{false,false,true})==3,"new remote ID cannot overwrite a different allocated inactive slot");
Check(TagSlotPolicy.Choose(14,new[]{0},new[]{false})==0,"first replicated marker binds native placeholder");
var masterIds=new List<int>{11};var clientIds=new List<int>{0};var masterActive=new List<bool>{false};var clientActive=new List<bool>{false};
for(int add=0;add<12;add++){
 int index=TagSlotPolicy.Choose(-1,masterIds.ToArray(),masterActive.ToArray());
 if(index==masterIds.Count){masterIds.Add(11+index);masterActive.Add(false);}masterActive[index]=true;
 int remote=TagSlotPolicy.Choose(masterIds[index],clientIds.ToArray(),clientActive.ToArray());
 if(remote==clientIds.Count){clientIds.Add(masterIds[index]);clientActive.Add(false);}else clientIds[remote]=masterIds[index];clientActive[remote]=true;
 Check(index==remote,"master and peer native deletion indices agree for marker "+add);
}
masterActive[3]=clientActive[3]=false;Check(TagSlotPolicy.Choose(-1,masterIds.ToArray(),masterActive.ToArray())==3&&TagSlotPolicy.Choose(masterIds[3],clientIds.ToArray(),clientActive.ToArray())==3,"reusing a deleted marker keeps peer index stable");
Check(business.Types.Single(t=>t.Name=="MultiTagPatches").Methods.Any(m=>m.Name=="Restore"),"multi-marker native snapshot restoration is patched");
Check(business.Types.Single(t=>t.Name=="MultiTagInput").Methods.Single(m=>m.Name=="Tick").Body.Instructions.Any(i=>i.Operand is MethodReference m&&m.Name=="get_realtimeSinceStartup"),"long hold timer uses unscaled wall time");
var leaveAfterClear=new TagGesture();leaveAfterClear.Step(true,true,false,0);leaveAfterClear.Step(false,true,false,1.6f);leaveAfterClear.Reset();
Check(leaveAfterClear.Step(false,true,false,2)==TagAction.None&&leaveAfterClear.Step(false,false,true,2.1f)==TagAction.None,"leaving map while holding after clear never creates a world marker");
ulong Pack(int view,int owner,int row,int column,int floor,bool active){var bits=new SaveHelpers.BitField();bits.Set(12,(uint)view);bits.Set(12,(uint)owner);bits.Set(10,(uint)row);bits.Set(10,(uint)column);bits.Set(4,(uint)floor);bits.Set(1,active?1U:0U);return (ulong)bits;}
var fullTags=new List<ulong>{Pack(11,100,0,0,0,false),Pack(12,100,4,5,3,true),Pack(13,100,6,7,3,true),Pack(21,200,1,2,3,true)};
var save=TagSnapshotCodec.Build(fullTags);Check(save.m_SerializedTags.Count==2&&save.m_BetterKBMSerializedTags.SequenceEqual(fullTags),"native-compatible one-per-player field coexists with all ordered mod slots");
Check(Tag.GlobalDeserialize(save.m_SerializedTags[0]).viewID==12&&Tag.GlobalDeserialize(save.m_SerializedTags[1]).viewID==21,"native fallback retains an active marker and native player order");
Console.WriteLine(passed+" focused migration and boundary checks passed.");
