using System;
using System.Globalization;
using System.IO;
using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using HarmonyLib;
using TE2_ModMenu;
namespace TE2_BetterKBM
{
    [BepInPlugin(Id,"TE2_BetterKBM","1.3.1")]
    [BepInDependency(MenuApi.PluginId,"1.5.0")]
    public sealed class Plugin:BaseUnityPlugin
    {
        public const string Id="TE2_BetterKBM";
        internal static ManualLogSource Log;
        internal static bool Focused=true;
        internal static ConfigEntry<float> MapZoomStep;
        internal static ConfigEntry<bool> Walking;
        private Harmony _harmony;
        private IDisposable _pointer,_profile,_mapTag,_dropSelf,_dropInteraction;
        private void Awake()
        {
            Log=Logger;
            float? previous=ZoomMigration.Capture(Paths.ConfigPath);
            bool? walking=MovementMigration.Capture(Paths.ConfigPath);
            var menu=MenuApi.Load(this,"TE2_BetterKBM.modmenu.json");
            MapZoomStep=menu.Get<float>("地图","滚轮缩放步长");
            Walking=menu.Get<bool>("操作","随身界面允许移动");
            if(previous.HasValue)MapZoomStep.Value=previous.Value;
            if(walking.HasValue)Walking.Value=walking.Value;
            if(previous.HasValue||walking.HasValue)menu.File.Save();
            SelfMenuMovement.Initialize(this);
            _mapTag=KeyboardApi.RegisterInputInheritance(this,"MapTag",KeyboardPage.Map,KeyboardPage.Game,new[]{"Tag"},delegate{return true;},delegate(InGameRootMenu root){return Focused;});
            _dropSelf=KeyboardApi.RegisterInputInheritance(this,"BackpackDropSelf",KeyboardPage.Self,KeyboardPage.Game,new[]{"UI_Drop"},delegate{return true;},delegate(InGameRootMenu root){return Focused;});
            _dropInteraction=KeyboardApi.RegisterInputInheritance(this,"BackpackDropInteraction",KeyboardPage.Interaction,KeyboardPage.Game,new[]{"UI_Drop"},delegate{return true;},delegate(InGameRootMenu root){return Focused;});
            _pointer=KeyboardApi.RegisterPointerFilter(this,"ItemPrimary",1000,ItemPrimaryPatches.Click);
            _profile=KeyboardApi.RegisterInputInheritance(this,"ProfileShortcut",KeyboardPage.Self,KeyboardPage.Game,
                new[]{"Open Ingame Menu"},delegate{return true;},delegate(InGameRootMenu root){return Focused&&root!=null&&root.gameObject.activeInHierarchy;});
            _harmony=new Harmony(Id);
            foreach(var type in new[]{typeof(MultiTagPatches),typeof(MapTagPatches),typeof(MapNamePatches),typeof(MapTextPatches),typeof(MapPromptPatches),typeof(MapControlPatches),typeof(ProfileHotkeyPatches),typeof(HudActionPatches),typeof(MenuDiscardPatches)})
            {
                var hooks=_harmony.CreateClassProcessor(type,true).Patch();
                if(hooks==null||hooks.Count==0)throw new InvalidOperationException("Missing BetterKBM hooks: "+type.Name);
                Log.LogInfo("[patch] "+type.Name+": "+hooks.Count);
            }
            Log.LogInfo("TE2_BetterKBM 1.3.1 loaded; QoL is optional.");
        }
        private void Update(){ItemPrimaryInput.Tick();MultiTagInput.Tick();}
        private void LateUpdate(){MultiTagStore.Flush();}
        private void OnApplicationFocus(bool focused){Focused=focused;SelfMenuMovement.Focus(focused);}
        private void OnDestroy()
        {MultiTagInput.Shutdown();SelfMenuMovement.Shutdown();if(_dropSelf!=null)_dropSelf.Dispose();if(_dropInteraction!=null)_dropInteraction.Dispose();if(_mapTag!=null)_mapTag.Dispose();if(_pointer!=null)_pointer.Dispose();if(_profile!=null)_profile.Dispose();if(_harmony!=null)_harmony.UnpatchSelf();}
    }
}
