global using Object = UnityEngine.Object;
using System.Reflection;
namespace UnityEngine
{
    public class Object
    {
        internal bool Destroyed;
        private static readonly List<Object> PendingDestroy=new();
        public static void Destroy(Object value){if(value!=null&&!value.Destroyed&&!PendingDestroy.Contains(value))PendingDestroy.Add(value);}
        internal static void EndFrame(){var pending=PendingDestroy.ToArray();PendingDestroy.Clear();foreach(var value in pending)if(!value.Destroyed)DestroyImmediate(value);}
        public static void DestroyImmediate(Object value)
        {
            if(value is GameObject go){foreach(var child in go.transform.Children.ToArray())DestroyImmediate(child.gameObject);foreach(var slot in go.Components.OfType<InventoryItem>())slot.UnbindTargets();go.transform.parent?.Children.Remove(go.transform);GameObject.All.Remove(go);}
            else if(value is Component c)c.gameObject.Components.Remove(c);
            value.Destroyed=true;
        }
    }
    public class Component:Object
    {
        public GameObject gameObject;public Transform transform=>gameObject.transform;
        public T GetComponent<T>() where T:Component=>gameObject.GetComponent<T>();
        public T GetComponentInParent<T>() where T:Component{for(var node=transform;node!=null;node=node.parent){var value=node.GetComponent<T>();if(value!=null)return value;}return null;}
        public T[] GetComponentsInChildren<T>(bool inactive=false) where T:Component=>gameObject.GetComponentsInChildren<T>(inactive);
    }
    public class MonoBehaviour:Component{}
    public class Transform:Component
    {
        public readonly List<Transform> Children=new();private Transform _parent;
        public Transform parent=>_parent;public Vector3 localScale=new(1,1,1);public Quaternion localRotation;
        public Vector3 localPosition;
        public Vector3 position{get=>TransformPoint(new());set=>localPosition=parent!=null?parent.InverseTransformPoint(value):value;}
        public Vector3 TransformPoint(Vector3 value){var p=localPosition+new Vector3(value.x*localScale.x,value.y*localScale.y,value.z*localScale.z);return parent!=null?parent.TransformPoint(p):p;}
        public Vector3 InverseTransformPoint(Vector3 value){var p=(parent!=null?parent.InverseTransformPoint(value):value)-localPosition;return new(p.x/localScale.x,p.y/localScale.y,p.z/localScale.z);}
        public Vector3 TransformVector(Vector3 value)=>TransformPoint(value)-TransformPoint(new());
        public void SetParent(Transform value,bool world){
            var point=position;var scale=TransformVector(new(1,1,1));
            _parent?.Children.Remove(this);_parent=value;value?.Children.Add(this);
            if(world){position=point;var inherited=value!=null?value.TransformVector(new(1,1,1)):new Vector3(1,1,1);localScale=new(scale.x/inherited.x,scale.y/inherited.y,scale.z/inherited.z);}
        }
        public int GetSiblingIndex()=>_parent?.Children.IndexOf(this)??0;
        public void SetSiblingIndex(int value){if(_parent==null)return;var siblings=_parent.Children;siblings.Remove(this);siblings.Insert(Math.Min(value,siblings.Count),this);}
    }
    public class RectTransform:Transform
    {
        public Vector2 anchorMin,anchorMax,pivot,sizeDelta;
        public Vector3 anchoredPosition3D{get=>localPosition;set=>localPosition=value;}
        public Rect rect=>new(-pivot.x*sizeDelta.x,-pivot.y*sizeDelta.y,sizeDelta.x,sizeDelta.y);
        public void GetWorldCorners(Vector3[] corners){var r=rect;corners[0]=TransformPoint(new(r.xMin,r.yMin,0));corners[1]=TransformPoint(new(r.xMin,r.yMax,0));corners[2]=TransformPoint(new(r.xMax,r.yMax,0));corners[3]=TransformPoint(new(r.xMax,r.yMin,0));}
    }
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
    public readonly record struct Vector2(float x,float y){public static Vector2 one=>new(1,1);public float sqrMagnitude=>x*x+y*y;public static Vector2 operator+(Vector2 a,Vector2 b)=>new(a.x+b.x,a.y+b.y);public static Vector2 Min(Vector2 a,Vector2 b)=>new(Math.Min(a.x,b.x),Math.Min(a.y,b.y));public static Vector2 Max(Vector2 a,Vector2 b)=>new(Math.Max(a.x,b.x),Math.Max(a.y,b.y));public static Vector2 operator*(Vector2 a,float s)=>new(a.x*s,a.y*s);public static implicit operator Vector2(Vector3 a)=>new(a.x,a.y);}
    public readonly record struct Vector3(float x,float y,float z)
    {public float sqrMagnitude=>x*x+y*y+z*z;public static Vector3 operator+(Vector3 a,Vector3 b)=>new(a.x+b.x,a.y+b.y,a.z+b.z);public static Vector3 operator-(Vector3 a,Vector3 b)=>new(a.x-b.x,a.y-b.y,a.z-b.z);public static Vector3 operator*(Vector3 a,float s)=>new(a.x*s,a.y*s,a.z*s);}
    public record struct Rect(float x,float y,float width,float height)
    {public float xMin=>x;public float yMin=>y;public float xMax=>x+width;public float yMax=>y+height;public Vector2 size=>new(width,height);public bool Overlaps(Rect other)=>xMin<other.xMax&&xMax>other.xMin&&yMin<other.yMax&&yMax>other.yMin;public static Rect MinMaxRect(float l,float b,float r,float t)=>new(l,b,r-l,t-b);}
    public readonly record struct Matrix4x4(Vector3 Position,Vector3 Scale)
    {public static Matrix4x4 TRS(Vector3 p,Quaternion q,Vector3 s)=>new(p,s);public Vector3 MultiplyPoint3x4(Vector3 p)=>Position+new Vector3(p.x*Scale.x,p.y*Scale.y,p.z*Scale.z);}
    public static class Mathf{public static float Min(float a,float b)=>Math.Min(a,b);public static float Max(float a,float b)=>Math.Max(a,b);public static int Min(int a,int b)=>Math.Min(a,b);public static int Max(int a,int b)=>Math.Max(a,b);public static float Clamp(float a,float min,float max)=>Math.Clamp(a,min,max);public static float Abs(float a)=>Math.Abs(a);}
    public class Camera
    {
        public static Camera main;public Rect pixelRect;public Rect rect=new(0,0,1,1);public Vector2 ScreenOrigin,WorldOrigin;public float PixelsPerWorld=1;
        public Vector2 Project(Vector3 world)=>new((world.x-WorldOrigin.x)*PixelsPerWorld+ScreenOrigin.x,(world.y-WorldOrigin.y)*PixelsPerWorld+ScreenOrigin.y);
        public Vector3 Unproject(Vector2 screen,float z)=>new((screen.x-ScreenOrigin.x)/PixelsPerWorld+WorldOrigin.x,(screen.y-ScreenOrigin.y)/PixelsPerWorld+WorldOrigin.y,z);
    }
    public static class Screen{public static int width=1920,height=1080;}
    public static class RectTransformUtility
    {
        public static Vector2 WorldToScreenPoint(Camera camera,Vector3 world)=>camera!=null?camera.Project(world):(Vector2)world;
        public static bool ScreenPointToWorldPointInRectangle(RectTransform space,Vector2 pixel,Camera camera,out Vector3 point){point=camera!=null?camera.Unproject(pixel,space.position.z):new(pixel.x,pixel.y,space.position.z);return true;}
        public static bool ScreenPointToLocalPointInRectangle(RectTransform space,Vector2 pixel,Camera camera,out Vector2 point){ScreenPointToWorldPointInRectangle(space,pixel,camera,out var world);point=space.InverseTransformPoint(world);return true;}
    }
    public readonly record struct Quaternion(float x,float y,float z,float w);
    public class RectOffset{public int left,right,top,bottom;public RectOffset(){}public RectOffset(int l,int r,int t,int b){left=l;right=r;top=t;bottom=b;}}
    public enum TextAnchor{UpperLeft,UpperCenter}
    public enum RenderMode{ScreenSpaceOverlay,ScreenSpaceCamera,WorldSpace}
    public class Canvas:Component{public Canvas Root=null;public Canvas rootCanvas=>Root??this;public RenderMode renderMode=RenderMode.ScreenSpaceOverlay;public Camera worldCamera=null;public static void ForceUpdateCanvases(){TE2_Qol.Trace.Add("canvas");}}
    public class CanvasGroup:Component{public float alpha;public bool blocksRaycasts;}
    public static class Resources{public static T[] FindObjectsOfTypeAll<T>() where T:Component=>GameObject.All.SelectMany(x=>x.Components).OfType<T>().ToArray();}
}
namespace UnityEngine.UI
{
    public class GraphicRaycaster:UnityEngine.Component{public UnityEngine.Camera eventCamera;}
    public class LayoutGroup:UnityEngine.Component{public bool enabled=true;}
    public class LayoutElement:UnityEngine.Component{public bool ignoreLayout;}
    public struct Navigation{public enum Mode{None,Horizontal,Vertical,Automatic,Explicit}public Mode mode;public Selectable selectOnLeft,selectOnRight,selectOnUp,selectOnDown;}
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
        public T GetValue<T>()=>(T)_target.GetType().GetField(_name,BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic).GetValue(_target);
        public void SetValue(object value)=>_target.GetType().GetField(_name,BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic).SetValue(_target,value);
    }
}
public class T17GridLayoutGroup:UnityEngine.UI.LayoutGroup
{public UnityEngine.Vector2 cellSize,spacing,scalingFactor;public bool scaleAspect,resizeToFitChildren;public UnityEngine.TextAnchor childAlignment;public UnityEngine.RectOffset padding=new(),ourPadding=new();public void ForceRefresh(){}}
public class InventoryItem:UnityEngine.Component
{
    public UnityEngine.UI.Selectable InteractableElement=>GetComponent<UnityEngine.UI.Selectable>();
    public int Index,ResetCalls;private CameraManager _camera;
    public void BindTargets(CameraManager camera){_camera=camera;camera.OnTargetsUpdated+=ResetTooltip;}
    public void UnbindTargets(){if(_camera!=null)_camera.OnTargetsUpdated-=ResetTooltip;}
    private void ResetTooltip(){if(Destroyed||gameObject.Destroyed)throw new InvalidOperationException("InventoryItem.ResetTooltip called after native destruction");ResetCalls++;if(!gameObject.activeInHierarchy)return;}
}
public class BaseMenu:UnityEngine.Component{public bool Initialized=true;public bool HasPerformedFirstTimeInitialise()=>Initialized;}
public class PlayerInventoryMenu:BaseMenu
{
    public InventoryItem[] m_InventoryItems;public ItemContainer Container;
    public void RefreshAllSlotsWithCurrentContainer(){TE2_Qol.Trace.Add("menu");TE2_Qol.TestUi.Populate(this,TE2_Qol.Plugin.BackpackCapacity()+1);}
}
public class PlayerInventoryHUD:BaseMenu
{
    public UnityEngine.GameObject m_ExpandParent;public InventoryItem m_CurrentEquippedItem;
    public InventoryItem[] m_ExpandItemList;
    public void PopulateWithItemContainer(bool init){TE2_Qol.Trace.Add("hud");TE2_Qol.TestUi.Populate(this,TE2_Qol.Plugin.BackpackCapacity());}
}
public class DeskMenu:BaseMenu{public void RefreshAllSlotsWithCurrentContainer(){TE2_Qol.Trace.Add("desk");}}
public class Player:Character{public int m_PlayerCameraManagerBindingID;}
public class Gamer{public Player m_PlayerObject;}
public class BaseTooltip:UnityEngine.Component
{
    public int Binding;public UnityEngine.Transform ScaleParent;
    public UnityEngine.Vector3 Full=new(1,1,1),Half=new(.8f,.8f,1),Quarter=new(.6f,.6f,1);
    public void SetCameraBinding(int binding){Binding=binding;}
    public void SetLocalScaleSplit(){ScaleParent=transform.parent;int count=CameraManager.Current.Count;transform.localScale=count==1?Full:count==2||count==3&&Binding==1?Half:Quarter;}
}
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
{
    public static CameraManager Current=new();public int Count=1;public readonly Dictionary<int,UnityEngine.Camera> Cameras=new();
    public UnityEngine.Rect[] DisplayViewports;public int[] ActiveBindings;
    public Action OnTargetsUpdated;
    public static CameraManager GetInstance()=>Current;public int GetUsedCameraCount(bool any)=>Count;public UnityEngine.Camera GetCamera(int binding)=>Cameras.GetValueOrDefault(binding);
    public int GetUsedBindingID(int index)=>ActiveBindings!=null?ActiveBindings[index]:Cameras.Keys.OrderBy(x=>x).ElementAt(index);
    public UnityEngine.Rect[] GetCameraViewportRects()=>DisplayViewports??Cameras.OrderBy(x=>x.Key).Select(x=>{var r=x.Value.pixelRect;return new UnityEngine.Rect(r.x/UnityEngine.Screen.width,1-r.yMax/UnityEngine.Screen.height,r.width/UnityEngine.Screen.width,r.height/UnityEngine.Screen.height);}).ToArray();
}
public class HUDMenuFlow{public class PlayerHUDData{public UnityEngine.Canvas m_ParentObject;}public List<PlayerHUDData> m_PlayersHUDData=new();}
public class InGameMenuFlow{public class PlayerIGMData{public UnityEngine.Canvas m_ParentObject;}public List<PlayerIGMData> m_PlayersIGMData=new();}
namespace TE2_Qol
{
    internal static class PointerTools{internal static UnityEngine.Camera CameraFor(UnityEngine.RectTransform space)=>null;}
    internal static class NativeInventoryPanels
    {internal static void PrepareClone(UnityEngine.Transform source){}internal static UnityEngine.Rect BoundsIn(UnityEngine.RectTransform space,UnityEngine.RectTransform target){var corners=new UnityEngine.Vector3[4];target.GetWorldCorners(corners);var min=space.InverseTransformPoint(corners[0]);var max=space.InverseTransformPoint(corners[2]);return UnityEngine.Rect.MinMaxRect(min.x,min.y,max.x,max.y);}}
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
