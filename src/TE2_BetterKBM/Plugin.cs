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
    [BepInPlugin(Id,"TE2_BetterKBM","1.0.0")]
    [BepInDependency(MenuApi.PluginId,"1.3.0")]
    public sealed class Plugin:BaseUnityPlugin
    {
        public const string Id="TE2_BetterKBM";
        internal static ManualLogSource Log;
        internal static bool Focused=true;
        internal static ConfigEntry<float> MapZoomStep;
        private Harmony _harmony;
        private IDisposable _pointer,_profile;
        private void Awake()
        {
            Log=Logger;
            float? previous=ZoomMigration.Capture(Paths.ConfigPath);
            var menu=MenuApi.Load(this,"TE2_BetterKBM.modmenu.json");
            MapZoomStep=menu.Get<float>("地图","滚轮缩放步长");
            if(previous.HasValue){MapZoomStep.Value=previous.Value;menu.File.Save();}
            _pointer=KeyboardApi.RegisterPointerFilter(this,"ItemPrimary",1000,ItemPrimaryPatches.Click);
            _profile=KeyboardApi.RegisterInputInheritance(this,"ProfileShortcut",KeyboardPage.Self,KeyboardPage.Game,
                new[]{"Open Ingame Menu"},delegate{return true;},delegate(InGameRootMenu root){return Focused&&root!=null&&root.gameObject.activeInHierarchy;});
            _harmony=new Harmony(Id);
            foreach(var type in new[]{typeof(MapNamePatches),typeof(MapTextPatches),typeof(MapPromptPatches),typeof(MapControlPatches),typeof(ProfileHotkeyPatches),typeof(HudActionPatches),typeof(MenuDiscardPatches)})
            {
                var hooks=_harmony.CreateClassProcessor(type,true).Patch();
                if(hooks==null||hooks.Count==0)throw new InvalidOperationException("Missing BetterKBM hooks: "+type.Name);
                Log.LogInfo("[patch] "+type.Name+": "+hooks.Count);
            }
            Log.LogInfo("TE2_BetterKBM 1.0.0 loaded; QoL is optional.");
        }
        private void Update(){ItemPrimaryInput.Tick();}
        private void OnApplicationFocus(bool focused){Focused=focused;}
        private void OnDestroy()
        {if(_pointer!=null)_pointer.Dispose();if(_profile!=null)_profile.Dispose();if(_harmony!=null)_harmony.UnpatchSelf();}
    }
}
