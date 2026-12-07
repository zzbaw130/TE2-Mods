// Event-flow substitutes only. Native signatures and IL are checked separately
// against the actual game and production plugin using Mono.Cecil.
using System;
using System.Collections.Generic;
using System.Reflection;

namespace BepInEx
{
    public class BaseUnityPlugin
    {
        public Configuration.ConfigFile Config = new Configuration.ConfigFile();
        public TestLogger Logger = new TestLogger();
    }
    public class TestLogger { public void LogInfo(object value) { } public void LogError(object value) { } public void LogWarning(object value) { } }
    public class BepInDependency:Attribute{public BepInDependency(string id,string minimumVersion=null){}}
    public class BepInPlugin : Attribute { public BepInPlugin(string id, string name, string version) { } }
    public static class Paths { public static string BepInExRootPath; }
}
namespace BepInEx.Configuration
{
    public class ConfigEntry<T> { public T Value; }
    public class ConfigFile
    {
        public ConfigEntry<bool> Enabled;
        public ConfigEntry<T> Bind<T>(string section, string key, T value, string description)
        {
            var entry = new ConfigEntry<T> { Value = value };
            if (entry is ConfigEntry<bool> flag) Enabled = flag;
            return entry;
        }
    }
}
namespace HarmonyLib
{
    public class HarmonyPatch : Attribute { public HarmonyPatch(Type type, string name, Type[] args) { } }
    public class Harmony
    {
        public Harmony(string id) { }
        public Processor CreateClassProcessor(Type type, bool allow) { return new Processor(); }
        public void UnpatchSelf() { }
    }
    public class Processor { public List<int> Patch() { return new List<int> { 1 }; } }
    public static class AccessTools { public static FieldInfo Field(Type type, string name) { return type.GetField(name, BindingFlags.NonPublic | BindingFlags.Instance); } }
}
public enum RPC_CallContexts { Unknown }
public class T17NetView { public int ownerId = 3; public bool isMine = true; }
public static class T17NetManager { public static bool IsMasterClient = true; }
public class Gamer
{
    public static Gamer[] All;
    public static Gamer[] GetAllGamers() { return All; }
    public bool Local = true, m_bActive = true;
    public string m_GamerName = "Host";
    public Player m_PlayerObject = new Player();
    public bool IsLocal() { return Local; }
}
public class CharacterCustomisation { public string m_DisplayName = "Host Character"; }
public class Player
{
    public T17NetView m_NetView = new T17NetView();
    public CharacterStats m_CharacterStats = new CharacterStats();
    public ItemContainer m_ItemContainer = new ItemContainer();
    public CharacterCustomisation m_CharacterCustomisation = new CharacterCustomisation();
}
public class CharacterStats
{
    public float Money;
    public bool LocallyOwned = true;
    public int RemoteRequests;
    public void IncreaseMoney(float amount) { if (!LocallyOwned) RemoteRequests++; Money = Math.Clamp(Money + amount, 0, 999); }
}
public class ChatFeedHUD
{
    public UnityEngine.GameObject gameObject = new UnityEngine.GameObject();
    public bool HasPerformedFirstTimeInitialise() { return true; }
    public Gamer CurrentGamer = new Gamer();
    public List<string> Messages = new List<string>();
    public void AddFeedMessage(string message) { Messages.Add(message); }
    public void FadeUp() { }
}
public class BaseItemFunctionality { public enum Functionality { Key } }
public class KeyFunctionality : BaseItemFunctionality { public bool IsHidden; }
public class ItemData
{
    public int m_ItemDataID;
    public string m_ItemLocalizationTag;
    public string name;
    public KeyFunctionality Key;
    public BaseItemFunctionality HasFunctionality(BaseItemFunctionality.Functionality type) { return Key; }
}
public class Item { public int DataId; }
public class ItemContainer
{
    public List<Item> Items = new List<Item>();
    public int Capacity = 6;
    public bool Reject;
    public Action AfterAdded;
    public bool IsVisibleFull() { return Items.Count >= Capacity; }
    public int GetFreeSpaceCount() { return Capacity - Items.Count; }
    public bool AddItemRPC(Item item, bool hidden, RPC_CallContexts context)
    {
        if (hidden || Reject || IsVisibleFull()) return false;
        Items.Add(item); AfterAdded?.Invoke(); return true;
    }
}
public class ItemManager
{
    public static ItemManager Current;
    public static ItemManager GetInstance() { return Current; }
    public bool DataInitialised = true;
    private List<ItemData> m_ExistingItemData;
    private List<ItemData> m_AllowedItems;
    public int Generated, Released, LastOwner, LastTracking;
    public bool Immediate = true, ReturnNull, Throw;
    private int _next;
    private readonly Queue<Action> _callbacks = new Queue<Action>();
    public delegate void ItemManagerEvent(Item item, int eventId);
    public ItemManager(List<ItemData> data, bool fallback = false)
    { m_ExistingItemData = fallback ? new List<ItemData>() : data; m_AllowedItems = data; }
    public ItemData GetItemDataWithID(int id) { return (m_ExistingItemData.Count > 0 ? m_ExistingItemData : m_AllowedItems).Find(x => x != null && x.m_ItemDataID == id); }
    public int AssignItemRPC(int owner, int dataId, ItemManagerEvent callback, ref int requestId, int tracking)
    {
        if (Throw) throw new InvalidOperationException("test allocation failure");
        requestId = ++_next;
        int responseId = requestId;
        Generated++; LastOwner = owner; LastTracking = tracking;
        Action complete = () => callback(ReturnNull ? null : new Item { DataId = dataId }, responseId);
        if (Immediate) complete(); else _callbacks.Enqueue(complete);
        return responseId;
    }
    public void Respond() { _callbacks.Dequeue()(); }
    public void RequestReleaseItem(Item item, RPC_CallContexts context) { Released++; }
}
public static class Localization
{
    public enum GameSupportedLanguages { Unset, English, Chinese }
    public static bool Get(string tag, out string text, GameSupportedLanguages language)
    {
        text = tag == "soap" ? (language == GameSupportedLanguages.English ? "Soap" : "肥皂") :
            tag == "sock" ? (language == GameSupportedLanguages.English ? "Sock" : "袜子") : "隐藏钥匙";
        return true;
    }
}

