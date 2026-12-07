using System;
using System.Collections.Generic;
using System.Reflection;
using System.Text;
using BepInEx;
using BepInEx.Configuration;
using HarmonyLib;

namespace TE2_ChatCheat
{
    [BepInDependency(TE2_ModMenu.MenuApi.PluginId,"1.8.0")]
    [BepInPlugin(Id, Id, Version)]
    public sealed class Plugin : BaseUnityPlugin, TE2_ModMenu.IModLifecycle
    {
        internal const string Id = "TE2_ChatCheat", Version = "1.5.0";
        internal readonly CommandHistory History = new CommandHistory();
        internal static Plugin Instance;
        private Harmony _harmony;
        private ConfigEntry<bool> _enabled;
        // ModMenu automatically advertises our release version. No business
        // channel is needed: all item/money changes use the native game RPCs.
        private readonly Dictionary<ItemContainer, SpawnRequest> _pending = new Dictionary<ItemContainer, SpawnRequest>();
        private int _pendingGeneration = -1;
        private ItemManager _pendingManager;
        internal bool CompletionEnabled { get { return _enabled != null && _enabled.Value && T17NetManager.IsMasterClient; } }

        private void Awake()
        {
            var menu=TE2_ModMenu.MenuApi.Load(this,"TE2_ChatCheat.modmenu.json");
            _enabled=menu.File.Bind("General","Enabled",true,menu.GetText("Settings.EnabledDescription"));
            menu.SetLifecycle(this,_enabled);
        }
        void TE2_ModMenu.IModLifecycle.Start()
        {
            Instance = this;
            _harmony = new Harmony(Id);
            try
            {
                var patched = _harmony.CreateClassProcessor(typeof(ChatSubmitPatch), true).Patch();
                if (patched == null || patched.Count != 1)
                    throw new InvalidOperationException("Expected one ChatFeedHUD.InputSubmitted patch");
                Logger.LogInfo("ChatSubmitPatch: " + patched.Count + " target; " + Id + " " + Version + " loaded");
                ApplyCompletion(typeof(ChatCompletionAttachPatch));
                ApplyCompletion(typeof(ChatCompletionKeyPatch));
                foreach(var hud in UnityEngine.Resources.FindObjectsOfTypeAll<ChatFeedHUD>())
                    if(hud!=null&&hud.gameObject.scene.IsValid()&&hud.HasPerformedFirstTimeInitialise())ChatCompletionView.Attach(hud);
            }
            catch
            {
                _harmony.UnpatchSelf();
                ChatCompletionView.Shutdown();
                Instance = null;
                throw;
            }
        }

        TE2_ModMenu.StopResult TE2_ModMenu.IModLifecycle.Stop()
        {
            if(_pendingGeneration!=TE2_ModMenu.NetworkApi.Generation||_pendingManager!=ItemManager.GetInstance())_pending.Clear();
            if(_pending.Count>0)return TE2_ModMenu.StopResult.Failed(ModText.Get("Lifecycle.Pending"));
            Cleanup();return TE2_ModMenu.StopResult.Ok();
        }

        private void OnDestroy()
        {Cleanup();}
        private void Cleanup()
        {
            if (_harmony != null){_harmony.UnpatchSelf();_harmony=null;}
            ChatCompletionView.Shutdown();
            _pending.Clear();
            if (Instance == this) Instance = null;
        }

        private void ApplyCompletion(Type type)
        {
            var patched = _harmony.CreateClassProcessor(type, true).Patch();
            if (patched == null || patched.Count != 1) throw new InvalidOperationException("Expected one patch: " + type.Name);
            Logger.LogInfo(type.Name + ": " + patched.Count + " target");
        }

