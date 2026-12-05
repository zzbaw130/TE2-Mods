using System.Reflection;
using System.Reflection.Emit;
using UnityEngine;
namespace UnityEngine {
 public class Object {}
 public class Component:Object {public GameObject gameObject;public Transform transform=>gameObject.transform;public T GetComponent<T>() where T:class=>gameObject.GetComponent<T>();public T GetComponentInParent<T>() where T:class=>gameObject.GetComponent<T>();}
 public class MonoBehaviour:Component {}
 public class Transform:Component {}
 public class RectTransform:Transform {public Vector2 Point;}
 public class GameObject:Object {public bool activeInHierarchy=true;public RectTransform transform;private List<Component> components=new();public GameObject(){transform=new RectTransform{gameObject=this};}public T GetComponent<T>() where T:class=>components.OfType<T>().FirstOrDefault();public T GetComponentInParent<T>() where T:class=>GetComponent<T>();public T AddComponent<T>() where T:Component,new(){var c=new T{gameObject=this};components.Add(c);return c;}}
 public struct Vector2 {public float x,y;public Vector2(float x,float y){this.x=x;this.y=y;}public static Vector2 operator-(Vector2 a,Vector2 b)=>new(a.x-b.x,a.y-b.y);}
 public struct Rect {public Vector2 center;}
 public static class Mathf {public static float Abs(float v)=>Math.Abs(v);public static float Max(float a,float b)=>Math.Max(a,b);}
 public static class Time {public static int frameCount;public static float unscaledTime;}
}
namespace Rewired {public class Player {public bool Controller=true;public TE2_ModMenu.InputPage Page;public GameObject Target;public Vector2 Stick,LeftStick;public Dictionary<string,TE2_ModMenu.InputActionState> Keys=new();public float GetAxis(string a)=>a.StartsWith("Move_")?(a.EndsWith("Horizontal")?LeftStick.x:LeftStick.y):(a.EndsWith("Horizontal")?Stick.x:Stick.y);public bool GetButton(string a)=>Keys.GetValueOrDefault(a).Held;public bool GetButtonDown(string a)=>Keys.GetValueOrDefault(a).Down;public bool GetButtonUp(string a)=>Keys.GetValueOrDefault(a).Up;}}
namespace TE2_ModMenu {
 public static class InputApi {public static bool IsController(Rewired.Player p)=>p.Controller;public static bool IsContext(Rewired.Player p,InputPage page)=>p.Page==page;public static InputActionState Read(Rewired.Player p,string owner,string action)=>p.Keys.GetValueOrDefault(action);public static GameObject GetUiTarget(Rewired.Player p)=>p.Target;public static Vector2 ReadRightStick(Rewired.Player p)=>p.Stick;}
}
public class Player:MonoBehaviour {
 public Gamer m_Gamer;public bool m_bInventoryRequested;
 public bool ProcessShowSelfMenu()=>true;public bool ProcessShowMap()=>true;public bool ProcessShowPauseMenu()=>true;public bool ProcessAttack()=>true;public bool ProcessPickUpItem()=>true;public bool ProcessTransition()=>true;public bool ProcessPickUpTileCover()=>true;public bool ProcessStopInteraction()=>true;public bool ProcessCharacterTargetting()=>true;public bool ProcessTagTile()=>true;public bool ProcessShowNamePlates()=>true;public bool ProcessCloseContainer()=>true;
}
public class Gamer {public Rewired.Player m_RewiredPlayer;public bool IsLocal()=>true;}
public class ContentImage {public object sprite;public GameObject gameObject=new();}
public class InventoryItem:MonoBehaviour {public ContentImage m_ContentObject;public ItemData Item;public int LinkedItemDataID=-1;public object InteractableElement;public ItemData GetItemDataForItem()=>Item;}
public class ItemData {public string Name;}
public class ItemManager {public static ItemManager Instance=new();public Dictionary<int,ItemData> Items=new();public static ItemManager GetInstance()=>Instance;public ItemData GetItemDataWithID(int id)=>Items.GetValueOrDefault(id);}
public class CraftingMenu {public Player CurrentGamePlayer;}
public class CraftingTooltip {public class Bar {public float value;}public Bar m_HoldToCraftBar;}
public class InGameRootMenu:MonoBehaviour {public BaseMenuBehaviour Page=new();public BaseMenuBehaviour GetCurrentOpenMenu()=>Page;}
public class BaseMenuBehaviour {public virtual void Update(){}}
public static class T17DialogBoxManager {public static bool Dialog;public static bool HasDialogsForGamer(Gamer g)=>Dialog;}
namespace HarmonyLib {
 [AttributeUsage(AttributeTargets.All,AllowMultiple=true)]public class HarmonyPatch:Attribute {public HarmonyPatch(Type type,string name){}}
 public class HarmonyTargetMethods:Attribute {} public class HarmonyPrefix:Attribute {} public class HarmonyTranspiler:Attribute {}
 public class CodeInstruction {public OpCode opcode;public object operand;}
 public static class AccessTools {public static MethodInfo Method(Type t,string name,Type[] args=null)=>args==null?t.GetMethod(name,BindingFlags.Static|BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic):t.GetMethod(name,args);}
 public class Traverse {private object target;private string field;public static Traverse Create(object o)=>new(){target=o};public Traverse Method(string name,params object[] args)=>this;public Traverse Field(string name){field=name;return this;}public void SetValue(object value){target?.GetType().GetField(field,BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic)?.SetValue(target,value);}public T GetValue<T>()=>default;public object GetValue()=>null;}
}
namespace TE2_Qol {
 internal static class HudControllerBrowser {internal static bool HudActive;internal static bool BlocksWorld(Player p)=>TooltipControllerBrowser.Blocks(p)||HudActive&&p!=null&&p.m_Gamer.m_RewiredPlayer.Controller;}
 internal static class Plugin {internal static bool Focused=true;internal const string Id="fixture";internal static Logger Log=new();internal class Logger {internal void LogError(string message)=>throw new Exception(message);}}
 internal static class NativeInventoryPanels {internal static Rect BoundsIn(RectTransform space,RectTransform card)=>new(){center=card.Point};}
 internal class ItemTooltipCard:MonoBehaviour {internal ItemData Item;internal bool Selected;internal ItemTooltipDetails Next;internal void SelectController(bool selected)=>Selected=selected;}
 internal class ItemTooltipDetails:MonoBehaviour {
  internal static Dictionary<InventoryItem,ItemTooltipDetails> Roots=new();internal Gamer TrackingGamer {get;set;}internal ItemData TrackingItem;internal ItemTooltipDetails ControllerChild;internal bool ControllerPinned;internal int Reveals,Closes;internal List<ItemTooltipCard> Cards=new();
  internal static ItemTooltipDetails ControllerRoot(InventoryItem slot)=>Roots.GetValueOrDefault(slot);
  internal void ControllerCards(List<ItemTooltipCard> result)=>result.AddRange(Cards);
  internal Vector2 ControllerPosition(ItemTooltipCard card)=>((RectTransform)card.transform).Point;
  internal void RevealControllerCard(ItemTooltipCard card)=>Reveals++;
  internal void OpenChild(ItemTooltipCard card){if(ControllerChild!=null&&ControllerChild==card.Next)return;ControllerCloseChild();ControllerChild=card.Next;if(ControllerChild!=null)ControllerChild.gameObject.activeInHierarchy=true;}
  internal void ControllerCloseChild(){Closes++;if(ControllerChild!=null){ControllerChild.ControllerPinned=false;ControllerChild.ControllerCloseChild();ControllerChild.gameObject.activeInHierarchy=false;}ControllerChild=null;}
 }
 internal class CraftIngredientNames:MonoBehaviour {
  internal static Dictionary<InventoryItem,CraftIngredientNames> Roots=new();internal Gamer TrackingGamer {get;set;}internal List<ItemTooltipCard> Cards=new();internal ItemTooltipDetails Child;internal RectTransform TooltipRect=>(RectTransform)transform;
  internal static CraftIngredientNames ControllerRoot(InventoryItem slot)=>Roots.GetValueOrDefault(slot);
  internal void ControllerCards(List<ItemTooltipCard> result)=>result.AddRange(Cards);
  internal ItemTooltipDetails OpenControllerChild(ItemTooltipCard card){if(Child!=null&&Child==card.Next)return Child;CloseControllerChild();Child=card.Next;if(Child!=null)Child.gameObject.activeInHierarchy=true;return Child;}
  internal void CloseControllerChild(){if(Child!=null){Child.ControllerPinned=false;Child.ControllerCloseChild();Child.gameObject.activeInHierarchy=false;}Child=null;}
 }
}
