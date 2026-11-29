using HarmonyLib;
using Rewired;
using Rewired.Integration.UnityUI;
namespace TE2_KeyboardTweak
{
    internal static class KeyboardFocusPatches
    {
        [HarmonyPrefix,HarmonyPatch(typeof(RewiredStandaloneInputModule),"IsKeyboardActive")]
        private static bool BoundInput(RewiredStandaloneInputModule __instance,ref bool __result)
        {
            if(!(__instance is T17RewiredStandaloneInputModule))return true;
            var events=__instance.GetComponent<T17EventSystem>();var gamer=events!=null?events.AssignedGamer:null;
            var input=gamer!=null?gamer.m_RewiredPlayer:null;if(input==null||T17DialogBoxManager.HasDialogsForGamer(gamer))return true;
            string context=BindingRuntime.Context(input);
            if(!BindingPolicy.Self(context)&&context!=BindingPolicy.InteractionContext)return true;
            var selected=events.currentSelectedGameObject;var field=selected!=null?selected.GetComponent<T17InputField>():null;
            if(field!=null&&field.isFocused)return true;
            // Raw Keyboard.GetAnyButton also fires for unbound physical keys.
            // Switch focus only when an enabled binding drives a UI action.
            __result=false;
            if(input.controllers.Keyboard==null||!input.controllers.Keyboard.GetAnyButton())return false;
            foreach(var map in input.controllers.maps.GetAllMaps())
            {
                if(!map.enabled||map.controllerType!=ControllerType.Keyboard)continue;
                foreach(var element in map.GetElementMaps())
                {
                    var action=ReInput.mapping.GetAction(element.actionId);if(action==null||!KeyboardFocusPolicy.UiAction(action.name,__instance.horizontalAxis,__instance.verticalAxis,__instance.submitButton,__instance.cancelButton))continue;
                    foreach(var source in input.GetCurrentInputSources(action.name))if(source.controllerType==ControllerType.Keyboard){__result=true;return false;}
                }
            }
            return false;
        }
    }
}
