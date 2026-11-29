using System.Collections.Generic;
using UnityEngine;
// Managed stand-ins allow the actual index to run without starting Unity.
class TrackingTransform {public Vector3 position;}
class TrackingName {public string m_DisplayName;}
enum CharacterRole {Inmate,Guard,Medic,Dog}
class Character
{
    public int Identity;public TrackingName m_CharacterCustomisation=new TrackingName();
    public CharacterRole m_CharacterRole;
    public TrackingTransform transform=new TrackingTransform();public ItemContainer m_ItemContainer;
    public int GetInstanceID(){return Identity;}
}
class Player:Character
{
    public MapItemTracker m_MapItemTracker;
    public static readonly List<Player> All=new List<Player>();public static List<Player> GetAllPlayers(){return All;}
}
class Item {public int ItemDataID;public bool Key,Keycard;}
class MapItemTracker
{
    public class NetSaveData{public readonly List<NetContainerData> m_SerializedData=new List<NetContainerData>();public class NetContainerData{public int viewID;public readonly List<int> itemViewIDs=new List<int>();}}
    public int Viewed,Closed;public readonly HashSet<ItemContainer> Tracked=new HashSet<ItemContainer>();
    public static bool IsTrackableItem(Item item){return item.Key||item.Keycard;}
    public bool IsTracked(ItemContainer container){return Tracked.Contains(container);}
    public void OnContainerViewed(ItemContainer container){Viewed++;}public void OnContainerClosed(ItemContainer container){Closed++;}
}
class T17NetView
{
    public static readonly Dictionary<int,object> Views=new Dictionary<int,object>();
    public static T Find<T>(int id) where T:class {object value;return Views.TryGetValue(id,out value)?value as T:null;}
}
class ItemContainer
{
    public enum ItemContainerType {Desk,DeskGuard,DeskInmate,Inmate,Guard,Vendor}
    public ItemContainerType m_ContainerType;private static int Next;private int Identity=++Next;
    public int GetInstanceID(){return Identity;}
    public delegate void ItemContainerChangedEvent();
    public ItemContainerChangedEvent OnItemsChangedEvent;
    public Character Owner;
    public readonly List<Item> Items=new List<Item>(),Hidden=new List<Item>();
    public int Reads;
    public Character GetCharacterOwner(){return Owner;}
    public bool HasSpecificItem(int id){return Items.Exists(i=>i.ItemDataID==id);}
    public int GetItemCount(){return Items.Count;}
    public int GetHiddenItemCount(){return Hidden.Count;}
    public Item GetItem(int i){Reads++;return Items[i];}
    public Item GetHiddenItem(int i){Reads++;return Hidden[i];}
}
class AICharacter {public Character m_Character;}
class NPCManager
{
    public static NPCManager Instance;public List<AICharacter> m_AICharacters=new List<AICharacter>();
    public static NPCManager GetInstance(){return Instance;}
}
class Vendor
{
    public Character Character;public ItemContainer Container;
    public Character GetCharacter(){return Character;}public ItemContainer GetItemContainer(){return Container;}
}
class VendorManager
{
    public static VendorManager Instance;public readonly Dictionary<Character,Vendor> Vendors=new Dictionary<Character,Vendor>();
    public static VendorManager GetInstance(){return Instance;}
    public Vendor GetVendorForCharacter(Character character,out bool success){Vendor vendor;success=Vendors.TryGetValue(character,out vendor);return vendor;}
}
class DeskInteraction
{
    public static readonly List<DeskInteraction> Inmates=new List<DeskInteraction>(),Players=new List<DeskInteraction>();
    public int Identity;public Character Owner;public ItemContainer m_LinkedItemContainer;
    public TrackingTransform transform=new TrackingTransform();
    public int GetInstanceID(){return Identity;}
    public Character GetOwner(){return Owner;}
    public static List<DeskInteraction> GetInmateDesks(){return Inmates;}
    public static List<DeskInteraction> GetPlayerDesks(){return Players;}
}
