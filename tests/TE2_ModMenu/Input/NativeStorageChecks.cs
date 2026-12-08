using TE2_ModMenu;
using Rewired;
using UnityEngine;
using BepInEx.Configuration;

public class GlobalSave
{
 public static GlobalSave Instance=new();public int Requests;public Dictionary<string,string> Maps=new();
 public static GlobalSave GetInstance()=>Instance;public void RequestSave(){Requests++;}
}
public class T17UserDataStore
{
 private void SaveControllerMap(Rewired.Player player,ControllerMapSaveData saveData){
  if(!NativeBindingPersistence.CanSave(player,saveData))return;
  GlobalSave.Instance.Maps[Key(player,saveData.map)]=saveData.map.ToXmlString();
 }
 internal void Save(Rewired.Player player){foreach(var map in player.controllers.maps.GetAllMaps())SaveControllerMap(player,new(){map=map,controller=ReInput.controllers.GetController(map.controllerType,map.controllerId)});}
 internal static string Key(Rewired.Player player,ControllerMap map)=>player.id+"/"+map.controllerType+"/"+map.controllerId+"/"+map.categoryId+"/"+map.layoutId;
}
internal static class NativeStorageChecks
{
 internal static void Run(Action<bool,string> check){
  BindingRuntime.RestoreAll();Gamer.Local.Clear();GlobalSave.Instance=new();ReInput.mapping.Actions.Clear();ReInput.mapping.Categories.Clear();ReInput.mapping.Factories.Clear();ReInput.mapping.Layouts=new(){new(){id=0}};
  ReInput.controllers.Keyboard=new Keyboard{id=0};ReInput.controllers.Mouse=new Mouse{id=0};
  var pad=new Joystick{id=50,hardwareIdentifier="A",hardwareTypeGuid=Guid.NewGuid()};var otherPad=new Joystick{id=51,hardwareIdentifier="B",hardwareTypeGuid=Guid.NewGuid()};ReInput.controllers.Joysticks.Clear();ReInput.controllers.Joysticks.AddRange(new[]{pad,otherPad});
  var player=new Rewired.Player{id=60};player.controllers.Joysticks.AddRange(new[]{pad,otherPad});
  ReInput.mapping.Categories.Add(new(){id=0,name="Default"});ReInput.mapping.Categories.Add(new(){id=7,name="Hidden"});
  KeyboardMap Keyboard(int category,int key)=>new(){categoryId=category,layoutId=0,controllerId=0,Elements=new(){new(){actionId=category+10,keyCode=(KeyCode)key,elementType=ControllerElementType.Button}}};
  var factory=Keyboard(0,113);var hidden=Keyboard(7,114);ReInput.mapping.Factories["0/0/0"]=factory;ReInput.mapping.Factories["0/7/0"]=hidden;
  var broken=Keyboard(0,0);var brokenHidden=Keyboard(7,0);player.controllers.maps.All.AddRange(new[]{broken,brokenHidden});
  // A retained record with no current factory definition must be made empty.
  var retired=Keyboard(9,120);player.controllers.maps.All.Add(retired);
  var controllerMap=new JoystickMap{categoryId=0,controllerId=50};controllerMap.Elements.Add(new(){actionId=10,elementIdentifierId=4});player.controllers.maps.All.Add(controllerMap);
  GlobalSave.Instance.Maps["sentinel"]="unchanged native settings";ReInput.userDataStore.Save(player);
  check(GlobalSave.Instance.Maps.Count==1,"ordinary native save cannot persist modified or hidden maps");
  var requests=new List<NativeBindingPersistence.Request>();NativeBindingPersistence.Add(requests,player,(Controller)ReInput.controllers.Keyboard);
  var planned=NativeBindingPersistence.FactoryMaps(requests[0]);
  check(planned.Any(m=>m.categoryId==7&&m.GetElementMaps()[0].keyCode==KeyCode.R),"defaults plan includes factory actions hidden by the mod editor");
  check(planned.Single(m=>m.categoryId==9).GetElementMaps().Length==0,"obsolete saved maps are cleared instead of retaining stale bindings");
  NativeBindingPersistence.Apply(requests);
  check(player.controllers.maps.All.Single(m=>m.controllerType==ControllerType.Keyboard&&m.categoryId==0).GetElementMaps()[0].keyCode==KeyCode.Q,"native reset replaces an unbound original action with its factory binding");
  check(player.controllers.maps.All.Single(m=>m.controllerType==ControllerType.Keyboard&&m.categoryId==7).GetElementMaps()[0].keyCode==KeyCode.R,"native reset restores hidden original bindings");
  check(GlobalSave.Instance.Maps.Count==4&&GlobalSave.Instance.Requests==1,"only an explicit defaults transaction writes native maps including hidden/retired categories");
  check(ReferenceEquals(player.controllers.maps.All.Single(m=>m.controllerType==ControllerType.Joystick),controllerMap),"keyboard defaults preserve controller mappings");
  var before=new Dictionary<string,string>(GlobalSave.Instance.Maps);ReInput.userDataStore.Save(player);
  check(before.Count==GlobalSave.Instance.Maps.Count&&before.All(p=>GlobalSave.Instance.Maps[p.Key]==p.Value),"native writes are blocked again after the defaults transaction ends");
  check(factory.GetElementMaps()[0].keyCode==KeyCode.Q&&hidden.GetElementMaps()[0].keyCode==KeyCode.R,"factory definitions remain unchanged");
  check(!NativeBindingPersistence.CanSave(player,new(){map=broken,controller=ReInput.controllers.Keyboard}),"normal code cannot reuse defaults write permission later");
  var joystickFactory=new JoystickMap{categoryId=0,controllerId=50};joystickFactory.Elements.Add(new(){actionId=10,elementIdentifierId=2,elementType=ControllerElementType.Button});ReInput.mapping.Factories["50/0/0"]=joystickFactory;
  var otherMap=new JoystickMap{categoryId=0,controllerId=51};otherMap.Elements.Add(new(){actionId=10,elementIdentifierId=4});player.controllers.maps.All.Add(otherMap);
  var joystickRequests=new List<NativeBindingPersistence.Request>();NativeBindingPersistence.Add(joystickRequests,player,pad);NativeBindingPersistence.Apply(joystickRequests);
  check(player.controllers.maps.All.Single(m=>m.controllerId==50&&m.controllerType==ControllerType.Joystick).GetElementMaps()[0].elementIdentifierId==2,"controller reset restores factory physical mappings");
  check(ReferenceEquals(player.controllers.maps.All.Single(m=>m.controllerId==51&&m.controllerType==ControllerType.Joystick),otherMap),"controller defaults leave the other connected controller unchanged");
  player.controllers.Joysticks.Remove(pad);int saved=GlobalSave.Instance.Maps.Count;bool failed=false;try{NativeBindingPersistence.Apply(joystickRequests);}catch(InvalidOperationException){failed=true;}
  check(failed&&GlobalSave.Instance.Maps.Count==saved&&!NativeBindingPersistence.CanSave(player,new(){map=controllerMap,controller=pad}),"disconnect before Apply aborts reset without leaving write permission enabled");
  using(var built=Mono.Cecil.AssemblyDefinition.ReadAssembly(Path.Combine(TestPaths.RepoRoot,"src/TE2_ModMenu/bin/Release/TE2_ModMenu.dll"))){
   var editor=built.MainModule.Types.Single(t=>t.Name=="BindingEditor");
   bool Calls(string method,string name)=>editor.Methods.Single(m=>m.Name==method).Body.Instructions.Any(i=>i.Operand is Mono.Cecil.MethodReference r&&r.DeclaringType.Name=="NativeBindingPersistence"&&r.Name==name);
   check(Calls("Defaults","Add")&&!Calls("Defaults","Apply")&&Calls("Apply","Apply"),"defaults remain a draft until the user applies the binding settings");
   var gate=built.MainModule.Types.Single(t=>t.Name=="BindingSavePatches").Methods.Single(m=>m.Name=="Save");
   check(gate.Body.Instructions.Any(i=>i.Operand is Mono.Cecil.MethodReference r&&r.Name=="CanSave"),"actual plugin guards native serialization at its map-writing boundary");
  }
  ReInput.mapping.Factories.Remove("50/0/0");int currentMaps=player.controllers.maps.All.Count;bool missingFactory=false;
  try{NativeBindingPersistence.FactoryMaps(joystickRequests[0]);}catch(InvalidOperationException){missingFactory=true;}
  check(missingFactory&&player.controllers.maps.All.Count==currentMaps,"missing factory definitions never clear a device's working maps");
  var file=new ConfigFile();ControllerBindingStore.Initialize(file);
  ControllerBindingStore.Set(ControllerBindingStore.Profile(player,pad)+"/game/hidden","j1:0:4:1:0");ControllerBindingStore.Set(ControllerBindingStore.Profile(player,otherPad)+"/game/hidden","keep");
  check(ControllerBindingStore.Ids().Length==2,"all saved controller identities are available for a scoped defaults draft");
 }
}
