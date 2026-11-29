namespace TE2_KeyboardTweak
{
    internal static class MenuControlPolicy
    {
        internal static bool MovementAction(string action)
        {return action=="Move_Horizontal"||action=="Move_Vertical"||action=="Walk";}
        internal static bool CanMove(bool selfMenu,bool active,bool local,bool ready,bool menuInput,bool pause,bool map,bool dialog,bool textFocus,bool focused)
        {return selfMenu&&active&&local&&ready&&menuInput&&!pause&&!map&&!dialog&&!textFocus&&focused;}
    }
}
