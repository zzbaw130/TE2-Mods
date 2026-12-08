using System;
using System.Collections.Generic;
using System.Reflection;
using Rewired;
namespace TE2_ModMenu
{
    internal static class NativeMapFactory
    {
        private static readonly PropertyInfo TypeProperty=typeof(ControllerMap).GetProperty("controllerType"),CategoryProperty=typeof(ControllerMap).GetProperty("categoryId"),LayoutProperty=typeof(ControllerMap).GetProperty("layoutId");
        private static readonly FieldInfo AxesField=typeof(ControllerMapWithAxes).GetField("axisMaps",BindingFlags.Instance|BindingFlags.NonPublic);
        internal static ControllerMap Clone(ControllerMap original)
        {
            if(original==null)throw new ArgumentNullException("original");
            var mouse=original as MouseMap;
            var joystick=original as JoystickMap;
            ControllerMap copy=joystick!=null?(ControllerMap)new JoystickMap(joystick):mouse!=null?(ControllerMap)new MouseMap(mouse):new KeyboardMap((KeyboardMap)original);
            var originalAxes=original as ControllerMapWithAxes;
            if(originalAxes!=null)
            {
                // This shipped Rewired constructor uses destination.axisMaps.Count
                // (zero) as its copy loop bound, so every axis is silently omitted.
                var axes=AxesField.GetValue(copy) as ICollection<ActionElementMap>;
                if(axes==null)throw new InvalidOperationException("Native axis map collection unavailable");
                axes.Clear();foreach(var axis in originalAxes.AxisMaps)axes.Add(new ActionElementMap(axis));
            }
            Initialize(copy,original.controllerType,original.categoryId,original.layoutId);
            if(copy.GetElementMaps().Length!=original.GetElementMaps().Length)throw new InvalidOperationException("Native map clone lost elements: "+original.controllerType+" category "+original.categoryId);
            return copy;
        }
        internal static ControllerMap Create(ControllerType type,int category,int layout)
        {
            ControllerMap map=type==ControllerType.Joystick?(ControllerMap)new JoystickMap():type==ControllerType.Mouse?(ControllerMap)new MouseMap():new KeyboardMap();
            Initialize(map,type,category,layout);return map;
        }
        private static void Initialize(ControllerMap map,ControllerType type,int category,int layout)
        {
            // Rewired's parameterless MouseMap ctor leaves controllerType at its
            // enum default (Keyboard). AddMap dispatches using this property and
            // casts to the concrete map type; initialize it BEFORE adding elements.
            TypeProperty.SetValue(map,type,null);CategoryProperty.SetValue(map,category,null);LayoutProperty.SetValue(map,layout,null);
            if(map.controllerType!=type)throw new InvalidOperationException("Controller map type initialization failed");
        }
    }
}
