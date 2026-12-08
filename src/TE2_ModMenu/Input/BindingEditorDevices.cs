using HarmonyLib;
using Rewired;
using UnityEngine;
using System.Collections.Generic;

namespace TE2_ModMenu
{
    internal sealed partial class BindingEditor
    {
        private readonly ControllerBindingEditor _controllerEditor=new ControllerBindingEditor();
        private readonly MenuFocusMemory _focusMemory=new MenuFocusMemory();
        private static readonly List<BindingEditor> ActiveEditors=new List<BindingEditor>();
        private Joystick _joystick;private Rewired.Player _devicePlayer;private bool _deviceInitialized;
        private readonly List<T17Button> _viewRows=new List<T17Button>();private int _deviceSwitchFrame=-1;
        private bool _unavailableFocus;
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
            return true;
        }
        private void Update()
        {
            _controllerEditor.Tick();
            if(_dialog!=null&&(_dialog.OnUpdate!=Poll||Time.frameCount>_frame+2&&!_dialog.IsActive))Close();
            DeviceTick();
        }
        private void OnEnable(){if(!ActiveEditors.Contains(this))ActiveEditors.Add(this);}
        internal static bool BeforeUi(T17RewiredStandaloneInputModule module)
        {
            bool blocked=InputAreas.Exclusive!=InputArea.None;
            var events=module.GetComponent<T17EventSystem>();
            foreach(var editor in ActiveEditors){
                if(editor._menu==null||events==null||editor._menu.CurrentGamer!=events.AssignedGamer)continue;
                editor._controllerEditor.PrepareUi();if(T17DialogBoxManager.HasDialogsForGamer(events.AssignedGamer))continue;
                var returned=editor._controllerEditor.TakeReturnFocus();
                if(editor._joystick!=null&&returned!=null&&returned.activeInHierarchy)MenuFocusMemory.Handoff(module,events,returned);
                if(blocked)continue;
                bool switched=editor.DeviceTick()||editor._deviceSwitchFrame==Time.frameCount;
                if(editor._joystick!=null&&events.currentSelectedGameObject==null){var target=editor._focusMemory.Last;if(target==null&&editor._viewRows.Count>0)target=editor._viewRows[0].gameObject;MenuFocusMemory.Handoff(module,events,target);}
                if(switched){
                        if(editor._joystick!=null)MenuFocusMemory.Handoff(module,events,events.currentSelectedGameObject);
                        if(editor._joystick!=null&&editor._unavailableFocus&&editor._devicePlayer.GetButtonDown("UI_Submit"))return false;
                    }
            }
            if(blocked)return false;
            ModMenuPage.PrepareController(module,events);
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
            return BindingEditor.BeforeUi(__instance);
        }
        [HarmonyPrefix,HarmonyPatch(typeof(BaseMenuBehaviour),"Update")]
        private static bool CaptureCancel(){return InputAreas.Exclusive==InputArea.None;}
    }
}
