using System;
using Rewired;
using UnityEngine;
namespace TE2_ModMenu
{
    public struct MappedActionInput
    {
        public bool Held {get;internal set;}
        // Buttons produce one pulse on press; relative axes retain their delta.
        public float Pulse {get;internal set;}
    }
    internal static class ActionInputReader
    {
        internal static MappedActionInput Read(Rewired.Player player,string action,ControllerType device)
        {
            var result=new MappedActionInput();if(player==null||!ReInput.isReady)return result;
            foreach(var source in player.GetCurrentInputSources(action))
            {
                if(source.controllerType!=device||source.controller==null||source.controllerMap==null||!source.controllerMap.enabled)continue;
                if(!InputRouting.AllowsSource(player,action,source))continue;
                var map=source.actionElementMap;if(map==null)continue;float pulse=0;
                if(map.elementType==ControllerElementType.Button)
                {
                    result.Held|=source.controller.GetButton(map.elementIndex);
                    if(source.controller.GetButtonDown(map.elementIndex))pulse=1;
                }
                else
                {
                    var axes=source.controller as ControllerWithAxes;if(axes==null)continue;
                    float value;
                    // Normalize the platform's wheel to detents only AFTER the
                    // active mapping identifies that physical input as a source.
                    // A rebound/unbound action never reads the old wheel binding.
                    if(device==ControllerType.Mouse&&source.elementIdentifierName!=null&&source.elementIdentifierName.IndexOf("Wheel",StringComparison.OrdinalIgnoreCase)>=0)
                        value=Input.mouseScrollDelta.y;
                    else value=device==ControllerType.Joystick?axes.GetAxisById(map.elementIdentifierId):axes.GetAxisRawById(map.elementIdentifierId);
                    if(map.invert)value=-value;
                    pulse=map.axisRange==AxisRange.Negative?Math.Max(0,-value):map.axisRange==AxisRange.Positive?Math.Max(0,value):Math.Abs(value);
                    result.Held|=pulse>0;
                }
                // Duplicate mappings of the same action are alternatives, not
                // extra copies of the gameplay operation.
                result.Pulse=Math.Max(result.Pulse,pulse);
            }
            return result;
        }
        internal static bool HeldExcept(Rewired.Player player,string action,ControllerType excluded)
        {
            if(player==null||!player.GetButton(action))return false;
            foreach(var source in player.GetCurrentInputSources(action))
                if(source.controllerType!=excluded&&source.controllerMap!=null&&source.controllerMap.enabled&&InputRouting.AllowsSource(player,action,source))return true;
            return false;
        }
    }
}
