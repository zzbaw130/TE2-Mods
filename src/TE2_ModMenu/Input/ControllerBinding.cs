using System;
using System.Collections.Generic;
using System.Text;
using BepInEx.Configuration;
using Rewired;
using UnityEngine;

namespace TE2_ModMenu
{
    // Physical Rewired element ids belong to a hardware profile, not to Unity KeyCode.
    internal sealed class ControllerBinding
    {
        internal ControllerElementType Type;
        internal int Element;
        internal AxisRange Range;
        internal bool Invert;
        internal bool Bound {get{return Element>=0;}}
        internal static ControllerBinding Empty(){return new ControllerBinding{Element=-1};}
        internal static ControllerBinding From(ActionElementMap element)
        {return new ControllerBinding{Type=element.elementType,Element=element.elementIdentifierId,Range=element.axisRange,Invert=element.invert};}
        internal string Serialize(){return "j1:"+(int)Type+":"+Element+":"+(int)Range+":"+(Invert?1:0);}
        internal static bool TryParse(string text,out ControllerBinding binding)
        {
            binding=null;var parts=text.Split(':');int type,element,range,invert;
            if(parts.Length!=5||parts[0]!="j1"||!int.TryParse(parts[1],out type)||!int.TryParse(parts[2],out element)||element< -1
                ||!int.TryParse(parts[3],out range)||!int.TryParse(parts[4],out invert)||(invert!=0&&invert!=1)
                ||(type!=(int)ControllerElementType.Button&&type!=(int)ControllerElementType.Axis)||!Enum.IsDefined(typeof(AxisRange),range))return false;
            binding=new ControllerBinding{Type=(ControllerElementType)type,Element=element,Range=(AxisRange)range,Invert=invert!=0};return true;
        }
        internal bool Overlaps(ControllerBinding other)
        {return Bound&&other.Bound&&Type==other.Type&&Element==other.Element&&(Type==ControllerElementType.Button||Range==AxisRange.Full||other.Range==AxisRange.Full||Range==other.Range);}
        internal bool Available(Joystick joystick)
        {
            if(!Bound)return true;
            var elements=Type==ControllerElementType.Button?joystick.ButtonElementIdentifiers:joystick.AxisElementIdentifiers;
            foreach(var element in elements)if(element.id==Element)return true;return false;
        }
        internal ElementAssignment Assignment(ActionElementMap target)
        {return new ElementAssignment(ControllerType.Joystick,Type,Element,Range,KeyCode.None,ModifierKeyFlags.None,target.actionId,target.axisContribution,Invert,-1);}
    }

    internal static class ControllerBindingPolicy
    {
        internal static bool Navigation(string action)
        {return BindingPolicy.Navigation(action)||action=="UI_PrevPage"||action=="UI_NextPage";}
        internal static string Scope(string context,string category,string action)
        {return Navigation(action)?BindingPolicy.Normalize(context):BindingPolicy.Scope(context,category,action);}
        internal static bool Include(string context,string category,string action)
        {
            context=BindingPolicy.Normalize(context);
            if(context=="游戏"&&(action=="HUD_CycleLeft"||action=="HUD_CycleRight"))return BindingPolicy.Category(context,category);
            if(context=="游戏"&&action=="UI_Close")return BindingPolicy.Category(context,category);
            if((BindingPolicy.Self(context)||context==BindingPolicy.InteractionContext)&&category=="UI"&&Navigation(action))return true;
            return BindingPolicy.Include(context,category,action);
        }
    }

