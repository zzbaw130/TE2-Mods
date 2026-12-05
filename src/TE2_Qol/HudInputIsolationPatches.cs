using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
namespace TE2_Qol
{
    // HUD browsing and tooltip navigation are input contexts. Do not let a shared
    // face button also invoke a game action or a self-menu shortcut on release.
    internal static class HudInputIsolationPatches
    {
        internal static readonly string[] Actions={"ProcessShowSelfMenu","ProcessShowMap","ProcessShowPauseMenu","ProcessAttack","ProcessPickUpItem","ProcessTransition","ProcessPickUpTileCover","ProcessStopInteraction","ProcessCharacterTargetting","ProcessTagTile","ProcessShowNamePlates","ProcessCloseContainer"};
        [HarmonyTargetMethods]
        private static IEnumerable<MethodBase> Targets()
        {foreach(var name in Actions){var method=AccessTools.Method(typeof(Player),name);if(method==null)throw new System.MissingMethodException(typeof(Player).FullName,name);yield return method;}}
        [HarmonyPrefix]
        private static bool Guard(Player __instance,MethodBase __originalMethod,ref bool __result)
        {
            if(!HudControllerBrowser.BlocksWorld(__instance)
                &&(ControllerMenuInput.OpensMenu(__originalMethod.Name)||!ControllerMenuInput.Reserved(__instance)))return true;
            if(__originalMethod.Name=="ProcessShowSelfMenu")Traverse.Create(__instance).Field("m_bInventoryRequested").SetValue(false);
            __result=false;return false;
        }
    }
}
