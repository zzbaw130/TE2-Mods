using System.Reflection;
using System.Reflection.Emit;
using UnityEngine;
namespace UnityEngine {
 public class Object {public string name="fixture";}
 public class Component:Object {public GameObject gameObject;public Transform transform=>gameObject.transform;public T GetComponent<T>() where T:class=>gameObject.GetComponent<T>();public T GetComponentInParent<T>() where T:class {for(var t=transform;t!=null;t=t.parent){var c=t.gameObject.GetComponent<T>();if(c!=null)return c;}return null;}public T[] GetComponentsInChildren<T>(bool all) where T:class=>gameObject.GetComponentsInChildren<T>(all);}
 public class MonoBehaviour:Component {public bool enabled=true;public bool isActiveAndEnabled=>enabled&&gameObject.activeInHierarchy;}
 public class Transform:Component {public Transform parent;public Vector3 position;}
 public class RectTransform:Transform {public Vector2 Point,anchorMin,anchorMax,pivot,sizeDelta,anchoredPosition;}
 public class GameObject:Object {public bool activeInHierarchy=true;public RectTransform transform;private List<Component> components=new();public List<GameObject> Children=new();public T[] GetComponentsInChildren<T>(bool all) where T:class=>components.OfType<T>().Concat(Children.SelectMany(c=>c.GetComponentsInChildren<T>(all))).ToArray();public GameObject(){transform=new RectTransform{gameObject=this};}public T GetComponent<T>() where T:class=>components.OfType<T>().FirstOrDefault();public T GetComponentInParent<T>() where T:class=>transform.GetComponentInParent<T>();public T AddComponent<T>() where T:Component,new(){var c=new T{gameObject=this};components.Add(c);return c;}}
 public struct Vector2 {public static Vector2 up=>new(0,1);public float sqrMagnitude=>x*x+y*y;public float x,y;public Vector2(float x,float y){this.x=x;this.y=y;}public static Vector2 operator-(Vector2 a,Vector2 b)=>new(a.x-b.x,a.y-b.y);}
 public struct Vector3 {}
 public class Camera {}
 public enum RenderMode {ScreenSpaceOverlay}
 public class Canvas:Component {public RenderMode renderMode;public Camera worldCamera;}
 public static class RectTransformUtility {public static bool RectangleContainsScreenPoint(RectTransform rect,Vector2 point,Camera camera)=>true;}
 public struct Rect {public Vector2 center;}
 public static class Mathf {public static float Abs(float v)=>Math.Abs(v);public static float Max(float a,float b)=>Math.Max(a,b);public static float Clamp01(float v)=>Math.Clamp(v,0,1);}
 public static class Time {public static int frameCount;public static float unscaledTime;public static float unscaledDeltaTime=.02f;}
}
namespace Rewired {public class Player {public Controllers controllers=new();public int id;public int FocusCount;public bool Controller=true;public TE2_ModMenu.InputPage Page;public GameObject Target;public Vector2 Stick,LeftStick;public Dictionary<string,TE2_ModMenu.InputActionState> Keys=new();public float GetAxis(string a)=>a.StartsWith("Move_")?(a.EndsWith("Horizontal")?LeftStick.x:LeftStick.y):(a.EndsWith("Horizontal")?Stick.x:Stick.y);public bool GetButton(string a)=>Keys.GetValueOrDefault(a).Held;public bool GetButtonDown(string a)=>Keys.GetValueOrDefault(a).Down;public bool GetButtonUp(string a)=>Keys.GetValueOrDefault(a).Up;}}
namespace TE2_ModMenu {
 [Flags]public enum InputUseScope {Any=0,World=1,InventoryHud=2,InventoryPanel=4,Menu=8,Map=16}
 [Flags]public enum InputArea {None=0,World=1,InventoryHud=2,SelfPanel=4,InteractionPanel=8,GameTooltip=16,SelfTooltip=32,InteractionTooltip=64,Map=128,Minigame=256,Pause=512,Menu=1024,InventoryPanel=12,ItemTooltip=112,All=2047}
 public static class InputApi {
 public static bool IsController(Rewired.Player p)=>p!=null&&p.Controller;
 public static bool IsArea(Rewired.Player p,InputArea area){if(p==null)return false;InputArea current=p.Target?.GetComponentInParent<TE2_Qol.ItemTooltipCard>()!=null?InputArea.GameTooltip:p.Page==InputPage.Map?InputArea.Map:p.Page==InputPage.Game?(p.Target?.GetComponentInParent<PlayerInventoryHUD>()!=null?InputArea.InventoryHud:InputArea.World):p.Page==InputPage.Self?InputArea.SelfPanel:InputArea.InteractionPanel;return (current&area)!=0;}
 public static bool IsArea(Player p,InputArea area)=>p!=null&&IsArea(p.m_Gamer?.m_RewiredPlayer,area);
 public static InputActionState ReadNative(Rewired.Player p,string action,InputArea area)=>IsArea(p,area)?p.Keys.GetValueOrDefault(action):default;
 public static bool Button(Rewired.Player p,string action,InputArea area)=>ReadNative(p,action,area).Held;
 public static bool ButtonDown(Rewired.Player p,string action,InputArea area)=>ReadNative(p,action,area).Down;
 public static bool ButtonUp(Rewired.Player p,string action,InputArea area)=>ReadNative(p,action,area).Up;
 public static bool IsContext(Rewired.Player p,InputPage page)=>p.Page==page;
 public static InputActionState Read(Rewired.Player p,string owner,string action)=>p.Keys.GetValueOrDefault(action);
 public static GameObject GetUiTarget(Rewired.Player p)=>p.Target;
 public static Vector2 ReadRightStick(Rewired.Player p,InputArea area)=>p.Stick;
 public static Vector2 ReadRightStick(Rewired.Player p)=>p.Stick;
 public static void FocusUi(Rewired.Player p,GameObject target){p.Target=target;p.FocusCount++;foreach(var e in T17EventSystem.All)if(e.Input==p)e.currentSelectedGameObject=target;}}

}
public class Player:MonoBehaviour {
 public PlayerInventoryHUD m_PlayerInventoryHUD;public ItemData m_AllowedUsableItem;public int m_PlayerCameraManagerBindingID;public float m_DropItemHoldTime=.5f;public bool Immobilized,Interacting;public int Dropped;public bool GetIsImmobilised()=>Immobilized;public bool IsInteracting()=>Interacting;public enum PlayerInputs {UseItem,DropItemHUD}
 public bool CheckInputEnabled(PlayerInputs p)=>true;public void DropEquipedItem(Vector3 p){Dropped++;}public void DropInventoryItem(Item i){Dropped++;}
 public TrackedUI GetMyTrackedUIElements()=>null;public void CombatBlock(bool value){}private bool ReturnFalseAndCheckInteractionInputProcessed()=>false;
 public Gamer m_Gamer;public bool m_bInventoryRequested,m_bPendingRequest,IsBrowsingPauseMenu,IsBrowsingMainMap;public ItemContainer m_ItemContainer=new();public Item Equipped;public Item GetEquippedItem()=>Equipped;
 public bool KnockedOut;public Item Outfit;public Item GetOutFit()=>Outfit;public bool GetIsKnockedOut()=>KnockedOut;
 public bool CanEquipItem(Item item)=>item!=Equipped&&(Equipped==null||!Equipped.Busy)&&(item==null||item.m_ItemData.m_CanBeEquiped);
 public bool SetEquippedItem(Item item,bool tellOthers,bool addOldToInventory,RPC_CallContexts context)
 {
  if(!CanEquipItem(item))return false;
  if(addOldToInventory&&Equipped!=null)m_ItemContainer.Items.Add(Equipped.m_NetView.viewID);
  Equipped=item;return true;
 }
 public bool SetOutFit(Item item,bool tellOthers,bool addOldToInventory,RPC_CallContexts context){Outfit=item;return true;}
 public bool ProcessShowSelfMenu()=>true;public bool ProcessShowMap()=>true;public bool ProcessShowPauseMenu()=>true;public bool ProcessAttack()=>true;public bool ProcessPickUpItem()=>true;public bool ProcessTransition()=>true;public bool ProcessPickUpTileCover()=>true;public bool ProcessStopInteraction()=>true;public bool ProcessCharacterTargetting()=>true;public bool ProcessTagTile()=>true;public bool ProcessShowNamePlates()=>true;public bool ProcessCloseContainer()=>true;
}
public class Gamer {public enum CharacterSelectionStage {EnabledInGame}public CharacterSelectionStage m_eCharacterSelectionStage;public bool m_bIsInPlayerSelectMenu;public Rewired.Player m_RewiredPlayer;public bool IsLocal()=>true;}
public class ContentImage {public object sprite;public GameObject gameObject=new();}
public class InventoryItem:MonoBehaviour {public ContentImage m_ContentObject;public ItemData Item;public int LinkedItemDataID=-1;public T17Button InteractableElement;public Item Linked;public Item GetLinkedItem()=>Linked;public ItemData GetItemDataForItem()=>Item;}
public enum RPC_CallContexts {Unknown}
public class ItemData {public int m_ItemDataID;public bool Consumable=true,m_CanBeEquiped=true;public bool IsConsumable()=>Consumable;public string Name;}
public class ItemManager {public static ItemManager Instance=new();public Dictionary<int,ItemData> Items=new();public static ItemManager GetInstance()=>Instance;public ItemData GetItemDataWithID(int id)=>Items.GetValueOrDefault(id);}
public class CraftingMenu {public Player CurrentGamePlayer;}
public class CraftingTooltip {public class Bar {public float value;}public Bar m_HoldToCraftBar;}
public class InGameRootMenu:MonoBehaviour {public BaseMenuBehaviour Page=new();public TabPanel m_MainTabPanel;public BaseMenuBehaviour GetCurrentOpenMenu()=>Page;}
public class BaseMenuBehaviour {public virtual void Update(){}}
public static class T17DialogBoxManager {public static bool Dialog;public static bool HasDialogsForGamer(Gamer g)=>Dialog;}
namespace HarmonyLib {
 [AttributeUsage(AttributeTargets.All,AllowMultiple=true)]public class HarmonyPatch:Attribute {public HarmonyPatch(Type type,string name){}}
 public class HarmonyTargetMethods:Attribute {} public class HarmonyPrefix:Attribute {} public class HarmonyTranspiler:Attribute {}
 public class CodeInstruction {public OpCode opcode;public object operand;}
 public static class AccessTools {public static FieldInfo Field(Type t,string name)=>t.GetField(name,BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic);public static MethodInfo Method(Type t,string name,Type[] args=null)=>args==null?t.GetMethod(name,BindingFlags.Static|BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic):t.GetMethod(name,args);}
 public class Traverse {private object target;private string field;public static Traverse Create(object o)=>new(){target=o};public Traverse Method(string name,params object[] args)=>this;public Traverse Field(string name){field=name;return this;}public void SetValue(object value){target?.GetType().GetField(field,BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic)?.SetValue(target,value);}public T GetValue<T>()=>default;public object GetValue()=>null;}
}
namespace TE2_Qol {
 internal static class HudControllerBrowser {internal static void Advance(Player p){}internal static bool HudActive;internal static bool Browsing(Player p)=>HudActive;internal static bool Cancelling(Player p)=>false;internal static bool BlocksWorld(Player p)=>TE2_ModMenu.InputApi.IsArea(p,TE2_ModMenu.InputArea.ItemTooltip)||HudActive&&p!=null&&p.m_Gamer.m_RewiredPlayer.Controller;}
 internal static class Plugin {internal static bool Focused=true;internal const string Id="fixture";internal static Logger Log=new();internal class Logger {internal List<string> Messages=new();internal void LogInfo(string message){Messages.Add(message);}internal void LogError(string message)=>throw new Exception(message);}}
 internal static class NativeInventoryPanels {internal static Rect BoundsIn(RectTransform space,RectTransform card)=>new(){center=card.Point};}
 internal class ItemTooltipCard:MonoBehaviour {internal ItemData Item;internal bool Selected;private GameObject focus;internal GameObject ControllerFocus{get {if(focus==null){focus=new GameObject();focus.transform.parent=transform;}return focus;}}internal ItemTooltipDetails Next;internal void SelectController(bool selected)=>Selected=selected;}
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
  internal static Dictionary<InventoryItem,CraftIngredientNames> Roots=new();internal bool ControllerPinned;internal Gamer TrackingGamer {get;set;}internal List<ItemTooltipCard> Cards=new();internal ItemTooltipDetails Child;internal RectTransform TooltipRect=>(RectTransform)transform;
  internal static CraftIngredientNames ControllerRoot(InventoryItem slot)=>Roots.GetValueOrDefault(slot);
  internal void ControllerCards(List<ItemTooltipCard> result)=>result.AddRange(Cards);
  internal ItemTooltipDetails OpenControllerChild(ItemTooltipCard card){if(Child!=null&&Child==card.Next)return Child;CloseControllerChild();Child=card.Next;if(Child!=null)Child.gameObject.activeInHierarchy=true;return Child;}
  internal void CloseControllerChild(){if(Child!=null){Child.ControllerPinned=false;Child.ControllerCloseChild();Child.gameObject.activeInHierarchy=false;}Child=null;}
 }
}

