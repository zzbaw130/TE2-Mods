using System;
namespace TE2_Qol
{
    internal static class MapTextPolicy
    {
        internal static string Resolve(string key,Func<string,string> custom,Func<string,string> native,bool chinese)
        {
            if(key=="Map.Back")return native("Text.Legend.Back");
            if(key=="Map.Tag")return native("Text.RewiredAction.Tag");
            if(key=="Map.Names")return (chinese?"NPC":"NPC ")+native("Text.Menu.Name");
            return custom(key);
        }
        internal static bool Relevant(string tag)
        {return tag=="Text.Menu.Legend08_PC"||tag=="Text.Map.KeyTitle"||tag=="Text.Map.KeyTitle_PC";}
        internal static string Rewrite(string tag,string text,Func<string,string> translate)
        {
            if(tag=="Text.Map.KeyTitle"||tag=="Text.Map.KeyTitle_PC")return translate("Map.Legend");
            if(tag!="Text.Menu.Legend08_PC")return text;
            // Keep native markup so rebinding and unbinding remain live.
            return "[IN=UI_Cancel] "+translate("Map.Back")
                +"  [IN=CycleFilter2] [IN=CycleFilter1] "+translate("Map.CycleLegend")
                +"  [IN=ZoomIn] [IN=ZoomOut] "+translate("Map.Zoom")
                +"  [IN=UpAFloor] [IN=DownAFloor] "+translate("Map.Floor")
                +"  [KT=ToggleNpcNames] "+translate("Map.Names")
                +"  [KT=ToggleLandmarks] "+translate("Map.Places")
                +"  [IN=Tag] "+translate("Map.Tag");
        }
        internal static string CustomNames(string text,string npc,string places,string color)
        {return text.Replace("[KT=ToggleNpcNames]","<color=#"+color+">["+npc+"]</color>").Replace("[KT=ToggleLandmarks]","<color=#"+color+">["+places+"]</color>");}
    }
}
