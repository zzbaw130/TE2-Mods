using System.Reflection;
namespace BepInEx
{
 public class BaseUnityPlugin {protected BepInEx.Logging.ManualLogSource Logger=new();}
 public class PluginInfo{public BaseUnityPlugin Instance;}
 public class BepInPlugin:Attribute {public BepInPlugin(string id,string name,string version){}}
 [AttributeUsage(AttributeTargets.Class,AllowMultiple=true)]
 public class BepInDependency:Attribute {public enum DependencyFlags{SoftDependency}public BepInDependency(string id,string version){} public BepInDependency(string id,DependencyFlags flags){}}
}
namespace BepInEx.Bootstrap{public static class Chainloader{public static Dictionary<string,BepInEx.PluginInfo> PluginInfos=new();}}
namespace BepInEx.Configuration
{
 public class ConfigEntryBase{}
 public class ConfigEntry<T>:ConfigEntryBase
 {
  T value;public ConfigEntry(T initial){value=initial;}
  public T Value{get=>value;set{if(Equals(this.value,value))return;this.value=value;SettingChanged?.Invoke(this,EventArgs.Empty);}}
  public event EventHandler SettingChanged;
  public int Subscribers=>SettingChanged?.GetInvocationList().Length??0;
 }
}
namespace TE2_ModMenu
{
 public interface IModLifecycle{void Start();StopResult Stop();}
 public sealed class StopResult
 {
  public bool Success;public string Reason;
  public static StopResult Ok()=>new(){Success=true};public static StopResult Failed(string s)=>new(){Reason=s};
 }
 public class MenuConfig
 {
  Dictionary<string,object> fields=new();public IModLifecycle Lifecycle;
  public MenuConfig File=>this;
  public BepInEx.Configuration.ConfigEntry<T> Bind<T>(string section,string key,T initial)
  {
   string id=section+key;
   if(!fields.ContainsKey(id))fields[id]=new BepInEx.Configuration.ConfigEntry<T>(initial);
   return (BepInEx.Configuration.ConfigEntry<T>)fields[id];
  }
  public BepInEx.Configuration.ConfigEntry<T> Get<T>(string section,string key)
  {
   string id=section+key;
   if(!fields.ContainsKey(id))fields[id]=new BepInEx.Configuration.ConfigEntry<T>((T)(object)(typeof(T)==typeof(string)?(key=="AdvertiseAddress"?"":"127.0.0.1"):typeof(T)==typeof(int)?(key=="AdvertisePort"?0:5055):false));
   return (BepInEx.Configuration.ConfigEntry<T>)fields[id];
  }
  public void SetProvider(SettingsProvider provider){}public void SetLifecycle(IModLifecycle lifecycle){Lifecycle=lifecycle;}
  public string GetText(string s)=>s;public string FormatText(string s,params object[] args)=>s;
 }
 public static class MenuApi
 {
  public static int Notifications;
  public const string PluginId="TE2_ModMenu";public static MenuConfig Load(BepInEx.BaseUnityPlugin owner,string filename)=>new();public static void NotifyChanged(string id){Notifications++;}
 }
 public static class LocalizationApi{public static string GetText(string id,string key)=>key;}
 public abstract class SettingsProvider
 {
  public virtual bool ReadOnly(BepInEx.Configuration.ConfigEntryBase e)=>false;public virtual string Hint(BepInEx.Configuration.ConfigEntryBase e)=>"";public virtual string Status=>"";
  public virtual void Validate(IDictionary<BepInEx.Configuration.ConfigEntryBase,object> c){}
  public virtual Confirmation Confirm(IDictionary<BepInEx.Configuration.ConfigEntryBase,object> c)=>null;
 }
 public class Confirmation{public Confirmation(string title,string text){}}
}
namespace BepInEx.Logging
{
 public class ManualLogSource { public void LogInfo(object o){} public void LogWarning(object o){} public void LogError(object o){} public void LogDebug(object o){} }
}
namespace HarmonyLib
{
 [AttributeUsage(AttributeTargets.Method,AllowMultiple=true)] public class HarmonyPatch:Attribute {public HarmonyPatch(Type t,string m){} public HarmonyPatch(Type t,string m,Type[] args){} }
 public class HarmonyTranspiler:Attribute{}
 public class CodeInstruction
 {
  public System.Reflection.Emit.OpCode opcode;public object operand;
  public CodeInstruction(System.Reflection.Emit.OpCode code,object value=null){opcode=code;operand=value;}
 }
 public class HarmonyPrefix:Attribute{} public class HarmonyPostfix:Attribute{} public class HarmonyFinalizer:Attribute{}
 public class Harmony
 {
  public static bool Patched;public Harmony(string id){}
  public Processor CreateClassProcessor(Type type,bool value)=>new();public void UnpatchSelf(){Patched=false;}
  public class Processor{public List<int> Patch(){Patched=true;return new(){1};}}
 }
 public static class AccessTools
 {
  public static FieldInfo Field(Type t,string name)=>t.GetField(name,BindingFlags.Instance|BindingFlags.Static|BindingFlags.Public|BindingFlags.NonPublic);
  public static PropertyInfo Property(Type t,string name)=>t.GetProperty(name,BindingFlags.Instance|BindingFlags.Static|BindingFlags.Public|BindingFlags.NonPublic);
 }
}
namespace ExitGames.Client.Photon
{
 public enum ConnectionProtocol {Udp,Tcp} public enum PeerStateValue{Disconnected,Connected}
 public class PhotonPeer {public ConnectionProtocol TransportProtocol;public PeerStateValue PeerState;}
}
namespace UnityEngine
{
 public static class Time{public static float realtimeSinceStartup=10;}
 public class Object {public static T[] FindObjectsOfType<T>()=>Array.Empty<T>();}
 public static class Resources{public static T[] FindObjectsOfTypeAll<T>()=>PhotonRegionOptionSelector.Existing.Cast<object>().Concat(OptionsSettingsMenu.Existing).OfType<T>().ToArray();}
 public class GameObject{public Scene scene=new();}public class Scene{public bool IsValid()=>true;}
}
public enum CloudRegionCode {none=4,eu=0,cn=11}
public enum EncryptionMode {PayloadEncryption,DatagramEncryption}
public enum ConnectionState {Disconnected,Connecting,Connected,Disconnecting,InitializingApplication}
public class FakePeer:ExitGames.Client.Photon.PhotonPeer
{
 public EncryptionMode EncryptionMode;
 public string MasterServerAddress{get;set;}
 public CloudRegionCode CloudRegion{get;set;}
}
public class ServerSettings
{
 public enum HostingOption{BestRegion,SelfHosted}
 public HostingOption HostType;
 public string ServerAddress,AppID;
 public int ServerPort;
 public ExitGames.Client.Photon.ConnectionProtocol Protocol;
 public void UseMyServer(string a,int p,string id){HostType=HostingOption.SelfHosted;ServerAddress=a;ServerPort=p;AppID=id;}
}
public static class PhotonNetwork
{
 public static string ServerAddress=>LastAddress??"cloud.example:5055";public static string Server=>"MasterServer";
 public static FakePeer networkingPeer=new FakePeer();
 public static ServerSettings PhotonServerSettings=new ServerSettings();
 public static bool inRoom;
 public static bool offlineMode;
 public static object room;
 public static ConnectionState connectionState=>offlineMode||networkingPeer.PeerState==ExitGames.Client.Photon.PeerStateValue.Connected?ConnectionState.Connected:ConnectionState.Disconnected;
 public static string LastAddress,LastVersion,LastAppId;public static int LastPort,Calls;
 public static bool SubmitResult=true;
 public static void Disconnect(){networkingPeer.PeerState=ExitGames.Client.Photon.PeerStateValue.Disconnected;}
 public static void SwitchToProtocol(ExitGames.Client.Photon.ConnectionProtocol cp){networkingPeer.TransportProtocol=cp;}
 public static bool ConnectToMaster(string a,int p,string id,string version){LastAddress=a;LastPort=p;LastAppId=id;LastVersion=version;Calls++;return SubmitResult;}
}
public enum NetConnectionState{OfflineMode}
public static class NetConnectAndJoinRoom
{
 public static CloudRegionCode PhotonRegion=CloudRegionCode.cn;
 public static int Disconnects;
 public static void RequestConnectionState(NetConnectionState state,bool silent){Disconnects++;PhotonNetwork.Disconnect();}
}
public class T17NetConnectAndJoinRoom {public static T17NetConnectAndJoinRoom Instance=new T17NetConnectAndJoinRoom();public string AppVersion="native-version";}
public class T17NetConnectAgent{}
public class PauseMenu{}
public class Platform
{
 public enum OnlineAccessErrorCode {OnlineAccessOK,NotConnectedToNet}
 public delegate void OnlineAreaEntryResponderCallback(OnlineAccessErrorCode code,bool show);
 public delegate void OnlineAreaEntryCheckCallback(bool allowed,OnlineAccessErrorCode code,bool handled);
 public bool Online;public int AccessCalls,OnlineCalls;
 public virtual bool OnlineCheck(){OnlineCalls++;return Online;}
 public virtual void GetOnlineAccessCode(OnlineAreaEntryResponderCallback callback,bool show)
 {AccessCalls++;callback(Online?OnlineAccessErrorCode.OnlineAccessOK:OnlineAccessErrorCode.NotConnectedToNet,show);}
}
public class SteamPlatform:Platform{}
public static class T17NetInvites {public static CloudRegionCode Region=CloudRegionCode.none;}
namespace TES2.LanMod
{
 public static class PhotonLiteServer
 {
  public static bool Running,BindResult=true;
  public static int Starts,Stops,ListenPort;
  public static string AdvertisedHost;public static int AdvertisedPort;
  public static bool Start(int port,ILog log,bool verbose){ListenPort=port;Starts++;Running=BindResult;return Running;}
  public static bool Start(int port,ILog log,bool verbose,string host,int externalPort){AdvertisedHost=host;AdvertisedPort=externalPort;return Start(port,log,verbose);}
  public static void Stop(){Stops++;Running=false;}
 }
}
public class T17Text{public string Value;public void SetNonLocalizedText(string s){Value=s;}}
public static class T17DialogBoxManager{public static int Dialogs;public static bool HasAnyOpenDialogs()=>false;public static T17DialogBox GetDialog(bool a,object b,bool c)=>new();}
public static class ErrorDialogHandler{public enum Type{None}public static bool HasErrorsToShow()=>false;}
public static class NetGoOnlineHelper{public static bool IsActive=>false;}
public class GlobalStart
{
 public enum GLOBALSTART_MODE{SHOW_FRONTEND,IN_LEVEL,END_LEVEL_BEHIND_RESULTS}
 public static GlobalStart GetInstance()=>new();public GLOBALSTART_MODE GetMode()=>GLOBALSTART_MODE.SHOW_FRONTEND;
}
public class T17DialogBox
{
 public enum Symbols{Error}
 public void Initialize(bool a,bool b,bool c,string d,string e,string f,string g,string h,Symbols i,bool j,bool k,ErrorDialogHandler.Type l){}
 public void Show(){T17DialogBoxManager.Dialogs++;}
}
public class BaseOptionItem
{
 protected float m_InitialValue,m_CurrentValue;
 protected bool m_bDirty;
 public bool IsDirty=>m_bDirty;
 public void ResetToInitialValue(){m_CurrentValue=m_InitialValue;SyncUIObject();m_bDirty=false;}
 protected virtual void SyncUIObject(){}
}
public class PhotonRegionOptionItem:BaseOptionItem
{
 private PhotonRegionOptionSelector m_Option;
 public PhotonRegionOptionItem(PhotonRegionOptionSelector selector){m_Option=selector;selector.m_TheOption=this;m_CurrentValue=m_InitialValue=1;_ = new OptionsSettingsMenu(this);}
 public void Initialise(){m_Option.SetFromRegion(NetConnectAndJoinRoom.PhotonRegion);m_CurrentValue=m_InitialValue=m_Option.GetCurrent().m_OptionValue;m_bDirty=false;if(HarmonyLib.Harmony.Patched&&TE2_Lan.Plugin.Instance!=null)TE2_Lan.RegionIntegration.Initialise(this);}
 public float Initial=>m_InitialValue;public float Current=>m_CurrentValue;
 public void Changed(){m_CurrentValue=m_Option.GetCurrent().m_OptionValue;m_bDirty=m_CurrentValue!=m_InitialValue;}
 protected override void SyncUIObject(){m_Option.SetFromOptionsSettingValue(m_CurrentValue);}
}
public class OptionsSettingsMenu
{
 public static List<object> Existing=new();private BaseOptionItem[] m_Options;public UnityEngine.GameObject gameObject=new();
 public OptionsSettingsMenu(BaseOptionItem item){m_Options=new[]{item};Existing.Add(this);}
}
public class PhotonRegionOptionSelector
{
 public static List<PhotonRegionOptionSelector> Existing=new();
 public PhotonRegionOptionSelector(){Existing.Add(this);}
 public UnityEngine.GameObject gameObject=new();public PhotonRegionOptionItem m_TheOption;
 private static LookupData[] m_LookupTable={new(1,CloudRegionCode.none,"Auto"),new(2,CloudRegionCode.eu,"Europe"),new(3,(CloudRegionCode)1,"US"),new(4,(CloudRegionCode)2,"Asia"),new(5,CloudRegionCode.cn,"China"),new(6,(CloudRegionCode)12,"Russia")};
 public int m_CurrentIndex;
 public T17Text m_UIObject=new T17Text();
 public LookupData GetCurrent()=>m_LookupTable[m_CurrentIndex];
 public void SetFromRegion(CloudRegionCode region){for(int i=0;i<m_LookupTable.Length;i++)if(m_LookupTable[i].m_PhotonRegion==region)m_CurrentIndex=i;}
 public void SetFromOptionsSettingValue(float value){for(int i=0;i<m_LookupTable.Length;i++)if(m_LookupTable[i].m_OptionValue==value)m_CurrentIndex=i;}
 public void SelectNext(){m_CurrentIndex=(m_CurrentIndex+1)%m_LookupTable.Length;}
 public void SelectPrevious(){m_CurrentIndex=(m_CurrentIndex+m_LookupTable.Length-1)%m_LookupTable.Length;}
 public class LookupData
 {
  public float m_OptionValue;public CloudRegionCode m_PhotonRegion;public string m_Description;
  public LookupData(float v,CloudRegionCode r,string d){m_OptionValue=v;m_PhotonRegion=r;m_Description=d;}
 }
}
