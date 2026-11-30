using System.Collections.Generic;
namespace TE2_ModMenu
{
    internal static class BindingDescriptions
    {
        private static readonly Dictionary<string,string> Names=new Dictionary<string,string>{
            {"Move_Horizontal","人物左右移动"},{"Move_Vertical","人物上下移动"},{"Walk","慢走"},
            {"UI_Horizontal","界面左右选格"},{"UI_Vertical","界面上下选格"},
            {"CycleLeft","上一页签"},{"CycleRight","下一页签"},{"UI_CycleLeft","界面上一项"},{"UI_CycleRight","界面下一项"},
            {"ToggleKey","地图：切换钥匙标记"},{"MoveMap_Horizontal","地图：左右平移"},{"MoveMap_Vertical","地图：上下平移"},
            {"Zoom","地图：缩放"},{"ZoomIn","地图：放大"},{"ZoomOut","地图：缩小"},{"UpAFloor","地图：上一层"},{"DownAFloor","地图：下一层"},
            {"Center","地图：居中"},{"CloseMap","地图：关闭"},{"OpenMainMap","打开地图"},{"CycleFilter1","地图：切换筛选1"},{"CycleFilter2","地图：切换筛选2"},
            {"MapUp","地图向上"},{"MapDown","地图向下"},{"MapLeft","地图向左"},{"MapRight","地图向右"},
            {"UI_Submit","界面确认／物品主操作"},{"UI_Cancel","界面取消"},{"UI_Close","关闭界面"},{"UI_Save","界面保存"},
            {"UI_Drop","HUD长按丢弃"},{"UI_PutIntoHidden","物品隐藏／取出"},{"Use","使用手持物品"},{"Pickup","拾取物品"},
            {"PrimaryInteraction","主要交互"},{"SecondaryInteraction","次要交互"},{"TertiaryInteraction","第三交互"},{"StopInteraction","停止交互"},
            {"Hotkey_ProfileMenu","打开档案"},{"Hotkey_CraftingMenu","打开制作页"},{"Hotkey_JournalMenu","打开日志"},
            {"Open Ingame Menu","打开随身界面"},{"Attack","攻击"},{"Block","格挡"},{"CombatTargetting","战斗锁定"},
            {"CombatTarget_Horizontal","切换左右战斗目标"},{"CombatTarget_Vertical","切换上下战斗目标"},{"CombatTarget_Next","下个战斗目标"},
            {"Pause","暂停／选项"},{"Chat","联机聊天"},{"ShowNamePlates","显示角色名牌"},{"Skip","跳过"},
            {"Alternate_Key1","小游戏操作1"},{"Alternate_Key2","小游戏操作2"},{"Accept","确认"},{"Cancel","取消"},{"Act","操作"},
            {"PS_SelectPlayer","选人：选择角色"},{"PS_NextPlayer","选人：下个角色"},{"PS_PreviousPlayer","选人：上个角色"}
        };
        internal static string Name(string action,string localized)
        {
            string grouped=BindingGroups.Caption(action);if(grouped!=null)return grouped;
            string mapName=MapName(action);if(mapName!=null)return mapName;
            if(Readable(localized))return localized;
            string value;if(Names.TryGetValue(action,out value))return value.Replace("地图：",string.Empty).Replace("界面",string.Empty).Replace("人物",string.Empty).Replace("HUD",string.Empty);
            if(action.StartsWith("HUD_HotKeySlot"))return "物品栏"+action.Substring("HUD_HotKeySlot".Length);
            if(action.StartsWith("EmoteCategory"))return "表情"+action.Substring("EmoteCategory".Length);
            switch(action){case "Hotkey_Journal":return "日志";case "HUD_InventoryToggle":return "背包显隐";case "HUD_CycleRight":return "切换物品";case "PrimaryKey":return "主操作";case "Close":return "关闭";case "Open":return "打开";case "Tag":return "标记";case "MoveMap0":return "拖动地图";case "OpenIngameMenu":return "档案";default:return null;}
        }
        private static bool Readable(string value)
        {if(string.IsNullOrEmpty(value)||value.StartsWith("Text."))return false;foreach(char c in value)if(c>='一'&&c<='鿿')return true;return false;}
        internal static string Caption(string action,string localized,bool positive,bool analog)
        {
            if(action=="Move_Horizontal")return analog?"左右":positive?"右":"左";
            if(action=="Move_Vertical")return analog?"上下":positive?"上":"下";
            string grouped=BindingGroups.Caption(action);if(grouped!=null)return grouped;
            string mapName=MapName(action);if(mapName!=null)return mapName;
            if(Readable(localized))return localized;
            switch(action)
            {
                case "Move_Horizontal":case "MoveMap_Horizontal":return analog?"左右移动":positive?"右移":"左移";
                case "Move_Vertical":case "MoveMap_Vertical":return analog?"上下移动":positive?"上移":"下移";
                case "UI_Horizontal":return positive?"向右选择":"向左选择";
                case "UI_Vertical":return positive?"向上选择":"向下选择";
                case "CycleLeft":case "UI_CycleLeft":return "上一标签";
                case "CycleRight":case "UI_CycleRight":return "下一标签";
                case "CombatTarget_Horizontal":return positive?"右侧目标":"左侧目标";
                case "CombatTarget_Vertical":return positive?"上方目标":"下方目标";
                default:return Name(action,localized);
            }
        }
        private static string MapName(string action)
        {switch(action){case "ToggleKey":return "图例显隐";case "CycleFilter1":return "向下切换图例";case "CycleFilter2":return "向上切换图例";case "MoveMap0":return "拖动地图";case "ZoomIn":return "地图放大";case "ZoomOut":return "地图缩小";case "Alternate_Key1":return "小游戏左";case "Alternate_Key2":return "小游戏右";default:return null;}}
        internal static string Category(string value)
        {
            switch(value){case "InGame":return "游戏";case "InGameMouse":return "游戏鼠标";case "UI":return "界面";case "MainMap":return "地图";case "MiniGames":return "小游戏";case "PCPause":return "暂停";case "Default":return "通用";case "Frontend":return "主菜单";case "PlayerSelect":return "角色选择";case "DebugKeys":return "调试";case "InputField":return "文本输入";default:return value;}
        }
    }
}
