using System;
using System.Collections.Generic;

namespace TE2_ModMenu
{
    internal enum NativeInputSource {Keyboard,Mouse,LeftStick,RightStick,Dpad,Controller}
    internal sealed class NativeInputDeclaration
    {
        internal string Id;internal InputArea ActiveIn;
    }
    // Native IDs describe input routes, never a new ConfigEntry or controller map.
    internal static class NativeInputRules
    {
        private sealed class Owner {internal string Id;internal NativeInputDeclaration[] Inputs;}
        private static readonly Dictionary<string,InputArea> Defaults=new Dictionary<string,InputArea>(StringComparer.Ordinal);
        private static readonly Dictionary<string,InputArea> Effective=new Dictionary<string,InputArea>(StringComparer.Ordinal);
        private static readonly Dictionary<string,Owner> Owners=new Dictionary<string,Owner>(StringComparer.Ordinal);
        private static readonly HashSet<string> Declared=new HashSet<string>(StringComparer.Ordinal);
        private static bool dirty=true;private static int revision;
        private sealed class Entry {internal InputArea From,To;internal bool Continue;}
        private static readonly Dictionary<string,Entry> Entries=new Dictionary<string,Entry>(StringComparer.Ordinal){
            {"hud.cycle",new Entry{From=InputArea.World,To=InputArea.InventoryHud}},
            {"player.target.toggle",new Entry{From=InputArea.World,To=InputArea.InventoryHud}},
            {"ui.browse.rightStick",new Entry{From=InputArea.World,To=InputArea.InventoryHud,Continue=true}}
        };
        internal static readonly InputArea Ordinary=InputAreas.Expand(InputArea.All);
        static NativeInputRules()
        {
            foreach(string id in new[]{"player.move.leftStick","player.move.keyboard","player.move.controller",
                "ui.navigate.leftStick","ui.navigate.rightStick","ui.navigate.dpad","ui.navigate.keyboard","ui.navigate.mouse","ui.navigate.controller",
                "ui.confirm","ui.cancel","ui.secondary","ui.other","player.interact","player.combat","player.target.toggle","player.target.axes",
                "player.tag","player.names","player.shortcut.keyboard","player.shortcut.controller","hud.cycle","ui.browse.rightStick","native.other"})Defaults.Add(id,Ordinary);
            InputArea common=InputArea.World|InputArea.InventoryHud|InputArea.Panels|InputArea.Frontend;
            Defaults.Add("native.dispatch.other",common);
            Defaults.Add("native.dispatch.gameplay",InputArea.World|InputArea.Frontend);
            Defaults.Add("native.dispatch.ui",Ordinary&~InputArea.ItemTooltip);
            Defaults.Add("native.dispatch.movement",Ordinary&~(InputArea.Pause|InputArea.Dialog));
            Defaults.Add("native.dispatch.shortcut.keyboard",Ordinary&~(InputArea.Pause|InputArea.Dialog));
            Defaults.Add("native.dispatch.pause",Ordinary&~InputArea.ItemTooltip);
            Defaults.Add("native.reserve.shortcuts",InputArea.World);
            Defaults.Add("native.dispatch.map",InputArea.Map);
            Defaults.Add("native.dispatch.minigame",InputArea.Minigame);
        }
        internal static void Validate(string id)
        {if(id==null||!Defaults.ContainsKey(id))throw new FormatException("Unknown native input route: "+id+". See SDK/README-ModMenu.txt nativeInputs catalog.");}
        internal static string[] Ids(){var result=new List<string>(Defaults.Keys);result.Sort(StringComparer.Ordinal);return result.ToArray();}
        internal static void Set(string owner,IEnumerable<NativeInputDeclaration> inputs)
        {
            var copy=new List<NativeInputDeclaration>();var ids=new HashSet<string>(StringComparer.Ordinal);
            foreach(var input in inputs){Validate(input.Id);if(!ids.Add(input.Id))throw new FormatException("Duplicate native input route: "+input.Id);
                if((input.ActiveIn&InputArea.BindingCapture)!=0)throw new FormatException("BindingCapture is reserved.");
                copy.Add(new NativeInputDeclaration{Id=input.Id,ActiveIn=InputAreas.Expand(input.ActiveIn)&Ordinary});}
            Owners[owner]=new Owner{Id=owner,Inputs=copy.ToArray()};Invalidate();
        }
        internal static void Invalidate(){dirty=true;}
        internal static int Revision {get{Refresh();return revision;}}
        internal static InputArea Areas(string id){Refresh();Validate(id);return Effective[id];}
        internal static bool Allows(string id,InputArea area){return (Areas(id)&area)!=0;}
        internal static bool HasDeclaration(string id){Refresh();return Declared.Contains(id);}
        private static void Refresh()
        {
            if(!dirty)return;dirty=false;
            var next=new Dictionary<string,InputArea>(Defaults,StringComparer.Ordinal);var counts=new Dictionary<string,int>(StringComparer.Ordinal);
            foreach(var owner in Owners.Values)if(LifecycleControl.Enabled(owner.Id))foreach(var input in owner.Inputs){
                int count;counts.TryGetValue(input.Id,out count);
                next[input.Id]=count==0?input.ActiveIn:next[input.Id]&input.ActiveIn;counts[input.Id]=count+1;
            }
            bool changed=Effective.Count!=next.Count||Declared.Count!=counts.Count;
            foreach(string id in counts.Keys)if(!Declared.Contains(id))changed=true;
            foreach(var pair in next){InputArea old;if(!Effective.TryGetValue(pair.Key,out old)||old!=pair.Value){changed=true;
                int count;if(pair.Value==InputArea.None&&counts.TryGetValue(pair.Key,out count)&&count>1&&KeyboardRuntime.Log!=null)
                    KeyboardRuntime.Log.LogWarning("[native inputs] Empty scope intersection: "+pair.Key);}}
            Effective.Clear();foreach(var pair in next)Effective.Add(pair.Key,pair.Value);
            Declared.Clear();foreach(string id in counts.Keys)Declared.Add(id);
            if(changed)revision++;
        }
        internal static void Reset(){Owners.Clear();Effective.Clear();Declared.Clear();dirty=true;revision++;}
        internal static bool Direction(string action){return action=="UIHorizontal"||action=="UIVertical"||action=="UI_Horizontal"||action=="UI_Vertical";}
        internal static bool Ui(string action){return action.StartsWith("UI",StringComparison.Ordinal)||BindingPolicy.Navigation(action)||action=="Cancel"||action=="Close";}
        internal static bool Movement(string action){return action=="Move_Horizontal"||action=="Move_Vertical"||action=="Walk";}
        internal static bool Shortcut(string action){return action=="Open Ingame Menu"||action=="Hotkey_CraftingMenu"||action=="Hotkey_Journal"||action=="OpenMainMap"||action=="Pause";}
        internal static bool Gameplay(string action)
        {switch(action){case "PrimaryInteraction":case "Pickup":case "Open":case "SecondaryInteraction":case "TertiaryInteraction":case "Use":case "Attack":case "Block":case "StopInteraction":case "CombatTargetting":case "Tag":case "ShowNamePlates":return true;default:return false;}}
        private static string NavigationRoute(NativeInputSource source)
        {switch(source){case NativeInputSource.Keyboard:return "ui.navigate.keyboard";case NativeInputSource.Mouse:return "ui.navigate.mouse";case NativeInputSource.LeftStick:return "ui.navigate.leftStick";case NativeInputSource.RightStick:return "ui.navigate.rightStick";case NativeInputSource.Dpad:return "ui.navigate.dpad";default:return "ui.navigate.controller";}}
        internal static string Route(string action,NativeInputSource source)
        {
            if(Direction(action))return NavigationRoute(source);
            if(Movement(action))return source==NativeInputSource.LeftStick?"player.move.leftStick":source==NativeInputSource.Keyboard||source==NativeInputSource.Mouse?"player.move.keyboard":"player.move.controller";
            if(Shortcut(action))return source==NativeInputSource.Keyboard||source==NativeInputSource.Mouse?"player.shortcut.keyboard":"player.shortcut.controller";
            switch(action){
                case "UI_Submit":return "ui.confirm";
                case "UI_Cancel":case "UI_Close":case "Cancel":case "Close":return "ui.cancel";
                case "UI_Drop":case "UI_PutIntoHidden":return "ui.secondary";
                case "HUD_CycleLeft":case "HUD_CycleRight":return "hud.cycle";
                case "CombatTargetting":return "player.target.toggle";
                case "Attack":case "Block":return "player.combat";
                case "Tag":return "player.tag";
                case "ShowNamePlates":return "player.names";
            }
            if(action.StartsWith("CombatTarget_",StringComparison.Ordinal))return "player.target.axes";
            if(Gameplay(action))return "player.interact";
            return Ui(action)?"ui.other":"native.other";
        }
        internal static bool Automatic(string action,NativeInputSource source,InputArea area)
        {
            if(area==InputArea.None)return true; // Unknown native modes retain native behavior.
            string receiver=Movement(action)?"native.dispatch.movement":Ui(action)?"native.dispatch.ui":Gameplay(action)||action.StartsWith("CombatTarget_",StringComparison.Ordinal)?"native.dispatch.gameplay":"native.dispatch.other";
            if(Allows(receiver,area))return true;
            if(Shortcut(action)&&(source==NativeInputSource.Keyboard||source==NativeInputSource.Mouse)&&Allows("native.dispatch.shortcut.keyboard",area))return true;
            if(action=="Pause"&&Allows("native.dispatch.pause",area))return true;
            if((BindingPolicy.MapAction(action)||BindingPolicy.MapCommon(action)||action=="Tag")&&Allows("native.dispatch.map",area))return true;
            return BindingPolicy.MiniAction(action)&&Allows("native.dispatch.minigame",area);
        }
        // Entering a UI is an input route too; caller scopes cannot extend policy.
        internal static bool Consumer(string route,InputArea requested,InputArea current)
        {
            if(InputAreas.Matches(requested,current))return true;
            Entry entry;return Entries.TryGetValue(route,out entry)&&(requested&entry.To)!=0&&(current&entry.From)!=0;
        }
        internal static bool Continuous(string route,InputArea from,InputArea to)
        {Entry entry;return Entries.TryGetValue(route,out entry)&&entry.Continue&&(entry.From&from)!=0&&(entry.To&to)!=0;}
    }
}
