using UnityEngine;
namespace TE2_ModMenu
{
    internal static partial class BindingGroups
    {
        internal static bool Locked(string action,KeyBinding original){return FixedEscape(action)||original.Key==KeyCode.Escape;}
        internal static KeyBinding Effective(string action,KeyBinding original,string raw,string page)
        {
            if(Locked(action,original)||action=="UI_Close"&&page=="地图")return new KeyBinding(KeyCode.Escape);
            if(raw!="inherit"&&raw!="native")return KeyBinding.Parse(raw);
            if(original.Key!=KeyCode.None&&Canonical(action)=="Open Ingame Menu")return new KeyBinding(KeyCode.H);
            if(original.Key!=KeyCode.None&&action=="UI_Close")return new KeyBinding(KeyCode.Q);
            return original;
        }
        internal static KeyBinding MissingDefault(string action)
        {switch(Canonical(action)){case "Open Ingame Menu":return new KeyBinding(KeyCode.H);case "Hotkey_CraftingMenu":return new KeyBinding(KeyCode.C);case "Hotkey_Journal":return new KeyBinding(KeyCode.J);case "UI_Close":return new KeyBinding(KeyCode.Q);default:return new KeyBinding(KeyCode.None);}}
    }
}
