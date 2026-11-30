using System.Collections.Generic;
namespace TE2_Qol
{
    internal sealed class DeskTabMemory
    {
        private readonly Dictionary<int,bool> _hidden=new Dictionary<int,bool>();
        internal int Default(int player,bool split)
        {bool hidden;if(!_hidden.TryGetValue(player,out hidden))hidden=true;return split&&hidden?1:0;}
        internal void Remember(int player,bool split,bool hidden){if(split)_hidden[player]=hidden;}
        internal void Reset(){_hidden.Clear();}
    }
}
