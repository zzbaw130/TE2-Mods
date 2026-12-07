using System.Reflection;
using System.Text.Json;
namespace HarmonyLib {
 public class HarmonyPatch:Attribute {} public class HarmonyPrefix:Attribute {} public class HarmonyPostfix:Attribute {} public class HarmonyTargetMethod:Attribute {}
 public static class AccessTools {
  public static FieldInfo Field(Type type,string name){return type.GetField(name,BindingFlags.Instance|BindingFlags.NonPublic|BindingFlags.Public);}
  public static MethodInfo Method(Type type,string name,Type[] parameters){return type.GetMethod(name,BindingFlags.Instance|BindingFlags.NonPublic|BindingFlags.Public,null,parameters,null);}
 }
}
public struct Vector3 {public float x;}
public class Transform {public Vector3 position;}
public class GameObject {public bool activeInHierarchy=true;}
public enum CharacterRole {Inmate,Guard,Medic}
public class Character {public CharacterRole m_CharacterRole;}
public class Player:Character{}
public class ItemData {public int m_ItemDataID;public string m_ItemLocalizationTag,name;public List<FunctionalityData> m_ItemFunctionalities;public bool IsOutfit()=>false;}
namespace TE2_Qol {
 internal static class ItemSpecificDetails {
  internal class Data {}
  internal static readonly HashSet<ItemData> ReadItems=new();
  internal static Data Read(ItemData item,IEnumerable<string> outfitUses){ReadItems.Add(item);return new();}
 }
}
public class FunctionalityData {public object m_Functionality;}
public class SharpeningFunctionality {public ItemData m_SharpenedItemData;}
public class RandomItemGroup {public List<ItemData> m_Items=new();}
public class ItemContainer {
 public enum ItemContainerType {Desk,DeskGuard,DeskInmate,Inmate,Guard,Dog,Toilet,Vendor,Job,SwagBag,Level,LevelObject,SolitaryKeys,Cutlrey,Bed}
 public ItemContainerType m_ContainerType;public List<ItemData> m_StartingItems=new(),m_TrackedItems=new();public List<RandomItemGroup> m_RandomGroups=new();public int[] m_RandomPercentages=Array.Empty<int>();public int m_MaxSize=6,m_NumberFromGroups=1;public bool m_bShouldConsiderItemRefresh=true;public GameObject gameObject=new();public Character Owner;public DeskInteraction Desk;public List<object> Components=new();
 public Character GetCharacterOwner(){return Owner;}public T GetComponent<T>() where T:class{return Desk as T;}public T[] GetComponents<T>(){return Components.OfType<T>().ToArray();}
}
public class DeskInteraction {public string m_DeskNameOverrideTag;public Character Owner;public Transform transform=new();public bool Refresh=true;public Character GetOwner(){return Owner;}public bool AllowRefresh(){return Refresh;}}
public class RoomBlob {public enum eLocation {NowhereSpecial,Infirmary,InfirmaryStockRoom,Maintenance,ContrabandRoom}public eLocation location;}
public class RoomManager {public static RoomManager Instance;public bool Ready=true;public Dictionary<int,RoomBlob> Rooms=new();public static RoomManager GetInstance(){return Instance;}public bool IsInited(){return Ready;}public RoomBlob LookUpRoom(Vector3 pos){return Rooms.GetValueOrDefault((int)pos.x);}}
public class SpawnItemLimits {public class ItemLimit {public ItemData m_Item;public int m_Min,m_Max=2;}public List<ItemLimit> m_ItemLimits=new();}
public class ItemContainerManager {public static ItemContainerManager Instance;private Dictionary<ItemContainer.ItemContainerType,List<ItemContainer>> m_AllItemContainers=new();public SpawnItemLimits m_SpawnItemLimits;public static ItemContainerManager GetInstance(){return Instance;}public void Add(ItemContainer c){if(!m_AllItemContainers.TryGetValue(c.m_ContainerType,out var list))m_AllItemContainers[c.m_ContainerType]=list=new();list.Add(c);} }
public class ItemManager {public static ItemManager Instance;public Dictionary<int,ItemData> Items=new();public static ItemManager GetInstance(){return Instance;}public ItemData GetItemDataWithID(int id){return Items.GetValueOrDefault(id);}public List<ItemData> GetAllowedList(){return Items.Values.ToList();}}
public class Recipe {public ItemData m_Product;public List<ItemData> m_Ingredients=new();}
public class CraftManager {public static CraftManager Instance;public List<Recipe> Recipes=new();public static CraftManager GetInstance(){return Instance;}public List<Recipe> GetCurrentRecipes(){return Recipes;}}
public class VendorManager {public class Weighted {public int chance;public RandomItemGroup itemGroup;}public static VendorManager Instance;public int m_MaxItems=3;public List<Weighted> m_PossibleItemSets=new();public static VendorManager GetInstance(){return Instance;}}
public class InteractiveObject{}
public class FishingInteraction:InteractiveObject {public ItemData m_FishRewardItem;}
public class Stage {public ItemData m_ItemRequired;}
public class CivilianClothesEscapeInteraction {public ItemData m_RequiredOutfit;public List<Stage> m_Stages;}
public class MultiStageTransferInteraction:InteractiveObject {public object m_InteractableItem;public List<Stage> m_Stages;}
public class InteractiveObjectManager {public static InteractiveObjectManager Instance;private List<InteractiveObject> m_InteractiveObjects=new();public static InteractiveObjectManager GetInstance(){return Instance;}}
public class ItemProcessorBase {public List<ItemData> Outputs=new();public List<ItemData> GetOutputItemTypes(){return Outputs;}}
public class CookingItemProcessor:ItemProcessorBase{}
public class MultistageItemConverter {public List<ItemData> Outputs=new();public List<ItemData> GetPossibleOutputItemTypes(){return Outputs;}}
public class PlantPatch:MultistageItemConverter{}
public static class Localization {
 public enum GameSupportedLanguages {Unset,English,Chinese,Japanese,Korean}
 public static GameSupportedLanguages LanguageOverride=GameSupportedLanguages.Chinese;
 public delegate void LocalizationEvent();public static event LocalizationEvent OnLanguageChanged;
 public static Dictionary<string,Dictionary<string,string>> Native=new();public static void Raise(){OnLanguageChanged?.Invoke();}
 public static bool Get(string key,out string text,GameSupportedLanguages language){language=language==GameSupportedLanguages.Unset?LanguageOverride:language;string code=language==GameSupportedLanguages.Chinese?"zh":language==GameSupportedLanguages.Japanese?"ja":language==GameSupportedLanguages.Korean?"ko":"en";if(Native.TryGetValue(key,out var values)&&values.TryGetValue(code,out text)&&text!=null)return true;text="M: "+key+" "+language;return false;}
}
namespace TE2_ModMenu {
 public static class LocalizationApi {
  public static JsonElement Strings;
  public static string CurrentLanguage {get{return Localization.LanguageOverride==Localization.GameSupportedLanguages.Chinese?"zh-CN":Localization.LanguageOverride==Localization.GameSupportedLanguages.Japanese?"ja":Localization.LanguageOverride==Localization.GameSupportedLanguages.Korean?"ko":"en";}}
  public static string GetText(string owner,string key){var item=Strings.GetProperty(key);return item.TryGetProperty(CurrentLanguage,out var text)?text.GetString():item.GetProperty("en").GetString();}
  public static string FormatText(string owner,string key,params object[] args){return string.Format(System.Globalization.CultureInfo.InvariantCulture,GetText(owner,key),args);}
 }
}
