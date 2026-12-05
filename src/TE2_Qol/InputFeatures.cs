using System;
using BepInEx;
using HarmonyLib;
using TE2_ModMenu;
namespace TE2_Qol
{
 internal static class InputFeatures
 {
  private static Harmony _harmony;
  private static IDisposable _pointer,_profile,_dropSelf,_dropInteraction;
  internal static void Initialize(Plugin owner,MenuConfig menu)
  {
   HudUseTrace.Reset();Plugin.Log.LogInfo("[HUD use diag] enabled; build=hand-focus-scope; raw input / scoped input / native item use");
   Plugin.MapZoomStep=menu.Get<float>("地图","鼠标缩放量");Plugin.Walking=menu.Get<bool>("操作","个人菜单移动");
   SelfMenuMovement.Initialize(owner);
   _dropSelf=KeyboardApi.RegisterInputInheritance(owner,"BackpackDropSelf",KeyboardPage.Self,KeyboardPage.Game,new[]{"UI_Drop"},delegate{return true;},delegate(InGameRootMenu root){return Plugin.Focused;});
   _dropInteraction=KeyboardApi.RegisterInputInheritance(owner,"BackpackDropInteraction",KeyboardPage.Interaction,KeyboardPage.Game,new[]{"UI_Drop"},delegate{return true;},delegate(InGameRootMenu root){return Plugin.Focused;});
   _pointer=KeyboardApi.RegisterPointerFilter(owner,"ItemPointer",1000,ItemPointerFilter.Click);
   _profile=KeyboardApi.RegisterInputInheritance(owner,"ProfileShortcut",KeyboardPage.Self,KeyboardPage.Game,new[]{"Open Ingame Menu"},delegate{return true;},delegate(InGameRootMenu root){return Plugin.Focused&&root!=null&&root.gameObject.activeInHierarchy;});
   _harmony=new Harmony(Plugin.Id+".input");
   foreach(var type in new[]{typeof(MapNamePatches),typeof(MapTextPatches),typeof(MapPromptPatches),typeof(MapLegendPatches),typeof(MapControlPatches),typeof(ProfileHotkeyPatches),typeof(HudActionPatches),typeof(HudInputIsolationPatches),typeof(HudControllerPatches),typeof(StorageSubmitPatches),typeof(StorageNavigationPatches),typeof(TooltipControllerPatches),typeof(HudPromptPatches),typeof(MenuDiscardPatches)})
   {
    var hooks=_harmony.CreateClassProcessor(type,true).Patch();if(hooks==null||hooks.Count==0)throw new InvalidOperationException("Missing QoL input hooks: "+type.Name);
    Plugin.Log.LogInfo("[input patch] "+type.Name+": "+hooks.Count);
   }
  }
  internal static void Shutdown(){TooltipControllerBrowser.StopAll();HudUseTrace.Reset();SelfMenuMovement.Shutdown();foreach(var handle in new[]{_pointer,_profile,_dropSelf,_dropInteraction})if(handle!=null)handle.Dispose();if(_harmony!=null)_harmony.UnpatchSelf();}
 }
}
