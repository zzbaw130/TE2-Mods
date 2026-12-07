using System;
using Rewired;

namespace TE2_ModMenu
{
    [Flags]
    public enum InputUseScope {Any=0,World=1,InventoryHud=2,InventoryPanel=4,Menu=8,Map=16}
    internal static class ActionScopes
    {
        private const InputUseScope All=(InputUseScope)31;
        internal static InputUseScope Expand(InputUseScope scope){return scope==InputUseScope.Any?All:scope;}
        internal static bool Overlap(InputUseScope a,InputUseScope b){return (Expand(a)&Expand(b))!=0;}
        internal static void Validate(InputUseScope value){if((value&~All)!=0)throw new FormatException("Unknown input use scope.");}
        internal static InputUseScope Parse(string value)
        {
            switch(value){case "world":return InputUseScope.World;case "inventoryHud":return InputUseScope.InventoryHud;case "inventoryPanel":return InputUseScope.InventoryPanel;case "menu":return InputUseScope.Menu;case "map":return InputUseScope.Map;default:throw new FormatException("Unknown input scope: "+value);}
        }
        internal static InputUseScope Page(string context)
        {
            context=BindingPolicy.Normalize(context);
            if(context=="游戏")return InputUseScope.World|InputUseScope.InventoryHud;
            if(BindingPolicy.Self(context)||context==BindingPolicy.InteractionContext)return InputUseScope.InventoryPanel;
            return context=="地图"?InputUseScope.Map:InputUseScope.Menu;
        }
        internal static bool NativeRelevant(string context,string action)
        {
            if(action=="UI_Save")return !BindingPolicy.Play(context);
            if(context!="游戏"&&BindingPolicy.Play(context)&&WorldOnly(action))return false;
            if(action=="UI_PutIntoHidden")return BindingPolicy.Normalize(context)==BindingPolicy.InteractionContext;
            if(action=="HUD_CycleLeft"||action=="HUD_CycleRight"||action.StartsWith("HUD_HotKey"))return context=="游戏";
            return true;
        }
        private static bool WorldOnly(string action)
        {
            switch(action){case "PrimaryInteraction":case "Pickup":case "Open":case "SecondaryInteraction":case "TertiaryInteraction":case "Use":case "Attack":case "Block":case "StopInteraction":case "CombatTargetting":case "Tag":case "ShowNamePlates":return true;default:return false;}
        }
        internal static InputUseScope Native(string context,string action)
        {
            if(context!="游戏")return Page(context);
            if(action=="UI_Drop")return Page(context);
            if(action.StartsWith("UI_"))return InputUseScope.InventoryHud;
            return WorldOnly(action)?InputUseScope.World:Page(context);
        }
        internal static bool CanConflict(string context,string first,string second)
        {
            var a=InputApi.Find(first);var b=InputApi.Find(second);
            if(a!=null&&a.ActiveIn!=InputArea.None||b!=null&&b.ActiveIn!=InputArea.None)
                return a!=null&&b!=null&&a.Active(context)&&b.Active(context)&&InputAreas.Overlap(a,b);
            if(a!=null?!a.Active(context):!NativeRelevant(context,first))return false;
            if(b!=null?!b.Active(context):!NativeRelevant(context,second))return false;
            return Overlap(a!=null?a.Scopes:Native(context,first),b!=null?b.Scopes:Native(context,second));
        }
        internal static InputUseScope Current(Rewired.Player player)
        {
            string context=BindingRuntime.Context(player);var scope=Page(context);
            if(context=="游戏"){
                var target=InputApi.GetUiTarget(player);
                scope=target!=null&&target.GetComponentInParent<PlayerInventoryHUD>()!=null?InputUseScope.InventoryHud:InputUseScope.World;
            }
            return scope;
        }
        internal static bool Allows(Rewired.Player player,ExternalBinding action)
        {return action.Scopes==InputUseScope.Any||Overlap(action.Scopes,Current(player));}
    }
}
