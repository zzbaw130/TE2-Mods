using System;
using HarmonyLib;
using Rewired;
using UnityEngine;

namespace TE2_ModMenu
{
    public static class PromptApi
    {
        public static string Action(string pluginId,string actionId){return "[IN=mod:"+pluginId+"/"+ExternalBindings.Identifier(actionId)+"]";}
        public static string Native(string actionName){return "[IN="+actionName+"]";}
        /// <summary>One localized template. [ACTION=id] becomes the owner's logical action binding.</summary>
        public static void Bind(T17Text text,string pluginId,string textKey)
        {
            if(text==null)throw new ArgumentNullException("text");var view=text.GetComponent<InputPromptView>();if(view==null)view=text.gameObject.AddComponent<InputPromptView>();view.Bind(text,pluginId,textKey);
        }
        public static void SetText(T17Text text,string template){if(text==null)throw new ArgumentNullException("text");text.SetNonLocalizedText(template,true);}
        public static void Refresh(){BindingRuntime.RefreshPrompts();}
        internal static string Expand(string text,string owner)
        {
            int position=0;while((position=text.IndexOf("[ACTION=",position,StringComparison.Ordinal))>=0){int end=text.IndexOf(']',position);if(end<0)break;string id=text.Substring(position+8,end-position-8);string replacement=Action(owner,id);text=text.Substring(0,position)+replacement+text.Substring(end+1);position+=replacement.Length;}return text;
        }
        public static string GetBindingLabel(Rewired.Player player,string pluginId,string actionId)
        {
            var action=InputApi.Find(pluginId+"/"+actionId);if(action==null||!LifecycleControl.Enabled(action.OwnerId))return Unbound;
            var joystick=ControllerDevices.Current(player);if(joystick==null)return Label(action.Binding);return Label(joystick,InputApi.ControllerBinding(player,joystick,action));
        }
        internal static string Unbound {get{string name;return Localization.Get("Text.RewiredInput.None",out name,Localization.GameSupportedLanguages.Unset)?name:"—";}}
        internal static string Label(KeyBinding binding){return binding.Key==KeyCode.None?Unbound:binding.ToString();}
        internal static string Label(Joystick joystick,ControllerBinding binding)
        {
            if(!binding.Bound)return Unbound;var elements=binding.Type==ControllerElementType.Button?joystick.ButtonElementIdentifiers:joystick.AxisElementIdentifiers;
            foreach(var element in elements)if(element.id==binding.Element)return element.name+(binding.Type==ControllerElementType.Axis?(binding.Range==AxisRange.Negative?" −":binding.Range==AxisRange.Positive?" +":binding.Invert?" ↔":""):"");
            return Unbound;
        }
    }
    internal sealed class InputPromptView:MonoBehaviour
    {
        private T17Text _text;private string _owner,_key;
        internal void Bind(T17Text text,string owner,string key){_text=text;_owner=owner;_key=key;Refresh();}
        private void Refresh(){if(_text!=null)_text.SetNonLocalizedText(PromptApi.Expand(LocalizationApi.GetText(_owner,_key),_owner),true);}
        private void OnEnable(){Localization.OnLanguageChanged+=Refresh;Refresh();}
        private void OnDisable(){Localization.OnLanguageChanged-=Refresh;}
    }
    internal static class ActionPromptPatches
    {
        [ThreadStatic] private static Rewired.Player _player;
        // Let the native parser visit every token in its original order. Rendering
        // custom icons ahead of native ones gives ImageData the wrong quad index.
        [HarmonyPrefix,HarmonyPatch(typeof(Localization),"CheckForInputActionMarkup")]
        private static void Begin(int playerID,out Rewired.Player __state)
        {
            __state=_player;_player=ReInput.isReady?ReInput.players.GetPlayer(playerID):null;
        }
        [HarmonyFinalizer,HarmonyPatch(typeof(Localization),"CheckForInputActionMarkup")]
        private static void End(Rewired.Player __state){_player=__state;}
        private static bool Custom(string token){return token!=null&&token.StartsWith("[IN=mod:",StringComparison.Ordinal)&&token.EndsWith("]",StringComparison.Ordinal);}
        private static ExternalBinding Action(string token)
        {var action=InputApi.Find(token.Substring(8,token.Length-9));return action!=null&&LifecycleControl.Enabled(action.OwnerId)?action:null;}
        [HarmonyPrefix,HarmonyPatch(typeof(Localization),"ProcessMatchedKBMString")]
        private static bool Keyboard(Rewired.Player player,string matchValue,ref string trans,string textColour,string prefix,string suffix)
        {
            if(!Custom(matchValue))return true;var action=Action(matchValue);
            string label=action!=null?PromptApi.Label(action.Binding):PromptApi.Unbound;
            trans=trans.Replace(matchValue,"<color=#"+textColour+">"+prefix+label+suffix+"</color>");return false;
        }
        [HarmonyPrefix,HarmonyPatch(typeof(Localization),"ProcessMatchedIconString")]
        private static bool Controller(string matchValue,ref string trans,int? imageSizeOverride,ref Func<string,Sprite> spriteDelegate,string prefx,string suffix)
        {
            if(!Custom(matchValue))return true;var action=Action(matchValue);Sprite sprite=null;string label=PromptApi.Unbound;
            var joystick=ControllerDevices.Current(_player);
            // This native path also handles controls explicitly forcing pad icons.
            if(joystick==null&&_player!=null&&_player.controllers.joystickCount>0)joystick=_player.controllers.Joysticks[0];
            if(action!=null&&joystick!=null){var binding=InputApi.ControllerBinding(_player,joystick,action);label=PromptApi.Label(joystick,binding);
                if(binding.Bound){var icon=TextIconManager.GetIconData(joystick.hardwareTypeGuid,binding.Element,binding.Range,imageSizeOverride);if(icon!=null)sprite=icon.Sprite;}}
            if(sprite==null){trans=trans.Replace(matchValue,prefx+"["+label+"]"+suffix);return false;}
            var resolved=sprite;spriteDelegate=delegate(string ignored){return resolved;};return true;
        }
    }
}
