using TE2_ModMenu;
namespace TE2_BetterKBM
{
    internal static class MapTextPolicy
    {
        internal static bool Relevant(string tag)
        {return tag=="Text.Menu.Legend08_PC"||tag=="Text.Map.KeyTitle"||tag=="Text.Map.KeyTitle_PC";}
        internal static string Rewrite(string tag,string text,bool chinese)
        {
            if(tag=="Text.Map.KeyTitle"||tag=="Text.Map.KeyTitle_PC")return chinese?"图例":text;
            if(tag!="Text.Menu.Legend08_PC")return text;
            // The shipped PC legend refers to UI page/tab actions, while MainMap
            // reads separate map actions. Keep action markup, never literal keys.
            if(chinese)return "[IN=UI_Cancel] 后退  [IN=CycleFilter2] [IN=CycleFilter1] 向上/下切换图例  [IN=ZoomIn] [IN=ZoomOut] 放大/缩小  [IN=UpAFloor] [IN=DownAFloor] 变更楼层  [KT=MapNpcNames] NPC名称显隐  [KT=MapPlaceNames] 地图名称显隐  [IN=Tag] 标记/取消（长按清空）";
            if(text==null)return text;
            return text.Replace("[IN=UI_CycleLeft]","[IN=CycleFilter2]").Replace("[IN=UI_CycleRight]","[IN=CycleFilter1]")
                .Replace("[IN=UI_PrevPage]","[IN=ZoomIn]").Replace("[IN=UI_NextPage]","[IN=ZoomOut]")
                .Replace("[IN=EmoteCategory1]","[IN=UpAFloor]").Replace("[IN=EmoteCategory4]","[IN=DownAFloor]");
        }
        internal static string CustomNames(string text,string npc,string places,string color)
        {return text.Replace("[KT=MapNpcNames]","<color=#"+color+">["+npc+"]</color>").Replace("[KT=MapPlaceNames]","<color=#"+color+">["+places+"]</color>");}
    }
}
