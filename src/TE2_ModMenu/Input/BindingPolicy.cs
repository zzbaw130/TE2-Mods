using System;
namespace TE2_ModMenu
{
    internal static class BindingPolicy
    {
        internal const string SelfContext="随身",InteractionContext="交互";
        internal static readonly string[] Contexts={"游戏","地图","小游戏",SelfContext,InteractionContext};
        internal static string Normalize(string context)
        {if(context=="档案"||context=="制作"||context=="日志")return SelfContext;if(context!=null&&context.StartsWith("交互/"))return InteractionContext;return context=="MiniGames"?"小游戏":context;}
        internal static string Label(string context){return Normalize(context)==SelfContext?"档案／制作／日志":context+"界面";}
        internal static bool Self(string context){return Normalize(context)==SelfContext;}
        internal static bool Play(string context){return Array.IndexOf(Contexts,Normalize(context))>=0;}
        internal static bool Navigation(string action)
        {return action=="UI_Horizontal"||action=="UI_Vertical"||action=="CycleLeft"||action=="CycleRight"||action=="UI_CycleLeft"||action=="UI_CycleRight";}
        internal static bool MapAction(string action)
        {return action.StartsWith("MoveMap")||action=="ToggleKey"||action=="CloseMap"||action=="Zoom"||action=="ZoomIn"||action=="ZoomOut"||action=="UpAFloor"||action=="DownAFloor"||action=="Center"||action=="CycleFilter1"||action=="CycleFilter2";}
        internal static bool MiniAction(string action){return action=="Alternate_Key1"||action=="Alternate_Key2";}
        internal static bool MapButton(string action)
        {return MapVisible(action)&&action!="MoveMap_Horizontal"&&action!="MoveMap_Vertical";}
        internal static bool MapVisible(string action)
        {return action=="MoveMap_Horizontal"||action=="MoveMap_Vertical"||action=="ZoomIn"||action=="ZoomOut"||action=="UpAFloor"||action=="DownAFloor"||action=="ToggleKey"||action=="CycleFilter1"||action=="CycleFilter2"||action=="MoveMap0";}
        internal static bool MapCommon(string action)
        {return action=="UI_Close"||action=="UI_Cancel"||action=="OpenMainMap"||action=="Pause";}
        internal static bool OfferUnbound(string context,string category,string action)
        {return action!="UI_Close"&&Include(context,category,action)&&(Navigation(action)||MiniAction(action)||Normalize(context)=="游戏"&&category=="Default"&&BindingGroups.Collapsed(action));}
        internal static bool DefaultUnbound(string context,string action){return false;}
        internal static bool Conflicts(string aContext,string bContext,string aKey,string bKey)
        {return Normalize(aContext)==Normalize(bContext)&&!string.IsNullOrEmpty(aKey)&&aKey!="None"&&aKey==bKey;}
        internal static bool Category(string context,string category)
        {
            context=Normalize(context);
            if(context=="游戏")return category=="Default"||category=="InGame"||category=="InGameMouse"||category=="UI"||category=="MainMap"||category=="PCPause";
            if(context=="地图")return category=="MainMap"||category=="Default"||category=="UI";
            if(context=="小游戏")return category=="MiniGames"||category=="Default";
            if(context==SelfContext||context==InteractionContext)return category=="UI"||category=="Default";
            return false;
        }
        internal static bool Include(string context,string category,string action)
        {
            if(action=="HUD_CycleLeft"||action=="HUD_CycleRight")return false;
            context=Normalize(context);if(BindingGroups.FixedEscape(action)||context=="游戏"&&BindingGroups.HiddenGame(action))return false;
            if(context=="游戏"&&BindingGroups.Hotkey(action))return true;
            if(!Category(context,category))return false;
            if(context==SelfContext||context==InteractionContext)return Navigation(action);
            if(context=="地图")return MapVisible(action);
            if(context=="小游戏")return MiniAction(action);
            if(Navigation(action)||MapAction(action)||MiniAction(action))return false;
            if(category=="UI"&&BindingGroups.Hotkey(action))return true;
            if(category=="UI")return action=="UI_Submit"||action=="UI_Cancel"||action=="UI_Close"||action=="UI_PutIntoHidden"||action=="UI_Drop";
            return category!="MainMap"||action=="OpenMainMap";
        }
        internal static string Scope(string context,string category,string action)
        {
            context=Normalize(context);if(!Play(context))return context;
            if(category=="MiniGames"||MiniAction(action))return "小游戏";
            if(MapAction(action))return "地图";
            if(Navigation(action))return context;
            return "游戏";
        }
    }
}
