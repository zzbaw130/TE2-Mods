using UnityEngine;
using UnityEngine.UI;

// A small component tree for running the production value renderer and list
// navigation. This is not a Unity rendering or hardware integration test.
namespace UnityEngine
{
    public class Component
    {
        public GameObject gameObject;public Transform transform=>gameObject.transform;
        public T GetComponent<T>() where T:class=>gameObject.GetComponent<T>();
    }
    public class MonoBehaviour:Component{}
    public partial class GameObject
    {
        private readonly Dictionary<Type,Component> _components=new();
        public Transform transform;public string name;
        public GameObject():this(""){}
        public GameObject(string name,params Type[] components)
        {this.name=name;transform=new RectTransform{gameObject=this};_components.Add(typeof(RectTransform),transform);foreach(var type in components)if(type!=typeof(RectTransform))Attach((Component)Activator.CreateInstance(type));}
        private void Attach(Component component){component.gameObject=this;_components[component.GetType()]=component;}
        public T AddComponent<T>() where T:Component,new(){var c=new T();Attach(c);return c;}
        public T GetComponent<T>() where T:class=>_components.Values.OfType<T>().FirstOrDefault();
        public T GetComponentInParent<T>() where T:class=>GetComponent<T>()??transform.Parent?.gameObject.GetComponentInParent<T>();
        public T[] GetComponentsInChildren<T>() where T:class=>_components.Values.OfType<T>().Concat(transform.Children.SelectMany(c=>c.gameObject.GetComponentsInChildren<T>())).ToArray();
        public void SetActive(bool active){activeInHierarchy=active;}
    }
    public class Transform:Component
    {
        public List<Transform> Children=new();public Transform Parent;
        public void SetParent(Transform parent,bool worldPositionStays){Parent=parent;parent.Children.Add(this);}
    }
    public class RectTransform:Transform {public Vector2 anchorMin,anchorMax,pivot,anchoredPosition,sizeDelta,offsetMin,offsetMax;}
    public struct Color {public float r,g,b,a;public Color(float r,float g,float b,float a){this.r=r;this.g=g;this.b=b;this.a=a;}}
    public struct Rect {public float width,height;public Rect(float width,float height){this.width=width;this.height=height;}}
    public class Sprite {public Rect rect;}
    public enum TextAnchor {MiddleRight}
    public static class Mathf {public static float Max(float a,float b)=>Math.Max(a,b);}
}
namespace UnityEngine.UI
{
    public struct Navigation {public enum Mode {Explicit}public Mode mode;public Selectable selectOnUp,selectOnDown,selectOnLeft,selectOnRight;}
    public class Selectable:Component {public Navigation navigation;public bool interactable=true;}
    public class InputField:Component {public bool isFocused;}
    public class Image:Component {public Sprite sprite;public bool raycastTarget,preserveAspect;public RectTransform rectTransform=>(RectTransform)transform;}
}
public class T17Text:Component
{
    public bool m_bTagFound;public int Converted,Marked,Dirty;
    public void Convert(){Converted++;}public void CheckMarkup(){Marked++;}public void SetVerticesDirty(){Dirty++;}
    public int fontSize=20;public string text="";public TextAnchor alignment;public float preferredWidth=>text.Length*fontSize*0.5f;
    public void SetNonLocalizedText(string value,bool markup){text=value;}
}
public class T17Button:Selectable{}
public class OptionsControlsMenu
{
    public Selectable m_TopSelectable;public T17EventSystem CachedEventSystem=new();public T17ScrollView m_DesktopPanelScrollView=new();
}
public class T17ScrollView
{
    public Selectable m_TopSelectable=new GameObject("native top").AddComponent<T17Button>(),m_BottomSelectable=new GameObject("native bottom").AddComponent<T17Button>();
    public GameObject LastScrollTarget;public bool SelectAfterScroll;
    public void ScrollToEntry(GameObject target,bool select){LastScrollTarget=target;SelectAfterScroll=select;}
}
