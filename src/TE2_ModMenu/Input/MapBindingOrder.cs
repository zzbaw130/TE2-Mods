namespace TE2_ModMenu
{
    internal static class MapBindingOrder
    {
        internal static int Rank(string action)
        {
            switch(action){case "MoveMap_Horizontal":return 0;case "MoveMap_Vertical":return 1;case "ZoomIn":return 2;case "ZoomOut":return 3;case "UpAFloor":return 4;case "DownAFloor":return 5;case "ToggleKey":return 6;case "CycleFilter2":return 7;case "CycleFilter1":return 8;case "MoveMap0":return 11;default:return 12;}
        }
    }
}