    internal static class ControllerBindingStore
    {
        private static ConfigFile _file;
        private static readonly Dictionary<string,ConfigEntry<string>> Entries=new Dictionary<string,ConfigEntry<string>>();
        internal static void Initialize(ConfigFile file){_file=file;Entries.Clear();}
        private static string Encode(string value){return BitConverter.ToString(Encoding.UTF8.GetBytes(value??string.Empty)).Replace("-",string.Empty);}
        internal static string Profile(Rewired.Player player,Joystick joystick)
        {return Encode(player.name)+"-"+player.id+"/"+joystick.hardwareTypeGuid.ToString("N")+"/"+Encode(joystick.hardwareIdentifier);}
        internal static string Id(Rewired.Player player,Joystick joystick,string context,ControllerMap map,ActionElementMap element,int slot)
        {
            var action=ReInput.mapping.GetAction(element.actionId);var category=ReInput.mapping.GetMapCategory(map.categoryId);
            string scope=ControllerBindingPolicy.Scope(context,category.name,action.name);
            return Profile(player,joystick)+"/"+scope+"/"+map.categoryId+"/"+map.layoutId+"/"+element.actionId+"/"+element.axisContribution+"/"+slot;
        }
        private static ConfigEntry<string> Entry(string id)
        {
            ConfigEntry<string> entry;if(!Entries.TryGetValue(id,out entry)){
                entry=_file.Bind("手柄绑定",id,"inherit","按玩家和手柄硬件独立保存；inherit继承原版映射，native恢复原版默认映射。");Entries.Add(id,entry);
            }return entry;
        }
        internal static string[] Ids(){return StoredBindingKeys.Read(_file,"手柄绑定",Entries.Keys);}
        internal static string Raw(string id){return Entry(id).Value;}
        internal static void Set(string id,string value){Entry(id).Value=value;BindingStore.Revision++;}
        internal static ControllerBinding Read(string raw,ActionElementMap original,ActionElementMap factory)
        {
            ControllerBinding binding;
            if(raw=="native")return ControllerBinding.From(factory??original);
            return ControllerBinding.TryParse(raw,out binding)?binding:ControllerBinding.From(original);
        }
        internal static ControllerMap Apply(Rewired.Player player,ControllerMap original,string context)
        {
            var joystick=ReInput.controllers.GetJoystick(original.controllerId);if(joystick==null)return null;
            original=ControllerMenuDefaults.Augment(player,joystick,context,original);
            ControllerMap copy=null,factory=null;var slots=new Dictionary<string,int>();var nativeMovement=new HashSet<int>();
            foreach(var element in original.GetElementMaps())
            {
                var action=ReInput.mapping.GetAction(element.actionId);if(action==null)continue;
                var category=ReInput.mapping.GetMapCategory(original.categoryId);if(category==null)continue;
                string group=element.actionId+"/"+element.axisContribution;int slot;slots.TryGetValue(group,out slot);slots[group]=slot+1;
                string id=Id(player,joystick,context,original,element,slot),raw=Raw(id);bool locked=ControllerMovement.Locked(action.name);
                if(locked){
                    if(factory==null)factory=ReInput.mapping.GetControllerMapInstance(joystick,original.categoryId,original.layoutId);
                    var fixedInput=ControllerMovement.Default(player,joystick,action.name,Find(factory,element.actionId,element.axisContribution,slot)??element);
                    if(nativeMovement.Add(action.id)&&element.axisContribution==Pole.Positive&&ControllerBinding.From(element).Serialize()==fixedInput.Serialize())continue;
                }else if(raw=="inherit"){
                    var preset=ControllerDefaults.MapDefault(player,joystick,context,action.name,slot);
                    if(preset==null||ControllerBinding.From(element).Serialize()==preset.Serialize())continue;
                }
                if(copy==null)copy=NativeMapFactory.Clone(original);
                if((raw=="native"||ControllerMovement.Locked(action.name))&&factory==null)factory=ReInput.mapping.GetControllerMapInstance(joystick,original.categoryId,original.layoutId);
            }
            if(copy==null)return null;
            // Capture ids before editing: deleting an alternative must not shift
            // the slot numbers of the remaining alternatives.
            var copied=copy.GetElementMaps();var originals=original.GetElementMaps();slots.Clear();var movementAssigned=new HashSet<int>();
            for(int i=0;i<originals.Length;i++){
                var element=originals[i];var action=ReInput.mapping.GetAction(element.actionId);if(action==null||ReInput.mapping.GetMapCategory(original.categoryId)==null)continue;
                string group=element.actionId+"/"+element.axisContribution;int slot;slots.TryGetValue(group,out slot);slots[group]=slot+1;
                string raw=Raw(Id(player,joystick,context,original,element,slot));bool locked=ControllerMovement.Locked(action.name);if(raw=="inherit"&&!locked&&ControllerDefaults.MapRole(context,action.name)==null)continue;
                var binding=locked?ControllerMovement.Default(player,joystick,action.name,Find(factory,element.actionId,element.axisContribution,slot)??element):ControllerDefaults.Effective(player,joystick,context,raw,element,Find(factory,element.actionId,element.axisContribution,slot),slot);if(!binding.Available(joystick))continue;
                copy.DeleteElementMap(copied[i].id);
                if(locked&&!movementAssigned.Add(action.id))continue;
                if(locked&&binding.Type==ControllerElementType.Axis&&binding.Range==AxisRange.Full){if(!copy.CreateElementMap(new ElementAssignment(ControllerType.Joystick,binding.Type,binding.Element,binding.Range,KeyCode.None,ModifierKeyFlags.None,action.id,Pole.Positive,binding.Invert,-1)))throw new InvalidOperationException("Could not restore native movement "+action.name);continue;}
                if(binding.Bound&&!copy.CreateElementMap(binding.Assignment(element)))throw new InvalidOperationException("Could not map controller action "+element.actionId);
            }
            return copy;
        }
        internal static ActionElementMap Find(ControllerMap map,int action,Pole pole,int slot)
        {if(map!=null)foreach(var element in map.GetElementMaps())if(element.actionId==action&&element.axisContribution==pole&&slot--==0)return element;return null;}
    }
}