namespace TE2_ModMenu{public static class MenuApi{public const string PluginId="TE2_ModMenu";public static MenuConfig Load(BepInEx.BaseUnityPlugin owner,string name){return new MenuConfig{File=owner.Config};}}public class MenuConfig{public BepInEx.Configuration.ConfigFile File;public string GetText(string key)=>key;public BepInEx.Configuration.ConfigEntry<T> Get<T>(string section,string key){return File.Bind(section,key,(T)(object)true,"");}public void SetLifecycle(IModLifecycle handler,BepInEx.Configuration.ConfigEntry<bool> preference){if(preference.Value)handler.Start();}}}
namespace TE2_ModMenu
{
    public interface IModLifecycle { void Start(); StopResult Stop(); }
    public sealed class StopResult
    {
        public bool Success;
        public string Reason;
        public static StopResult Ok(string reason = "") { return new StopResult { Success = true, Reason = reason }; }
        public static StopResult Failed(string reason) { return new StopResult { Reason = reason }; }
    }
    public static class NetworkApi { public static int Generation { get; set; } }
    public static class LocalizationApi
    {
        public static string CurrentLanguage { get { return TestLocalization.Language; } }
        public static string GetText(string pluginId, string key)
        {
            if (pluginId != "TE2_ChatCheat") throw new Exception("Wrong localization owner");
            return TestLocalization.Get(key);
        }
        public static string FormatText(string pluginId, string key, params object[] args)
        { return string.Format(System.Globalization.CultureInfo.GetCultureInfo(CurrentLanguage), GetText(pluginId, key), args); }
    }
}
// Unity UI is inspected from the compiled production DLL rather than simulated.
namespace TE2_ChatCheat
{
    internal static class ChatCompletionView { internal static void Attach(ChatFeedHUD hud) { } internal static void Shutdown() { } internal static string CompleteForSubmit(ChatFeedHUD hud, string message) { return message; } }
    internal static class ChatCompletionAttachPatch { }
    internal static class ChatCompletionKeyPatch { }
}
namespace UnityEngine
{
    public static class Resources { public static T[] FindObjectsOfTypeAll<T>() { return new T[0]; } }
    public class GameObject { public Scene scene; }
    public struct Scene { public bool IsValid() { return true; } }
}
