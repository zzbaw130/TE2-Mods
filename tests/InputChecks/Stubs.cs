using System;
using System.Collections.Generic;
using System.Reflection;
namespace HarmonyLib {
 [AttributeUsage(AttributeTargets.Class|AttributeTargets.Method,AllowMultiple=true)]public class HarmonyPatch:Attribute {public HarmonyPatch(){}public HarmonyPatch(Type t,string n){}}
 public class HarmonyTranspiler:Attribute{}public class HarmonyPrefix:Attribute{}public class HarmonyPostfix:Attribute{}public class HarmonyTargetMethod:Attribute{}
 public class CodeInstruction {public System.Reflection.Emit.OpCode opcode;public object operand;public readonly List<System.Reflection.Emit.Label> labels=new List<System.Reflection.Emit.Label>();public readonly List<object> blocks=new List<object>();public CodeInstruction(System.Reflection.Emit.OpCode op){opcode=op;}}
 public static class AccessTools {public static MethodInfo Method(Type t,string n,Type[] types=null){return types==null?t.GetMethod(n,BindingFlags.Static|BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic):t.GetMethod(n,types);}public static FieldInfo Field(Type t,string n){return t.GetField(n,BindingFlags.Instance|BindingFlags.NonPublic|BindingFlags.Public);}}
}
namespace UnityEngine {
 public class MonoBehaviour {public GameObject gameObject;public T GetComponent<T>()where T:class{return gameObject.GetComponent<T>();}}
 public class GameObject {public bool activeInHierarchy=true;private readonly Dictionary<Type,object> components=new Dictionary<Type,object>();
 public T AddComponent<T>()where T:MonoBehaviour,new(){var v=new T();v.gameObject=this;components[typeof(T)]=v;return v;}
 public T GetComponent<T>()where T:class{object v;return components.TryGetValue(typeof(T),out v)?(T)v:null;}}
}
namespace UnityEngine.UI {public class InputField:UnityEngine.MonoBehaviour{public bool isFocused;}}
namespace Rewired {
 public enum ControllerType {Keyboard,Mouse,Joystick}
 public class InputAction {public string name;}
 public class ActionElementMap {public int actionId,id;}
 public class ControllerMap {
  private static int next;public int id=++next,categoryId=1,layoutId,controllerId;public ControllerType controllerType;public bool enabled;
  public readonly List<ActionElementMap> elements=new List<ActionElementMap>();
  public ControllerMap(){}public ControllerMap(ControllerMap m){categoryId=m.categoryId;layoutId=m.layoutId;controllerId=m.controllerId;controllerType=m.controllerType;foreach(var e in m.elements)elements.Add(new ActionElementMap{actionId=e.actionId,id=e.id});}
  public ActionElementMap[] GetElementMaps(){return elements.ToArray();}public bool DeleteElementMap(int id){return elements.RemoveAll(e=>e.id==id)>0;}
  public string ToXmlString(){throw new NotSupportedException();}public static ControllerMap CreateFromXml(ControllerType t,string x){throw new NotSupportedException();}
 }
 public class KeyboardMap:ControllerMap {public KeyboardMap(){}public KeyboardMap(KeyboardMap m):base(m){}}
 public class JoystickMap:ControllerMap {public JoystickMap(){controllerType=ControllerType.Joystick;}public JoystickMap(JoystickMap m):base(m){}}
 public class ControllerMapSaveData {public ControllerMap map;}
 public class Player {public bool buttonUp=true;public bool GetButtonUp(string action){return buttonUp;}public int id;public readonly ControllerHelper controllers=new ControllerHelper();
 public class ControllerHelper {public bool ContainsController(ControllerType t,int id){return true;}public readonly MapHelper maps=new MapHelper();public class MapHelper {
  public readonly List<ControllerMap> values=new List<ControllerMap>();
  public IEnumerable<ControllerMap> GetAllMapsInCategory(string c){return values;}
  public void AddMap(ControllerType t,int id,ControllerMap map,bool enabled){int i=values.FindIndex(v=>v.controllerType==t&&v.controllerId==id&&v.categoryId==map.categoryId&&v.layoutId==map.layoutId);map.enabled=enabled;if(i>=0)values[i]=map;else values.Add(map);}
 }}}
 public static class ReInput {public static readonly Mapping mapping=new Mapping();public class Mapping {public readonly Dictionary<int,InputAction> actions=new Dictionary<int,InputAction>();public InputAction GetAction(int id){InputAction a;return actions.TryGetValue(id,out a)?a:null;}}}
}
namespace Rewired.Integration.UnityUI {public class RewiredStandaloneInputModule:UnityEngine.MonoBehaviour{}}
public class T17EventSystem:UnityEngine.MonoBehaviour {
 public Gamer AssignedGamer;public UnityEngine.GameObject currentSelectedGameObject;
 public enum InputCateogryStates {Disabled,InGame,InGameMenu,InGamePaused,InGameMouseOnHUD,Dialogbox,InputField,InGameMainMap}
 public static readonly Dictionary<int,InputCateogryStates> states=new Dictionary<int,InputCateogryStates>();
 public static InputCateogryStates GetStateForRewiredPlayer(Rewired.Player p){InputCateogryStates s;return states.TryGetValue(p.id,out s)?s:InputCateogryStates.Disabled;}
}
class T17UserDataStore {private void SaveControllerMap(Rewired.Player player,Rewired.ControllerMapSaveData saveData){}}
public class Gamer {public enum CharacterSelectionStage{Other,EnabledInGame}public CharacterSelectionStage m_eCharacterSelectionStage=CharacterSelectionStage.EnabledInGame;public bool local=true,m_bIsInPlayerSelectMenu;public Player m_PlayerObject;public Rewired.Player m_RewiredPlayer;public bool IsLocal(){return local;}}
public class InGameRootMenu:UnityEngine.MonoBehaviour {public enum InGameMenuTypeToOpen{MainSelf,Desk,Npc}public InGameMenuTypeToOpen m_CurrentInGameMenuType;public T17EventSystem CachedEventSystem;public T17TabPanel m_MainTabPanel;}
public static class T17DialogBoxManager {public static bool Dialog;public static bool HasDialogsForGamer(Gamer g){return Dialog;}}
public class Character {}
public class NetView {public int viewID=1;}
public class ItemData {public int m_ItemDataID=1;public bool consumable=true;public bool IsConsumable(){return consumable;}}
public class Item {
 public NetView m_NetView=new NetView();public ItemData m_ItemData=new ItemData();public int ItemDataID{get{return m_ItemData.m_ItemDataID;}}
 public Character owner;public bool inUse,immediate=true,canUse=true;public int uses,ownerChanges;public Action effect;
 public bool IsInUse(){return inUse;}public bool IsImmediateUse(){return immediate;}public Character GetOwner(){return owner;}public void SetOwner(Character c){owner=c;ownerChanges++;}
 public bool CanUse(){return canUse;}public void Use(){uses++;if(effect!=null)effect();}
}
public class ItemContainer {public readonly List<Item> items=new List<Item>();public bool HasSpecificItem(int id){return items.Exists(i=>i.m_NetView.viewID==id);}}
public class Player:Character {
 public enum PlayerInputs{UseItem}public bool input=true,IsBrowsingPauseMenu,IsBrowsingMainMap;public Item held;public ItemContainer m_ItemContainer=new ItemContainer();
 private ItemData m_AllowedUsableItem=null;public void Allowed(ItemData d){m_AllowedUsableItem=d;}
 public Item GetEquippedItem(){return held;}public bool CheckInputEnabled(PlayerInputs i){return input;}
}
namespace TE2_Qol {internal static class Plugin {internal static readonly Logger Log=new Logger();internal class Logger{internal void LogError(string s){throw new Exception(s);}}}}


public class T17RewiredStandaloneInputModule:Rewired.Integration.UnityUI.RewiredStandaloneInputModule{}
public static class T17BlockKeyboardAutoFocus {public static bool Blocked;public static bool IsAutoFocusBlocked(){return Blocked;}}

public class BaseMenuBehaviour:UnityEngine.MonoBehaviour{}
public class CraftingMenu:BaseMenuBehaviour{}
public class T17TabPanel:UnityEngine.MonoBehaviour{public BaseMenuBehaviour[] m_MenuBodies;public int CurrentTabIndex;public Gamer CurrentGamer;}
namespace UnityEngine {public enum KeyCode{Tab}public static class Input{public static bool TabUp;public static bool GetKeyUp(KeyCode key){return TabUp;}}}
