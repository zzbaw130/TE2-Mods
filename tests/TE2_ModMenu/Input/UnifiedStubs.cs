using System;
using System.Collections.Generic;
using System.Linq;
using Rewired;
using UnityEngine;

namespace BepInEx
{
    public class BaseUnityPlugin {public Info Info=new();}
    public class Info {public Metadata Metadata=new();}
    public class Metadata {public string GUID="fixture",Name="Fixture";}
}
namespace BepInEx.Configuration
{
    public struct KeyboardShortcut {public KeyCode MainKey;public KeyCode[] Modifiers;public KeyboardShortcut(KeyCode key,params KeyCode[] modifiers){MainKey=key;Modifiers=modifiers;}}
}
namespace UnityEngine.EventSystems
{
    public class PointerEventData {public PointerEventData(T17EventSystem events){}public Vector2 position;}
    public struct RaycastResult {public GameObject gameObject;}
}
public class GlobalStart
{
    public enum GLOBALSTART_MODE {IN_LEVEL,FRONTEND}public GLOBALSTART_MODE Mode=GLOBALSTART_MODE.IN_LEVEL;
    public static GlobalStart Instance=new();public static GlobalStart GetInstance()=>Instance;public GLOBALSTART_MODE GetMode()=>Mode;
}
public static class T17DialogBoxManager
{
    public static HashSet<Gamer> Blocked=new();public static bool HasDialogsForGamer(Gamer gamer)=>Blocked.Contains(gamer);
}
public class T17EventSystemsManager
{
    public static T17EventSystemsManager Instance=new();public readonly Dictionary<Gamer,T17EventSystem> Systems=new();
    public T17EventSystem GetEventSystemForGamer(Gamer gamer)=>Systems.TryGetValue(gamer,out var value)?value:null;
}
namespace TE2_ModMenu
{
    public enum KeyboardPage {Game,Map,Minigame,Self,Interaction,Pause}
    public static class KeyboardApi {public static bool IsContext(Rewired.Player p,KeyboardPage page)=>BindingRuntime.Context(p)==ExternalBindings.Context(page);}
    internal class ExternalBinding
    {
        internal string Id,Name,OwnerName,Page,ControllerDefault;internal string[] Contexts,SharedInputWith;internal KeyBinding Default;internal InputValueKind Kind;
        internal bool PollOnly,Enabled=true;internal Action<InputActionEvent> PlayerPressed;
        internal string OwnerId=>Id.Substring(0,Id.IndexOf('/'));
        internal KeyBinding Binding=>Default;
        internal bool Active(string context)=>Enabled&&Contexts.Contains(context);
    }
    internal static class ExternalBindings
    {
        internal static List<ExternalBinding> All=new();
        internal static string Identifier(string id)=>id;
        internal static string Context(KeyboardPage p)=>p==KeyboardPage.Game?"游戏":p==KeyboardPage.Map?"地图":p.ToString();
        internal static string[] Contexts(KeyboardPage p,KeyboardPage[] pages)=>new[]{Context(p)}.Concat(pages.Select(Context)).Distinct().ToArray();
        internal static KeyBinding From(BepInEx.Configuration.KeyboardShortcut key)=>new(key.MainKey);
        internal static void Add(ExternalBinding binding)=>All.Add(binding);
    }
}
