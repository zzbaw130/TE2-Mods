using UnityEngine;
namespace TE2_ModMenu
{
    internal static class BindingPageDefaults
    {
        internal static bool TryGet(string context,string action,out KeyCode key)
        {
            key=KeyCode.None;context=BindingPolicy.Normalize(context);
            if(BindingPolicy.Self(context)||context==BindingPolicy.InteractionContext)return BindingPolicy.Navigation(action);
            if(context!="地图")return false;
            switch(action)
            {
                case "MoveMap_Horizontal":case "MoveMap_Vertical":case "ZoomIn":case "ZoomOut":case "ToggleKey":return true;
                case "UpAFloor":key=KeyCode.W;return true;
                case "DownAFloor":key=KeyCode.S;return true;
                case "CycleFilter2":key=KeyCode.A;return true;
                case "CycleFilter1":key=KeyCode.D;return true;
                case "MoveMap0":key=KeyCode.Mouse0;return true;
                default:return false;
            }
        }
    }
}
