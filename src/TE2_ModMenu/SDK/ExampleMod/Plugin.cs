using System;
using BepInEx;
using BepInEx.Configuration;
using TE2_ModMenu;
namespace ExampleMod
{
 [BepInPlugin("ExampleMod","ExampleMod","1.0.0")]
 [BepInDependency(MenuApi.PluginId,"1.14.0")]
 public sealed class Plugin:BaseUnityPlugin
 {
  internal static ConfigEntry<float> Rate;internal static ConfigEntry<bool> ShowHints;internal static MenuConfig Menu;
  private void Awake()
  {
   // JSON migrations run before any settings are bound. Stable section/key/action IDs
   // keep user preferences; do not bind the retired ExampleRate/LegacyHints entries.
   Menu=MenuApi.Load(this,"ExampleMod.modmenu.json");Rate=Menu.Get<float>("Gameplay","Rate");ShowHints=Menu.Get<bool>("Display","ShowHints");Menu.SetLifecycle(new Runtime(this));
  }
  // Call when your own UI creates its T17Text. One localized template works for
  // keyboard/mouse and every controller recognized by the game. No Update scan.
  public static void AttachFooter(T17Text footer){PromptApi.Bind(footer,"ExampleMod","Hints.Footer");}
  // Polling alternative for continuous/held actions. Call from your own UI Update
  // with that UI's owning player; the framework handles devices and input gates.
  public static float ReadPreviewAxis(Rewired.Player player)
  {return InputApi.Read(player,"ExampleMod","PreviewAxis").Value;}
  // Physical defaults can use gamepad:LeftStickPress (LS/L3) or
  // gamepad:FaceWest (Xbox X / PS Square / Switch Y), without button indices.
  // This JSON action is controller-only; scope gates still require validating ownership.
  public static InputActionState ReadInventoryInput(Rewired.Player player)
  {return InputApi.Read(player,"ExampleMod","InspectSelectedItem");}
  public static UnityEngine.Vector2 ReadRightStick(Rewired.Player player)
  {return InputApi.ReadRightStick(player);}
  public static void FocusSelected(Rewired.Player player,UnityEngine.GameObject target)
  {InputApi.FocusUi(player,target);}
  // Raw native polling must respect the same runtime scope as declared actions.
  public static bool ReadWorldTag(Rewired.Player player)
  {return InputApi.IsScope(player,InputUseScope.World)&&InputApi.IsContext(player,InputPage.Game)&&player.GetButtonDown("Tag");}
  // Optional: call only if your map feature owns the native Tag behavior.
  // Keep the handle and Dispose it in Stop. Not enabled by this demo.
  public IDisposable AttachMapTagInputs()
  {return InputApi.RegisterInputInheritance(this,"MapTag",InputPage.Map,InputPage.Game,new[]{"Tag"},()=>true,root=>true);}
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
  public static event Action<InputActionEvent> HintToggled;
  public static void ToggleHint(InputActionEvent input)
  {
   // input.Player/Gamer identifies the local player who pressed the action.
   // This example's setting is shared by local players; target a player's own
   // view instead if your feature has independent split-screen state.
   Plugin.ShowHints.Value=!Plugin.ShowHints.Value;
   if(HintToggled!=null)HintToggled(input);
  }
 }
}
