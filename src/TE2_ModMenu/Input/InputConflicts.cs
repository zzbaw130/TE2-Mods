using Rewired;
namespace TE2_ModMenu
{
    internal static class InputConflicts
    {
        internal static string Controller(Rewired.Player player,Joystick joystick,ExternalBinding editing,ControllerBinding chosen,System.Func<string,string> read)
        {
            foreach(var context in editing.Contexts){
                foreach(var other in ExternalBindings.All){
                    if(other==editing||!other.Active(context)||!InputAreas.Overlap(editing,other)||ExternalBindings.Shared(editing.Id,other.Id))continue;
                    ControllerBinding otherBinding;string otherRaw=read(InputApi.ControllerId(player,joystick,other));
                    if(!ControllerBinding.TryParse(otherRaw,out otherBinding))otherBinding=InputApi.ControllerDefault(player,joystick,other);
                    if(chosen.Overlaps(otherBinding))return other.DisplayName;
                }
                if(editing.ActiveIn!=InputArea.None)continue; // Routed custom actions override native fallback in their declared area.
                foreach(var nativeMap in BindingRuntime.Originals(player)){
                    if(nativeMap.controllerType!=ControllerType.Joystick||nativeMap.controllerId!=joystick.id)continue;
                    var map=ControllerMenuDefaults.Augment(player,joystick,context,nativeMap);
                    var category=ReInput.mapping.GetMapCategory(map.categoryId);if(category==null||!BindingPolicy.Category(context,category.name))continue;
                    var slots=new System.Collections.Generic.Dictionary<string,int>();
                    var factory=ReInput.mapping.GetControllerMapInstance(joystick,map.categoryId,map.layoutId);
                    foreach(var element in map.GetElementMaps()){
                        var action=ReInput.mapping.GetAction(element.actionId);if(action==null)continue;
                        string group=element.actionId+"/"+element.axisContribution;int slot;slots.TryGetValue(group,out slot);slots[group]=slot+1;
                        if(!ActionScopes.NativeRelevant(context,action.name)||!ActionScopes.Overlap(editing.Scopes,ActionScopes.Native(context,action.name)))continue;
                        if(ExternalBindings.Shared(editing.Id,action.name))continue;
                        string raw=read(ControllerBindingStore.Id(player,joystick,context,map,element,slot));
                        var original=ControllerBindingStore.Find(factory,element.actionId,element.axisContribution,slot);
                        var binding=ControllerMovement.Locked(action.name)?ControllerMovement.Default(player,joystick,action.name,original??element):ControllerDefaults.Effective(player,joystick,context,raw,element,original,slot);
                        if(chosen.Overlaps(binding))return BindingDescriptions.Caption(action.name,string.Empty,element.axisContribution==Pole.Positive,element.elementType==ControllerElementType.Axis)??action.name;
                    }
                }
            }return null;
        }
    }
}
