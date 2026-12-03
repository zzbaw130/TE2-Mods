using UnityEngine;
namespace TE2_ModMenu
{
    internal static partial class BindingGroups
    {
        internal static bool Locked(string action,KeyBinding original){return FixedEscape(action)||original.Key==KeyCode.Escape;}
        internal static KeyBinding Effective(string action,KeyBinding original,string raw,string page,string id=null)
        {
            if(Locked(action,original)||action=="UI_Close"&&page=="地图")return new KeyBinding(KeyCode.Escape);
            if(action=="TertiaryInteraction"||action=="UI_PutIntoHidden")return GameDefault(id,action,original);
            if(raw!="inherit"&&raw!="native")return KeyBinding.Parse(raw);
            KeyCode preset;if(BindingPageDefaults.TryGet(page,action,out preset))return SourceDefault(id,preset,original);
            if(HasGameDefault(action))return GameDefault(id,action,original);
            if(original.Key!=KeyCode.None&&action=="UI_Close")return CloseDefault();
            return original;
        }
        // A default belongs to one device and one slot of each native action.
        // Otherwise keyboard alternatives would be turned into duplicate mouse bindings.
        internal static KeyBinding GameDefault(string id,string action,KeyBinding original)
        {
            KeyCode key;
            switch(Canonical(action)){
                case "Open Ingame Menu":key=KeyCode.X;break;case "Hotkey_CraftingMenu":key=KeyCode.C;break;case "Hotkey_Journal":key=KeyCode.V;break;
                case "StopInteraction":key=KeyCode.Z;break;case "PrimaryInteraction":key=KeyCode.E;break;case "Use":key=KeyCode.Space;break;
                case "Attack":key=KeyCode.Mouse0;break;case "UI_Drop":case "Block":case "UI_PutIntoHidden":key=KeyCode.Mouse1;break;case "CombatTargetting":key=KeyCode.Mouse2;break;
                case "TertiaryInteraction":return new KeyBinding(KeyCode.None);default:return original;
            }
            return SourceDefault(id,key,original);
        }
        private static KeyBinding SourceDefault(string id,KeyCode key,KeyBinding original)
        {
            bool mouse=key>=KeyCode.Mouse0&&key<=KeyCode.Mouse6;
            string device=original.Key>=KeyCode.Mouse0&&original.Key<=KeyCode.Mouse6?"Mouse":"Keyboard";int slot=0;
            if(id!=null){var parts=id.Split('/');if(parts.Length==7){device=parts[3];int.TryParse(parts[6],out slot);}}
            return new KeyBinding(slot==0&&(device==(mouse?"Mouse":"Keyboard")||original.Key==KeyCode.None&&device=="Keyboard")?key:KeyCode.None);
        }
        internal static KeyBinding CloseDefault(){return new KeyBinding(KeyCode.E);}
        internal static KeyBinding MissingDefault(string action)
        {switch(Canonical(action)){case "Open Ingame Menu":return new KeyBinding(KeyCode.X);case "Hotkey_CraftingMenu":return new KeyBinding(KeyCode.C);case "Hotkey_Journal":return new KeyBinding(KeyCode.V);case "UI_Close":return CloseDefault();default:return new KeyBinding(KeyCode.None);}}
    }
}
