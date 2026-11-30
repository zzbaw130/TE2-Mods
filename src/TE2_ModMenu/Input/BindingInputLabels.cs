using Rewired;
using UnityEngine;
namespace TE2_ModMenu
{
    internal static class BindingInputLabels
    {
        internal static string Axis(ControllerType device,string name,int id,AxisRange range,KeyBinding key)
        {
            if(key.Key!=KeyCode.None)return key.ToString();name=name??string.Empty;
            if(device==ControllerType.Mouse){
                if(name.IndexOf("Wheel",System.StringComparison.OrdinalIgnoreCase)>=0)return range==AxisRange.Positive?"鼠标滚轮向上":range==AxisRange.Negative?"鼠标滚轮向下":"鼠标滚轮";
                if(name.IndexOf("Mouse X",System.StringComparison.OrdinalIgnoreCase)>=0)return "鼠标左右";if(name.IndexOf("Mouse Y",System.StringComparison.OrdinalIgnoreCase)>=0)return "鼠标上下";
            }
            if(name.Length>0){string translated=Localization.GetPCInputTranslation(name);if(!string.IsNullOrEmpty(translated))return translated;return name;}
            return (device==ControllerType.Mouse?"鼠标轴 ":"键盘轴 ")+id;
        }
    }
}
