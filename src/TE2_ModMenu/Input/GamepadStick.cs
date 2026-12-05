using System.Collections.Generic;
using Rewired;
using UnityEngine;

namespace TE2_ModMenu
{
    internal static class GamepadStick
    {
        private sealed class Axes {internal Rewired.Player Player;internal Joystick Pad;internal ControllerBinding X,Y;}
        private static readonly Dictionary<int,Axes> Cache=new Dictionary<int,Axes>();
        internal static Vector2 Read(Rewired.Player player)
        {
            var pad=ControllerDevices.Current(player);if(pad==null||!ControllerDevices.Connected(player,pad))return Vector2.zero;
            Axes axes;if(!Cache.TryGetValue(player.id,out axes)||axes.Player!=player||axes.Pad!=pad){
                axes=new Axes{Player=player,Pad=pad,X=ControllerDefaults.Resolve(player,pad,"RightStickHorizontal"),Y=ControllerDefaults.Resolve(player,pad,"RightStickVertical")};Cache[player.id]=axes;
            }
            float x,y;bool down;InputApi.ReadController(pad,axes.X,InputValueKind.Axis,out x,out down);InputApi.ReadController(pad,axes.Y,InputValueKind.Axis,out y,out down);return new Vector2(x,y);
        }
        internal static void Reset(){Cache.Clear();}
    }
}
