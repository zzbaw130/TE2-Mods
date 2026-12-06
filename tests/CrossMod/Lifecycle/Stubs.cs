using TE2_ModMenu;
namespace BepInEx.Configuration
{
 public class ConfigFile
 {
  public bool SaveOnConfigSet=true;public int Saves;
  public ConfigEntry<T> Bind<T>(string section,string key,T value,string description){return new ConfigEntry<T>{ConfigFile=this,Value=value};}
  public void Save(){Saves++;}
 }
 public class ConfigEntry<T>{public ConfigFile ConfigFile;public T Value;public string Definition="Enabled";}
}
namespace BepInEx
{
 public class BepInDependency{[Flags]public enum DependencyFlags{HardDependency=1}public DependencyFlags Flags;public string DependencyGUID;}
 public class Metadata{public string GUID,Name;}
 public class Info{public Metadata Metadata=new();public object Instance;public List<BepInDependency> Dependencies=new();}
}
namespace BepInEx.Bootstrap{public static class Chainloader{public static Dictionary<string,BepInEx.Info> PluginInfos=new();}}
namespace TE2_ModMenu
{
 public enum PeerSupport{Pending,Supported,Unsupported}
 public static class NetworkApi{public static bool Online;}
 internal static class BindingStore{internal static int Revision;}
 internal static class InputApi{internal static void Reset(){}}
 internal static class KeyboardRuntime{internal static object Log=null;}
 internal static class BindingRuntime{internal static void RefreshPrompts(){}}
 public class Log{public void LogError(object value){}}
 public static class Plugin{public static Log Log=new();}
 internal class SettingMetadata{internal bool Visible;}
 internal class Registration
 {internal string Id;internal BepInEx.Configuration.ConfigFile File=new();internal LifecycleState Lifecycle;internal Dictionary<string,SettingMetadata> Metadata=new();}
 internal static class Catalog
 {internal static Dictionary<string,Registration> Owners=new();internal static void Touch(){}internal static Registration Find(string id){return Owners.TryGetValue(id,out var result)?result:null;}}
 public static class MenuApi{public const string PluginId="TE2_ModMenu";}
}
namespace Rewired{public static class ReInput{public static bool isReady=false;}}
namespace UnityEngine
{
 public static class Time{public static float time,unscaledTime;}
 public struct Vector3
 {public float x,y,z;public Vector3(float a,float b,float c){x=a;y=b;z=c;}public static Vector3 operator+(Vector3 a,Vector3 b){return new(a.x+b.x,a.y+b.y,a.z+b.z);}}
 public class Transform{public Vector3 position;}
 public class GameObject{public bool activeInHierarchy;}
 public static class Mathf{public static float Sin(float x)=>(float)Math.Sin(x);public static float Cos(float x)=>(float)Math.Cos(x);}
}
public class View{public int viewID=1;}
public class Item
{
 public View m_NetView=new();public ItemContainer m_ItemContainer;public static bool FailDrop;public UnityEngine.Vector3 DroppedAt;
 public void RPC_MASTER_DropItemInLevel(int item,int character,float x,float y,float z)
 {if(FailDrop)throw new Exception("native transfer rejected");DroppedAt=new(x,y,z);LevelScript.Instance.m_LevelItemContainer.AddItemRPC(this,false,RPC_CallContexts.All);}
}
public class Character{public UnityEngine.Transform transform=new();}
public class DeskInteraction{public UnityEngine.Transform transform=new();}
public enum RPC_CallContexts{All}
public class ItemContainer
{
 public bool Pack,Desk;public int m_MaxSize=24;public View NetView=new();public UnityEngine.Transform transform=new();
 public Character Owner=new();public DeskInteraction DeskObject=new();public List<Item> Visible=new(),Hidden=new();public static int Removed;
 public int GetItemCount()=>Visible.Count;public int GetHiddenItemCount()=>Hidden.Count;
 public Item GetItem(int i)=>Visible[i];public Item GetHiddenItem(int i)=>Hidden[i];public Character GetCharacterOwner()=>Owner;public DeskInteraction GetDeskInteraction()=>Desk?DeskObject:null;
 public void RemoveItemRPC(Item item,bool release,RPC_CallContexts context){Visible.Remove(item);Hidden.Remove(item);item.m_ItemContainer=null;Removed++;}
 public void AddItemRPC(Item item,bool hidden,RPC_CallContexts context){(hidden?Hidden:Visible).Add(item);item.m_ItemContainer=this;}
}
public class GlobalStart{public enum GLOBALSTART_MODE{IN_LEVEL,FRONTEND}public static GlobalStart Instance=new();public static bool InLevel=true;public static GlobalStart GetInstance()=>Instance;public GLOBALSTART_MODE GetMode()=>InLevel?GLOBALSTART_MODE.IN_LEVEL:GLOBALSTART_MODE.FRONTEND;}
public class ItemManager{public bool DataInitialised=true;public static ItemManager Instance=new();public static ItemManager GetInstance()=>Instance;}
public class LevelScript{public ItemContainer m_LevelItemContainer=new(){m_MaxSize=100};public static LevelScript Instance=new();public static LevelScript GetInstance()=>Instance;}
public static class PhotonNetwork{public static bool isMasterClient=true;}
public static class T17NetManager{public static bool IsMasterClient=true;}
public static class T17NetView{public static List<object> QuestionNetViews=new();}
public class CharacterSerializer{public static CharacterSerializer Instance;public static CharacterSerializer GetInstance()=>Instance;}
public static class NavMeshUtil{public static bool Found=true;public static bool GetPositionOnNavMesh(UnityEngine.Vector3 pos,out UnityEngine.Vector3 ground){ground=pos;return Found;}}
public class GameMenuBehaviour{public UnityEngine.GameObject gameObject=new();}
public class DeskMenu:GameMenuBehaviour{}
public class CraftingMenu:GameMenuBehaviour{}
public class LootingMenu:GameMenuBehaviour{}
public class PlayerInventoryMenu{public UnityEngine.GameObject gameObject=new();}
namespace TE2_Qol
{
 public static class Plugin{public const string Id="qol";public static TE2_ModMenu.Log Log=new();}
 internal class NetworkClockPatches{}
 internal class PausedNetworkPatches{}
 internal static class PausedNetwork{internal static int AlignCalls;internal static float Offset;internal static void SetClockOffset(float offset){AlignCalls++;Offset=offset;}}
 internal static class QolPeers{internal static bool Online,HostSupported=true;}
 internal static class ContainerCapacity{internal static bool RestoringItems;internal static bool IsPlayerBackpack(ItemContainer c)=>c.Pack;internal static bool IsPlayerDesk(ItemContainer c)=>c.Desk;}
 internal static class MultiplayerSession{internal static bool Transferring;}
 internal static class QolText{internal static string T(string key)=>key;internal static string F(string key,params object[] args)=>key+" "+string.Join(",",args);}
 internal static class LiveCapacity{internal static List<object> Objects=new();internal static T[] SceneObjects<T>()=>Objects.OfType<T>().ToArray();}
}
namespace HarmonyLib
{
 public class Harmony{public Harmony(string id){}public Processor CreateClassProcessor(Type type,bool required)=>new();public void UnpatchSelf(){}}
 public class Processor{public List<int> Patch()=>new(){1};}
}
