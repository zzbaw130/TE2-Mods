using HarmonyLib;
using UnityEngine;
using UnityEngine.UI;
using PhotonHash=ExitGames.Client.Photon.Hashtable;

namespace TE2_Qol
{
    internal static class GamePause
    {
        private static readonly PauseState State=new PauseState();
        private static Room _room;
        private static int _host;
        private static bool _context,_online,_guest,_ownedScale,_focused=true,_leaving;
        private static float _previousScale=1f;
        private static string _observed;
        private static GUIStyle _label;
        internal static bool Active {get;private set;}
        private static bool InLevel()
        {
            var start=GlobalStart.GetInstance();
            return !_leaving&&start!=null&&start.GetMode()==GlobalStart.GLOBALSTART_MODE.IN_LEVEL;
        }
        private static Player LocalPlayer()
        {
            var players=Player.GetAllPlayers();
            for(int i=0;i<players.Count;i++)
            {var p=players[i];if(p!=null&&p.m_Gamer!=null&&p.m_Gamer.IsLocal()
                &&p.m_Gamer.m_eCharacterSelectionStage==Gamer.CharacterSelectionStage.EnabledInGame)return p;}
            return null;
        }
        internal static void Focus(bool focused){_focused=focused;}
        internal static void Tick()
        {
            var room=PhotonNetwork.room;bool online=room!=null&&!PhotonNetwork.offlineMode;
            int host=online&&PhotonNetwork.masterClient!=null?PhotonNetwork.masterClient.ID:0;
            bool guest=online&&!PhotonNetwork.isMasterClient;
            if(!_context||!object.ReferenceEquals(room,_room)||host!=_host||online!=_online||guest!=_guest)
            {
                Release();_context=true;_room=room;_host=host;_online=online;_guest=guest;_observed=null;
                State.Reset(host,guest);
                Publish();
            }
            if(_leaving)
            {
                var start=GlobalStart.GetInstance();
                if(start==null||start.GetMode()!=GlobalStart.GLOBALSTART_MODE.IN_LEVEL)_leaving=false;
            }
            if(online&&guest)
            {
                var value=room.CustomProperties[PauseState.Property] as string;
                if(value!=_observed){_observed=value;State.Accept(value);}
            }
            bool playing=InLevel();
            if(!playing&&!guest&&State.Set(false))Publish();
            bool requested=playing&&State.Paused;
            if(!requested)Release();
            else
            {
                // A joiner completes the native loading/init pipeline before freezing.
                // PhotonHandler.Update and its realtime send/dispatch queues keep running.
                var player=LocalPlayer();
                if(player!=null&&InGameMenuFlow.Instance!=null)Acquire();
            }
}
        internal static void RequestToggle()
        {
            if(!_context)Tick();
            if(!InLevel()||_guest||!_focused||Typing()||T17DialogBoxManager.HasAnyOpenDialogs()||LocalPlayer()==null||CutsceneManagerBase.IsACutscenePlaying())return;
            Toggle();
        }
        private static bool Typing()
        {
            var systems=T17EventSystemsManager.Instance;
            var player=LocalPlayer();
            var events=systems!=null&&player!=null?systems.GetEventSystemForGamer(player.m_Gamer):null;
            var selected=events!=null?events.currentSelectedGameObject:null;
            var field=selected!=null?selected.GetComponent<InputField>():null;
            return field!=null&&field.isFocused;
        }
        internal static void Toggle()
        {
            if(!State.Set(!State.Paused))return;
            Publish();
            if(State.Paused){if(LocalPlayer()!=null)Acquire();}
            else Release();
        }
        private static void Publish()
        {
            if(!_online||_guest||_room==null)return;
            string value=State.Encode();
            if(!object.Equals(_room.CustomProperties[PauseState.Property],value))
                _room.SetCustomProperties(new PhotonHash{{PauseState.Property,value}},null,false);
        }
        private static void Acquire()
        {
            if(!_ownedScale){_previousScale=Time.timeScale;_ownedScale=true;}
            Active=true;
            Enforce();
        }
        internal static void Enforce(){if(Active&&InLevel())Time.timeScale=0f;}
        internal static float MapDeltaTime(){return Active?Time.unscaledDeltaTime:UpdateManager.deltaTime;}
        private static void Release()
        {
            bool owned=_ownedScale;_ownedScale=false;Active=false;
            if(owned)
            {
                // The shortcut never owns a menu. Existing settings, maps and
                // native singleplayer pause menus keep their normal lifetime.
                var native=InGameMenuFlow.Instance!=null?PauseMenu.GetOpenPauseMenuInstance():null;
                Time.timeScale=native!=null&&!_online?0f:(_previousScale>0f?_previousScale:1f);
            }
        }
        internal static void Leaving()
        {
            _leaving=true;if(!_guest&&State.Set(false))Publish();
            // Native exit handles its own menus/snapshots.
            Release();
        }
        internal static void Shutdown(){if(!_guest&&State.Set(false))Publish();Release();}
        internal static void Draw()
        {
            if(!Active)return;
            if(_label==null)_label=new GUIStyle(GUI.skin.box){alignment=TextAnchor.MiddleCenter,wordWrap=true};
            _label.fontSize=Mathf.Max(14,Mathf.RoundToInt(Screen.height*.025f));
            string text=_guest?"房主已暂停游戏 · 等待房主继续":"游戏已暂停 · 再按暂停键恢复 · Esc打开菜单";
            GUI.Box(new Rect(Screen.width*.2f,Screen.height*.025f,Screen.width*.6f,Screen.height*.07f),text,_label);
        }
    }
    internal static class GamePausePatches
    {
        [HarmonyPostfix,HarmonyPatch(typeof(PauseMenu),"ResumeGame")]
        private static void Resume(){GamePause.Enforce();}
        [HarmonyPrefix,HarmonyPatch(typeof(PauseMenu),"DoExit")]
        private static void Exit(){GamePause.Leaving();}
        [HarmonyPrefix,HarmonyPatch(typeof(GlobalStart),"EndLevel")]
        private static void EndLevel(){GamePause.Leaving();}
        [HarmonyPostfix,HarmonyPatch(typeof(PauseMenu),"ShowPauseMenu")]
        private static void Show(){GamePause.Enforce();}
    }
}
