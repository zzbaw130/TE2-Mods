using TE2_ModMenu;
using UnityEngine;
using Rewired;
using System.Reflection;
static class AuditCounters {internal static long Raycasts,NativePolls,MapScans,PlayerLists;internal static void Reset(){Raycasts=NativePolls=MapScans=PlayerLists=0;}}
static class Audit
{
 static void Main(string[] args)
 {
  if(args.Contains("--trace")){TraceAudit.Run();return;}
  foreach(bool desktop in new[]{true,false})foreach(int actionCount in new[]{0,7,24})foreach(string action in new[]{"PrimaryInteraction","UIHorizontal","UI_Cancel"})
  {
   var(p,pad,events)=ParityRegressionChecks.Setup();p.controllers.Last=desktop?p.controllers.Keyboard:pad;
   pad.AxisElementIdentifiers=new List<ControllerElementIdentifier>{new(){id=37,name="Left Stick X"}};
   ControllerMap map=desktop?new KeyboardMap{enabled=true}:new JoystickMap{enabled=true,controllerId=pad.id};p.controllers.maps.All.Add(map);
   int id=0;foreach(var name in new[]{"PrimaryInteraction","UIHorizontal","UI_Cancel","UI_Close","Cancel","Close"}){
    ReInput.mapping.Actions.Add(new InputAction{id=++id,name=name});map.Elements.Add(new ActionElementMap{actionId=id,elementType=name=="UIHorizontal"?ControllerElementType.Axis:ControllerElementType.Button,elementIdentifierId=name=="UIHorizontal"?37:1,axisRange=AxisRange.Full,keyCode=KeyCode.E});
   }
   for(int i=0;i<actionCount;i++)ExternalBindings.All.Add(new ExternalBinding{Id="fixture/Action"+i,Page="游戏",Contexts=new[]{"游戏"},ActiveIn=InputArea.World,Default=new KeyBinding((KeyCode)(48+i)),ControllerDefault="None"});
   const int repeats=40,frames=1500;
   void Frame(){Time.frameCount++;for(int i=0;i<repeats;i++)InputRouting.FilterButton(p,action,0,false);}
   for(int i=0;i<50;i++)Frame();AuditCounters.Reset();long before=GC.GetAllocatedBytesForCurrentThread();
   for(int i=0;i<frames;i++)Frame();long allocated=GC.GetAllocatedBytesForCurrentThread()-before;
   Console.WriteLine(System.Text.Json.JsonSerializer.Serialize(new {device=desktop?"desktop":"controller",action,actionCount,readsPerFrame=repeats,raycastsPerFrame=(double)AuditCounters.Raycasts/frames,rawButtonPollsPerRead=(double)AuditCounters.NativePolls/(frames*repeats),mapEnumerationsPerFrame=(double)AuditCounters.MapScans/frames,playerArrayCallsPerFrame=(double)AuditCounters.PlayerLists/frames,boundaryHarnessBytesPerFrame=(double)allocated/frames}));
  }
  var(owner,device,ui)=ParityRegressionChecks.Setup();owner.controllers.Last=owner.controllers.Keyboard;
  var binding=new ExternalBinding{Id="fixture/Remap",Page="游戏",Contexts=new[]{"游戏"},ActiveIn=InputArea.World,Default=new KeyBinding(KeyCode.E),ControllerDefault="None"};ExternalBindings.All.Add(binding);
  for(int i=0;i<60;i++){binding.Default=new KeyBinding((KeyCode)(48+i));Time.frameCount++;InputApi.Read(owner,"fixture","Remap");}
  for(int i=0;i<120;i++){Time.frameCount++;InputApi.Read(owner,"fixture","Remap");}
  var states=(System.Collections.IDictionary)typeof(InputRouting).GetField("States",BindingFlags.NonPublic|BindingFlags.Static).GetValue(null);var state=states[owner.id];
  var probes=(System.Collections.IDictionary)state.GetType().GetField("Probes",BindingFlags.NonPublic|BindingFlags.Instance).GetValue(state);
  Console.WriteLine("Neutral remap history: active action count=1; retained probes="+probes.Count);
 }
}
