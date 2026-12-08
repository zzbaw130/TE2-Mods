using System;
using System.Collections.Generic;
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

    internal sealed class ControllerNeutral
    {
        private sealed class IdleSample
        {
            internal readonly Dictionary<int,float> Rest=new Dictionary<int,float>();
            internal readonly HashSet<int> Endpoints=new HashSet<int>();
        }
        private static readonly Dictionary<Joystick,IdleSample> History=new Dictionary<Joystick,IdleSample>();
        private readonly Joystick _pad;
        private readonly Dictionary<int,float> _rest=new Dictionary<int,float>();
        private bool _waitingForNeutral;
        internal ControllerNeutral(Joystick pad)
        {
            _pad=pad;
            IdleSample previous;
            if(History.TryGetValue(pad,out previous)){foreach(var pair in previous.Rest)_rest.Add(pair.Key,pair.Value);return;}
            // A first-ever capture has no earlier sample to distinguish an idle
            // endpoint from a trigger already held before Edit. Wait for native
            // neutral instead of learning the pressed value as the resting value.
            _waitingForNeutral=pad.PollForFirstElement().success;
            Snapshot(pad,_rest);
        }
        private static void Snapshot(Joystick pad,Dictionary<int,float> rest,HashSet<int> endpoints=null)
        {
            rest.Clear();
            foreach(var axis in pad.AxisElementIdentifiers){
                string name=(axis.name??string.Empty).ToLowerInvariant().Replace(" ","");
                bool trigger=name.Contains("trigger")||name=="lt"||name=="rt"||name=="l2"||name=="r2";
                float value=pad.GetAxisById(axis.id);
                bool centeredStick=name.Contains("stick")||name.Contains("thumb")||name=="xaxis"||name=="yaxis";
                // Generic HID trigger names can be just "Axis 4"; their idle
                // endpoint is as valid as a named trigger's resting position.
                bool endpoint=trigger||!centeredStick&&Math.Abs(value)>=.9f;
                if(endpoint&&endpoints!=null)endpoints.Add(axis.id);
                // A partially pressed trigger is neither a center nor an idle
                // endpoint. Never learn it as a new resting position.
                rest[axis.id]=endpoint&&(Math.Abs(value)<=.1f||Math.Abs(value)>=.9f)?value:0f;
            }
        }
        internal static void Observe(Joystick pad)
        {
            IdleSample sample;
            if(!History.TryGetValue(pad,out sample)){sample=new IdleSample();History.Add(pad,sample);Snapshot(pad,sample.Rest,sample.Endpoints);}
            else if(!BindingCaptureLock.Recording&&!pad.PollForFirstElement().success){
                // Element names are classified once per connection, not every
                // idle frame. Reuse the dictionaries without frame allocations.
                foreach(int axis in sample.Endpoints){float value=pad.GetAxisById(axis);if(Math.Abs(value)<=.1f||Math.Abs(value)>=.9f)sample.Rest[axis]=value;}
            }
        }
        internal static void ForgetDisconnected()
        {
            var removed=new List<Joystick>();foreach(var pad in History.Keys)if(ReInput.controllers.GetJoystick(pad.id)!=pad)removed.Add(pad);
            foreach(var pad in removed)History.Remove(pad);
        }
        internal static void ResetHistory(){History.Clear();}
        internal float Rest(int element){float value;return _rest.TryGetValue(element,out value)?value:0f;}
        internal bool Held(ControllerBinding input)
        {return input.Type==ControllerElementType.Button?_pad.GetButtonById(input.Element):Math.Abs(_pad.GetAxisById(input.Element)-Rest(input.Element))>.25f;}
        internal bool AnyHeld()
        {
            if(_waitingForNeutral){
                if(_pad.PollForFirstElement().success)return true;
                Snapshot(_pad,_rest);_waitingForNeutral=false;
            }
            foreach(var button in _pad.ButtonElementIdentifiers)if(_pad.GetButtonById(button.id))return true;
            foreach(var axis in _pad.AxisElementIdentifiers)if(Math.Abs(_pad.GetAxisById(axis.id)-Rest(axis.id))>.25f)return true;
            return false;
        }
    }

    // The lock also consumes the release of the newly bound input, preventing
    // an A/B press used for capture from confirming/cancelling the underlying UI.
    internal static class BindingCaptureLock
    {
        internal static bool Recording;
        private static Joystick _joystick;
        private static ControllerNeutral _neutral;private static ControllerBinding _releaseInput;private static float _releaseRest;
        private static bool _releasing;
        private static int _frame,_neutralFrame=-1;
        private static int _cancelFrame=-1;
        internal static void SuppressCancel(){_cancelFrame=Time.frameCount+1;}
        internal static void Begin(Joystick joystick,ControllerNeutral neutral=null){_joystick=joystick;_neutral=joystick!=null?(neutral??new ControllerNeutral(joystick)):null;_releaseInput=null;Recording=true;_releasing=false;_neutralFrame=-1;_cancelFrame=-1;}
        internal static void End(ControllerBinding input=null,float rest=0){if(!Recording)return;_releaseInput=input;_releaseRest=rest;Recording=false;_releasing=true;_frame=Time.frameCount;_neutralFrame=-1;}
        internal static bool Blocked
        {
            get{
                if(!ReInput.isReady){Reset();return false;}
                if(Recording||Time.frameCount<=_cancelFrame)return true;if(!_releasing)return false;
                bool held=_joystick!=null?ReInput.controllers.GetJoystick(_joystick.id)==_joystick&&(_releaseInput!=null?(_releaseInput.Type==ControllerElementType.Button?_joystick.GetButtonById(_releaseInput.Element):Math.Abs(_joystick.GetAxisById(_releaseInput.Element)-_releaseRest)>.25f):_neutral.AnyHeld()):Input.anyKey;
                if(held){_neutralFrame=-1;return true;}
                // The first neutral frame still contains GetButtonUp and pointer
                // click events. Keep consuming it even after a long held input.
                if(_neutralFrame<0)_neutralFrame=Time.frameCount;
                if(Time.frameCount<=_frame+1||Time.frameCount<=_neutralFrame)return true;
                _releasing=false;_joystick=null;return false;
            }
        }
        internal static void Reset(){Recording=false;_releasing=false;_joystick=null;_neutral=null;_releaseInput=null;_neutralFrame=-1;_cancelFrame=-1;}
    }

    internal sealed class ControllerInputCapture
    {
        private readonly Joystick _joystick;
        private readonly bool _fullAxis,_invert;
        private bool _ready;private readonly ControllerNeutral _neutral;
        internal ControllerBinding ReleaseInput;internal float ReleaseRest;
        internal ControllerInputCapture(Joystick joystick,bool fullAxis,bool invert,ControllerNeutral neutral=null){_joystick=joystick;_fullAxis=fullAxis;_invert=invert;_neutral=neutral??new ControllerNeutral(joystick);}
        internal void Retry()
        {
            // Conflict is normally detected while the proposed trigger is held.
            // Keep the original resting values and wait for neutral again.
            _ready=false;ReleaseInput=null;ReleaseRest=0f;
        }
        internal ControllerBinding Poll()
        {
            if(!_ready){_ready=!_neutral.AnyHeld();return null;}
            foreach(var input in _joystick.PollForAllElementsDown()){
                if(!input.success||input.controllerType!=ControllerType.Joystick||input.controllerId!=_joystick.id)continue;
                if(input.elementType!=ControllerElementType.Button&&input.elementType!=ControllerElementType.Axis)continue;
                if(_fullAxis&&input.elementType!=ControllerElementType.Axis)continue;
                if(input.elementType==ControllerElementType.Axis&&Math.Abs(_joystick.GetAxisById(input.elementIdentifierId)-_neutral.Rest(input.elementIdentifierId))<.5f)continue;
                ReleaseRest=_neutral.Rest(input.elementIdentifierId);
                return ReleaseInput=new ControllerBinding{Type=input.elementType,Element=input.elementIdentifierId,
                    Range=input.elementType==ControllerElementType.Button?AxisRange.Positive:_fullAxis?AxisRange.Full:input.axisPole==Pole.Positive?AxisRange.Positive:AxisRange.Negative,
                    Invert=_fullAxis&&_invert};
            }
            return null;
        }
    }
}
