using System.Collections.Generic;
using Rewired;

namespace TE2_ModMenu
{
    // Supply the crafting shortcut even on older device maps which contain only
    // the generic self-menu button. Stored identities still use the real action ID.
    internal static class ControllerMenuDefaults
    {
        internal static bool Context(string context){return context=="游戏"||BindingPolicy.Self(context);}
        private static ActionElementMap Opener(ControllerMap map)
        {foreach(var element in map.GetElementMaps()){var action=ReInput.mapping.GetAction(element.actionId);if(action!=null&&BindingGroups.Canonical(action.name)=="Open Ingame Menu")return element;}return null;}
        internal static ControllerMap Augment(Rewired.Player player,Joystick pad,string context,ControllerMap map)
        {
            var craft=ReInput.mapping.GetAction("Hotkey_CraftingMenu");
            if(!Context(context)||map.controllerType!=ControllerType.Joystick||map.controllerId!=pad.id||craft==null||map.ContainsAction(craft.id))return map;
            var source=Opener(map);if(source==null)return map;var binding=ControllerBinding.From(source);if(!binding.Bound)return map;
            var copy=NativeMapFactory.Clone(map);
            if(!copy.CreateElementMap(new ElementAssignment(ControllerType.Joystick,binding.Type,binding.Element,binding.Range,UnityEngine.KeyCode.None,ModifierKeyFlags.None,craft.id,Pole.Positive,binding.Invert,-1)))throw new System.InvalidOperationException("Could not supply controller crafting shortcut.");
            return copy;
        }
        internal static ControllerBinding Default(Rewired.Player player,Joystick pad)
        {
            ControllerBinding fallback=null;
            foreach(var map in BindingRuntime.Originals(player)){
                if(map.controllerType!=ControllerType.Joystick||map.controllerId!=pad.id)continue;
                var factory=ReInput.mapping.GetControllerMapInstance(pad,map.categoryId,map.layoutId)??map;
                var source=Opener(factory);
                if(source==null){var craft=ReInput.mapping.GetAction("Hotkey_CraftingMenu");if(craft!=null){var element=ControllerBindingStore.Find(factory,craft.id,Pole.Positive,0);if(element!=null)fallback=ControllerBinding.From(element);}continue;}
                var result=ControllerBinding.From(source);if(!result.Bound)continue;
                // A saved personal profile shortcut wins over a newly introduced default.
                var slots=new Dictionary<string,int>();foreach(var original in map.GetElementMaps()){
                    string group=original.actionId+"/"+original.axisContribution;int slot;slots.TryGetValue(group,out slot);slots[group]=slot+1;
                    var action=ReInput.mapping.GetAction(original.actionId);if(action==null||BindingGroups.Canonical(action.name)!="Open Ingame Menu")continue;
                    ControllerBinding saved;var raw=ControllerBindingStore.Raw(ControllerBindingStore.Id(player,pad,"游戏",map,original,slot));
                    if(ControllerBinding.TryParse(raw,out saved)&&saved.Overlaps(result))return ControllerBinding.Empty();
                }
                return result;
            }
            return fallback??ControllerBinding.Empty();
        }
    }
}
