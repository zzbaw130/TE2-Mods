using TE2_ModMenu;
using System.Collections.Generic;
namespace TE2_BetterKBM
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
}
