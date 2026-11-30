using System;
using System.Collections.Generic;
using System.Linq;
namespace ExitGames.Client.Photon
{
    public class Hashtable:Dictionary<object,object>
    {public new object this[object key] {get {object v;return TryGetValue(key,out v)?v:null;}set{base[key]=value;}}}
}
namespace BepInEx.Configuration
{
    public class ConfigEntryBase {public object BoxedValue;}
    public class ConfigEntry<T>:ConfigEntryBase
    {
        public event EventHandler SettingChanged;
        public ConfigEntry(T value){BoxedValue=value;}
        public T Value {get{return (T)BoxedValue;}set{if(object.Equals(BoxedValue,value))return;BoxedValue=value;if(SettingChanged!=null)SettingChanged(this,EventArgs.Empty);}}
    }
    public class ConfigFile {public bool SaveOnConfigSet=true;public int Saves;public void Save(){Saves++;}}
}
namespace UnityEngine
{
    public class Component
    {
        public GameObject gameObject=new GameObject();
        public T GetComponent<T>() where T:class {Resources.ComponentLookups++;if(this is T)return this as T;object v;return gameObject.Components.TryGetValue(typeof(T),out v)?v as T:null;}
    }
    public class GameObject {public bool activeInHierarchy;public Scene scene=new Scene();public readonly Dictionary<Type,object> Components=new Dictionary<Type,object>();}
    public struct Scene {public bool IsValid(){return true;}}
    public static class Resources
    {
        public static readonly List<Component> All=new List<Component>();public static int Scans,ComponentLookups;
        public static T[] FindObjectsOfTypeAll<T>() {Scans++;return All.OfType<T>().ToArray();}
    }
    public static class Time {public static float realtimeSinceStartup;}
}
class Character:UnityEngine.Component {}
class Player:Character {}
class DeskInteraction:UnityEngine.Component {public Character Owner;public Character GetOwner(){return Owner;}}
class ItemContainer:UnityEngine.Component
{
    public enum ItemContainerType {Inmate,Guard,Desk,Other}
    public ItemContainerType m_ContainerType;public int m_MaxSize=6,m_MaxHiddenSize=6;
    public Character Owner;public DeskInteraction Desk;public readonly List<int> Items=new List<int>(),Hidden=new List<int>();
    public Character GetCharacterOwner(){return Owner;}public DeskInteraction GetDeskInteraction(){return Desk;}
    public int GetItemCount(){return Items.Count;}public int GetHiddenItemCount(){return Hidden.Count;}
    public bool RestoreItem(int id,bool hidden=false)
    {
        TE2_Qol.ContainerCapacity.BeforeAdd(this,hidden);
        var items=hidden?Hidden:Items;int limit=hidden?m_MaxHiddenSize:m_MaxSize;
        if(items.Count>=limit)return false;items.Add(id);return true;
    }
}
class PlayerInventoryMenu:UnityEngine.Component {public bool HasPerformedFirstTimeInitialise(){return false;}public void RefreshAllSlotsWithCurrentContainer(){}}
class PlayerInventoryHUD:UnityEngine.Component {public bool HasPerformedFirstTimeInitialise(){return false;}public void PopulateWithItemContainer(bool value){}}
class DeskMenu:UnityEngine.Component {public bool HasPerformedFirstTimeInitialise(){return false;}public void RefreshAllSlotsWithCurrentContainer(){}}
class PhotonPlayer
{
    public int ID;public bool IsLocal;public readonly ExitGames.Client.Photon.Hashtable CustomProperties=new ExitGames.Client.Photon.Hashtable();
    public static readonly List<PhotonPlayer> All=new List<PhotonPlayer>();
    public void SetCustomProperties(ExitGames.Client.Photon.Hashtable values,object expected,bool web){foreach(var pair in values)CustomProperties[pair.Key]=pair.Value;}
    public static PhotonPlayer Find(int id){return All.Find(p=>p.ID==id);}
}
class Room
{
    public readonly ExitGames.Client.Photon.Hashtable CustomProperties=new ExitGames.Client.Photon.Hashtable();public int Sends;
    public void SetCustomProperties(ExitGames.Client.Photon.Hashtable values,object expected,bool web){Sends++;foreach(var pair in values)CustomProperties[pair.Key]=pair.Value;}
}
static class PhotonNetwork
{
    public static Room room;public static PhotonPlayer player,masterClient;public static bool offlineMode,isMasterClient;public static int Kicks;
    public static bool CloseConnection(PhotonPlayer player){Kicks++;PhotonPlayer.All.Remove(player);return true;}
}
struct PhotonMessageInfo {}
class ItemManager:UnityEngine.Component
{
    public int Sent,Received;public Action OnReceive;
    public void SendLoadDataToClientRPC(PhotonPlayer player){Sent++;}
    public void RPC_RequestStateResponce_Yes(long[] items,int[] tracked,PhotonMessageInfo info){Received++;if(OnReceive!=null)OnReceive();}
}
enum NetConnectionState {OfflineMode}
static class NetConnectAndJoinRoom {public static int Disconnects;public static void RequestConnectionState(NetConnectionState state,bool silent){Disconnects++;}}
namespace TE2_Qol
{
    internal class TestLog
    {public readonly List<string> Errors=new List<string>();public void LogInfo(object text){}public void LogWarning(object text){}public void LogError(object text){Errors.Add(text.ToString());}}
    internal static class Plugin
    {
        internal static BepInEx.Configuration.ConfigFile Cfg=new BepInEx.Configuration.ConfigFile();internal static TestLog Log=new TestLog();
        internal static BepInEx.Configuration.ConfigEntry<int> BackpackSlots,DeskDrawerSlots,DeskHiddenSlots,PotatoReductionSeconds;
        internal static BepInEx.Configuration.ConfigEntry<float> DeskSearchRate,MovementRate;internal static BepInEx.Configuration.ConfigEntry<bool> SharePlayerDesks;
        internal static int BackpackCapacity(){return MultiplayerSession.Settings.Backpack;}internal static int DrawerCapacity(){return MultiplayerSession.Settings.Drawer;}internal static int HiddenCapacity(){return MultiplayerSession.Settings.Hidden;}
    }
    internal static class InventoryPaging {internal static void RestoreNative(PlayerInventoryMenu menu){}}
    internal static class NativeInventoryState {internal static void Restore(PlayerInventoryHUD menu,string name){}}
    internal static class HudPaging {internal static void Adjust(PlayerInventoryHUD menu){}}
    internal static class DeskTabs {internal static void Rebind(DeskMenu menu){}internal static void Shown(DeskMenu menu){}}
    internal static class DeskLayout {internal static void Prepare(DeskMenu menu){}internal static void Apply(DeskMenu menu,string reason){}}
    internal static class QoLMenuPage {internal static int Refreshes;internal static void RefreshNetworkState(){Refreshes++;}}
}

namespace TE2_ModMenu{internal static class MenuApi{internal static void NotifyChanged(string id){TE2_Qol.QoLMenuPage.RefreshNetworkState();}}}
