using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using BepInEx;
using BepInEx.Bootstrap;
using BepInEx.Configuration;
using Newtonsoft.Json.Linq;
using Rewired;
using UnityEngine;
using UnityEngine.UI;

namespace TE2_ModMenu
{
    public enum KeyboardPage{Game,Map,Minigame,Self,Interaction,Pause}
    /// <summary>Register an action at runtime, or declare actions in the plugin's *.modmenu.json beside the plugin DLL.</summary>
    public static class KeyboardApi
    {
        public static void Register(BaseUnityPlugin owner,string id,string name,KeyboardPage page,KeyboardShortcut key,Action pressed,params KeyboardPage[] activePages)
        {
            if(owner==null||pressed==null)throw new ArgumentNullException("owner/pressed");
            ExternalBindings.Add(new ExternalBinding{Id=owner.Info.Metadata.GUID+"/"+ExternalBindings.Identifier(id),Name=name,OwnerName=owner.Info.Metadata.Name,Page=ExternalBindings.Context(page),
                Contexts=ExternalBindings.Contexts(page,activePages),Default=ExternalBindings.From(key),Pressed=pressed});
        }
        /// <summary>Temporarily inherit selected native actions and their source-page bindings.
        /// Dispose the registration when the owning plugin unloads.</summary>
        public static IDisposable RegisterInputInheritance(BaseUnityPlugin owner,string id,KeyboardPage target,KeyboardPage source,string[] actions,Func<bool> enabled,Func<InGameRootMenu,bool> available)
        {
            if(owner==null||enabled==null)throw new ArgumentNullException("owner/enabled");
            return InputInheritance.Register(owner.Info.Metadata.GUID+"/"+ExternalBindings.Identifier(id),
                ExternalBindings.Context(target),ExternalBindings.Context(source),actions,
                delegate{return owner!=null&&owner.isActiveAndEnabled&&LifecycleControl.Enabled(owner.Info.Metadata.GUID)&&enabled();},available);
        }
        public static MappedActionInput GetActionInput(Rewired.Player player,string action,ControllerType device)
        {return ActionInputReader.Read(player,action,device);}
        public static bool GetButtonExcept(Rewired.Player player,string action,ControllerType excluded)
        {return ActionInputReader.HeldExcept(player,action,excluded);}
        private static readonly KeyBinding Unbound=new KeyBinding(KeyCode.None);
        public static KeyBinding GetBinding(string pluginId,string id)
        {if(!LifecycleControl.Enabled(pluginId))return Unbound;foreach(var action in ExternalBindings.All)if(action.Id==pluginId+"/"+id)return action.ControllerOnly?Unbound:action.Binding;return Unbound;}
        public static bool IsContext(Rewired.Player player,KeyboardPage page)
        {return player!=null&&BindingRuntime.Context(player)==ExternalBindings.Context(page);}
        public static IDisposable RegisterPointerFilter(BaseUnityPlugin owner,string id,int priority,Func<T17Button,UnityEngine.EventSystems.PointerEventData,bool> filter)
        {return PointerFilters.Register(owner,id,priority,filter);}
        public static bool FilterPointerClick(T17Button button,UnityEngine.EventSystems.PointerEventData data)
        {return PointerFilters.Process(button,data);}
        public static string GetBindingLabel(string pluginId,string id)
        {foreach(var action in ExternalBindings.All)if(action.Id==pluginId+"/"+id)return action.Binding.ToString();return "未绑定";}
    }
    internal sealed class ExternalBinding
    {
        internal string Id,Name,Page,OwnerName,NameKey,OwnerNameKey;
        internal LocalizationTable Localization=LocalizationTable.Empty;
        private string _ownerId;
        internal string OwnerId {get{return _ownerId??(_ownerId=Id.Substring(0,Id.IndexOf('/')));}}
        internal bool Visible=true;
        internal bool ControllerOnly;
        internal string DisplayName
        {
            get
            {
                string owner=OwnerName??Id.Split('/')[0],name=Name;
                if(NameKey!=null||OwnerNameKey!=null)
                {
                    string language=LocalizationApi.CurrentLanguage;
                    if(OwnerNameKey!=null)owner=Localization.GetText(OwnerNameKey,language,owner);
                    if(NameKey!=null)name=Localization.GetText(NameKey,language,name);
                }
                return ActionLabels.Qualify(owner,name);
            }
        }
        internal string[] Contexts,LegacyBindingIds,SharedInputWith;
        internal InputUseScope Scopes;
        internal bool PollOnly;
        internal KeyBinding Default;
        internal Action Pressed,Registered;
        internal Action<InputActionEvent> PlayerPressed;
        internal string ControllerDefault;
        internal InputValueKind Kind;
        internal string LegacyFile,LegacySection,LegacyKey;
        internal string StoreId {get{return Page+"/mods/"+Id;}}
        internal KeyBinding Binding {get{return BindingStore.Get(StoreId,Default,Page,Id);}}
        internal bool Active(string context){return LifecycleControl.Enabled(OwnerId)&&Array.IndexOf(Contexts,context)>=0;}
    }
    internal static class ExternalBindings
    {
        internal static readonly List<ExternalBinding> All=new List<ExternalBinding>();
        private static readonly HashSet<string> Fired=new HashSet<string>();
        private static bool _discovered;
        internal static string Context(KeyboardPage page)
        {switch(page){case KeyboardPage.Game:return "游戏";case KeyboardPage.Map:return "地图";case KeyboardPage.Minigame:return "小游戏";case KeyboardPage.Self:return BindingPolicy.SelfContext;case KeyboardPage.Interaction:return BindingPolicy.InteractionContext;case KeyboardPage.Pause:return "暂停设置";default:throw new ArgumentOutOfRangeException("page");}}
        internal static string[] Contexts(KeyboardPage page,KeyboardPage[] active)
        {if(page==KeyboardPage.Pause)throw new ArgumentException("Pause is an activation context, not a separate settings page.");var result=new List<string>{Context(page)};foreach(var item in active)if(!result.Contains(Context(item)))result.Add(Context(item));return result.ToArray();}
        internal static string Identifier(string id)
        {if(string.IsNullOrEmpty(id))throw new FormatException("Action id required.");foreach(char c in id)if(!char.IsLetterOrDigit(c)&&c!='_'&&c!='-'&&c!='.')throw new FormatException("Invalid action id.");return id;}
        internal static KeyBinding From(KeyboardShortcut shortcut)
        {ModifierKeyFlags mods=ModifierKeyFlags.None;if(shortcut.Modifiers!=null)foreach(var key in shortcut.Modifiers){if(!Rewired.Keyboard.IsModifierKey(key))throw new FormatException("Shortcut modifiers must be modifier keys.");mods|=Rewired.Keyboard.KeyCodeToModifierKeyFlags(key);}return new KeyBinding(shortcut.MainKey,mods);}
        internal static List<ExternalBinding> Parse(string json,string expectedId,Assembly assembly,LocalizationTable localization=null)
        {
            var root=JObject.Parse(json);if((string)root["pluginId"]!=expectedId||(root["schemaVersion"]==null||root["schemaVersion"].ToString()!="1"))throw new FormatException("Invalid keybind manifest owner/version.");
            var items=root["actions"] as JArray;if(items==null)throw new FormatException("actions must be an array.");
            var texts=localization??LocalizationTable.Parse(root["localization"]);string ownerNameKey=texts.Reference(root["nameKey"]);
            var result=new List<ExternalBinding>();var ids=new HashSet<string>();
            foreach(var item in items)
            {
                string id=Identifier((string)item["id"]);if(!ids.Add(id))throw new FormatException("Duplicate action id.");
                var page=Page((string)item["page"]);var pages=new List<KeyboardPage>();var list=item["contexts"] as JArray;if(list!=null)foreach(var value in list)pages.Add(Page((string)value));
                string raw=(string)item["default"]??"None";var shortcut=KeyboardShortcut.Deserialize(raw);
                if(shortcut.MainKey==KeyCode.None&&raw!="None"&&raw!="")throw new FormatException("Invalid shortcut.");
                string kind=(string)item["kind"]??"button";if(kind!="button"&&kind!="axis")throw new FormatException("Action kind must be button or axis.");
                var entry=new ExternalBinding{Id=expectedId+"/"+id,Name=(string)item["name"]??id,OwnerName=(string)root["name"]??expectedId,Visible=(bool?)item["visible"]??true,Page=Context(page),Contexts=Contexts(page,pages.ToArray()),Default=From(shortcut),PollOnly=(bool?)item["pollOnly"]??item["handler"]==null,ControllerDefault=(string)item["controllerDefault"],Kind=kind=="axis"?InputValueKind.Axis:InputValueKind.Button};
                if(!entry.PollOnly)AssignHandler(entry,(string)item["handler"],assembly);
                ControllerDefaults.Validate(entry.ControllerDefault);
                entry.ControllerOnly=(bool?)item["controllerOnly"]??false;
                entry.Localization=texts;entry.NameKey=texts.Reference(item["nameKey"]);entry.OwnerNameKey=ownerNameKey;
                var legacyIds=item["legacyBindingIds"] as JArray;if(legacyIds!=null){var values=new List<string>();foreach(var value in legacyIds){string text=(string)value;if(string.IsNullOrEmpty(text))throw new FormatException("Legacy binding id required.");values.Add(text);}entry.LegacyBindingIds=values.ToArray();}
                var shared=item["sharedInputWith"] as JArray;if(shared!=null){var values=new List<string>();foreach(var value in shared)values.Add((string)value);entry.SharedInputWith=values.ToArray();}
                var scopes=item["scopes"] as JArray;if(item["scopes"]!=null&&scopes==null)throw new FormatException("scopes must be an array.");
                if(scopes!=null){if(scopes.Count==0)throw new FormatException("scopes must not be empty.");foreach(var value in scopes)entry.Scopes|=ActionScopes.Parse((string)value);}
                if(item["onRegistered"]!=null)entry.Registered=Handler((string)item["onRegistered"],assembly);
                var legacy=item["legacy"] as JObject;
                if(legacy!=null)
                {
                    entry.LegacyFile=(string)legacy["configFile"];entry.LegacySection=(string)legacy["section"];entry.LegacyKey=(string)legacy["key"];
                    if(string.IsNullOrEmpty(entry.LegacyFile)||Path.GetFileName(entry.LegacyFile)!=entry.LegacyFile||entry.LegacyFile.IndexOfAny(new[]{'/','\\',':'})>=0||!entry.LegacyFile.EndsWith(".cfg",StringComparison.OrdinalIgnoreCase)||string.IsNullOrEmpty(entry.LegacySection)||string.IsNullOrEmpty(entry.LegacyKey))throw new FormatException("Invalid legacy binding path/key.");
                }
                result.Add(entry);
            }
            return result;
        }
        private static KeyboardPage Page(string page)
        {switch(page){case "game":return KeyboardPage.Game;case "map":return KeyboardPage.Map;case "minigame":return KeyboardPage.Minigame;case "self":return KeyboardPage.Self;case "interaction":return KeyboardPage.Interaction;case "pause":return KeyboardPage.Pause;default:throw new FormatException("Unknown keyboard page: "+page);}}
        private static Action Handler(string name,Assembly assembly)
        {
            if(string.IsNullOrEmpty(name))throw new FormatException("Handler required.");int split=name.LastIndexOf('.');if(split<1)throw new FormatException("Use Namespace.Type.Method for handler.");
            var type=assembly.GetType(name.Substring(0,split),false);if(type==null||!type.IsVisible)throw new FormatException("Handler type must be public and belong to the declaring plugin.");
            var method=type.GetMethod(name.Substring(split+1),BindingFlags.Public|BindingFlags.Static,null,Type.EmptyTypes,null);
            if(method==null||method.ReturnType!=typeof(void))throw new FormatException("Handler must be public static void Method().");
            return (Action)Delegate.CreateDelegate(typeof(Action),method);
        }
        private static void AssignHandler(ExternalBinding entry,string name,Assembly assembly)
        {
            if(string.IsNullOrEmpty(name))throw new FormatException("Handler required.");int split=name.LastIndexOf('.');if(split<1)throw new FormatException("Use Namespace.Type.Method for handler.");
            var type=assembly.GetType(name.Substring(0,split),false);if(type==null||!type.IsVisible)throw new FormatException("Handler must be public and owned by the plugin.");
            var method=type.GetMethod(name.Substring(split+1),BindingFlags.Public|BindingFlags.Static,null,new[]{typeof(InputActionEvent)},null);
            if(method==null){entry.Pressed=Handler(name,assembly);return;}if(method.ReturnType!=typeof(void))throw new FormatException("Handler must return void.");
            entry.PlayerPressed=(Action<InputActionEvent>)Delegate.CreateDelegate(typeof(Action<InputActionEvent>),method);
        }
        internal static void Add(ExternalBinding action)
        {if(All.Exists(delegate(ExternalBinding value){return value.Id==action.Id;}))throw new InvalidOperationException("Action already registered: "+action.Id);All.Add(action);BindingStore.Raw(action.StoreId);BindingStore.Revision++;if(action.Registered!=null)action.Registered();if(KeyboardRuntime.Log!=null&&ReInput.isReady)BindingRuntime.RefreshPrompts();}
        internal static void Discover()
        {
            if(_discovered)return;_discovered=true;Catalog.Read();
            foreach(var owner in Catalog.Registered)
            {
                try
                {
                    foreach(var action in owner.Actions)
                    {
                        if(All.Exists(delegate(ExternalBinding other){return other.Id==action.Id;}))throw new FormatException("Duplicate action: "+action.Id);
                        ImportLegacy(action);
                        if(action.LegacyFile!=null&&BindingStore.Raw(action.StoreId)=="inherit")
                        {
                            string legacy=Path.Combine(Paths.ConfigPath,action.LegacyFile);
                            if(File.Exists(legacy))
                            {var raw=LegacyValue(legacy,action.LegacySection,action.LegacyKey);if(raw!=null){var key=From(KeyboardShortcut.Deserialize(raw));if(key.Serialize()!=action.Default.Serialize())BindingStore.Set(action.StoreId,key.Serialize());}}
                        }
                        Add(action);
                    }
                    if(owner.Actions.Count>0)KeyboardRuntime.Log.LogInfo("[custom actions] "+owner.Id+": "+owner.Actions.Count);
                }
                catch(Exception e){KeyboardRuntime.Log.LogError("[modmenu actions] "+owner.Id+": "+e);}
            }
            BindingStore.Save();
        }
        internal static string LegacyValue(string file,string section,string key)
        {
            // Missing old entries must inherit the action's current default.
            const string missing="<no-legacy-binding>";
            var cfg=new ConfigFile(file,false);cfg.SaveOnConfigSet=false;
            string value=cfg.Bind(section,key,missing).Value;
            return value==missing?null:value;
        }
        internal static void ImportLegacy(ExternalBinding action)
        {
            if(!BindingStore.Known(action.StoreId)&&action.LegacyBindingIds!=null)
                foreach(string oldId in action.LegacyBindingIds)if(BindingStore.Known(oldId)){BindingStore.Set(action.StoreId,BindingStore.Raw(oldId));break;}
        }
        internal static bool Shared(string first,string second)
        {
            foreach(var entry in All)
                if(entry.SharedInputWith!=null&&((entry.Id==first&&Array.IndexOf(entry.SharedInputWith,second)>=0)||(entry.Id==second&&Array.IndexOf(entry.SharedInputWith,first)>=0)))return true;
            return false;
        }
        internal static void Tick()
        {
            if(!ReInput.isReady||All.Count==0)return;
            Fired.Clear();
            foreach(var gamer in Gamer.GetLocalGamers())
            {
                if(gamer==null||gamer.m_RewiredPlayer==null||gamer.m_eCharacterSelectionStage!=Gamer.CharacterSelectionStage.EnabledInGame)continue;
                foreach(var action in All)
                {var state=InputApi.Read(gamer.m_RewiredPlayer,action.OwnerId,action.Id.Substring(action.OwnerId.Length+1));if(action.PollOnly||!state.Down)continue;
                    try{if(action.PlayerPressed!=null)action.PlayerPressed(new InputActionEvent{Gamer=gamer,Player=gamer.m_RewiredPlayer,State=state});
                        else if(action.Pressed!=null&&Fired.Add(action.Id))action.Pressed();}
                    catch(Exception e){KeyboardRuntime.Log.LogError("[custom action] "+action.Id+": "+e);}}
            }
        }
    }
}
