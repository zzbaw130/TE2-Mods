// Engine boundary only: production record, camera and reset paths run unchanged.
namespace UnityEngine
{
    public class Object
    {
        public string name="";public bool Destroyed;public HideFlags hideFlags;
        public static void Destroy(Object obj){obj.Destroyed=true;}
        public static bool operator ==(Object a,Object b)=>ReferenceEquals(a,b)||(ReferenceEquals(a,null)&&b.Destroyed)||(ReferenceEquals(b,null)&&a.Destroyed);
        public static bool operator !=(Object a,Object b)=>!(a==b);
        public override bool Equals(object other)=>ReferenceEquals(this,other);
        public override int GetHashCode()=>System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(this);
    }
    public struct Color
    {
        public float r,g,b,a;
        public Color(float r,float g,float b,float a=1){this.r=r;this.g=g;this.b=b;this.a=a;}
        public static Color white=>new(1,1,1);public static Color clear=>new(0,0,0,0);
        public static Color Lerp(Color a,Color b,float t)=>new(a.r+(b.r-a.r)*t,a.g+(b.g-a.g)*t,a.b+(b.b-a.b)*t,a.a+(b.a-a.a)*t);
        public static Color operator *(Color a,Color b)=>new(a.r*b.r,a.g*b.g,a.b*b.b,a.a*b.a);
        public static bool operator ==(Color a,Color b)=>a.Equals(b);
        public static bool operator !=(Color a,Color b)=>!a.Equals(b);
        public override bool Equals(object other)=>other is Color c&&r==c.r&&g==c.g&&b==c.b&&a==c.a;
        public override int GetHashCode()=>HashCode.Combine(r,g,b,a);
    }
    public struct Color32
    {
        public byte r,g,b,a;
        public Color32(byte r,byte g,byte b,byte a=255){this.r=r;this.g=g;this.b=b;this.a=a;}
        public static implicit operator Color(Color32 c)=>new(c.r/255f,c.g/255f,c.b/255f,c.a/255f);
        public static implicit operator Color32(Color c)=>new((byte)Math.Clamp((int)MathF.Round(c.r*255),0,255),(byte)Math.Clamp((int)MathF.Round(c.g*255),0,255),(byte)Math.Clamp((int)MathF.Round(c.b*255),0,255),(byte)Math.Clamp((int)MathF.Round(c.a*255),0,255));
    }
    public enum HideFlags{HideAndDontSave}
    public enum TextureFormat{RGBA32}
    public enum RenderTextureFormat{ARGB32}
    public enum RenderTextureReadWrite{sRGB}
    public enum ColorSpace{Gamma,Linear}
    public struct Rect{public Rect(float x,float y,float w,float h){}}
    public class Texture:Object{public int width=1,height=1;public int filterMode,wrapMode;}
    public class Texture2D:Texture
    {
        public Color32[] Pixels=new[]{new Color32(255,255,255)};
        public static readonly Texture2D whiteTexture=new(1,1,TextureFormat.RGBA32,false);
        public Texture2D(int w,int h,TextureFormat format,bool mip){width=w;height=h;}
        public Color32[] GetPixels32()=>Pixels.ToArray();
        public void SetPixels32(Color32[] pixels)=>Pixels=pixels.ToArray();
        public void Apply(bool mip,bool discard){}
        public void ReadPixels(Rect rect,int x,int y,bool mip)=>Pixels=RenderTexture.active.Pixels.ToArray();
    }
    public class RenderTexture:Texture
    {
        public static RenderTexture active;public Color32[] Pixels;
        public static int Reads,Releases;
        public static RenderTexture GetTemporary(int w,int h,int depth,RenderTextureFormat format,RenderTextureReadWrite mode)=>new(){width=w,height=h};
        public static void ReleaseTemporary(RenderTexture texture){Releases++;}
    }
    public static class GL{public static bool sRGBWrite;}
    public static class QualitySettings{public static ColorSpace activeColorSpace=ColorSpace.Linear;}
    public static class Graphics
    {
        public static bool FailRead;
        public static void Blit(Texture2D source,RenderTexture dest){RenderTexture.Reads++;if(FailRead)throw new Exception("GPU boundary failed");dest.Pixels=source.Pixels.ToArray();RenderTexture.active=dest;}
    }
    public class Shader:Object
    {
        static readonly Dictionary<string,int> Ids=new();
        public static int PropertyToID(string name){if(!Ids.TryGetValue(name,out int id))Ids.Add(name,id=Ids.Count+1);return id;}
    }
    public class Material:Object
    {
        public Shader shader=new(){name="NativeDesk"};public bool SupportsColor=true;public Color color=Color.white;public Texture mainTexture=Texture2D.whiteTexture;
        public bool HasProperty(int id)=>SupportsColor;public Color GetColor(int id)=>color;
    }
    public class MaterialPropertyBlock
    {
        internal readonly Dictionary<int,Color> Values=new();
        internal readonly Dictionary<int,Texture> Textures=new();
        public void SetTexture(int id,Texture texture)=>Textures[id]=texture;
        public Texture GetTexture(int id)=>Textures.TryGetValue(id,out var texture)?texture:null;
        public void SetColor(int id,Color value)=>Values[id]=value;
        public Color GetVector(int id)=>Values.TryGetValue(id,out var value)?value:Color.clear;
        internal void Copy(MaterialPropertyBlock other){Values.Clear();foreach(var pair in other.Values)Values.Add(pair.Key,pair.Value);Textures.Clear();foreach(var pair in other.Textures)Textures.Add(pair.Key,pair.Value);}
    }
    public class GameObject:Object
    {
        public bool activeInHierarchy=true;
        public int layer;
    }
    public class MeshRenderer:Object
    {
        public Material sharedMaterial=new();public readonly MaterialPropertyBlock Properties=new();public int Reads,Writes;
        public bool enabled=true;public readonly GameObject gameObject=new();
        public void GetPropertyBlock(MaterialPropertyBlock block){Reads++;block.Copy(Properties);}
        public void SetPropertyBlock(MaterialPropertyBlock block){if(Destroyed)throw new Exception("Destroyed renderer touched");Properties.Copy(block);Writes++;}
    }
    public class Camera:Object
    {
        public int cullingMask=-1;
        public static event Action<Camera> onPreRender,onPostRender;
        public static int PreHandlers=>onPreRender?.GetInvocationList().Length??0;
        public void Begin()=>onPreRender?.Invoke(this);public void End()=>onPostRender?.Invoke(this);
    }
}
public class Setting
{
    int value;public event EventHandler SettingChanged;
    public int Value{get=>value;set{if(this.value==value)return;this.value=value;SettingChanged?.Invoke(this,EventArgs.Empty);}}
}
namespace TE2_Qol
{
    public class Log{public List<string> Warnings=new();public void LogWarning(string text)=>Warnings.Add(text);}
    public static class Plugin{public static Setting DeskMarkStrength=new();public static Log Log=new();}
}
public class Gamer
{
    public enum CharacterSelectionStage{Selecting,EnabledInGame}
    public CharacterSelectionStage m_eCharacterSelectionStage=CharacterSelectionStage.EnabledInGame;
    public bool Local=true;public bool IsLocal()=>Local;
}
public class Character:UnityEngine.Object{}
public class Player:Character
{
    public Gamer m_Gamer=new();public int m_PlayerNumber;
    public DeskInteraction MyDesk;
    public DeskInteraction GetMyDesk()=>MyDesk;
    public void OnDestroy(){}
}
public class DeskInteraction:UnityEngine.Object
{
    public Character Owner;
    public Character GetOwner()=>Owner;
    public UnityEngine.MeshRenderer[] Renderers=Array.Empty<UnityEngine.MeshRenderer>();
    public T[] GetComponentsInChildren<T>(bool includeInactive){if(!includeInactive)throw new Exception("Desk parts excluded");return Renderers.Cast<T>().ToArray();}
    public void OnDestroy(){}
}
public class ItemContainer
{
    public bool Desk=true;public DeskInteraction Interaction;
    public bool IsDesk()=>Desk;public DeskInteraction GetDeskInteraction()=>Interaction;
}
public class DeskMenu:UnityEngine.Object
{
    public Player CurrentGamePlayer;public ItemContainer Container;
    public ItemContainer GetDrawerContainer()=>Container;public bool Show()=>true;
}
public class CameraManager
{
    public static CameraManager Instance=new();public readonly Dictionary<UnityEngine.Camera,Character> Bindings=new();
    public static CameraManager GetInstance()=>Instance;
    public Character GetCameraTargetCharacter(UnityEngine.Camera camera)=>Bindings.TryGetValue(camera,out var player)?player:null;
}
public class PlayerDataManager
{
    public class PlayerSpecificInfo{public UnityEngine.Color colour;}
    public static PlayerDataManager Instance=new();public readonly Dictionary<int,PlayerSpecificInfo> Data=new();
    public static PlayerDataManager GetInstance()=>Instance;
    public PlayerSpecificInfo GetPlayerSpecificStuff(int slot)=>Data.TryGetValue(slot,out var info)?info:null;
}
public class RoutineManager
{
    public void RPC_SetRefreshedItemContainerDay(){}public void RPC_MasterSendingSync(){}
    public void StartInit(){}public void OnDestroy(){}
}
