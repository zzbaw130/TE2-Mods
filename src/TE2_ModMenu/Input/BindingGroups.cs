using System.Collections.Generic;
namespace TE2_ModMenu
{
    internal static partial class BindingGroups
    {
        internal static string Canonical(string action)
        {
            switch(action){case "Pickup":case "Open":return "PrimaryInteraction";case "SecondaryInteraction":return "Use";case "OpenIngameMenu":case "Hotkey_ProfileMenu":return "Open Ingame Menu";case "Hotkey_JournalMenu":return "Hotkey_Journal";default:return action;}
        }
        internal static string[] Members(string action)
        {
            switch(Canonical(action)){case "PrimaryInteraction":return new[]{"PrimaryInteraction","Pickup","Open"};case "Use":return new[]{"Use","SecondaryInteraction"};case "Open Ingame Menu":return new[]{"Open Ingame Menu","OpenIngameMenu","Hotkey_ProfileMenu"};case "Hotkey_Journal":return new[]{"Hotkey_Journal","Hotkey_JournalMenu"};default:return new[]{action};}
        }
        internal static bool Hotkey(string action){action=Canonical(action);return action=="Open Ingame Menu"||action=="Hotkey_CraftingMenu"||action=="Hotkey_Journal";}
        internal static bool FixedEscape(string action){return action=="UI_Cancel"||action=="Cancel"||action=="Close"||action=="CloseMap"||action=="Pause";}
        internal static bool HiddenGame(string action){return action=="UI_Submit"||action=="UI_PutIntoHidden"||action=="TertiaryInteraction"||action=="CombatTarget_Next";}
        internal static bool HasGameDefault(string action)
        {switch(Canonical(action)){case "Open Ingame Menu":case "Hotkey_CraftingMenu":case "Hotkey_Journal":case "StopInteraction":case "Attack":case "Block":case "CombatTargetting":case "UI_Drop":case "PrimaryInteraction":case "Use":case "UI_PutIntoHidden":case "TertiaryInteraction":return true;default:return false;}}
        internal static int GameOrder(string action,bool positive)
        {switch(Canonical(action)){case "Open Ingame Menu":return 0;case "Hotkey_CraftingMenu":return 1;case "Hotkey_Journal":return 2;case "UI_Drop":return 3;case "Move_Vertical":return positive?4:5;case "Move_Horizontal":return positive?7:6;case "StopInteraction":return 8;case "Attack":return 9;case "Block":return 10;case "CombatTargetting":return 11;case "PrimaryInteraction":return 12;case "Use":return 13;case "UI_Close":return 14;default:return 100;}}
        internal static bool Collapsed(string action){return Caption(action)!=null;}
        internal static string Caption(string action)
        {
            switch(Canonical(action)){
                case "PrimaryInteraction":return "主要互动（拾取、打开）";case "Use":return "次要互动（使用）";case "TertiaryInteraction":return "三级互动";
                case "Open Ingame Menu":return "档案";case "Hotkey_CraftingMenu":return "制作";case "Hotkey_Journal":return "日志";case "UI_Close":return "关闭（工作台、交互）";
                case "StopInteraction":return "停止互动";case "Attack":return "攻击";case "Block":return "格挡";case "CombatTargetting":return "锁定";case "UI_Drop":return "丢弃";
                case "Alternate_Key1":return "小游戏左";case "Alternate_Key2":return "小游戏右";case "CombatTarget_Next":return "下个战斗目标";default:return null;}
        }
        internal static string Assign(string action,string raw,HashSet<string> assigned)
        {if(raw=="native"||raw=="inherit")return raw;return assigned.Add(action)?raw:"0:0";}
        internal static int SourceRank(string category){switch(category){case "Default":return 0;case "InGame":return 1;case "InGameMouse":return 2;case "UI":return 3;case "MainMap":return 4;case "PCPause":return 5;default:return 10;}}
    }
}
