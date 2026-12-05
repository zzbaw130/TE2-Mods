global using Object = UnityEngine.Object;
using System.Reflection;
namespace UnityEngine
{
    public class Object
    {
        internal bool Destroyed;
        public static void DestroyImmediate(Object value)
        {
            if(value is GameObject go){foreach(var child in go.transform.Children.ToArray())DestroyImmediate(child.gameObject);go.transform.parent?.Children.Remove(go.transform);GameObject.All.Remove(go);}
            else if(value is Component c)c.gameObject.Components.Remove(c);
            value.Destroyed=true;
        }
    }
    public class Component:Object
    {
        public GameObject gameObject;public Transform transform=>gameObject.transform;
        public T GetComponent<T>() where T:Component=>gameObject.GetComponent<T>();
        public T[] GetComponentsInChildren<T>(bool inactive=false) where T:Component=>gameObject.GetComponentsInChildren<T>(inactive);
    }
    public class Transform:Component
    {
        public readonly List<Transform> Children=new();private Transform _parent;
        public Transform parent=>_parent;public Vector3 localScale=new(1,1,1);public Quaternion localRotation;
        public void SetParent(Transform value,bool world){_parent?.Children.Remove(this);_parent=value;value?.Children.Add(this);}
        public int GetSiblingIndex()=>_parent?.Children.IndexOf(this)??0;
        public void SetSiblingIndex(int value){if(_parent==null)return;var siblings=_parent.Children;siblings.Remove(this);siblings.Insert(Math.Min(value,siblings.Count),this);}
    }
    public class RectTransform:Transform
    {public Vector2 anchorMin,anchorMax,pivot,sizeDelta;public Vector3 anchoredPosition3D;}
    public class GameObject:Object
    {
        internal static readonly List<GameObject> All=new();internal readonly List<Component> Components=new();
        public readonly RectTransform transform;public bool activeSelf=true;public Scene scene=new(true);
        public bool activeInHierarchy=>activeSelf&&(transform.parent==null||transform.parent.gameObject.activeInHierarchy);
        public GameObject(){transform=new RectTransform{gameObject=this};Components.Add(transform);All.Add(this);}
        public T AddComponent<T>() where T:Component,new(){var value=new T{gameObject=this};Components.Add(value);return value;}
        public T GetComponent<T>() where T:Component=>Components.OfType<T>().FirstOrDefault();
        public T[] GetComponentsInChildren<T>(bool inactive=false) where T:Component
        {var items=new List<T>();if(inactive||activeInHierarchy)items.AddRange(Components.OfType<T>());foreach(var c in transform.Children)items.AddRange(c.gameObject.GetComponentsInChildren<T>(inactive));return items.ToArray();}
        public void SetActive(bool value){activeSelf=value;}
    }
    public readonly record struct Scene(bool Valid){public bool IsValid()=>Valid;}
    public readonly record struct Vector2(float x,float y){public static Vector2 one=>new(1,1);}
    public readonly record struct Vector3(float x,float y,float z);
    public readonly record struct Quaternion(float x,float y,float z,float w);
    public class RectOffset{public int left,right,top,bottom;public RectOffset(){}public RectOffset(int l,int r,int t,int b){left=l;right=r;top=t;bottom=b;}}
    public enum TextAnchor{UpperLeft,UpperCenter}
    public class Canvas:Component{public static void ForceUpdateCanvases(){TE2_Qol.Trace.Add("canvas");}}
    public class CanvasGroup:Component{public float alpha;public bool blocksRaycasts;}
    public static class Resources{public static T[] FindObjectsOfTypeAll<T>() where T:Component=>GameObject.All.SelectMany(x=>x.Components).OfType<T>().ToArray();}
}
namespace UnityEngine.UI
{
    public class LayoutGroup:UnityEngine.Component{public bool enabled=true;}
    public class LayoutElement:UnityEngine.Component{public bool ignoreLayout;}
    public struct Navigation{public Selectable selectOnLeft,selectOnRight,selectOnUp,selectOnDown;}
    public class Selectable:UnityEngine.Component{public Navigation navigation;}
}
namespace HarmonyLib
{
    [AttributeUsage(AttributeTargets.Method)]public class HarmonyPrefix:Attribute{}
    [AttributeUsage(AttributeTargets.Method)]public class HarmonyFinalizer:Attribute{}
    [AttributeUsage(AttributeTargets.Method)]public class HarmonyPatch:Attribute{public HarmonyPatch(Type type,string name){}}
    public class Traverse
    {
        private readonly object _target;private string _name;
        private Traverse(object target){_target=target;}public static Traverse Create(object target)=>new(target);
        public Traverse Field(string name){_name=name;return this;}
        public void SetValue(object value)=>_target.GetType().GetField(_name,BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic).SetValue(_target,value);
    }
}
public class T17GridLayoutGroup:UnityEngine.UI.LayoutGroup
{public UnityEngine.Vector2 cellSize,spacing,scalingFactor;public bool scaleAspect,resizeToFitChildren;public UnityEngine.TextAnchor childAlignment;public UnityEngine.RectOffset padding=new(),ourPadding=new();public void ForceRefresh(){}}
public class InventoryItem:UnityEngine.Component{public int Index;}
public class BaseMenu:UnityEngine.Component{public bool Initialized=true;public bool HasPerformedFirstTimeInitialise()=>Initialized;}
public class PlayerInventoryMenu:BaseMenu
{
    public InventoryItem[] m_InventoryItems;public ItemContainer Container;
    public void RefreshAllSlotsWithCurrentContainer(){TE2_Qol.Trace.Add("menu");TE2_Qol.TestUi.Populate(this,TE2_Qol.Plugin.BackpackCapacity()+1);}
}
public class PlayerInventoryHUD:BaseMenu
{
    public InventoryItem[] m_ExpandItemList;
    public void PopulateWithItemContainer(bool init){TE2_Qol.Trace.Add("hud");TE2_Qol.TestUi.Populate(this,TE2_Qol.Plugin.BackpackCapacity());}
}
public class DeskMenu:BaseMenu{public void RefreshAllSlotsWithCurrentContainer(){TE2_Qol.Trace.Add("desk");}}
public class Player:Character{}
public class Character:UnityEngine.Component{}
public class DeskInteraction:UnityEngine.Component{public Character Owner;public Character GetOwner()=>Owner;}
public class ItemContainer:UnityEngine.Component
{
    public enum ItemContainerType{Inmate,Guard,Other}public ItemContainerType m_ContainerType;
    public int m_MaxSize,m_MaxHiddenSize;public Character Owner;
    public Character GetCharacterOwner()=>Owner;public DeskInteraction GetDeskInteraction()=>GetComponent<DeskInteraction>();
    public int GetItemCount()=>0;public int GetHiddenItemCount()=>0;
}
public class CameraManager
{public static CameraManager Current=new();public int Count=1;public static CameraManager GetInstance()=>Current;public int GetUsedCameraCount(bool any)=>Count;}
public class HUDMenuFlow{public class PlayerHUDData{public UnityEngine.Canvas m_ParentObject;}public List<PlayerHUDData> m_PlayersHUDData=new();}
public class InGameMenuFlow{public class PlayerIGMData{public UnityEngine.Canvas m_ParentObject;}public List<PlayerIGMData> m_PlayersIGMData=new();}
namespace TE2_Qol
{
    internal static class Trace{internal static List<string> Events=new();internal static void Add(string value)=>Events.Add(value);}
    internal class Setting<T>{public T Value;}
    internal class Config{public bool SaveOnConfigSet;public void Save(){}}
    internal static class Plugin
    {
        internal static int Capacity=12;internal static int BackpackCapacity()=>Capacity;internal static int DrawerCapacity()=>12;internal static int HiddenCapacity()=>6;
        internal static Setting<int> BackpackSlots=new(),DeskDrawerSlots=new(),DeskHiddenSlots=new();internal static Config Cfg=new();
        internal static class Log{public static void LogError(object e)=>throw new Exception(e.ToString());}
    }
    internal static class MultiplayerSession
    {
        internal static bool IsGuest=false;internal static void Ensure(){}internal static bool MixedCapacityAllowed(int a,int b,int c)=>true;
        internal static void HostCommitted(){Plugin.Capacity=Plugin.BackpackSlots.Value;}
        internal static void ApplyContainers(){Trace.Add("containers");foreach(var c in LiveCapacity.SceneObjects<ItemContainer>())ContainerCapacity.Apply(c);}
    }
    internal static class CapacityPolicy{internal const int Columns=6,BackpackMaximum=24,DeskMaximum=24;internal static int Normalize(int value,int min,int max)=>Math.Clamp(value,min,max);}
    internal static class QolText{internal static string T(string value)=>value;}
    internal static class QolLayoutRefresh{internal static void Changed(){Trace.Add("layout");}}
    internal static class InventoryRefreshFocus{internal static object Capture(PlayerInventoryMenu menu)=>null;}
    internal static class FocusExtension{internal static void Restore(this object value){}}
    internal static class InventoryPaging
    {internal static void RestoreNative(PlayerInventoryMenu menu){Trace.Add("restore menu");NativeInventoryState.Restore(menu,"m_InventoryItems");}}
    internal static class BackpackHud{internal static void Adjust(PlayerInventoryHUD hud){Trace.Add("adjust hud");}}
    internal static class StorageNavigation
    {
        internal static void BeforeRefresh(){Trace.Add("unlink");}
        internal static void AfterRefresh(){Trace.Add("navigation");foreach(var hud in LiveCapacity.SceneObjects<PlayerInventoryHUD>())TestUi.Link(hud.m_ExpandItemList);foreach(var menu in LiveCapacity.SceneObjects<PlayerInventoryMenu>())TestUi.Link(menu.m_InventoryItems);}
    }
    internal static class DeskLayout{internal static void PrepareClone(DeskMenu desk){Trace.Add("prepare desk");}internal static void Prepare(DeskMenu desk){}internal static void Apply(DeskMenu desk,string reason){}}
    internal static class DeskTabs{internal static void PrepareClone(UnityEngine.GameObject source){Trace.Add("prepare tabs");}internal static void Rebind(DeskMenu desk){}internal static void Shown(DeskMenu desk){}}
    internal static class TestUi
    {
        internal static InventoryItem[] Slots(UnityEngine.Component owner)=>owner.GetComponentsInChildren<InventoryItem>(true);
        internal static void Populate(UnityEngine.Component owner,int count)
        {
            var all=Slots(owner).ToList();while(all.Count<count){var go=new UnityEngine.GameObject();go.transform.SetParent(owner.transform,false);var slot=go.AddComponent<InventoryItem>();go.AddComponent<UnityEngine.UI.Selectable>();all.Add(slot);}
            for(int i=0;i<all.Count;i++){all[i].Index=i;all[i].gameObject.SetActive(i<count);}
            if(owner is PlayerInventoryHUD hud)hud.m_ExpandItemList=all.Take(count).ToArray();
            if(owner is PlayerInventoryMenu menu)menu.m_InventoryItems=all.Take(count).ToArray();
        }
        internal static void Link(InventoryItem[] slots){if(slots==null)return;for(int i=0;i<slots.Length;i++){var button=slots[i].GetComponent<UnityEngine.UI.Selectable>();button.navigation=new(){selectOnLeft=i>0?slots[i-1].GetComponent<UnityEngine.UI.Selectable>():null,selectOnRight=i+1<slots.Length?slots[i+1].GetComponent<UnityEngine.UI.Selectable>():null};}}
    }
}
