using System;
using HarmonyLib;
using Rewired;
using TE2_ModMenu;
namespace TE2_BetterKBM
{
    internal static class MapPromptPatches
    {
        [HarmonyPrefix,HarmonyPatch(typeof(Localization),"CheckForInputActionMarkup")]
        private static void CustomNames(ref string trans,string PCInputTextColour)
        {
            if(trans==null||trans.IndexOf("[KT=",StringComparison.Ordinal)<0)return;
            trans=MapTextPolicy.CustomNames(trans,KeyboardApi.GetBindingLabel(Plugin.Id,"MapNpcNames"),KeyboardApi.GetBindingLabel(Plugin.Id,"MapPlaceNames"),PCInputTextColour);
        }
        [HarmonyPrefix,HarmonyPatch(typeof(Localization),"ProcessMatchedKBMString")]
        private static bool PairedWheel(Rewired.Player player,string matchValue,ref string trans)
        {
            if(player==null||matchValue!="[IN=ZoomOut]"||!KeyboardApi.IsContext(player,KeyboardPage.Map))return true;
            foreach(var button in player.controllers.maps.ButtonMapsWithAction(Rewired.ControllerType.Mouse,"ZoomIn",true))return true;
            foreach(var button in player.controllers.maps.ButtonMapsWithAction(Rewired.ControllerType.Mouse,"ZoomOut",true))return true;
            foreach(var plus in player.controllers.maps.AxisMapsWithAction(Rewired.ControllerType.Mouse,"ZoomIn",true))
                foreach(var minus in player.controllers.maps.AxisMapsWithAction(Rewired.ControllerType.Mouse,"ZoomOut",true))
                    if(WheelHintPolicy.Shared(plus.elementIdentifierId,plus.elementIdentifierName,minus.elementIdentifierId,minus.elementIdentifierName))
                    {trans=trans.Replace(matchValue,string.Empty);return false;}
            return true;
        }
    }
    internal static class WheelHintPolicy
    {
        internal static bool Shared(int plusId,string plus,int minusId,string minus)
        {return plusId==minusId&&plus!=null&&minus!=null&&plus.IndexOf("Wheel",StringComparison.OrdinalIgnoreCase)>=0&&minus.IndexOf("Wheel",StringComparison.OrdinalIgnoreCase)>=0;}
    }
}
