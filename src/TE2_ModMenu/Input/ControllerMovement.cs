using System.Collections.Generic;
using Rewired;

namespace TE2_ModMenu
{
    // Resolve the device's own factory movement axes, never assume ABXY/axis ids.
    internal static class ControllerMovement
    {
        internal static bool Locked(string action)
        {return action=="Move_Horizontal"||action=="Move_Vertical"||action=="MoveMap_Horizontal"||action=="MoveMap_Vertical";}
        internal static string Group(string action)
        {return action.StartsWith("MoveMap_")?"MoveMap":"Move";}
        internal static ControllerBinding Default(Rewired.Player player,Joystick joystick,string action,ActionElementMap fallback)
        {
            string source=action.EndsWith("Horizontal")?"Move_Horizontal":"Move_Vertical";
            var native=ReInput.mapping.GetAction(source);
            if(native!=null)foreach(var map in player.controllers.maps.GetAllMaps()){
                if(map.controllerType!=ControllerType.Joystick||map.controllerId!=joystick.id)continue;
                var factory=ReInput.mapping.GetControllerMapInstance(joystick,map.categoryId,map.layoutId);if(factory==null)continue;
                foreach(var element in factory.GetElementMaps())if(element.actionId==native.id&&element.elementType==ControllerElementType.Axis&&element.axisRange==AxisRange.Full)return ControllerBinding.From(element);
            }
            return fallback!=null?ControllerBinding.From(fallback):ControllerBinding.Empty();
        }
    }
}
