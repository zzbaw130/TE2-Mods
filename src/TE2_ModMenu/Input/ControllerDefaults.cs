using System;
using System.Text;
using Rewired;

namespace TE2_ModMenu
{
    // Old Rewired exposes hardware element names but no modern IGamepadTemplate.
    // Resolve semantic defaults from that device's identifiers, never button ids.
    internal static class ControllerDefaults
    {
        internal const string Prefix="gamepad:";
        internal static bool Known(string role)
        {return role=="FaceNorth"||role=="FaceWest"||role=="LeftShoulder"||role=="RightShoulder"||role=="LeftStickPress"||role=="RightStickPress"||role=="RightStickUp"||role=="RightStickDown"||role=="RightStickHorizontal"||role=="RightStickVertical"||role=="DPadLeft"||role=="DPadRight";}
        internal static void Validate(string value)
        {if(value!=null&&value.StartsWith(Prefix,StringComparison.Ordinal)&&!Known(value.Substring(Prefix.Length)))throw new FormatException("Unknown gamepad default: "+value);}
        private static string Normalize(string value)
        {var result=new StringBuilder();foreach(char c in value??string.Empty)if(char.IsLetterOrDigit(c))result.Append(char.ToLowerInvariant(c));return result.ToString();}
        private static ControllerElementIdentifier Find(System.Collections.Generic.IList<ControllerElementIdentifier> elements,params string[] aliases)
        {foreach(var element in elements){string name=Normalize(element.name);foreach(string alias in aliases)if(name==Normalize(alias))return element;}return null;}
        internal static ControllerBinding Resolve(Rewired.Player player,Joystick joystick,string role)
        {
            ControllerElementIdentifier element=null;bool axis=false;AxisRange range=AxisRange.Positive;
            switch(role){
                case "FaceNorth":
                    element=Find(joystick.ButtonElementIdentifiers,"Action Top","Action Upper","North Button","Triangle");
                    if(element==null){string hardware=Normalize(joystick.hardwareIdentifier);bool nintendo=hardware.Contains("switch")||hardware.Contains("nintendo");element=Find(joystick.ButtonElementIdentifiers,nintendo?"X":"Y");}break;
                case "FaceWest":
                    element=Find(joystick.ButtonElementIdentifiers,"Action Left","Action West","West Button","Square");
                    if(element==null){string hardware=Normalize(joystick.hardwareIdentifier);bool nintendo=hardware.Contains("switch")||hardware.Contains("nintendo");element=Find(joystick.ButtonElementIdentifiers,nintendo?"Y":"X");}break;
                case "LeftShoulder":element=Find(joystick.ButtonElementIdentifiers,"Left Shoulder","Left Shoulder Button","Left Bumper","LB","L1","L");break;
                case "RightShoulder":element=Find(joystick.ButtonElementIdentifiers,"Right Shoulder","Right Shoulder Button","Right Bumper","RB","R1","R");break;
                case "LeftStickPress":element=Find(joystick.ButtonElementIdentifiers,"Left Stick Button","Left Stick Click","Left Stick Press","Left Stick","Left Thumbstick Button","Left Thumb Button","Left Thumb","L3","LS");break;
                case "RightStickPress":element=Find(joystick.ButtonElementIdentifiers,"Right Stick Button","Right Stick Click","Right Stick Press","Right Stick","Right Thumbstick Button","Right Thumb Button","Right Thumb","R3","RS");break;
                case "DPadLeft":case "DPadRight":
                    element=role=="DPadLeft"?Find(joystick.ButtonElementIdentifiers,"D-Pad Left","DPad Left","Hat Left"):Find(joystick.ButtonElementIdentifiers,"D-Pad Right","DPad Right","Hat Right");
                    if(element==null){element=Find(joystick.AxisElementIdentifiers,"D-Pad X","D-Pad Horizontal","Hat X","Hat Horizontal");axis=true;range=role=="DPadLeft"?AxisRange.Negative:AxisRange.Positive;}break;
                case "RightStickUp":case "RightStickDown":
                    element=Find(joystick.AxisElementIdentifiers,"Right Stick Y","Right Stick Vertical","Right Joystick Y","Right Thumb Y","Right Analog Y","Right Analog Stick Y","RS Y","Right Y");axis=true;
                    bool inverted=ControllerMovement.Default(player,joystick,"Move_Vertical",null).Invert;
                    range=(role=="RightStickUp")!=inverted?AxisRange.Positive:AxisRange.Negative;break;
                case "RightStickHorizontal":case "RightStickVertical":
                    bool vertical=role=="RightStickVertical";
                    element=vertical?Find(joystick.AxisElementIdentifiers,"Right Stick Y","Right Stick Vertical","Right Joystick Y","Right Thumb Y","Right Analog Y","Right Analog Stick Y","RS Y","Right Y")
                        :Find(joystick.AxisElementIdentifiers,"Right Stick X","Right Stick Horizontal","Right Joystick X","Right Thumb X","Right Analog X","Right Analog Stick X","RS X","Right X");
                    if(element==null)return ControllerBinding.Empty();
                    return new ControllerBinding{Type=ControllerElementType.Axis,Element=element.id,Range=AxisRange.Full,Invert=ControllerMovement.Default(player,joystick,vertical?"Move_Vertical":"Move_Horizontal",null).Invert};
            }
            return element!=null?new ControllerBinding{Type=axis?ControllerElementType.Axis:ControllerElementType.Button,Element=element.id,Range=range}:ControllerBinding.Empty();
        }
        internal static string MapRole(string context,string action)
        {
            context=BindingPolicy.Normalize(context);
            if(ControllerMenuDefaults.Context(context)){
                if(BindingGroups.Canonical(action)=="Open Ingame Menu")return "None";
                if(action=="Hotkey_CraftingMenu")return "SelfMenuButton";
            }
            if(context=="游戏"){if(action=="HUD_CycleLeft")return "LeftShoulder";if(action=="HUD_CycleRight")return "RightShoulder";if(action=="TertiaryInteraction")return "None";}
            if(context!="地图")return null;
            switch(action){case "CycleFilter2":return "DPadLeft";case "CycleFilter1":return "DPadRight";case "ZoomIn":return "RightStickUp";case "ZoomOut":return "RightStickDown";default:return null;}
        }
        internal static ControllerBinding MapDefault(Rewired.Player player,Joystick joystick,string context,string action,int slot)
        {string role=MapRole(context,action);return role==null?null:slot!=0||role=="None"?ControllerBinding.Empty():role=="SelfMenuButton"?ControllerMenuDefaults.Default(player,joystick):Resolve(player,joystick,role);}
        internal static ControllerBinding Effective(Rewired.Player player,Joystick joystick,string context,string raw,ActionElementMap original,ActionElementMap factory,int slot)
        {
            if(raw=="inherit"||raw=="native"){
                var action=ReInput.mapping.GetAction(original.actionId);var preset=action!=null?MapDefault(player,joystick,context,action.name,slot):null;
                if(preset!=null)return preset;
            }
            return ControllerBindingStore.Read(raw,original,factory);
        }
    }
}
