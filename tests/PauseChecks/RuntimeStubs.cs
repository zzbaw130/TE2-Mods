using System;
using System.Collections.Generic;
namespace BepInEx.Configuration {class KeyboardShortcut {internal bool Down;public UnityEngine.KeyCode MainKey=UnityEngine.KeyCode.F9;public UnityEngine.KeyCode[] Modifiers=new UnityEngine.KeyCode[0];} class Entry<T>{public T Value;}}
namespace HarmonyLib {
 [AttributeUsage(AttributeTargets.Method)]class HarmonyPrefix:Attribute{} [AttributeUsage(AttributeTargets.Method)]class HarmonyPostfix:Attribute{}
 [AttributeUsage(AttributeTargets.Method)]class HarmonyPatch:Attribute{public HarmonyPatch(Type t,string s){}}
}
namespace UnityEngine {
 enum KeyCode{None,F9,LeftControl}
 static class Input {public static bool ModifierHeld;public static bool GetKeyDown(KeyCode key){bool down=TE2_Qol.Plugin.PauseShortcut.Value.Down;TE2_Qol.Plugin.PauseShortcut.Value.Down=false;return down;}public static bool GetKey(KeyCode key){return ModifierHeld;}}
 class GameObject {public bool activeInHierarchy;public T GetComponent<T>() where T:class{return this as T;}}
 static class Time {public static float timeScale=1,unscaledDeltaTime=.02f;}
 enum TextAnchor{MiddleCenter} class GUIStyle{public GUIStyle(object o){} public TextAnchor alignment;public bool wordWrap;public int fontSize;}
 class Skin{public object box;}
 static class GUI{public static Skin skin=new Skin();public static void Box(Rect r,string s,GUIStyle style){}}
 struct Rect{public Rect(float a,float b,float c,float d){}}
 static class Screen{public static int width=1920,height=1080;}
 static class Mathf{public static int Max(int a,int b){return Math.Max(a,b);}public static int RoundToInt(float f){return (int)Math.Round(f);}}
}
namespace UnityEngine.UI{class InputField{public bool isFocused;}}
namespace UnityEngine.EventSystems{class EventSystem{public UnityEngine.GameObject currentSelectedGameObject;}}
namespace ExitGames.Client.Photon {class Hashtable:Dictionary<object,object>{public new object this[object k]{get{object v;return TryGetValue(k,out v)?v:null;}set{base[k]=value;}}}}
class Room{public ExitGames.Client.Photon.Hashtable CustomProperties=new ExitGames.Client.Photon.Hashtable();public int Writes;public void SetCustomProperties(ExitGames.Client.Photon.Hashtable h,object expected,bool web){Writes++;foreach(var p in h)CustomProperties[p.Key]=p.Value;}}
class PhotonPlayer{public int ID;}
static class PhotonNetwork{public static Room room;public static bool offlineMode=true,isMasterClient=true;public static PhotonPlayer masterClient;}
class GlobalStart{public enum GLOBALSTART_MODE{IN_LEVEL,FRONTEND,LOADING}public GLOBALSTART_MODE Mode=GLOBALSTART_MODE.IN_LEVEL;public static GlobalStart Instance=new GlobalStart();public static GlobalStart GetInstance(){return Instance;}public GLOBALSTART_MODE GetMode(){return Mode;}}
class Gamer{public enum CharacterSelectionStage{EnabledInGame,Loading}public CharacterSelectionStage m_eCharacterSelectionStage;public bool IsLocal(){return true;}}
class Player{public Gamer m_Gamer=new Gamer();public static List<Player> All=new List<Player>();public static List<Player> GetAllPlayers(){return All;}}
class T17EventSystemsManager{public static T17EventSystemsManager Instance;public UnityEngine.EventSystems.EventSystem GetEventSystemForGamer(Gamer g){return null;}}
class CutsceneManagerBase{public static bool Playing;public static bool IsACutscenePlaying(){return Playing;}}
class T17DialogBoxManager{public static bool Open;public static bool HasAnyOpenDialogs(){return Open;}}
class Button{public bool interactable=true;}
class PauseMenu{
 public UnityEngine.GameObject gameObject=new UnityEngine.GameObject();public Button m_ResumeButton=new Button();public static PauseMenu Current;public int Resumes;public bool Settings,SaveSlots;
 public bool IsSettingsMenuOpen(){return Settings;}public bool IsSaveSlotMenuOpen(){return SaveSlots;}
 public static PauseMenu GetOpenPauseMenuInstance(){return Current!=null&&Current.gameObject.activeInHierarchy?Current:null;}
 public void ResumeGame(){Resumes++;gameObject.activeInHierarchy=false;UnityEngine.Time.timeScale=1;TE2_Qol.GamePause.Enforce();}
}
class InGameMenuFlow{
 public static InGameMenuFlow Instance=new InGameMenuFlow();public int Opens;
 public void OpenPauseMenu(Player p){Opens++;PauseMenu.Current=new PauseMenu();PauseMenu.Current.gameObject.activeInHierarchy=true;if(PhotonNetwork.offlineMode)UnityEngine.Time.timeScale=0;}
}
namespace TE2_Qol{static class Plugin{internal static BepInEx.Configuration.Entry<BepInEx.Configuration.KeyboardShortcut> PauseShortcut=new BepInEx.Configuration.Entry<BepInEx.Configuration.KeyboardShortcut>{Value=new BepInEx.Configuration.KeyboardShortcut()};}}

static class UpdateManager {public static float deltaTime=.01f;}