public class T17Button:UnityEngine.UI.Selectable {public bool m_bCanInteractWithMouse=true,PointerAccepted=true;}
public class PlayerInventoryMenu:UnityEngine.MonoBehaviour {public Gamer CurrentGamer;public T17EventSystem CachedEventSystem;public InventoryItem[] m_InventoryItems;}
public class DeskMenu:BaseMenuBehaviour {public DeskInfo Info;public bool Split,Hidden;public List<InventoryItem> Slots=new();public InventoryItem[] GetComponentsInChildren<T>(bool all)=>Slots.ToArray();}
public class DeskInfo {public Player m_Player;public ItemContainer m_MenuRepresentativeContainer;}
public class Item {public ItemData m_ItemData=new();public object OutfitData;public int ItemDataID=>m_ItemData.m_ItemDataID;public bool Busy,Immediate=true,Usable=true;public int Used;private Player owner;public bool IsInUse()=>Busy;public bool IsImmediateUse()=>Immediate;public Player GetOwner()=>owner;public void SetOwner(Player p){owner=p;}public bool CanUse()=>Usable;public void Use(){Used++;}public NetView m_NetView=new();}
public class NetView {public int viewID;}
public class ItemContainer {public HashSet<int> Items=new(),Hidden=new();public int Capacity=6;public int GetFreeSpaceCount()=>Capacity-Items.Count;public bool HasSpecificItem(int id)=>Items.Contains(id);public Item GetHiddenItemByViewID(int id)=>Hidden.Contains(id)?new():null;}
public class TabPanel {public InGameRootMenu Root;public DeskMenu Target;public void SetTabIndex(int index,object data,bool silent){Root.Page=Target;}}
namespace TE2_Qol {
 internal static class DeskLayout {internal static DeskInfo Information(DeskMenu desk)=>desk.Info;internal static bool Split(DeskMenu desk)=>desk.Split;}
 internal static class DeskTabs {internal static bool HiddenSelected(DeskMenu desk)=>desk.Hidden;}

}

