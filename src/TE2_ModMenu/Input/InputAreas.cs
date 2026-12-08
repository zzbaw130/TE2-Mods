using System;
using System.Collections.Generic;
using Rewired;
using UnityEngine;
using UnityEngine.UI;

namespace TE2_ModMenu
{
    [Flags]
    public enum InputArea
    {
        None=0, World=1, InventoryHud=2, SelfPanel=4, InteractionPanel=8,
        GameTooltip=16, SelfTooltip=32, InteractionTooltip=64,
        Map=128, Minigame=256, Pause=512, Menu=1024,
        InventoryPanel=SelfPanel|InteractionPanel, ItemTooltip=GameTooltip|SelfTooltip|InteractionTooltip,
        // Framework-owned recording overlay, excluded from ordinary action ranges.
        BindingCapture=2048, All=2047
    }
    internal static class InputAreas
    {
        internal static InputArea Exclusive
        {get{return BindingCaptureLock.Blocked?InputArea.BindingCapture:InputArea.None;}}
        internal static InputArea Parse(string value)
        {
            switch(value){case "game":return InputArea.World|InputArea.InventoryHud|InputArea.GameTooltip;
                case "self":return InputArea.SelfPanel|InputArea.SelfTooltip;
                case "interaction":return InputArea.InteractionPanel|InputArea.InteractionTooltip;
                case "world":case "game.world":return InputArea.World;
                case "inventoryHud":case "game.inventoryHud":return InputArea.InventoryHud;
                case "self.inventory":return InputArea.SelfPanel;case "interaction.inventory":return InputArea.InteractionPanel;
                case "game.itemTooltip":return InputArea.GameTooltip;case "self.itemTooltip":return InputArea.SelfTooltip;
                case "interaction.itemTooltip":return InputArea.InteractionTooltip;
                case "inventoryPanel":return InputArea.InventoryPanel;case "itemTooltip":return InputArea.ItemTooltip;
                case "map":return InputArea.Map;case "minigame":return InputArea.Minigame;
                case "pause":return InputArea.Pause;case "menu":return InputArea.Menu;case "*":return InputArea.All;
                default:throw new FormatException("Unknown input area: "+value);}
        }
        internal static string[] Contexts(InputArea areas)
        {
            var result=new List<string>();
            if((areas&(InputArea.World|InputArea.InventoryHud|InputArea.GameTooltip))!=0)result.Add("游戏");
            if((areas&(InputArea.SelfPanel|InputArea.SelfTooltip))!=0)result.Add(BindingPolicy.SelfContext);
            if((areas&(InputArea.InteractionPanel|InputArea.InteractionTooltip))!=0)result.Add(BindingPolicy.InteractionContext);
            if((areas&InputArea.Map)!=0)result.Add("地图");
            if((areas&InputArea.Minigame)!=0)result.Add("小游戏");
            if((areas&InputArea.Pause)!=0)result.Add("暂停设置");
            if((areas&InputArea.Menu)!=0){result.Add("主菜单");result.Add("对话框");}
            return result.ToArray();
        }
        internal static InputArea ForPage(string context)
        {
            context=BindingPolicy.Normalize(context);
            if(context=="游戏")return InputArea.World|InputArea.InventoryHud|InputArea.GameTooltip;
            if(BindingPolicy.Self(context))return InputArea.SelfPanel|InputArea.SelfTooltip;
            if(context==BindingPolicy.InteractionContext)return InputArea.InteractionPanel|InputArea.InteractionTooltip;
            if(context=="地图")return InputArea.Map;
            if(context=="小游戏")return InputArea.Minigame;
            if(context=="暂停设置")return InputArea.Pause;
            return InputArea.Menu;
        }
        internal static InputArea Declared(ExternalBinding action)
        {
            if(action.ActiveIn!=InputArea.None)return action.ActiveIn;
            // Existing C# SDK registrations retain their saved identity and scope.
            InputArea areas=InputArea.None;
            foreach(var context in action.Contexts)areas|=ForPage(context);
            if(action.Scopes!=InputUseScope.Any)
            {
                InputArea filtered=InputArea.None;
                if((action.Scopes&InputUseScope.World)!=0)filtered|=InputArea.World;
                if((action.Scopes&InputUseScope.InventoryHud)!=0)filtered|=InputArea.InventoryHud;
                if((action.Scopes&InputUseScope.InventoryPanel)!=0)filtered|=InputArea.InventoryPanel|InputArea.ItemTooltip;
                if((action.Scopes&InputUseScope.Map)!=0)filtered|=InputArea.Map;
                if((action.Scopes&InputUseScope.Menu)!=0)filtered|=InputArea.Menu|InputArea.Pause|InputArea.Minigame;
                areas&=filtered;
            }
            return areas;
        }
        internal static bool Overlap(ExternalBinding a,ExternalBinding b){return (Declared(a)&Declared(b))!=0;}
        internal static bool Tooltip(GameObject target)
        {return target!=null&&(target.GetComponentInParent<T17ItemTooltip>()!=null||target.GetComponentInParent<CraftingTooltip>()!=null);}
        internal static InputArea Current(Rewired.Player player)
        {
            var exclusive=Exclusive;if(exclusive!=InputArea.None)return exclusive;
            string context=BindingRuntime.Context(player);
            if(context=="对话框"||context=="主菜单")return InputArea.Menu;
            if(context=="暂停设置")return InputArea.Pause;
            if(context=="地图")return InputArea.Map;
            if(context=="小游戏")return InputArea.Minigame;
            var target=InputApi.GetUiTarget(player);
            if(Tooltip(target))return BindingPolicy.Self(context)?InputArea.SelfTooltip:context==BindingPolicy.InteractionContext?InputArea.InteractionTooltip:InputArea.GameTooltip;
            if(BindingPolicy.Self(context))return InputArea.SelfPanel;
            if(context==BindingPolicy.InteractionContext)return InputArea.InteractionPanel;
            if(context=="游戏")return target!=null&&target.GetComponentInParent<PlayerInventoryHUD>()!=null?InputArea.InventoryHud:InputArea.World;
            return InputArea.Menu;
        }
        internal static int Specificity(InputArea areas)
        {int count=0;for(int bits=(int)areas;bits!=0;bits&=bits-1)count++;return 256-count;}
    }
}