        internal bool Submit(ChatFeedHUD hud, string message)
        {
            if (!_enabled.Value) return true;
            Command command = Command.Parse(message);
            if (command.Kind == CommandKind.Chat) return true;
            if (T17NetManager.IsMasterClient) History.Record(message);
            try
            {
                if (!T17NetManager.IsMasterClient) Reply(hud, ModText.Get("Error.HostOnly"));
                else if (command.Kind == CommandKind.Invalid) Reply(hud, Command.Usage);
                else
                {
                    Gamer sender = hud.CurrentGamer;
                    if (!Available(sender) || !sender.IsLocal() || !sender.m_PlayerObject.m_NetView.isMine)
                        Reply(hud, ModText.Get("Error.LocalPlayer"));
                    else
                    {
                        Gamer target = FindTarget(hud, sender, command.Target);
                        if (target != null)
                        {
                            if (command.Kind == CommandKind.Money)
                            {
                                var stats = target.m_PlayerObject.m_CharacterStats;
                                if (stats == null) Reply(hud, ModText.Get("Error.TargetNotReady"));
                                else
                                {
                                    float before = stats.Money;
                                    stats.IncreaseMoney(command.Amount);
                                    Reply(hud, ModText.Format("Result.Money", DisplayName(target), stats.Money - before, stats.Money));
                                }
                            }
                            else AddItem(hud, target, command.Argument, command.Quantity);
                        }
                    }
                }
            }
            catch (Exception error)
            {
                Logger.LogError(error);
                Reply(hud, ModText.Get("Error.CommandFailed"));
            }
            // Consume recognized commands even on errors; never broadcast them.
            return false;
        }

        private static bool Available(Gamer gamer)
        {
            return gamer != null && gamer.m_bActive && gamer.m_PlayerObject != null && gamer.m_PlayerObject.m_NetView != null;
        }

        private static string CharacterName(Gamer gamer)
        {
            var appearance = gamer.m_PlayerObject.m_CharacterCustomisation;
            return appearance != null ? appearance.m_DisplayName : "";
        }

        private static string DisplayName(Gamer gamer)
        {
            return !string.IsNullOrEmpty(gamer.m_GamerName) ? gamer.m_GamerName : CharacterName(gamer);
        }

        private static Gamer FindTarget(ChatFeedHUD hud, Gamer sender, string name)
        {
            if (name == null) return sender;
            Gamer found = null;
            var choices = new StringBuilder();
            Gamer[] gamers = Gamer.GetAllGamers();
            if (gamers != null)
            {
                foreach (Gamer gamer in gamers)
                {
                    if (!Available(gamer)) continue;
                    if (choices.Length > 0) choices.Append(ModText.Get("List.Separator"));
                    string character = CharacterName(gamer);
                    if (!string.IsNullOrEmpty(character) && !string.Equals(character, gamer.m_GamerName, StringComparison.OrdinalIgnoreCase))
                        choices.Append(ModText.Format("List.Alias", DisplayName(gamer), character));
                    else choices.Append(DisplayName(gamer));
                    if (!string.Equals(name, gamer.m_GamerName, StringComparison.OrdinalIgnoreCase) &&
                        !string.Equals(name, character, StringComparison.OrdinalIgnoreCase)) continue;
                    if (found != null && found != gamer)
                    {
                        Reply(hud, ModText.Format("Error.AmbiguousPlayer", name));
                        return null;
                    }
                    found = gamer;
                }
            }
            if (found == null) Reply(hud, ModText.Format("Error.PlayerNotFound", name, choices));
            return found;
        }

