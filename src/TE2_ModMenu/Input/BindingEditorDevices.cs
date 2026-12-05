using HarmonyLib;
using Rewired;
using UnityEngine;
using System.Collections.Generic;

namespace TE2_ModMenu
{
    internal sealed partial class BindingEditor
    {
        private readonly ControllerBindingEditor _controllerEditor=new ControllerBindingEditor();
        private static readonly List<BindingEditor> ActiveEditors=new List<BindingEditor>();
        private Joystick _joystick;private Rewired.Player _devicePlayer;private bool _deviceInitialized;
        private T17Button _firstRow;private int _deviceSwitchFrame=-1;
        private bool SelectDevice()
        {
            if(_menu==null||_menu.CurrentGamer==null||!ReInput.isReady)return false;
            var player=_menu.CurrentGamer.m_RewiredPlayer;if(player==null)return false;
            if(_controllerEditor.Open){if(ControllerDevices.Connected(player,_joystick))return false;_controllerEditor.Close();}
            if(_dialog!=null)return false;
            var next=ControllerDevices.Current(player);
            if(_deviceInitialized&&_devicePlayer==player&&next==_joystick)return false;
            _devicePlayer=player;_joystick=next;_deviceInitialized=true;_factoryMaps.Clear();_deviceSwitchFrame=Time.frameCount;return true;
        }
        internal bool DeviceTick()
        {
            if(!isActiveAndEnabled||_menu==null||!_menu.gameObject.activeInHierarchy||BindingCaptureLock.Blocked||T17DialogBoxManager.HasAnyOpenDialogs())return false;
            if(!SelectDevice())return false;
            Populate();
            if(_firstRow!=null){
                _menu.m_TopSelectable=_firstRow;
                if(_joystick!=null&&_menu.CachedEventSystem!=null){_menu.CachedEventSystem.SetSelectedGameObject(_firstRow.gameObject);_menu.m_DesktopPanelScrollView.ScrollToEntry(_firstRow.gameObject,true);}
            }
            return true;
        }
        private void Update()
        {
            _controllerEditor.Tick();
            if(_dialog!=null&&(_dialog.OnUpdate!=Poll||Time.frameCount>_frame+2&&!_dialog.IsActive))Close();
            DeviceTick();
        }
        private void OnEnable(){if(!ActiveEditors.Contains(this))ActiveEditors.Add(this);}
        internal static bool BeforeUi(T17EventSystem events)
        {
            if(BindingCaptureLock.Blocked)return false;
            foreach(var editor in ActiveEditors)
                if(editor._menu!=null&&events!=null&&editor._menu.CurrentGamer==events.AssignedGamer
                    &&(editor.DeviceTick()||editor._deviceSwitchFrame==Time.frameCount))return false;
            return true;
        }
    }

    internal static class ControllerControlsPatches
    {
        // A player without a mouse otherwise receives only the original static
        // controller diagram. All devices now use the same editable scroll list.
        [HarmonyPrefix,HarmonyPatch(typeof(OptionsControlsMenu),"ShowPCPanel")]
        private static bool UnifiedPanel(OptionsControlsMenu __instance)
        {AccessTools.Method(typeof(OptionsControlsMenu),"ShowDesktopPanel").Invoke(__instance,null);return false;}
        [HarmonyPrefix,HarmonyPatch(typeof(T17RewiredStandaloneInputModule),"Process")]
        private static bool CaptureUi(T17RewiredStandaloneInputModule __instance)
        {
            return BindingEditor.BeforeUi(__instance.GetComponent<T17EventSystem>());
        }
        [HarmonyPrefix,HarmonyPatch(typeof(BaseMenuBehaviour),"Update")]
        private static bool CaptureCancel(){return !BindingCaptureLock.Blocked;}
    }
}
