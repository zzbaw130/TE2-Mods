namespace TE2_Qol
{
    // Rebound primary input can invoke QoL's storage behavior without giving
    // KeyboardTweak ownership of the setting or transfer routing.
    public static class StorageUiAccess
    {
        public static bool Split(DeskMenu desk){return desk!=null&&DeskLayout.Split(desk);}
        public static bool Hidden(DeskMenu desk){return desk!=null&&DeskTabs.HiddenSelected(desk);}
        public static bool Primary(T17Button button,UnityEngine.EventSystems.PointerEventData data)
        {return DeskLeftClick.PointerClick(button,data,Plugin.LeftClickOptimization.Value);}
    }
    internal static class DeskLeftClickPatches
    {
        [HarmonyLib.HarmonyPrefix,HarmonyLib.HarmonyPatch(typeof(T17Button),"OnPointerClick")]
        [HarmonyLib.HarmonyPriority(HarmonyLib.Priority.Last)]
        private static bool Click(T17Button __instance,UnityEngine.EventSystems.PointerEventData eventData)
        {return StorageUiAccess.Primary(__instance,eventData);}
    }
}