        private void AddItem(ChatFeedHUD hud, Gamer gamer, string query, int quantity)
        {
            ItemManager manager = ItemManager.GetInstance();
            ItemContainer inventory = gamer.m_PlayerObject.m_ItemContainer;
            if (manager == null || !manager.DataInitialised || inventory == null)
            {
                Reply(hud, ModText.Get("Error.ItemsNotReady"));
                return;
            }
            int generation = TE2_ModMenu.NetworkApi.Generation;
            if (_pendingGeneration != generation || _pendingManager != manager)
            {
                _pending.Clear();
                _pendingGeneration = generation;
                _pendingManager = manager;
            }
            if (_pending.ContainsKey(inventory)) { Reply(hud, ModText.Get("Error.BatchPending")); return; }
            if (inventory.IsVisibleFull()) { Reply(hud, ModText.Format("Error.InventoryFull", DisplayName(gamer))); return; }

            List<ItemName> names = Catalog.Read(manager);
            if (names.Count == 0) { Reply(hud, ModText.Get("Error.CatalogNotReady")); return; }
            List<ItemName> matches = ItemNames.Match(names, query);
            if (matches.Count == 0)
            {
                Reply(hud, ModText.Format("Error.ItemNotFound", query));
                return;
            }
            if (matches.Count != 1)
            {
                var choices = new StringBuilder();
                for (int i = 0; i < Math.Min(matches.Count, 5); i++)
                {
                    if (i > 0) choices.Append(ModText.Get("List.Separator"));
                    choices.Append(matches[i].Display).Append(" [").Append(matches[i].Names[3]).Append("]");
                }
                if (matches.Count > 5) choices.Append(ModText.Get("List.Separator")).Append(ModText.Get("Error.MoreItems"));
                Reply(hud, ModText.Format("Error.AmbiguousItem", choices));
                return;
            }
            ItemName selected = matches[0];
            ItemData data = manager.GetItemDataWithID(selected.Id);
            var key = data != null ? data.HasFunctionality(BaseItemFunctionality.Functionality.Key) as KeyFunctionality : null;
            if (key != null && key.IsHidden)
            {
                Reply(hud, ModText.Get("Error.HiddenKey"));
                return;
            }
            var request = new SpawnRequest(this, manager, inventory, gamer, hud, selected, quantity);
            _pending.Add(inventory, request);
            request.Pump();
        }

        private static void Reply(ChatFeedHUD hud, string message)
        {
            if (hud != null)
            {
                hud.AddFeedMessage("<color=#80E8FF>[TE2_ChatCheat] " + ItemNames.Escape(message) + "</color>");
                hud.FadeUp();
            }
        }

        private sealed class SpawnRequest
        {
            internal int Id = -1;
            private readonly Plugin _plugin;
            private readonly ItemManager _manager;
            private readonly ItemContainer _inventory;
            private readonly Gamer _gamer;
            private readonly ChatFeedHUD _hud;
            private readonly ItemName _selected;
            private readonly T17NetView _targetView;
            private readonly int _requested, _limit, _generation, _ownerId;
            private int _added;
            private bool _waiting, _pumping, _finished;
            internal SpawnRequest(Plugin plugin, ItemManager manager, ItemContainer inventory, Gamer gamer, ChatFeedHUD hud, ItemName selected, int quantity)
            {
                _plugin = plugin; _manager = manager; _inventory = inventory; _gamer = gamer; _hud = hud; _selected = selected;
                _requested = quantity;
                _limit = Math.Min(quantity, Math.Max(0, inventory.GetFreeSpaceCount()));
                _generation = TE2_ModMenu.NetworkApi.Generation;
                _targetView = gamer.m_PlayerObject.m_NetView;
                _ownerId = _targetView.ownerId;
            }

            private bool Valid()
            {
                return _plugin != null && Plugin.Instance == _plugin && _plugin._enabled.Value && T17NetManager.IsMasterClient &&
                    TE2_ModMenu.NetworkApi.Generation == _generation &&
                    _manager != null && _manager == ItemManager.GetInstance() && _inventory != null && Available(_gamer) &&
                    _gamer.m_PlayerObject.m_NetView == _targetView && _targetView.ownerId == _ownerId &&
                    _gamer.m_PlayerObject.m_ItemContainer == _inventory;
            }

            private void Finish(string reason)
            {
                if (_finished) return;
                _finished = true;
                SpawnRequest current;
                if (_plugin != null && _plugin._pending.TryGetValue(_inventory, out current) && current == this)
                    _plugin._pending.Remove(_inventory);
                // An old-room callback must not write feedback into a reused HUD.
                if (Plugin.Instance != _plugin || TE2_ModMenu.NetworkApi.Generation != _generation) return;
                Reply(_hud, ModText.Format("Result.Items", _selected.Display, _added, _requested,
                    Available(_gamer) ? ModText.Format("Result.Target", DisplayName(_gamer)) : "",
                    string.IsNullOrEmpty(reason) ? "" : ModText.Get(reason)));
            }

