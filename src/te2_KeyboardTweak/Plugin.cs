using System;
using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using HarmonyLib;
namespace TE2_KeyboardTweak
{
    [BepInPlugin(Id,"te2_KeyboardTweak",Version)]
    public sealed class Plugin:BaseUnityPlugin
    {
        internal const string Id="te2_KeyboardTweak",Version="1.0.7";
        internal static bool Focused=true;
        internal static ManualLogSource Log;
        internal static ConfigFile Settings;
        internal static ConfigEntry<bool> Walking;
        internal static ConfigEntry<float> MapZoomStep;
        private Harmony _harmony;
        private void Awake()
        {
            Log=Logger;Settings=Config;
            var oldWheel=WheelSettingsMigration.ReadLegacy(Config.ConfigFilePath,System.IO.Path.Combine(Paths.ConfigPath,"te2qol.cfg"));
            Walking=Config.Bind("操作","随身界面允许移动",true,"仅档案、制作、日志；仍遵守暂停、对话、输入文字、失焦和角色状态限制。方向选格和切换页签由各界面的绑定决定。");
            MapZoomStep=Config.Bind("地图","滚轮缩放步长",.4f,new ConfigDescription("每格滚轮改变指定缩放值，数值越大缩放越快；默认和推荐值均为0.4。应用后实时生效，键盘与手柄速度保持原生。",new AcceptableValueRange<float>(.1f,2f),new System.Collections.Generic.KeyValuePair<string,object>("RecommendedValue",.4f)));
            if(oldWheel.HasValue)MapZoomStep.Value=oldWheel.Value;
            BindingStore.Initialize(new ConfigFile(System.IO.Path.Combine(Paths.ConfigPath,"te2_keyboardbindings.cfg"),true));
            _harmony=new Harmony(Id);
            foreach(var type in new[]{typeof(ContextPatches),typeof(BindingSavePatches),typeof(NativeDataStorePatches),typeof(KeyboardControlsPatches),typeof(BindingPromptPatches),typeof(MapTextPatches),typeof(MapNamePatches),typeof(MapControlPatches),typeof(KeyboardFocusPatches),typeof(SelfMenuMovementPatches),typeof(HudActionPatches),typeof(MenuDiscardPatches),typeof(ItemPrimaryPatches)})
            {
                var patched=_harmony.CreateClassProcessor(type,true).Patch();
                if(patched==null||patched.Count==0)throw new InvalidOperationException("No keyboard patches registered for "+type.Name);
                Log.LogInfo("[patch] "+type.Name+": "+patched.Count+" native targets registered");
            }
            Log.LogInfo("te2_KeyboardTweak "+Version+" loaded; contextual keyboard/mouse bindings");
        }
        private void Update(){BindingRuntime.Tick();ItemPrimaryInput.Tick();}
        private void OnApplicationFocus(bool focused){Focused=focused;BindingRuntime.Tick();}
        private void OnDestroy(){BindingRuntime.RestoreAll();if(_harmony!=null)_harmony.UnpatchSelf();}
    }
}
