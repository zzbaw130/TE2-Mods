using System;
using System.Collections.Generic;
using Rewired;

namespace TE2_ModMenu
{
    internal sealed class ControllerBindingTarget
    {
        internal string Id,Scope,AssignmentGroup;
        internal ActionElementMap Original,Factory;
        internal ControllerBinding DefaultBinding {get;set;}
    }
    internal class ControllerBindingRow
    {
        internal string Action;
        internal int Layout,Order;
        internal Pole Pole;
        internal bool FullAxis,Visible,Collapsed,Locked;
        internal readonly List<ControllerBindingTarget> Targets=new List<ControllerBindingTarget>();
    }
    internal static class ControllerBindingRows
    {
        internal static List<T> Build<T>(Rewired.Player player,Joystick joystick,string context,IList<ControllerMap> maps) where T:ControllerBindingRow,new()
        {
            var result=new List<T>();var index=new Dictionary<string,T>();
            foreach(var nativeMap in maps){
                if(nativeMap.controllerType!=ControllerType.Joystick||nativeMap.controllerId!=joystick.id)continue;
                var map=ControllerMenuDefaults.Augment(player,joystick,context,nativeMap);
                var category=ReInput.mapping.GetMapCategory(map.categoryId);if(category==null||!BindingPolicy.Category(context,category.name))continue;
                var factory=ReInput.mapping.GetControllerMapInstance(joystick,map.categoryId,map.layoutId);var slots=new Dictionary<string,int>();
                foreach(var element in map.GetElementMaps()){
                    var action=ReInput.mapping.GetAction(element.actionId);if(action==null)continue;
                    string group=element.actionId+"/"+element.axisContribution;int slot;slots.TryGetValue(group,out slot);slots[group]=slot+1;
                    string canonical=BindingGroups.Canonical(action.name),scope=ControllerBindingPolicy.Scope(context,category.name,action.name);
                    bool locked=ControllerMovement.Locked(action.name),collapsed=BindingGroups.Collapsed(action.name)||ControllerDefaults.MapRole(scope,action.name)!=null,full=element.elementType==ControllerElementType.Axis&&element.axisRange==AxisRange.Full&&ControllerDefaults.MapRole(scope,action.name)==null;
                    if(locked)canonical=ControllerMovement.Group(action.name);
                    string key=scope+"/"+map.layoutId+"/"+(locked||collapsed?canonical:group+"/"+slot+"/"+full);
                    T row;if(!index.TryGetValue(key,out row)){
                        row=new T{Action=canonical,Layout=map.layoutId,Order=result.Count,Pole=collapsed?Pole.Positive:element.axisContribution,FullAxis=full,Collapsed=collapsed,Locked=locked};
                        result.Add(row);index.Add(key,row);
                    }
                    row.Visible|=ControllerBindingPolicy.Include(context,category.name,action.name);
                    row.Targets.Add(new ControllerBindingTarget{Id=ControllerBindingStore.Id(player,joystick,context,map,element,slot),Scope=scope,
                        AssignmentGroup=map.categoryId+"/"+map.layoutId+"/"+group,Original=element,Factory=ControllerBindingStore.Find(factory,element.actionId,element.axisContribution,slot),
                        DefaultBinding=locked?ControllerMovement.Default(player,joystick,action.name,ControllerBindingStore.Find(factory,element.actionId,element.axisContribution,slot)??element):ControllerDefaults.MapDefault(player,joystick,scope,action.name,slot)});
                }
            }
            if(context=="游戏")result.Sort(delegate(T a,T b){int rank=BindingGroups.GameOrder(a.Action=="Move"?"Move_Horizontal":a.Action,a.Pole==Pole.Positive).CompareTo(BindingGroups.GameOrder(b.Action=="Move"?"Move_Horizontal":b.Action,b.Pole==Pole.Positive));return rank!=0?rank:a.Order.CompareTo(b.Order);});
            if(context=="地图")result.Sort(delegate(T a,T b){int rank=MapBindingOrder.Rank(a.Action=="MoveMap"?"MoveMap_Horizontal":a.Action).CompareTo(MapBindingOrder.Rank(b.Action=="MoveMap"?"MoveMap_Horizontal":b.Action));return rank!=0?rank:a.Order.CompareTo(b.Order);});
            return result;
        }
        internal static Dictionary<string,string> Assign(ControllerBindingRow row,string raw)
        {
            var result=new Dictionary<string,string>();var assigned=new HashSet<string>();
            foreach(var target in row.Targets)result[target.Id]=raw=="native"||raw=="inherit"||!row.Collapsed||assigned.Add(target.AssignmentGroup)?raw:ControllerBinding.Empty().Serialize();
            return result;
        }
        internal static List<ControllerBinding> Values(ControllerBindingRow row,Func<ControllerBindingTarget,ControllerBinding> read)
        {
            var result=new List<ControllerBinding>();var seen=new HashSet<string>();
            foreach(var target in row.Targets){var binding=read(target);if(binding.Bound&&seen.Add(binding.Serialize()))result.Add(binding);}
            return result;
        }
    }
}
