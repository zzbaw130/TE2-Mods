using System.Reflection;
using TE2_ModMenu;
using Rewired;
using UnityEngine;

internal static class InputPerformanceChecks
{
 internal static void Run(Action<bool,string> check)
 {
  var(p,pad,events)=ParityRegressionChecks.Setup();p.controllers.Last=p.controllers.Keyboard;
  ReInput.mapping.Actions.Add(new InputAction{id=9700,name="PrimaryInteraction"});
  var map=new KeyboardMap{enabled=true};map.Elements.Add(new ActionElementMap{actionId=9700,elementType=ControllerElementType.Button,keyCode=KeyCode.E});p.controllers.maps.All.Add(map);
  InputRouting.FilterButton(p,"PrimaryInteraction",0,false);InputTestCounters.Reset();
  Time.frameCount++;for(int i=0;i<40;i++)InputRouting.FilterButton(p,"PrimaryInteraction",0,false);
  check(InputTestCounters.Raycasts==40,"independent queries each sample current mouse hits once, without repeating hit tests inside a query");
  check(InputTestCounters.NativeReads==3,"forty idle native queries share one down/held/up sample");
  check(InputTestCounters.PlayerArrays==0,"input lookup does not call the allocating native local-player getter");
  p.Buttons["PrimaryInteraction"]=(true,true,false);Input.Keys.Add(KeyCode.E);Input.DownKeys.Add(KeyCode.E);
  check(InputRouting.FilterButton(p,"PrimaryInteraction",0,true),"a changed original native phase invalidates its same-frame sample immediately");
  var hud=new GameObject("HUD");hud.AddComponent<PlayerInventoryHUD>();ParityRegressionChecks.Focus(events,hud);
  check(!InputRouting.FilterButton(p,"PrimaryInteraction",0,true),"a UI target appearing at the same mouse position immediately cancels the held world gesture");
  var tooltip=new GameObject("tooltip");tooltip.AddComponent<T17ItemTooltip>();ParityRegressionChecks.Focus(events,tooltip);
  check(!InputRouting.FilterButton(p,"PrimaryInteraction",1,true),"same-frame tooltip activation uses fresh UI state, not a frame-wide pointer cache");
  ParityRegressionChecks.Focus(events,null);p.Buttons["PrimaryInteraction"]=(false,false,true);Input.Keys.Clear();Input.DownKeys.Clear();Time.frameCount++;
  check(!InputRouting.FilterButton(p,"PrimaryInteraction",2,true),"leaving the tooltip does not deliver the cancelled gesture's release");
  p.Buttons["PrimaryInteraction"]=(false,false,false);Time.frameCount++;InputRouting.FilterButton(p,"PrimaryInteraction",0,false);
  InputRouting.InvalidateNative(p);p.Buttons["PrimaryInteraction"]=(true,true,false);Input.Keys.Add(KeyCode.E);Input.DownKeys.Add(KeyCode.E);
  check(InputApi.ReadNative(p,"PrimaryInteraction",InputArea.World).Down,"native map invalidation refreshes explicit polling within the same frame");
  var oldGamers=Gamer.Local.ToArray();Gamer.Local.Clear();
  check(InputApi.GamerFor(p)==null,"local-player removal is visible immediately without a stale player cache");Gamer.Local.AddRange(oldGamers);
  check(InputApi.GamerFor(p)!=null,"local-player restoration is visible immediately");

  var(owner,device,ui)=ParityRegressionChecks.Setup();owner.controllers.Last=owner.controllers.Keyboard;
  var action=new ExternalBinding{Id="perf/Key",Page="游戏",Contexts=new[]{"游戏"},ActiveIn=InputArea.World,Default=new KeyBinding(KeyCode.E),ControllerDefault="None"};ExternalBindings.All.Add(action);
  Input.Keys.Add(KeyCode.E);Input.DownKeys.Add(KeyCode.E);Time.frameCount++;check(InputApi.Read(owner,"perf","Key").Down,"the custom action acquires its initial physical key");
  action.Default=new KeyBinding(KeyCode.R);BindingStore.Revision++;Time.frameCount++;Input.DownKeys.Clear();InputApi.Read(owner,"perf","Key");
  ReInput.mapping.Actions.Add(new InputAction{id=9701,name="PrimaryInteraction"});var oldMap=new KeyboardMap{enabled=true};oldMap.Elements.Add(new ActionElementMap{actionId=9701,elementType=ControllerElementType.Button,keyCode=KeyCode.E});owner.controllers.maps.All.Add(oldMap);
  owner.Buttons["PrimaryInteraction"]=(false,true,false);check(!InputRouting.FilterButton(owner,"PrimaryInteraction",1,true),"a removed but held binding continues to consume its original physical key");
  Input.Keys.Clear();owner.Buttons["PrimaryInteraction"]=(false,false,true);Time.frameCount++;check(!InputRouting.FilterButton(owner,"PrimaryInteraction",2,true),"retiring a probe does not expose its first release frame");
  for(int i=0;i<3;i++){Time.frameCount++;InputApi.Read(owner,"perf","Key");}
  object State(){var states=(System.Collections.IDictionary)typeof(InputRouting).GetField("States",BindingFlags.NonPublic|BindingFlags.Static).GetValue(null);return states[owner.id];}
  int Probes(){var state=State();return ((System.Collections.IDictionary)state.GetType().GetField("Probes",BindingFlags.NonPublic|BindingFlags.Instance).GetValue(state)).Count;}
  check(Probes()==1,"the released obsolete probe is reclaimed after its protection expires");
  for(int i=0;i<60;i++){action.Default=new KeyBinding((KeyCode)(48+i));BindingStore.Revision++;Time.frameCount++;InputApi.Read(owner,"perf","Key");}
  for(int i=0;i<3;i++){Time.frameCount++;InputApi.Read(owner,"perf","Key");}
  check(Probes()==1,"repeated neutral remaps do not accumulate a per-frame history scan");
  var(editorPlayer,editorPad,editorEvents)=ParityRegressionChecks.Setup();editorPlayer.controllers.Last=editorPlayer.controllers.Keyboard;
  var editable=new GameObject("editor");var field=editable.AddComponent<UnityEngine.UI.InputField>();ParityRegressionChecks.Focus(editorEvents,editable);
  ExternalBindings.All.Add(new ExternalBinding{Id="perf/Field",Page="游戏",Contexts=new[]{"游戏"},ActiveIn=InputArea.World,Default=new KeyBinding(KeyCode.Q),ControllerDefault="None"});
  Input.Keys.Add(KeyCode.Q);Input.DownKeys.Add(KeyCode.Q);Time.frameCount++;
  check(InputApi.Read(editorPlayer,"perf","Field").Down,"a non-editing field does not block the initial world gesture");
  field.isFocused=true;check(!InputApi.Read(editorPlayer,"perf","Field").Held,"a field gaining text focus cancels input within the same frame even without a target change");
  field.isFocused=false;check(!InputApi.Read(editorPlayer,"perf","Field").Held,"leaving text focus does not resurrect the held gesture in that frame");
  InputApi.Reset();Gamer.Local.Clear();ExternalBindings.All.Clear();Input.Keys.Clear();Input.DownKeys=null;InputRouting.Enabled=false;
 }
}
