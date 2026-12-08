using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using Rewired;

namespace TE2_ModMenu
{
    // Ordinary remaps never write native map records. Only an explicit defaults
    // transaction may serialize factory maps for its owning player/device.
    internal static class NativeBindingPersistence
    {
        internal sealed class Request {internal Rewired.Player Player;internal Controller Controller;}
        private static Rewired.Player _writer;
        private static Controller _device;
        internal static bool CanSave(Rewired.Player player,ControllerMapSaveData data)
        {return _writer==player&&_device!=null&&data!=null&&data.controller!=null&&data.controller.type==_device.type&&data.controller.id==_device.id&&!BindingRuntime.IsTemporary(data.map);}
        internal static void Add(List<Request> requests,Rewired.Player player,Joystick pad)
        {
            if(pad!=null)Add(requests,player,(Controller)pad);
            else{if(player.controllers.Keyboard!=null&&player.controllers.ContainsController(ControllerType.Keyboard,player.controllers.Keyboard.id))Add(requests,player,player.controllers.Keyboard);if(player.controllers.Mouse!=null&&player.controllers.hasMouse)Add(requests,player,player.controllers.Mouse);}
        }
        internal static void Add(List<Request> requests,Rewired.Player player,Controller device)
        {if(!requests.Exists(delegate(Request request){return request.Player==player&&request.Controller==device;}))requests.Add(new Request{Player=player,Controller=device});}
        internal static List<ControllerMap> FactoryMaps(Request request)
        {
            var maps=new List<ControllerMap>();
            foreach(var category in ReInput.mapping.MapCategories)foreach(var layout in ReInput.mapping.MapLayouts(request.Controller.type)){
                var factory=ReInput.mapping.GetControllerMapInstance(request.Controller,category.id,layout.id);
                if(factory!=null)maps.Add(NativeMapFactory.Clone(factory));
            }
            if(maps.Count==0)throw new InvalidOperationException("Native factory mappings are unavailable for this device; current bindings were preserved.");
            // Saved empty/retired maps must also be cleared, even when not listed
            // in the binding editor or no longer present in factory definitions.
            foreach(var old in BindingRuntime.Originals(request.Player)){
                if(old.controllerType!=request.Controller.type||old.controllerId!=request.Controller.id)continue;
                if(!maps.Exists(delegate(ControllerMap map){return map.categoryId==old.categoryId&&map.layoutId==old.layoutId;}))maps.Add(NativeMapFactory.Create(old.controllerType,old.categoryId,old.layoutId));
            }
            return maps;
        }
        internal static void Apply(IList<Request> requests)
        {
            if(requests.Count==0)return;
            // Build every factory map before replacing any live maps.
            var plans=new List<KeyValuePair<Request,List<ControllerMap>>>();
            foreach(var request in requests){
                if(!request.Player.controllers.ContainsController(request.Controller.type,request.Controller.id))throw new InvalidOperationException("Defaults device disconnected before Apply.");
                plans.Add(new KeyValuePair<Request,List<ControllerMap>>(request,FactoryMaps(request)));
            }
            BindingRuntime.Suspend();
            try{
                var store=ReInput.userDataStore;if(store==null)throw new InvalidOperationException("Native input storage is unavailable.");
                var save=AccessTools.Method(store.GetType(),"SaveControllerMap",new[]{typeof(Rewired.Player),typeof(ControllerMapSaveData)});
                if(save==null)throw new MissingMethodException("T17UserDataStore.SaveControllerMap");
                foreach(var plan in plans){
                    var request=plan.Key;var player=request.Player;var device=request.Controller;
                    foreach(var map in new List<ControllerMap>(player.controllers.maps.GetAllMaps()))if(map.controllerType==device.type&&map.controllerId==device.id)player.controllers.maps.RemoveMap(map.controllerType,map.controllerId,map.id);
                    foreach(var map in plan.Value)player.controllers.maps.AddMap(device.type,device.id,map,map.enabled);
                    _writer=player;_device=device;
                    try{
                        foreach(var data in player.controllers.maps.GetMapSaveData(device.type,device.id,false))save.Invoke(store,new object[]{player,data});
                    }finally{_writer=null;_device=null;}
                    T17EventSystem.ReApplyCurrentState(player);
                }
                GlobalSave.GetInstance().RequestSave();
            }finally{_writer=null;_device=null;InputApi.Reset();BindingRuntime.Resume();}
        }
    }
}
