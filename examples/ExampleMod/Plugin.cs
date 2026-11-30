using BepInEx;
using BepInEx.Configuration;
using TE2_ModMenu;
namespace ExampleMod
{
 [BepInPlugin("ExampleMod","ExampleMod","1.0.0")]
 [BepInDependency(MenuApi.PluginId,"1.1.0")]
 public sealed class Plugin:BaseUnityPlugin
 {
  internal static ConfigEntry<float> Rate;internal static ConfigEntry<bool> ShowHints;
  private void Awake(){var settings=MenuApi.Load(this,"ExampleMod.modmenu.json");Rate=settings.Get<float>("Gameplay","Rate");ShowHints=settings.Get<bool>("Display","ShowHints");}
 }
 public static class Actions
 {
  public static void ToggleHint(){Plugin.ShowHints.Value=!Plugin.ShowHints.Value;}
 }
}