namespace Rewired {public class Controllers {public Mouse Mouse=new();public List<Joystick> Joysticks=new();}public class Element {public string name;public int id;}public class Joystick {public int RawReads;public string name="pad";public List<Element> ButtonElementIdentifiers=new();public HashSet<int> Down=new(),Up=new(),Held=new();public bool GetButtonDownById(int id){RawReads++;return Down.Contains(id);}public bool GetButtonUpById(int id){RawReads++;return Up.Contains(id);}public bool GetButtonById(int id)=>Held.Contains(id);}public class Mouse {public UnityEngine.Vector2 screenPosition;}}
namespace UnityEngine.EventSystems {
 public struct RaycastResult {public GameObject gameObject;}
 public class PointerEventData {public enum InputButton {Left,Right,Middle} public PointerEventData(T17EventSystem events){}public Vector2 position;public InputButton button;}
}
public class T17EventSystem {public static List<T17EventSystem> All=new();public T17EventSystem(){All.Add(this);}public Rewired.Player Input;public GameObject currentSelectedGameObject;public static string GetStateForRewiredPlayer(Rewired.Player p)=>p.Page.ToString();public GameObject Hit;public void RaycastAll(UnityEngine.EventSystems.PointerEventData data,List<UnityEngine.EventSystems.RaycastResult> hits){if(Hit!=null)hits.Add(new(){gameObject=Hit});}}
public class PlayerInventoryHUD:UnityEngine.MonoBehaviour {public T17EventSystem CachedEventSystem=new();public Player CurrentGamePlayer;public InventoryItem m_CurrentEquippedItem;}
public class InGameMenuFlow {public static InGameMenuFlow Instance=new();public bool Open;public bool AnyMenusOpen(int id)=>Open;}
public class TrackedUI {public void SetPressAndHoldPercentage(float value,Vector3 position){}public void HidePressAndHold(){}}
public class T17RewiredStandaloneInputModule {public static bool ShouldSelectableAcceptPointer(T17Button b)=>b.PointerAccepted;}
namespace TE2_Qol {internal static class InventoryDiscardInput {internal static void CancelHudHold(Player p){}}}