            internal void Pump()
            {
                // Native offline/master callbacks may run synchronously. A loop
                // handles those without recursively nesting one call per item.
                if (_pumping || _finished) return;
                _pumping = true;
                try
                {
                    while (!_waiting && !_finished)
                    {
                        if (!Valid()) { Finish("Stop.InvalidSession"); break; }
                        if (_added >= _limit) { Finish(_limit < _requested ? "Stop.SpaceLimited" : ""); break; }
                        if (_inventory.IsVisibleFull()) { Finish("Stop.InventoryFull"); break; }
                        _waiting = true;
                        _manager.AssignItemRPC(_ownerId, _selected.Id, Complete, ref Id, -1);
                    }
                }
                catch (Exception error)
                {
                    if (_plugin != null) _plugin.Logger.LogError(error);
                    Finish("Stop.SpawnFailed");
                }
                finally { _pumping = false; }
            }

            internal void Complete(Item item, int eventId)
            {
                bool added = false;
                try
                {
                    if (_finished) return;
                    if (!Valid()) { Finish("Stop.InvalidSession"); return; }
                    if (eventId != Id || item == null) { Finish("Stop.InvalidItem"); return; }
                    if (_inventory.IsVisibleFull()) { Finish("Stop.InventoryFull"); return; }
                    added = _inventory.AddItemRPC(item, false, RPC_CallContexts.Unknown);
                    if (added) _added++;
                    else Finish("Stop.InsertRejected");
                }
                catch (Exception error)
                {
                    if (_plugin != null) _plugin.Logger.LogError(error);
                    Finish("Stop.InsertFailed");
                }
                finally
                {
                    _waiting = false;
                    if (!added && item != null && T17NetManager.IsMasterClient &&
                        TE2_ModMenu.NetworkApi.Generation == _generation && _manager != null && _manager == ItemManager.GetInstance())
                        _manager.RequestReleaseItem(item, RPC_CallContexts.Unknown);
                }
                if (added) Pump();
            }
        }
    }

    [HarmonyPatch(typeof(ChatFeedHUD), "InputSubmitted", new Type[] { typeof(string) })]
    internal static class ChatSubmitPatch
    {
        private static bool Prefix(ChatFeedHUD __instance, string message)
        {
            if (Plugin.Instance == null) return true;
            message = ChatCompletionView.CompleteForSubmit(__instance, message);
            return Plugin.Instance.Submit(__instance, message);
        }
    }

    internal static class Catalog
    {
        // Mirror GetItemDataWithID's source selection in the shipped game.
        private static readonly FieldInfo Existing = AccessTools.Field(typeof(ItemManager), "m_ExistingItemData");
        private static readonly FieldInfo Allowed = AccessTools.Field(typeof(ItemManager), "m_AllowedItems");

        internal static List<ItemName> Read(ItemManager manager)
        {
            var data = (List<ItemData>)Existing.GetValue(manager);
            if (data == null || data.Count == 0) data = (List<ItemData>)Allowed.GetValue(manager);
            var result = new List<ItemName>();
            var seen = new HashSet<int>();
            if (data == null) return result;
            foreach (ItemData item in data)
            {
                if (item == null || !seen.Add(item.m_ItemDataID)) continue;
                string current = Translate(item.m_ItemLocalizationTag, Localization.GameSupportedLanguages.Unset);
                string english = Translate(item.m_ItemLocalizationTag, Localization.GameSupportedLanguages.English);
                string chinese = Translate(item.m_ItemLocalizationTag, Localization.GameSupportedLanguages.Chinese);
                result.Add(new ItemName { Id = item.m_ItemDataID, Display = string.IsNullOrEmpty(current) ? item.name : current,
                    Names = new[] { current, english, chinese, item.name, item.m_ItemLocalizationTag } });
            }
            result.Sort((a, b) => a.Id.CompareTo(b.Id));
            return result;
        }

        private static string Translate(string tag, Localization.GameSupportedLanguages language)
        {
            string text;
            return !string.IsNullOrEmpty(tag) && Localization.Get(tag, out text, language) ? text : "";
        }
    }
}
