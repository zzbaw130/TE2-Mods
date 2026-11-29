using System.Collections.Generic;
namespace TE2_KeyboardTweak
{
    internal sealed class MapNameState
    {
        internal bool AllVisible{get;private set;}
        private readonly Dictionary<int,bool> _overrides=new Dictionary<int,bool>();
        internal bool Visible(int target){bool value;return _overrides.TryGetValue(target,out value)?value:AllVisible;}
        internal void Toggle(int target){if(target!=0)_overrides[target]=!Visible(target);}
        internal void ToggleAll(){AllVisible=!AllVisible;_overrides.Clear();}
        internal void Reset(){_overrides.Clear();AllVisible=false;}
    }
    internal static class MapBindingOrder
    {
        internal static int Rank(string action)
        {
            switch(action){case "MoveMap_Horizontal":return 0;case "MoveMap_Vertical":return 1;case "ZoomIn":return 2;case "ZoomOut":return 3;case "UpAFloor":return 4;case "DownAFloor":return 5;case "ToggleKey":return 6;case "CycleFilter2":return 7;case "CycleFilter1":return 8;case "MapNpcNames":return 9;case "MapPlaceNames":return 10;case "MoveMap0":return 11;default:return 12;}
        }
    }
}