public struct TextGenerationSettings {
 public bool resizeTextForBestFit,richText,alignByGeometry,updateBounds;
 public Vector2 generationExtents,pivot;
 public int fontSize,fontStyle,textAnchor,horizontalOverflow,verticalOverflow,resizeTextMinSize,resizeTextMaxSize;
 public object font;
 public float scaleFactor,lineSpacing;
}
public class TextGenerator {
 public string Measured;public TextGenerationSettings Settings;public float Height=20;public int Calls;
 public float GetPreferredHeight(string text,TextGenerationSettings settings){Calls++;Measured=text;Settings=settings;return Height;}
 public float GetPreferredWidth(string text,TextGenerationSettings settings){Calls++;return 100;}
}
namespace UnityEngine.UI {
 public class Text {
  public string text;public float pixelsPerUnit=1;public TextGenerator cachedTextGeneratorForLayout=new();
  public TextGenerationSettings GetGenerationSettings(Vector2 size)=>new(){generationExtents=size};
 }
}
public class T17Text {private string m_MarkedUpString;public string text;public int fontSize=20;public float lineSpacing=1,pixelsPerUnit=1;public TextGenerator cachedTextGeneratorForLayout=new();public void SetRendered(string raw,string rendered){text=raw;m_MarkedUpString=rendered;}public TextGenerationSettings GetGenerationSettings(Vector2 size)=>new(){generationExtents=size,fontSize=fontSize,lineSpacing=lineSpacing};}

namespace UnityEngine.UI {public class Selectable:MonoBehaviour {
  private bool m_CurrentSelectionState,hasSelection;public bool Interactable=true,Highlight;public int Cleared;
  public bool IsActive()=>gameObject.activeInHierarchy;public bool IsInteractable()=>Interactable;
  public void PrimeHighlight(){m_CurrentSelectionState=true;hasSelection=true;Highlight=true;}
  public void ReevaluateProperty(){InternalEvaluateAndTransitionToSelectionState(false);}
  private void InstantClearState(){Cleared++;hasSelection=false;Highlight=false;}
  private void UpdateSelectionState(object data){m_CurrentSelectionState=hasSelection;}
  private void InternalEvaluateAndTransitionToSelectionState(bool instant){Highlight=Interactable&&m_CurrentSelectionState;}
 }}
namespace TE2_ModMenu {
 public class KeyBinding {public bool Down,Up;public override string ToString()=>"Mouse1";}
 public static class KeyboardApi {public static KeyBinding Use=new();public static KeyBinding GetBinding(string owner,string action)=>Use;}
 public static class PromptApi {public static string GetBindingLabel(Rewired.Player player,string owner,string action)=>"X";}
}
