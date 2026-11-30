namespace TE2_ModMenu
{
    /// <summary>One release per observed press, even when Rewired's input update
    /// is slower than the consumer's render Update. Keep one gate per gesture.</summary>
    public sealed class ButtonReleaseGate
    {
        private bool _down,_held,_up,_armed;
        private Rewired.Player _player;
        private string _action;
        public bool Read(Rewired.Player player,string action)
        {
            if(player==null){Reset();return false;}
            if(player!=_player||action!=_action){Reset();_player=player;_action=action;}
            return Step(player.GetButtonDown(action),player.GetButton(action),player.GetButtonUp(action));
        }
        public bool Step(bool down,bool held,bool up)
        {
            if(down&&!_down||held&&!_held)_armed=true;
            bool released=up&&!_up&&_armed;
            if(released)_armed=false;
            _down=down;_held=held;_up=up;
            return released;
        }
        public void Reset(){_down=_held=_up=_armed=false;_player=null;_action=null;}
    }
}
