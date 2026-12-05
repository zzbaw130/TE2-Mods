using System;using System.Collections.Generic;using System.Linq;using System.Reflection;
namespace UnityEngine {
 public enum KeyCode {None=0,Escape=27,Backspace=8,C=99,H=104,J=106,X=120,V=118,Space=32,Z=122,A=97,D=100,S=115,W=119,Q=113,E=101,R=114,G=103,Tab=9,PageUp=280,PageDown=281,LeftShift=304,RightShift=303,LeftControl=306,RightControl=305,LeftAlt=308,RightAlt=307,LeftCommand=310,RightCommand=309,Mouse0=323,Mouse1,Mouse2,Mouse3,Mouse4,Mouse5,Mouse6,JoystickButton0=330,Joystick1Button0=350}
 public static class Input {public static bool anyKey=>Keys.Count>0;public static Vector2 mouseScrollDelta;public static HashSet<KeyCode> Keys=new HashSet<KeyCode>();public static bool GetKey(KeyCode k){return Keys.Contains(k);}public static bool GetKeyDown(KeyCode k){return GetKey(k);}public static bool GetKeyUp(KeyCode k){return false;}}
 public static class Time {public static int frameCount;}
 public struct Vector2 {public float x,y;public Vector2(float x,float y){this.x=x;this.y=y;}}
 public partial class GameObject {public bool activeInHierarchy=true;}
}
namespace BepInEx.Configuration {
 public class ConfigEntry<T>{public T Value;public ConfigEntry(T v){Value=v;}}
 public class ConfigFile {public string ConfigFilePath;public bool SaveOnConfigSet;public int Saved;private readonly Dictionary<string,object> entries=new Dictionary<string,object>();public ConfigEntry<T> Bind<T>(string section,string key,T value,string help){string id=section+"/"+key;if(!entries.TryGetValue(id,out var entry)){entry=new ConfigEntry<T>(value);entries.Add(id,entry);}return (ConfigEntry<T>)entry;}public void Save(){Saved++;}}
}
namespace HarmonyLib {
 [AttributeUsage(AttributeTargets.Class|AttributeTargets.Method,AllowMultiple=true)]public class HarmonyPatch:Attribute {public HarmonyPatch(){}public HarmonyPatch(Type t,string n){}}
 public class HarmonyPrefix:Attribute{}public class HarmonyPostfix:Attribute{}public class HarmonyFinalizer:Attribute{}public class HarmonyTargetMethod:Attribute{}public class HarmonyTargetMethods:Attribute{}
 public static class AccessTools {public static PropertyInfo Property(Type t,string n){return t.GetProperty(n);}public static FieldInfo Field(Type t,string n){return t.GetField(n,BindingFlags.Static|BindingFlags.Public|BindingFlags.NonPublic);}}
}
namespace Rewired {
 public enum ControllerType{Keyboard,Mouse,Joystick}public enum Pole{Positive,Negative}public enum AxisRange{Positive,Full,Negative}public enum InputActionType{Button,Axis}public enum ControllerElementType{Button,Axis}
 [Flags] public enum ModifierKeyFlags{None=0,LeftControl=1,RightControl=2,LeftAlt=4,RightAlt=8,LeftShift=16,RightShift=32,LeftCommand=64,RightCommand=128}
 public class ControllerElementIdentifier{public int id;public string name;}
 public class Controller {public int id;public string name,hardwareIdentifier;public ControllerType type;public readonly HashSet<int> Held=new HashSet<int>(),Down=new HashSet<int>();public bool GetButton(int i){return Held.Contains(i);}public bool GetButtonDown(int i){return Down.Contains(i);}}
 public class ControllerWithAxes:Controller {public float Axis;public IList<ControllerElementIdentifier> ButtonElementIdentifiers=new List<ControllerElementIdentifier>(),AxisElementIdentifiers=new List<ControllerElementIdentifier>();public float GetAxisRawById(int i){return Axis;}}
 public class Keyboard:Controller {public static ModifierKeyFlags KeyCodeToModifierKeyFlags(UnityEngine.KeyCode k){return (ModifierKeyFlags)Enum.Parse(typeof(ModifierKeyFlags),k.ToString());}}
 public class Mouse:ControllerWithAxes {public Mouse(){type=ControllerType.Mouse;ButtonElementIdentifiers=Enumerable.Range(0,7).Select(i=>new ControllerElementIdentifier{id=10+i}).ToList();}}
 public struct ControllerPollingInfo {public bool success;public int controllerId,elementIdentifierId;public ControllerType controllerType;public ControllerElementType elementType;public Pole axisPole;}
 public class Joystick:ControllerWithAxes {public Guid hardwareTypeGuid;public ControllerPollingInfo Active;public List<ControllerPollingInfo> Presses=new List<ControllerPollingInfo>();public Joystick(){type=ControllerType.Joystick;}public ControllerPollingInfo PollForFirstElement(){return Active;}public IEnumerable<ControllerPollingInfo> PollForAllElementsDown(){return Presses;}}
 public class InputAction {public int id;public string name;public InputActionType type;}
 public class InputMapCategory {public int id;public string name;}
 public struct ElementAssignment {public ControllerType Controller;public ControllerElementType Type;public int Element,Action;public UnityEngine.KeyCode Key;public ModifierKeyFlags Modifiers;public Pole Pole;public AxisRange Range;public bool Invert;public ElementAssignment(ControllerType c,ControllerElementType t,int e,AxisRange r,UnityEngine.KeyCode k,ModifierKeyFlags m,int a,Pole p,bool invert,int id){Controller=c;Type=t;Element=e;Action=a;Key=k;Modifiers=m;Pole=p;Range=r;Invert=invert;}}
 public class ActionElementMap {static int seq;public int id=++seq,actionId,elementIdentifierId,elementIndex;public Pole axisContribution;public ControllerElementType elementType;public AxisRange axisRange;public bool invert;public string elementIdentifierName;public UnityEngine.KeyCode keyCode;public ModifierKeyFlags modifierKeyFlags;public ActionElementMap(){}public ActionElementMap(ActionElementMap m){actionId=m.actionId;elementIdentifierId=m.elementIdentifierId;elementIndex=m.elementIndex;axisContribution=m.axisContribution;elementType=m.elementType;keyCode=m.keyCode;modifierKeyFlags=m.modifierKeyFlags;axisRange=m.axisRange;invert=m.invert;}public ActionElementMap Copy(){return new ActionElementMap(this);}}
 public class ControllerMap {
  static int seq;static Dictionary<string,ControllerMap> Xml=new Dictionary<string,ControllerMap>();public int id=++seq;public int categoryId{get;internal set;}public int layoutId{get;internal set;}public int controllerId;public ControllerType controllerType{get;internal set;}public bool enabled=true;public List<ActionElementMap> Elements=new List<ActionElementMap>();
  protected void CopyFrom(ControllerMap m){categoryId=m.categoryId;layoutId=m.layoutId;controllerId=m.controllerId;controllerType=m.controllerType;enabled=m.enabled;Elements=m.Elements.Select(e=>e.Copy()).ToList();}
  public virtual ActionElementMap[] GetElementMaps(){return Elements.ToArray();}public virtual bool ContainsAction(int a){return Elements.Any(e=>e.actionId==a);}public virtual bool DeleteElementMap(int id){return Elements.RemoveAll(e=>e.id==id)>0;}
  public bool CreateElementMap(ElementAssignment a){var element=new ActionElementMap{actionId=a.Action,elementType=a.Type,elementIdentifierId=a.Element,elementIndex=controllerType==ControllerType.Mouse?a.Element-10:0,keyCode=a.Key,modifierKeyFlags=a.Modifiers,axisContribution=a.Pole,axisRange=a.Range,invert=a.Invert};if(a.Type==ControllerElementType.Axis&&this is ControllerMapWithAxes axes)axes.AxisMaps.Add(element);else Elements.Add(element);return true;}
  public string ToXmlString(){string key=id.ToString();Xml[key]=this;return key;}public static ControllerMap CreateFromXml(ControllerType type,string text){ControllerMap map=type==ControllerType.Keyboard?(ControllerMap)new KeyboardMap():new MouseMap();map.CopyFrom(Xml[text]);return map;}
 }
 public class KeyboardMap:ControllerMap{public KeyboardMap(){controllerType=ControllerType.Keyboard;}public KeyboardMap(KeyboardMap m){CopyFrom(m);}}
 public class ControllerMapWithAxes:ControllerMap{private List<ActionElementMap> axisMaps=new List<ActionElementMap>();public IList<ActionElementMap> AxisMaps{get{return axisMaps;}}public override ActionElementMap[] GetElementMaps(){return base.GetElementMaps().Concat(axisMaps).ToArray();}public override bool ContainsAction(int a){return base.ContainsAction(a)||axisMaps.Any(e=>e.actionId==a);}public override bool DeleteElementMap(int id){return base.DeleteElementMap(id)||axisMaps.RemoveAll(e=>e.id==id)>0;}}public class MouseMap:ControllerMapWithAxes{public MouseMap(){}public MouseMap(MouseMap map){CopyFrom(map);}}
 public class ControllerMapSaveData{public ControllerMap map;}
 public class JoystickMap:ControllerMapWithAxes {public JoystickMap(){controllerType=ControllerType.Joystick;}public JoystickMap(JoystickMap map){CopyFrom(map);}}
 public class Maps {
  public List<ControllerMap> All=new List<ControllerMap>();public int Adds;public IEnumerable<ControllerMap> GetAllMaps(){return All.ToArray();}
  public void AddMap(ControllerType t,int id,ControllerMap map,bool enabled){if(t==ControllerType.Keyboard&&!(map is KeyboardMap)||t==ControllerType.Mouse&&!(map is MouseMap))throw new ArgumentNullException("native map cast");Adds++;All.RemoveAll(m=>m.categoryId==map.categoryId&&m.layoutId==map.layoutId&&m.controllerType==t&&m.controllerId==id);map.controllerId=id;map.enabled=enabled;All.Add(map);}
  public void RemoveMap(ControllerType t,int c,int id){All.RemoveAll(m=>m.controllerType==t&&m.controllerId==c&&m.id==id);}
 }
 public class Controllers {public Maps maps=new Maps();public Keyboard Keyboard=new Keyboard();public Mouse Mouse=new Mouse();public List<Joystick> Joysticks=new List<Joystick>();public int joystickCount=>Joysticks.Count;public bool hasMouse=true,hasKeyboard=true;public Controller Last;public Controller GetLastActiveController()=>Last;public bool ContainsController(ControllerType t,int id){return t==ControllerType.Joystick?Joysticks.Any(j=>j.id==id):t==ControllerType.Keyboard?hasKeyboard:hasMouse;}}
 public class InputActionSourceData {public Controller controller;public ControllerType controllerType;public ControllerMap controllerMap;public ActionElementMap actionElementMap;public string elementIdentifierName;}
 public class Player {public int id;public string name="Player";public Controllers controllers=new Controllers();public readonly Dictionary<string,List<InputActionSourceData>> Sources=new Dictionary<string,List<InputActionSourceData>>();public bool ActionHeld;public bool GetButton(string action){return ActionHeld;}public IList<InputActionSourceData> GetCurrentInputSources(string action){List<InputActionSourceData> sources;return Sources.TryGetValue(action,out sources)?sources:new List<InputActionSourceData>();}}
 public class Mapping {public Dictionary<string,ControllerMap> Factories=new Dictionary<string,ControllerMap>();public List<InputAction> Actions=new List<InputAction>();public List<InputMapCategory> Categories=new List<InputMapCategory>();public InputAction GetAction(int id){return Actions.FirstOrDefault(a=>a.id==id);}public InputMapCategory GetMapCategory(int id){return Categories.Find(c=>c.id==id);}public ControllerMap GetControllerMapInstance(Controller c,int category,int layout){Factories.TryGetValue(c.id+"/"+category+"/"+layout,out var map);return map;}}
 public class ControllerHelper {public Keyboard Keyboard=new Keyboard();public Mouse Mouse=new Mouse();public List<Joystick> Joysticks=new List<Joystick>();public Joystick GetJoystick(int id)=>Joysticks.Find(j=>j.id==id);}
 public static class ReInput {public static bool isReady=true;public static Mapping mapping=new Mapping();public static ControllerHelper controllers=new ControllerHelper();}
}
public class Gamer {public static List<Gamer> Local=new List<Gamer>();public Rewired.Player m_RewiredPlayer;public bool IsLocal(){return true;}public static IEnumerable<Gamer> GetLocalGamers(){return Local;}}
public class Player {public Gamer m_Gamer;}
public class Page {public T GetComponent<T>() where T:new(){return new T();}}
public class CraftingMenu:Page{}public class JournalMenu:Page{}public class CharacterMenu:Page{}
public class InGameRootMenu {public enum InGameMenuTypeToOpen{MainSelf,Desk,Inmate}public InGameMenuTypeToOpen m_CurrentInGameMenuType;public UnityEngine.GameObject gameObject=new UnityEngine.GameObject();public Page Current=new CraftingMenu();public Page GetCurrentOpenMenu(){return Current;}}
public class T17EventSystem {public enum InputCateogryStates{Disabled,MainFrontend,Frontend,InGame,InGameMouseOnHUD,InGameMenu,InGamePaused,InGameMainMap,Dialogbox,MiniGames,InputField,PlayerSelect,Assignment,LevelEditor,Cutscenes}public static InputCateogryStates State;public UnityEngine.GameObject currentSelectedGameObject;public int SelectionCalls;public void SetSelectedGameObject(UnityEngine.GameObject go){SelectionCalls++;currentSelectedGameObject=go;}public Gamer AssignedGamer;public static InputCateogryStates GetStateForRewiredPlayer(Rewired.Player input){return State;}}
public class T17TabPanel {public Gamer CurrentGamer;}
public class T17RewiredStandaloneInputModule {public static void ForceTextRefresh(){}public T GetComponent<T>() where T:new(){return new T();}}
public static class Localization {private static string m_LastTranslatedInput;public static void SetCache(string value){m_LastTranslatedInput=value;}public static string Cache(){return m_LastTranslatedInput;}public static string GetPCInputTranslation(string s){return s;}}
namespace TE2_ModMenu {
 internal static class KeyboardRuntime {public static bool Focused=true;public static LogSink Log=new LogSink();}internal class LogSink {public void LogError(object s){throw new Exception(s.ToString());}}

 internal static class BindingEditor {internal static bool ApplicableUnbound(string c,string category,string action){return TE2_ModMenu.BindingPolicy.OfferUnbound(c,category,action);}}
}
