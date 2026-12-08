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
        BindingCapture=2048,
        SelfProfile=1<<12, SelfCrafting=1<<13, SelfJournal=1<<14,
        Desk=1<<15, Toilet=1<<16, ContainerBag=1<<17, Cutlery=1<<18,
        NpcProfile=1<<19, NpcGift=1<<20, NpcPockets=1<<21, NpcShop=1<<22, NpcQuest=1<<23,
        Frontend=1<<24, Dialog=1<<25,
        SelfPanels=SelfPanel|SelfProfile|SelfCrafting|SelfJournal,
        NpcPanels=NpcProfile|NpcGift|NpcPockets|NpcShop|NpcQuest,
        ContainerPanels=Desk|Toilet|ContainerBag|Cutlery,
        InteractionPanels=InteractionPanel|NpcPanels|ContainerPanels,
        Game=World|InventoryHud|GameTooltip, Self=SelfPanels|SelfTooltip,
        Interaction=InteractionPanels|InteractionTooltip,
        Panels=SelfPanels|InteractionPanels, Menus=Frontend|Dialog,
        All=((1<<26)-1)&~BindingCapture
    }
    internal static class InputAreas
    {
        internal static InputArea Exclusive
        {get{return BindingCaptureLock.Blocked?InputArea.BindingCapture:InputArea.None;}}
        // Legacy SDK flags keep their numeric values. Expand at every routing
        // boundary so an already compiled SelfPanel/InteractionPanel/Menu consumer
        // still covers the refined leaves, without making sibling leaves overlap.
        internal static InputArea Expand(InputArea area)
        {
            if((area&InputArea.SelfPanel)!=0)area|=InputArea.SelfPanels;
            if((area&InputArea.InteractionPanel)!=0)area|=InputArea.InteractionPanels;
            if((area&InputArea.Menu)!=0)area=(area&~InputArea.Menu)|InputArea.Menus;
            return area;
        }
        internal static bool Matches(InputArea declared,InputArea current){return (Expand(declared)&current)!=0;}
        internal static InputArea Parse(string value)
        {
            switch(value){
                case "game":return InputArea.Game;
                case "self":return InputArea.Self;
                case "interaction":return InputArea.Interaction;
                case "world":case "game.world":return InputArea.World;
                case "inventoryHud":case "game.inventoryHud":case "game.hud":return InputArea.InventoryHud;
                case "self.inventory":case "self.panel":return InputArea.SelfPanels;
                case "interaction.inventory":case "interaction.panel":return InputArea.InteractionPanels;
                case "self.profile":return InputArea.SelfProfile;
                case "self.crafting":return InputArea.SelfCrafting;
                case "self.journal":return InputArea.SelfJournal;
                case "interaction.npc":return InputArea.NpcPanels;
                case "interaction.npc.profile":return InputArea.NpcProfile;
                case "interaction.npc.gift":return InputArea.NpcGift;
                case "interaction.npc.pockets":return InputArea.NpcPockets;
                case "interaction.npc.shop":return InputArea.NpcShop;
                case "interaction.npc.quest":return InputArea.NpcQuest;
                case "interaction.container":return InputArea.ContainerPanels;
                case "interaction.container.desk":return InputArea.Desk;
                case "interaction.container.toilet":return InputArea.Toilet;
                case "interaction.container.bag":return InputArea.ContainerBag;
                case "interaction.container.cutlery":return InputArea.Cutlery;
                case "game.itemTooltip":case "game.tooltip":return InputArea.GameTooltip;
                case "self.itemTooltip":case "self.tooltip":return InputArea.SelfTooltip;
                case "interaction.itemTooltip":case "interaction.tooltip":return InputArea.InteractionTooltip;
                case "inventoryPanel":case "panel":return InputArea.Panels;
                case "itemTooltip":case "tooltip":return InputArea.ItemTooltip;
                case "map":return InputArea.Map;
                case "minigame":return InputArea.Minigame;
                case "pause":return InputArea.Pause;
                case "menu":return InputArea.Menus;
                case "menu.frontend":return InputArea.Frontend;
                case "menu.dialog":return InputArea.Dialog;
                case "*":return Expand(InputArea.All);
                default:throw new FormatException("Unknown input area: "+value+". See SDK/README-ModMenu.txt: activeIn 区域目录。区域名称区分大小写。");
            }
        }
        internal static string[] Contexts(InputArea areas)
        {
            areas=Expand(areas);var result=new List<string>();
            if((areas&InputArea.Game)!=0)result.Add("游戏");
            if((areas&InputArea.Self)!=0)result.Add(BindingPolicy.SelfContext);
            if((areas&InputArea.Interaction)!=0)result.Add(BindingPolicy.InteractionContext);
            if((areas&InputArea.Map)!=0)result.Add("地图");
            if((areas&InputArea.Minigame)!=0)result.Add("小游戏");
            if((areas&InputArea.Pause)!=0)result.Add("暂停设置");
            if((areas&InputArea.Frontend)!=0)result.Add("主菜单");
            if((areas&InputArea.Dialog)!=0)result.Add("对话框");
            return result.ToArray();
        }
        internal static InputArea ForPage(string context)
        {
            context=BindingPolicy.Normalize(context);
            if(context=="游戏")return InputArea.Game;
            if(BindingPolicy.Self(context))return InputArea.Self;
            if(context==BindingPolicy.InteractionContext)return InputArea.Interaction;
            if(context=="地图")return InputArea.Map;
            if(context=="小游戏")return InputArea.Minigame;
            if(context=="暂停设置")return InputArea.Pause;
            return InputArea.Menus;
        }
        internal static InputArea Declared(ExternalBinding action)
        {
            if(action.ActiveIn!=InputArea.None)return Expand(action.ActiveIn);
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
                areas&=Expand(filtered);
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
            return Current(player,context,context=="游戏"||BindingPolicy.Self(context)||context==BindingPolicy.InteractionContext?InputApi.GetUiTarget(player):null);
        }
        internal static InputArea Current(Rewired.Player player,string context,GameObject target)
        {
            var exclusive=Exclusive;if(exclusive!=InputArea.None)return exclusive;
            if(context=="对话框")return InputArea.Dialog;
            if(context=="主菜单")return InputArea.Frontend;
            if(context=="暂停设置")return InputArea.Pause;
            if(context=="地图")return InputArea.Map;
            if(context=="小游戏")return InputArea.Minigame;
            if(context!="游戏"&&!BindingPolicy.Self(context)&&context!=BindingPolicy.InteractionContext)return InputArea.None;
            if(Tooltip(target))return BindingPolicy.Self(context)?InputArea.SelfTooltip:context==BindingPolicy.InteractionContext?InputArea.InteractionTooltip:InputArea.GameTooltip;
            if(BindingPolicy.Self(context)||context==BindingPolicy.InteractionContext)
                return Panel(BindingRuntime.OpenRoot(player),BindingPolicy.Self(context));
            if(context=="游戏")return target!=null&&target.GetComponentInParent<PlayerInventoryHUD>()!=null?InputArea.InventoryHud:InputArea.World;
            return InputArea.None;
        }
        internal static InputArea Panel(InGameRootMenu root,bool self)
        {
            if(root==null)return self?InputArea.SelfPanel:InputArea.InteractionPanel;
            var page=root.GetCurrentOpenMenu();
            if(self){
                if(page is CharacterInformation)return InputArea.SelfProfile;
                if(page is CraftingMenu)return InputArea.SelfCrafting;
                if(page is JournalFavoursMenu||page is JournalHintsMenu)return InputArea.SelfJournal;
                return InputArea.SelfPanel;
            }
            // Containers are independent from NPC pages, including while focus
            // is in the player's shared backpack rather than in the container.
            switch(root.m_CurrentInGameMenuType){
                case InGameRootMenu.InGameMenuTypeToOpen.Desk:return InputArea.Desk;
                case InGameRootMenu.InGameMenuTypeToOpen.Toilet:return InputArea.Toilet;
                case InGameRootMenu.InGameMenuTypeToOpen.SwagBag:return InputArea.ContainerBag;
                case InGameRootMenu.InGameMenuTypeToOpen.Cutlrey:return InputArea.Cutlery;
            }
            if(page is CharacterInformation)return InputArea.NpcProfile;
            if(page is GiftingMenu)return InputArea.NpcGift;
            if(page is LootingMenu)return InputArea.NpcPockets;
            if(page is ShopMenu)return InputArea.NpcShop;
            if(page is FavourMenu)return InputArea.NpcQuest;
            return InputArea.InteractionPanel;
        }
        internal static int Specificity(InputArea areas)
        {int count=0;for(int bits=(int)areas;bits!=0;bits&=bits-1)count++;return 256-count;}
    }
}
