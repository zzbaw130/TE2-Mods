using Rewired;
using UnityEngine;

namespace TE2_ModMenu
{
    internal static class ControllerDevices
    {
        internal static Joystick Current(Rewired.Player player)
        {
            if(player==null)return null;
            var last=player.controllers.GetLastActiveController();
            if(last!=null)return last.type==ControllerType.Joystick&&player.controllers.ContainsController(last.type,last.id)?last as Joystick:null;
            return !player.controllers.ContainsController(ControllerType.Keyboard,0)&&!player.controllers.hasMouse&&player.controllers.joystickCount>0?player.controllers.Joysticks[0]:null;
        }
        internal static bool Connected(Rewired.Player player,Joystick joystick)
        {return ReInput.isReady&&player!=null&&joystick!=null&&ReInput.controllers.GetJoystick(joystick.id)==joystick&&player.controllers.ContainsController(ControllerType.Joystick,joystick.id);}
        internal static bool DesktopKey(KeyCode key){return key>KeyCode.None&&key<KeyCode.JoystickButton0;}
    }

    // The lock also consumes the release of the newly bound input, preventing
    // an A/B press used for capture from confirming/cancelling the underlying UI.
    internal static class BindingCaptureLock
    {
        internal static bool Recording;
        private static Joystick _joystick;
        private static bool _releasing;
        private static int _frame,_neutralFrame=-1;
        private static int _cancelFrame=-1;
        internal static void SuppressCancel(){_cancelFrame=Time.frameCount+1;}
        internal static void Begin(Joystick joystick){_joystick=joystick;Recording=true;_releasing=false;_neutralFrame=-1;_cancelFrame=-1;}
        internal static void End(){if(!Recording)return;Recording=false;_releasing=true;_frame=Time.frameCount;_neutralFrame=-1;}
        internal static bool Blocked
        {
            get{
                if(!ReInput.isReady){Reset();return false;}
                if(Recording||Time.frameCount<=_cancelFrame)return true;if(!_releasing)return false;
                bool held=_joystick!=null?ReInput.controllers.GetJoystick(_joystick.id)==_joystick&&_joystick.PollForFirstElement().success:Input.anyKey;
                if(held){_neutralFrame=-1;return true;}
                // The first neutral frame still contains GetButtonUp and pointer
                // click events. Keep consuming it even after a long held input.
                if(_neutralFrame<0)_neutralFrame=Time.frameCount;
                if(Time.frameCount<=_frame+1||Time.frameCount<=_neutralFrame)return true;
                _releasing=false;_joystick=null;return false;
            }
        }
        internal static void Reset(){Recording=false;_releasing=false;_joystick=null;_neutralFrame=-1;_cancelFrame=-1;}
    }

    internal sealed class ControllerInputCapture
    {
        private readonly Joystick _joystick;
        private readonly bool _fullAxis,_invert;
        private bool _ready;
        internal ControllerInputCapture(Joystick joystick,bool fullAxis,bool invert){_joystick=joystick;_fullAxis=fullAxis;_invert=invert;}
        internal ControllerBinding Poll()
        {
            if(!_ready){_ready=!_joystick.PollForFirstElement().success;return null;}
            foreach(var input in _joystick.PollForAllElementsDown()){
                if(!input.success||input.controllerType!=ControllerType.Joystick||input.controllerId!=_joystick.id)continue;
                if(input.elementType!=ControllerElementType.Button&&input.elementType!=ControllerElementType.Axis)continue;
                if(_fullAxis&&input.elementType!=ControllerElementType.Axis)continue;
                return new ControllerBinding{Type=input.elementType,Element=input.elementIdentifierId,
                    Range=input.elementType==ControllerElementType.Button?AxisRange.Positive:_fullAxis?AxisRange.Full:input.axisPole==Pole.Positive?AxisRange.Positive:AxisRange.Negative,
                    Invert=_fullAxis&&_invert};
            }
            return null;
        }
    }
}
