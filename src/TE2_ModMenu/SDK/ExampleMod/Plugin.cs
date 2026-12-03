using BepInEx;
using BepInEx.Configuration;
using TE2_ModMenu;
namespace ExampleMod
{
 [BepInPlugin("ExampleMod","ExampleMod","1.0.0")]
 [BepInDependency(MenuApi.PluginId,"1.8.0")]
 public sealed class Plugin:BaseUnityPlugin
 {
  internal static ConfigEntry<float> Rate;internal static ConfigEntry<bool> ShowHints;internal static MenuConfig Menu;
  private void Awake(){Menu=MenuApi.Load(this,"ExampleMod.modmenu.json");Rate=Menu.Get<float>("Gameplay","Rate");ShowHints=Menu.Get<bool>("Display","ShowHints");Menu.SetLifecycle(new Runtime(this));}
  // A separate object avoids Unity automatically calling a MonoBehaviour.Start method.
  private sealed class Runtime:IModLifecycle
  {
   private readonly Plugin _owner;
   internal Runtime(Plugin owner){_owner=owner;}
   public void Start(){_owner.Logger.LogInfo(Menu.GetText("Mod.Name")+" started");}
   public StopResult Stop(){_owner.Logger.LogInfo("ExampleMod stopped");return StopResult.Ok();}
  }
 }
 public static class Actions
 {
  public static void ToggleHint(){Plugin.ShowHints.Value=!Plugin.ShowHints.Value;}
 }
}
