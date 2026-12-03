extern alias NativeMenu;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using Mono.Cecil;
using Mono.Cecil.Cil;
using TE2_ChatCheat;

internal static class Program
{
    private static int _checks;
    private static void Check(bool value, string message)
    { if (!value) throw new Exception(message); _checks++; }

    private static int Main(string[] args)
    {
        try
        {
            TestLocalization.Load(Path.Combine(Path.GetDirectoryName(args[1]), "TE2_ChatCheat.modmenu.json"));
            if (args.Length > 2 && args[2] == "--network-core")
            {
                NetworkCore(args[0], args[1]);
                Console.WriteLine("PASS " + _checks + " core checks: mixed peers, session/ownership changes, native RPC and no extra runtime files");
                return 0;
            }
            Parser(); Matching(); Flow(); Completion(); History();
            LocalizedFlow();
            NativeLocalization(Path.Combine(Path.GetDirectoryName(args[1]), "TE2_ChatCheat.modmenu.json"));
            Native(args[0], args[1]);
            Console.WriteLine("PASS " + _checks + " checks: bilingual text, parser, matching, history navigation, simulated native callbacks, shipped API/IL");
            return 0;
        }
        catch (Exception error) { Console.Error.WriteLine(error); return 1; }
    }

    private static void NetworkCore(string gameDir, string pluginPath)
    {
        TE2_ModMenu.NetworkApi.Generation = 100;
        var plugin = new Plugin();
        typeof(Plugin).GetMethod("Awake", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(plugin, null);
        var hud = new ChatFeedHUD();
        var manager = ItemManager.Current = new ItemManager(Data());
        var modded = new Gamer { Local = false, m_GamerName = "Modded" };
        var vanilla = new Gamer { Local = false, m_GamerName = "Vanilla" };
        Gamer.All = new[] { hud.CurrentGamer, modded, vanilla };
        int actor = 9;
        // Both remote endpoints expose only the base-game APIs. No custom
        // receiver, remote mod inventory or protocol confirmation is required.
        foreach (var remote in new[] { modded, vanilla })
        {
            remote.m_PlayerObject.m_NetView.ownerId = actor++;
            remote.m_PlayerObject.m_NetView.isMine = false;
            remote.m_PlayerObject.m_CharacterStats.LocallyOwned = false;
            plugin.Submit(hud, "add 100 to " + remote.m_GamerName);
            Check(remote.m_PlayerObject.m_CharacterStats.Money == 100 && remote.m_PlayerObject.m_CharacterStats.RemoteRequests == 1,
                "Native remote money route: " + remote.m_GamerName);
            plugin.Submit(hud, "add 2 Soap to " + remote.m_GamerName);
            Check(remote.m_PlayerObject.m_ItemContainer.Items.Count == 2 && manager.LastOwner == remote.m_PlayerObject.m_NetView.ownerId,
                "Native item owner and capacity route: " + remote.m_GamerName);
        }
        T17NetManager.IsMasterClient = false;
        int before = manager.Generated;
        plugin.Submit(hud, "add Soap");
        plugin.Submit(hud, "add 50");
        Check(manager.Generated == before && hud.CurrentGamer.m_PlayerObject.m_CharacterStats.Money == 0 && hud.Messages.Last().Contains("只有房主"),
            "Guest rejects commands locally regardless of whether the host has ChatCheat");
        Check(plugin.Submit(hud, "normal chat"), "Guest ordinary chat remains native");
        T17NetManager.IsMasterClient = true;
        var inventory = vanilla.m_PlayerObject.m_ItemContainer;
        inventory.Items.Clear();
        manager.Immediate = false;
        plugin.Submit(hud, "add Soap to Vanilla");
        TE2_ModMenu.NetworkApi.Generation++;
        plugin.Submit(hud, "add Soap to Vanilla");
        int messages = hud.Messages.Count;
        manager.Respond();
        Check(inventory.Items.Count == 0 && manager.Released == 0 && hud.Messages.Count == messages,
            "Previous session callback cannot add/release items or emit stale feedback");
        before = manager.Generated;
        plugin.Submit(hud, "add Soap to Vanilla");
        Check(manager.Generated == before && hud.Messages.Last().Contains("上一批"), "Old callback cannot remove a new session's pending request");
        manager.Respond();
        Check(inventory.Items.Count == 1, "New-session request completes normally");
        plugin.Submit(hud, "add Soap to Vanilla");
        vanilla.m_PlayerObject.m_NetView.ownerId++;
        manager.Respond();
        Check(inventory.Items.Count == 1 && manager.Released == 1, "Target ownership change stops insertion and host returns the unused item");
        plugin.Submit(hud, "add Soap to Vanilla");
        T17NetManager.IsMasterClient = false;
        manager.Respond();
        Check(inventory.Items.Count == 1 && manager.Released == 1, "Former host cannot send cleanup RPC after losing authority");
        T17NetManager.IsMasterClient = true;
        TE2_ModMenu.NetworkApi.Generation++;
        plugin.Submit(hud, "add Soap to Vanilla");
        var oldManager = manager;
        manager = ItemManager.Current = new ItemManager(Data());
        plugin.Submit(hud, "add Soap to Vanilla");
        Check(inventory.Items.Count == 2 && manager.Generated == 1, "New map manager is not blocked by an old pending allocation");
        oldManager.Respond();
        Check(inventory.Items.Count == 2 && oldManager.Released == 1, "Old map callback cannot alter the new item pool");
        typeof(Plugin).GetMethod("OnDestroy", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(plugin, null);

        using var module = ModuleDefinition.ReadModule(pluginPath);
        var types = module.Types.Concat(module.Types.SelectMany(t => t.NestedTypes)).ToList();
        var references = types.SelectMany(t => t.Methods).Where(m => m.HasBody).SelectMany(m => m.Body.Instructions)
            .Where(i => i.Operand is MethodReference).Select(i => (MethodReference)i.Operand).ToList();
        Check(references.Any(m => m.DeclaringType.FullName == "TE2_ModMenu.NetworkApi" && m.Name == "get_Generation"), "Uses framework session generation");
        Check(!references.Any(m => m.DeclaringType.FullName == "TE2_ModMenu.NetworkApi" && m.Name != "get_Generation"), "No invented business protocol or remote mod requirement");
        Check(!references.Any(m => m.DeclaringType.FullName == "System.IO.File" || m.DeclaringType.FullName == "System.IO.Directory" ||
            m.Name == "RaiseEvent" || m.Name == "SetCustomProperties" || m.Name == "RPC" || m.Name == "RPCQuestion"),
            "No extra file writes, raw transport or custom RPC calls");
        Check(!types.SelectMany(t => t.Methods).Any(m => m.CustomAttributes.Any(a => a.AttributeType.Name == "PunRPC") ||
            m.Name == "ExportCatalog" || m.Name == "GetSerializationData"), "No custom receiver, auto catalog export or save serialization");
        var dep = module.Types.Single(t => t.Name == "Plugin").CustomAttributes.Single(a => a.AttributeType.Name == "BepInDependency");
        Check(new Version((string)dep.ConstructorArguments[1].Value) >= new Version("1.8.0"), "Framework lifecycle/session API minimum dependency declared");
        using var game = ModuleDefinition.ReadModule(Path.Combine(gameDir, "TheEscapists2_Data", "Managed", "Assembly-CSharp.dll"));
        var money = game.Types.Single(t => t.Name == "CharacterStats").Methods.Single(m => m.Name == "IncreaseMoney");
        var addItem = game.Types.Single(t => t.Name == "ItemContainer").Methods.Single(m => m.Name == "AddItemRPC");
        Check(money.Body.Instructions.Any(i => object.Equals(i.Operand, "RPC_ModifyMoney")) &&
            addItem.Body.Instructions.Any(i => object.Equals(i.Operand, "RPC_AddItem")), "Actual game supplies both remote money and inventory RPCs");
        using var menu = ModuleDefinition.ReadModule(Path.Combine(TestPaths.RepoRoot, "src/TE2_ModMenu/bin/Release/TE2_ModMenu.dll"));
        var inventoryMethod = menu.Types.Single(t => t.Name == "NetworkApi").Methods.Single(m => m.Name == "Inventory");
        Check(inventoryMethod.Body.Instructions.Any(i => i.Operand is MethodReference m && m.Name == "get_PluginInfos") ||
            inventoryMethod.Body.Instructions.Any(i => i.Operand is FieldReference f && f.Name == "PluginInfos"),
            "Built framework discovers loaded mod versions automatically");
    }

    private static void NativeLocalization(string manifestPath)
    {
        // Exercise the actual ModMenu parser/table without loading Unity scenes
        // or binding a real plugin config file.
        var assembly = typeof(NativeMenu::TE2_ModMenu.LocalizationApi).Assembly;
        var manifestType = assembly.GetType("TE2_ModMenu.Manifest", true);
        var flags = BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Static | BindingFlags.Instance;
        var manifest = manifestType.GetMethod("Parse", flags).Invoke(null, new object[] {
            File.ReadAllText(manifestPath), "TE2_ChatCheat", typeof(Program).Assembly });
        var table = manifestType.GetField("Localization", flags).GetValue(manifest);
        var get = table.GetType().GetMethod("GetText", flags);
        var format = table.GetType().GetMethod("FormatText", flags);
        Check(table != null, "Actual ModMenu accepts the full ChatCheat manifest");
        foreach (var entry in TestLocalization.Strings)
        foreach (string language in new[] { "en", "zh-CN", "ja" })
        {
            string expected = entry.Value[language == "zh-CN" ? "zh-CN" : "en"];
            Check((string)get.Invoke(table, new object[] { entry.Key, language, null }) == expected,
                "Actual ModMenu translation/fallback: " + language + "/" + entry.Key);
            Check((string)format.Invoke(table, new object[] { entry.Key, language, new object[] { 1, 2, 3, 4, 5 } }) ==
                string.Format(System.Globalization.CultureInfo.GetCultureInfo(language), expected, 1, 2, 3, 4, 5),
                "Actual ModMenu template formatting: " + language + "/" + entry.Key);
        }
    }

    private static void LocalizedFlow()
    {
        Check(TestLocalization.Strings.Count == 33, "Custom texts exclude removed runtime catalog header");
        foreach (var entry in TestLocalization.Strings)
        {
            Check(entry.Value.Count == 2 && entry.Value.ContainsKey("en") && entry.Value.ContainsKey("zh-CN"), "Exactly Chinese and English translations: " + entry.Key);
            var placeholders = new Func<string, string[]>(text => System.Text.RegularExpressions.Regex.Matches(text, @"\{\d+(?::[^}]+)?\}").Select(m => m.Value).OrderBy(v => v).ToArray());
            Check(placeholders(entry.Value["en"]).SequenceEqual(placeholders(entry.Value["zh-CN"])), "Placeholder parity: " + entry.Key);
            foreach (string language in new[] { "en", "zh-CN" })
            {
                TestLocalization.Language = language;
                Check(!string.IsNullOrEmpty(ModText.Format(entry.Key, 1, 2, 3, 4, 5)), "All templates format in " + language + ": " + entry.Key);
            }
            Check(!entry.Value["en"].Any(c => c >= '\u4e00' && c <= '\u9fff'), "English text contains no untranslated Chinese: " + entry.Key);
        }
        TestLocalization.Language = "en";
        Check(Command.Usage.StartsWith("Usage: add"), "Usage resolves current language at display time");
        Check(ModText.Get("Candidates.Items") == "Item suggestions" && ModText.Get("Candidates.Players") == "Player suggestions", "English candidate titles");
        Check(ModText.Format("List.Alias", "Soap", "肥皂") == "Soap (肥皂)", "Native item names remain intact inside localized aliases");
        var plugin = new Plugin();
        typeof(Plugin).GetMethod("Awake", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(plugin, null);
        var hud = new ChatFeedHUD();
        Gamer.All = new[] { hud.CurrentGamer };
        ItemManager.Current = new ItemManager(Data());
        T17NetManager.IsMasterClient = false;
        plugin.Submit(hud, "add 5");
        Check(hud.Messages.Last().Contains("Only the host"), "English permission error");
        T17NetManager.IsMasterClient = true;
        plugin.Submit(hud, "add 5");
        Check(hud.Messages.Last().Contains("money +5, current balance 5"), "English money feedback with formatted amounts");
        plugin.Submit(hud, "add");
        Check(hud.Messages.Last().Contains("Usage: add"), "English syntax feedback");
        plugin.Submit(hud, "add 2 Soap");
        Check(hud.Messages.Last().Contains("added 2/2, target Host"), "English item result preserves quantity and target");
        plugin.Submit(hud, "add <bad>");
        Check(hud.Messages.Last().Contains("Item not found: ＜bad＞"), "Localized replies still escape rich-text input");
        var manager = ItemManager.Current;
        manager.Immediate = false;
        plugin.Submit(hud, "add Soap");
        TestLocalization.Language = "zh-CN";
        manager.Respond();
        Check(hud.Messages.Last().Contains("已添加 1/1 件，目标 Host"), "Pending callback resolves language when feedback is displayed");
        Check(Command.Usage.StartsWith("用法：") && ModText.Get("Candidates.Items") == "物品候选", "Language can change without reloading the plugin");
        TestLocalization.Language = "ja";
        Check(ModText.Get("Candidates.Items") == "Item suggestions", "Other game languages fall back to English");
        typeof(Plugin).GetMethod("OnDestroy", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(plugin, null);
        TestLocalization.Language = "zh-CN";
    }

    private static void History()
    {
        var history = new CommandHistory();
        var navigation = new HistoryNavigation(history);
        string text;
        int caret;
        Check(!navigation.Move(-1, "", 0, out text, out caret) && text == "" && !navigation.Browsing, "Empty history leaves native arrows alone");
        foreach (string ignored in new[] { "", "   ", "hello", "add", "add -2 Soap", "add Soap to" }) history.Record(ignored);
        Check(history.Count == 0, "Ordinary chat, blank input and invalid commands do not displace command history");
        for (int i = 1; i <= 6; i++) history.Record("add " + i + " Soap");
        Check(history.Count == 5 && history[0] == "add 2 Soap" && history[4] == "add 6 Soap", "History evicts only the oldest entry above five");
        Check(!navigation.Move(1, "draft", 2, out text, out caret) && text == "draft" && caret == 2, "Down before browsing preserves unsent draft and caret");
        Check(navigation.Move(-1, "draft", 2, out text, out caret) && text == "add 6 Soap" && caret == text.Length && navigation.Browsing, "Up recalls newest entry and places caret at end");
        for (int i = 5; i >= 2; i--)
            Check(navigation.Move(-1, text, caret, out text, out caret) && text == "add " + i + " Soap", "Up traverses each older entry: " + i);
        Check(navigation.Move(-1, text, caret, out text, out caret) && text == "add 2 Soap", "Up at oldest stays there rather than wrapping");
        for (int i = 3; i <= 6; i++)
            Check(navigation.Move(1, text, caret, out text, out caret) && text == "add " + i + " Soap", "Down traverses each newer entry: " + i);
        Check(navigation.Move(1, text, caret, out text, out caret) && text == "draft" && caret == 2 && !navigation.Browsing, "Down past newest restores original draft and exact caret");
        Check(!navigation.Move(1, text, caret, out text, out caret), "Extra Down does not re-enter history");
        navigation.Move(-1, "", 0, out text, out caret);
        navigation.Reset();
        Check(!navigation.Browsing && navigation.Move(-1, "edited", 3, out text, out caret) && text == "add 6 Soap", "Editing or reopening resets navigation to newest");
        navigation.Move(1, text, caret, out text, out caret);
        Check(text == "edited" && caret == 3, "Editing begins a fresh draft session");
        string full = "/AdD 5 \"Letter to Mom\" to \"Bob Smith\"";
        history.Record(full);
        Check(navigation.Move(-1, "", 0, out text, out caret) && text == full && caret == full.Length, "Recall preserves item, quantity, target, quotes and verb casing verbatim");
        navigation.Move(1, text, caret, out text, out caret);
        Check(text == "" && caret == 0 && !navigation.Browsing, "Empty draft is restored after recall");
        history.Record(full);
        Check(history.Count == 5 && history[3] == full && history[4] == full, "Repeated submissions are retained as the last five actual records");
        var other = new HistoryNavigation(history);
        navigation.Move(-1, "first", 1, out text, out caret);
        navigation.Move(-1, text, caret, out text, out caret);
        Check(other.Move(-1, "second", 2, out text, out caret) && text == full, "Chat fields keep independent cursors over the shared run history");
        other.Move(1, text, caret, out text, out caret);
        Check(text == "second" && caret == 2 && navigation.Browsing, "One chat field cannot overwrite another field's draft");
    }

    private static void Completion()
    {
        string source = "add 5 So to Bob";
        var context = CompletionContext.Read(source, 8);
        Check(context != null && !context.Player && context.Query == "So", "Item prefix at caret, before existing target");
        int caret;
        string completed = context.Apply("Soap", out caret);
        Check(completed == "add 5 Soap to Bob" && caret == 10, "Completion preserves quantity and target suffix");
        completed = context.Apply("Letter to Mom", out caret);
        Check(Command.Parse(completed).Argument == "Letter to Mom" && Command.Parse(completed).Target == "Bob", "Reserved to inside item round-trips through quotes");
        context = CompletionContext.Read("add 5 \"Letter to M", 18);
        Check(context != null && !context.Player && context.Query == "Letter to M", "Incomplete quoted item prefix");
        context = CompletionContext.Read("add Soap to", 11);
        Check(context != null && context.Player && context.Query == "", "Bare to opens player candidates");
        completed = context.Apply("Bob Smith", out caret);
        Check(Command.Parse(completed).Target == "Bob Smith", "Player completion inserts missing separator and quotes spaced name");
        context = CompletionContext.Read("/AdD 肥皂 To xm", 13);
        Check(context != null && context.Player && context.Query == "xm", "Chinese item with uppercase to and player prefix");
        foreach (string input in new[] { "hello", "add", "add 500", "address So", "add -2 So" })
            Check(CompletionContext.Read(input, input.Length) == null || CompletionContext.Read(input, input.Length).Query == "-2 So", "No item suggestions for chat or bare amounts: " + input);
        context = CompletionContext.Read("add 5 ", 6);
        Check(context != null && context.Query == "" && !context.Player, "Quantity followed by blank item prefix");
        context = CompletionContext.Read("add Wire 2", 10);
        Check(context.Query == "Wire 2", "Trailing item-name digits are not mistaken for quantity");

        var items = new List<ItemName> {
            new ItemName { Id = 1, Display = "多用途工具", Names = new[] { "多用途工具", "Multitool", "多用途工具", "Multitool_ItemData", "Text.Item.Multitool" } },
            new ItemName { Id = 2, Display = "肥皂", Names = new[] { "肥皂", "Soap", "肥皂", "Soap_ItemData", "Text.Item.Soap" } },
            new ItemName { Id = 3, Display = "肥皂袜", Names = new[] { "肥皂袜", "Sock Mace", "肥皂袜", "SoapSock_ItemData", "Text.Item.SoapSock" } }
        };
        var catalog = new CompletionCatalog(items);
        Check(catalog.Items("dyt").Single().Value == "多用途工具", "Requested partial pinyin initials dyt");
        Check(catalog.Items("DYTGJ").Single().Value == "多用途工具", "Full pinyin initials ignoring case");
        Check(catalog.Items("多用").Single().Value == "多用途工具", "Chinese prefix completion");
        Check(catalog.Items("Multi").Single().Value == "Multitool", "English prefix produces English completion");
        Check(catalog.Items("Soap")[0].Value == "Soap", "Exact name sorts before partial matches");
        Check(catalog.Items("fz").Count == 2 && catalog.Items("fzw").Single().Value == "肥皂袜", "Shared pinyin prefixes remain separate candidates");
        Check(catalog.Items("zzzzzz").Count == 0, "No fabricated completion for unknown prefix");
        Check(PinyinInitials.Matches(PinyinInitials.Build("行李"), "hl") && PinyinInitials.Matches(PinyinInitials.Build("行李"), "xl"), "Polyphonic character supports either initial");
        Check(PinyinInitials.Matches(PinyinInitials.Build("多用途工具"), "dytgj") && !PinyinInitials.Matches(PinyinInitials.Build("多用途工具"), "dytgjx"), "Initial matching length boundary");
        var names = new[] { "小明", "Bob Smith", "小明" };
        Check(CompletionCatalog.Players(names, "xm").Single().Value == "小明", "Chinese player initials and duplicate alias deduplication");
        Check(CompletionCatalog.Players(names, "BOB").Single().Value == "Bob Smith", "English player prefix ignoring case");
        items.Add(new ItemName { Id = 4, Display = "肥皂", Names = new[] { "肥皂", "Soap", "肥皂", "AlternateSoap_ItemData", "Text.Item.AlternateSoap" } });
        catalog = new CompletionCatalog(items);
        Check(catalog.Items("肥皂").All(choice => choice.Value != "肥皂"), "Duplicate item aliases complete to unique internal names");
        context = CompletionContext.Read("add fz", 6);
        var cycle = new CompletionSelection();
        cycle.Reset(context, catalog.Items("fz"));
        string first = cycle.Complete(out caret);
        Check(cycle.Selected == 0 && cycle.Owns(first, caret), "First Tab selects first candidate");
        Check(cycle.Complete(out caret) == first && cycle.Selected == 0, "Repeated Tab keeps current candidate");
        cycle.Move(1);
        string second = cycle.Complete(out caret);
        Check(second != first && cycle.Selected == 1, "Only arrow movement selects another candidate");
        cycle.Reset(context, catalog.Items("fz"));
        Check(cycle.Move(1) && cycle.Selected == 1, "Down arrow selects next highlighted row");
        Check(cycle.Complete(out caret) == second && cycle.Selected == 1, "Tab completes arrow-selected row without advancing");
        cycle.Complete(out caret);
        Check(cycle.Selected == 1, "Further Tab never advances after confirmation");
        Check(cycle.Move(-1) && cycle.Selected == 0, "Up arrow changes selection after previous completion");
        Check(cycle.Complete(out caret) == first, "Tab after Up confirms current row");
        cycle.Reset(context, catalog.Items("fz"));
        Check(cycle.Move(-1) && cycle.Selected == cycle.Choices.Count - 1, "Up wraps from first row to last");
        Check(cycle.Move(1) && cycle.Selected == 0, "Down wraps from last row to first");
        Check(cycle.Complete(out caret) == first, "Explicit arrow selection remains current after completion");
        cycle.Reset(context, catalog.Items("fz"));
        Check(cycle.Complete(out caret) == first, "Editing/reset clears previous arrow selection");
        Check(!cycle.Owns(first + "x", caret + 1), "Typing after completion invalidates old cycle");
        cycle.Reset(context, new List<CompletionChoice>());
        Check(cycle.Complete(out caret) == null, "Empty candidate cycle leaves text alone");
        Check(!cycle.Move(1) && !cycle.Move(-1), "Arrows with no candidates leave native text handling alone");
        context = CompletionContext.Read("add 2 digit", 11);
        completed = context.Apply("5 Star", out caret);
        Check(Command.Parse(completed).Quantity == 2 && Command.Parse(completed).Argument == "5 Star", "Numeric-leading item name remains quoted");
        context = CompletionContext.Read("add 5 dyt to Bob", 9);
        cycle.Reset(context, catalog.Items("dyt"));
        completed = cycle.Complete(out caret);
        Check(Command.Parse(completed).Argument == "多用途工具" && Command.Parse(completed).Quantity == 5 && Command.Parse(completed).Target == "Bob",
            "Enter completion yields executable full item command with quantity and target");
        Check(cycle.Complete(out caret) == completed, "KeyPressed and native submit completion are idempotent");
        context = CompletionContext.Read("add Soap to xm", 14);
        cycle.Reset(context, CompletionCatalog.Players(names, "xm"));
        Check(Command.Parse(cycle.Complete(out caret)).Target == "小明", "Enter completion yields executable player target");
        context = CompletionContext.Read("add ", 4);
        cycle.Reset(context, catalog.Items("Soap"));
        completed = cycle.CompleteForTab(out caret);
        Check(completed.EndsWith(" to ") && caret == completed.Length, "Item Tab appends to and moves caret to empty player field");
        var playerContext = CompletionContext.Read(completed, caret);
        Check(playerContext.Player && playerContext.Query == "", "Item Tab immediately opens unfiltered player suggestions");
        cycle.Reset(context, catalog.Items("dyt"));
        Check(Command.Parse(cycle.Complete(out caret)).Target == null, "Item Enter still defaults to self without adding to");
        context = CompletionContext.Read("add 5 So", 8);
        completed = context.ApplyForTab("Soap", out caret);
        Check(completed == "add 5 Soap to " && caret == 14, "Tab preserves item quantity");
        context = CompletionContext.Read("add 5 So TO Bob", 8);
        completed = context.ApplyForTab("Soap", out caret);
        Check(completed == "add 5 Soap to Bob" && completed.Substring(caret) == "Bob", "Existing to target preserved without duplicate delimiter");
        Check(CompletionContext.Read(completed, caret).Query == "", "Existing target is ready for a fresh player choice");
        context = CompletionContext.Read("add Letter", 10);
        completed = context.ApplyForTab("Letter to Mom", out caret);
        Check(CompletionContext.Read(completed, caret).Player && completed.StartsWith("add \"Letter to Mom\" to "), "Quoted item delimiter does not confuse player transition");
        playerContext = CompletionContext.Read("add Soap to ", 12);
        completed = playerContext.ApplyForTab("Bob Smith", out caret);
        Check(completed == "add Soap to \"Bob Smith\"" && Command.Parse(completed).Target == "Bob Smith", "Player Tab completes name without another to");
        Check(CompletionCatalog.Players(new[] { "Alice", "小明" }, "aLi").Single().Value == "Alice", "Game character suggestions ignore case");
    }

    private static void Parser()
    {
        foreach (string chat in new[] { null, "", "hello", "please add 500", "added 500", "address Bob" })
            Check(Command.Parse(chat).Kind == CommandKind.Chat, "Preserve chat: " + chat);
        foreach (string bad in new[] { "add", "add \"\"", "add 0", "add -3", "add 1.2", "add +3", "add NaN", "add Infinity", "add 2147483648", "add 1,000", "add 1e3", "add １２", "add to Bob", "add Soap to", "add 500 to \"\"", "add \"Soap", "add Soap to \"Bob", "add \"Soap\"extra" })
            Check(Command.Parse(bad).Kind == CommandKind.Invalid, "Invalid command consumed: " + bad);
        Check(Command.Parse("  /AdD\t500 ").Amount == 500, "Whitespace, slash and casing");
        Check(Command.Parse("add 2147483647").Kind == CommandKind.Money, "Positive int upper bound");
        Check(Command.Parse("add Flimsy Cutters").Argument == "Flimsy Cutters", "Multiword item");
        Check(Command.Parse("add \"Flimsy Cutters\"").Argument == "Flimsy Cutters", "Quoted item");
        Check(Command.Parse("add 肥皂").Argument == "肥皂", "Chinese item");
        Check(Command.Parse("add 500").Target == null, "Omitted target means sender");
        var money = Command.Parse("add 500 To Bob Smith");
        Check(money.Kind == CommandKind.Money && money.Amount == 500 && money.Target == "Bob Smith", "Remote money and spaced target");
        var item = Command.Parse("add Flimsy Cutters TO 小明");
        Check(item.Kind == CommandKind.Item && item.Argument == "Flimsy Cutters" && item.Target == "小明", "Multiword item with Chinese target");
        var quoted = Command.Parse("add \"Letter to Mom\" to \"Bob to Joe\"");
        Check(quoted.Argument == "Letter to Mom" && quoted.Target == "Bob to Joe", "Quoted delimiter in item and target");
        Check(Command.Parse("add Tomato").Argument == "Tomato", "To inside word is not delimiter");
        Check(Command.Parse("add Wire 2").Kind == CommandKind.Item, "Digits in item names allowed");
        Check(Command.Parse("add 12").Kind == CommandKind.Money, "Numeric item IDs are now money");
        var batch = Command.Parse("add 5 Soap to Bob");
        Check(batch.Kind == CommandKind.Item && batch.Quantity == 5 && batch.Argument == "Soap" && batch.Target == "Bob", "Quantity with target");
        Check(Command.Parse("add Soap").Quantity == 1, "Omitted quantity defaults to one");
        batch = Command.Parse("add 5 \"Letter to Mom\" to \"Bob to Joe\"");
        Check(batch.Quantity == 5 && batch.Argument == "Letter to Mom" && batch.Target == "Bob to Joe", "Quantity with quoted item and player");
        Check(Command.Parse("add 2 Flimsy Cutters").Argument == "Flimsy Cutters", "Quantity with unquoted multiword item");
        foreach (string bad in new[] { "add 0 Soap", "add -2 Soap", "add 1.5 Soap", "add 2147483648 Soap", "add 1 500", "add 5 500", "add 2 \"\"" })
            Check(Command.Parse(bad).Kind == CommandKind.Invalid, "Invalid item quantity or numeric item name: " + bad);
        Check(!ItemNames.Escape("<b>\r\nx</b>").Contains('<'), "Feedback cannot inject rich text");
    }

    private static void Matching()
    {
        var names = new List<ItemName> {
            new ItemName { Id = 12, Names = new[] { "肥皂", "Soap", "Soap" } },
            new ItemName { Id = 123, Names = new[] { "肥皂袜", "Sock Mace", "Soap Sock" } },
            new ItemName { Id = 42, Names = new[] { "袜子", "Sock" } }
        };
        Check(ItemNames.Match(names, "12").Count == 0, "Item lookup no longer accepts numeric IDs");
        Check(ItemNames.Match(names, "999").Count == 0, "Unknown ID");
        Check(ItemNames.Match(names, "sOaP").Single().Id == 12, "Exact match preferred and aliases deduplicated");
        Check(ItemNames.Match(names, "肥皂").Single().Id == 12, "Chinese exact preferred");
        Check(ItemNames.Match(names, "Mace").Single().Id == 123, "Unique partial");
        Check(ItemNames.Match(names, "So").Count == 3, "Ambiguous partial is not arbitrarily selected");
        names.Add(new ItemName { Id = 77, Names = new[] { "Soap" } });
        Check(ItemNames.Match(names, "soap").Count == 2, "Duplicate item name requires a distinct full or internal name");
    }

    private static List<ItemData> Data()
    { return new List<ItemData> { new ItemData { m_ItemDataID = 12, m_ItemLocalizationTag = "soap", name = "Soap_ItemData" }, new ItemData { m_ItemDataID = 42, m_ItemLocalizationTag = "sock", name = "Sock_ItemData" }, new ItemData { m_ItemDataID = 99, m_ItemLocalizationTag = "hidden", name = "Key", Key = new KeyFunctionality { IsHidden = true } } }; }

    private static void Flow()
    {
        BepInEx.Paths.BepInExRootPath = TestPaths.Work("TE2_ChatCheat", "checks");
        var plugin = new Plugin();
        typeof(Plugin).GetMethod("Awake", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(plugin, null);
        var hud = new ChatFeedHUD();
        Gamer.All = new[] { hud.CurrentGamer };
        var player = hud.CurrentGamer.m_PlayerObject;
        var manager = ItemManager.Current = new ItemManager(Data());
        Check(plugin.Submit(hud, "hello"), "Ordinary chat reaches native sender");
        Check(!plugin.Submit(hud, "add -1") && player.m_CharacterStats.Money == 0, "Invalid amount has no effect");
        Check(!plugin.Submit(hud, "add 500") && player.m_CharacterStats.Money == 500, "Money added once, command consumed");
        plugin.Submit(hud, "add 2147483647");
        Check(player.m_CharacterStats.Money == 999 && hud.Messages.Last().Contains("+499"), "Native limit and actual increase reported");
        plugin.Submit(hud, "add 1");
        Check(hud.Messages.Last().Contains("+0"), "No false full-increase success at cap");
        hud.CurrentGamer.Local = false; plugin.Submit(hud, "add Soap");
        Check(manager.Generated == 0, "Remote gamers cannot invoke cheats"); hud.CurrentGamer.Local = true;
        player.m_NetView.isMine = false; plugin.Submit(hud, "add Soap");
        Check(manager.Generated == 0, "Only owned player"); player.m_NetView.isMine = true;
        manager.DataInitialised = false; plugin.Submit(hud, "add Soap");
        Check(manager.Generated == 0, "Wait for map data"); manager.DataInitialised = true;
        plugin.Submit(hud, "add unknown"); Check(manager.Generated == 0, "Unknown item does not allocate");
        plugin.Submit(hud, "add Key"); Check(manager.Generated == 0, "Hidden keys cannot consume ordinary backpack space");
        plugin.Submit(hud, "add 肥皂");
        Check(player.m_ItemContainer.Items.Single().DataId == 12 && manager.Released == 0, "Synchronous callback uses initialized request ID");
        Check(manager.LastOwner == player.m_NetView.ownerId && manager.LastTracking == -1, "Native owner and tracking arguments");
        player.m_ItemContainer.Capacity = 1; plugin.Submit(hud, "add Sock");
        Check(manager.Generated == 1 && hud.Messages.Last().Contains("背包已满"), "Full inventory never allocates");
        player.m_ItemContainer.Capacity = 6;
        manager.Immediate = false; plugin.Submit(hud, "add Sock"); plugin.Submit(hud, "add Sock");
        Check(manager.Generated == 2, "Only one allocation in flight per inventory");
        manager.Respond(); Check(player.m_ItemContainer.Items.Count == 2, "Delayed callback adds once");
        plugin.Submit(hud, "add Sock"); player.m_ItemContainer.Capacity = 2; manager.Respond();
        Check(manager.Released == 1 && player.m_ItemContainer.Items.Count == 2, "Inventory fills during request: release pooled item");
        player.m_ItemContainer.Capacity = 6; player.m_ItemContainer.Reject = true;
        plugin.Submit(hud, "add Sock"); manager.Respond();
        Check(manager.Released == 2, "Rejected native insertion releases pooled item"); player.m_ItemContainer.Reject = false;
        manager.ReturnNull = true; plugin.Submit(hud, "add Sock"); manager.Respond();
        Check(manager.Released == 2 && hud.Messages.Last().Contains("生成失败"), "Exhausted pool callback is safe"); manager.ReturnNull = false;
        manager.Throw = true; plugin.Submit(hud, "add Sock"); manager.Throw = false;
        int before = manager.Generated; plugin.Submit(hud, "add Sock");
        Check(manager.Generated == before + 1, "Allocation exception clears pending flag"); manager.Respond();
        plugin.Submit(hud, "add Sock"); var old = player.m_ItemContainer; player.m_ItemContainer = new ItemContainer(); manager.Respond();
        Check(manager.Released == 3 && old.Items.Count == 3 && player.m_ItemContainer.Items.Count == 0, "Changed player inventory rejects stale callback");
        plugin.Submit(hud, "add Sock"); ItemManager.Current = new ItemManager(Data()); manager.Respond();
        Check(player.m_ItemContainer.Items.Count == 0 && ItemManager.Current.Released == 0, "Late callback cannot change a new session");
        Check(Catalog.Read(new ItemManager(Data(), true)).Count == 3, "Native allowed-list fallback");
        Targeting(plugin, hud);
        Quantities(plugin, hud);
        plugin.Config.Enabled.Value = false;
        Check(plugin.Submit(hud, "add 50"), "Disabled plugin preserves original chat");
        typeof(Plugin).GetMethod("OnDestroy", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(plugin, null);
        Check(Plugin.Instance == null, "Unload clears plugin singleton");
    }

    private static void Quantities(Plugin plugin, ChatFeedHUD hud)
    {
        var bob = new Gamer { Local = false, m_GamerName = "Bob" };
        bob.m_PlayerObject.m_NetView.ownerId = 9;
        bob.m_PlayerObject.m_NetView.isMine = false;
        Gamer.All = new[] { hud.CurrentGamer, bob };
        var inventory = bob.m_PlayerObject.m_ItemContainer;
        var manager = ItemManager.Current = new ItemManager(Data());
        plugin.Submit(hud, "add 5 Soap to Bob");
        Check(inventory.Items.Count == 5 && manager.Generated == 5 && manager.LastOwner == 9, "Adds exactly five to remote player");
        Check(hud.Messages.Last().Contains("5/5") && hud.Messages.Last().Contains("Bob"), "Batch feedback names target and actual count");
        plugin.Submit(hud, "add Soap to Bob");
        Check(inventory.Items.Count == 6 && hud.Messages.Last().Contains("1/1"), "Default quantity remains one");
        inventory.Items.Clear(); inventory.Capacity = 3;
        int before = manager.Generated;
        plugin.Submit(hud, "add 2147483647 Soap to Bob");
        Check(inventory.Items.Count == 3 && manager.Generated - before == 3 && hud.Messages.Last().Contains("3/2147483647"), "Huge count bounded by initial free slots, reports partial result");
        inventory.Items.Clear(); inventory.Capacity = 6; manager.Immediate = false;
        plugin.Submit(hud, "add 5 Soap to Bob"); before = manager.Generated;
        plugin.Submit(hud, "add Soap to Bob");
        Check(manager.Generated == before, "Pending guard lasts entire batch");
        manager.Respond();
        Check(inventory.Items.Count == 1 && manager.Generated == before + 1, "Next allocation waits for previous native callback");
        manager.Respond(); manager.Respond(); manager.Respond(); manager.Respond();
        Check(inventory.Items.Count == 5 && hud.Messages.Last().Contains("5/5"), "Delayed callbacks complete full batch");
        inventory.Items.Clear(); plugin.Submit(hud, "add 5 Soap to Bob"); manager.Respond();
        manager.ReturnNull = true; manager.Respond(); manager.ReturnNull = false;
        Check(inventory.Items.Count == 1 && hud.Messages.Last().Contains("1/5") && hud.Messages.Last().Contains("生成失败"), "Pool exhaustion stops batch and reports already-added count");
        inventory.Items.Clear(); plugin.Submit(hud, "add 5 Soap to Bob"); manager.Respond();
        int released = manager.Released;
        T17NetManager.IsMasterClient = false; manager.Respond(); T17NetManager.IsMasterClient = true;
        Check(inventory.Items.Count == 1 && manager.Released == released + 1 && hud.Messages.Last().Contains("1/5"), "Host loss mid-batch releases pending item and stops remaining requests");
        inventory.Items.Clear(); plugin.Submit(hud, "add 5 Soap to Bob"); manager.Respond();
        inventory.Capacity = 1; manager.Respond();
        Check(inventory.Items.Count == 1 && manager.Released == released + 2 && hud.Messages.Last().Contains("1/5"), "Backpack filling mid-batch stops safely");
        inventory.Items.Clear(); inventory.Capacity = 6; manager.Immediate = true;
        inventory.AfterAdded = () => inventory.Reject = true;
        plugin.Submit(hud, "add 5 Soap to Bob");
        Check(inventory.Items.Count == 1 && manager.Released == released + 3 && hud.Messages.Last().Contains("1/5"), "Native insertion rejection cleans up only failed item");
        inventory.AfterAdded = null; inventory.Reject = false;
        inventory.Items.Clear(); inventory.Capacity = 1500;
        plugin.Submit(hud, "add 1500 Soap to Bob");
        Check(inventory.Items.Count == 1500 && hud.Messages.Last().Contains("1500/1500"), "Synchronous batch uses iterative pump without recursive stack growth");
    }

    private static void Targeting(Plugin plugin, ChatFeedHUD hud)
    {
        var host = hud.CurrentGamer;
        host.m_PlayerObject.m_CharacterStats.Money = 0;
        var bob = new Gamer { Local = false, m_GamerName = "Bob Smith" };
        bob.m_PlayerObject.m_CharacterCustomisation.m_DisplayName = "小明";
        bob.m_PlayerObject.m_NetView.ownerId = 7;
        bob.m_PlayerObject.m_NetView.isMine = false;
        bob.m_PlayerObject.m_CharacterStats.LocallyOwned = false;
        Gamer.All = new[] { host, null, bob };
        var manager = ItemManager.Current = new ItemManager(Data());

        T17NetManager.IsMasterClient = false;
        Check(!plugin.Submit(hud, "add 500") && host.m_PlayerObject.m_CharacterStats.Money == 0, "Client money command denied and consumed");
        plugin.Submit(hud, "add Soap to Bob Smith");
        Check(manager.Generated == 0 && hud.Messages.Last().Contains("只有房主"), "Client cannot generate items for another player");
        T17NetManager.IsMasterClient = true;
        plugin.Submit(hud, "add 500 to bOB sMITH");
        Check(bob.m_PlayerObject.m_CharacterStats.Money == 500 && host.m_PlayerObject.m_CharacterStats.Money == 0, "Host targets remote player by full name ignoring case");
        Check(bob.m_PlayerObject.m_CharacterStats.RemoteRequests == 1, "Remote money uses native owner forwarding");
        plugin.Submit(hud, "add 10 to 小明");
        Check(bob.m_PlayerObject.m_CharacterStats.Money == 510, "Character name is a supported target alias");
        plugin.Submit(hud, "add 10");
        Check(host.m_PlayerObject.m_CharacterStats.Money == 10 && bob.m_PlayerObject.m_CharacterStats.Money == 510, "No target defaults to actual submitting player");
        plugin.Submit(hud, "add Soap to \"Bob Smith\"");
        Check(bob.m_PlayerObject.m_ItemContainer.Items.Single().DataId == 12 && host.m_PlayerObject.m_ItemContainer.Items.Count == 0, "Host adds to remote backpack, not its own");
        Check(manager.LastOwner == 7, "Spawned item assigned to target network owner");
        plugin.Submit(hud, "add 20 to Bob");
        Check(bob.m_PlayerObject.m_CharacterStats.Money == 510 && hud.Messages.Last().Contains("找不到"), "Player partial names are not guessed");
        plugin.Submit(hud, "add Soap to Missing"); Check(manager.Generated == 1, "Unknown player does not allocate");
        bob.m_bActive = false; plugin.Submit(hud, "add 20 to Bob Smith");
        Check(bob.m_PlayerObject.m_CharacterStats.Money == 510, "Inactive player cannot be targeted"); bob.m_bActive = true;
        var duplicate = new Gamer { m_GamerName = "Bob Smith" };
        Gamer.All = new[] { host, bob, duplicate };
        plugin.Submit(hud, "add 20 to Bob Smith");
        Check(bob.m_PlayerObject.m_CharacterStats.Money == 510 && duplicate.m_PlayerObject.m_CharacterStats.Money == 0 && hud.Messages.Last().Contains("不唯一"), "Duplicate names are rejected without side effects");
        duplicate.m_GamerName = "Different"; duplicate.m_PlayerObject.m_CharacterCustomisation.m_DisplayName = "Bob Smith";
        plugin.Submit(hud, "add Soap to Bob Smith"); Check(manager.Generated == 1, "Alias collisions also rejected");
        Gamer.All = new[] { host, bob };
        bob.m_PlayerObject.m_ItemContainer.Capacity = 1;
        plugin.Submit(hud, "add Soap to 小明");
        Check(manager.Generated == 1 && hud.Messages.Last().Contains("Bob Smith：背包已满"), "Checks target backpack capacity");
        bob.m_PlayerObject.m_ItemContainer.Capacity = 6;
        manager.Immediate = false;
        plugin.Submit(hud, "add Sock to 小明"); plugin.Submit(hud, "add Soap");
        Check(manager.Generated == 3, "Different target inventories can have independent requests");
        manager.Respond(); manager.Respond();
        Check(bob.m_PlayerObject.m_ItemContainer.Items.Count == 2 && host.m_PlayerObject.m_ItemContainer.Items.Count == 1, "Delayed remote callback accepts nonlocal target");
        plugin.Submit(hud, "add Sock to 小明"); bob.m_bActive = false; manager.Respond(); bob.m_bActive = true;
        Check(manager.Released == 1 && bob.m_PlayerObject.m_ItemContainer.Items.Count == 2, "Disconnect during request releases new item");
        plugin.Submit(hud, "add Sock to 小明"); T17NetManager.IsMasterClient = false; manager.Respond(); T17NetManager.IsMasterClient = true;
        Check(manager.Released == 1 && bob.m_PlayerObject.m_ItemContainer.Items.Count == 2, "Host migration cancels pending cheat without non-host release RPC");
        plugin.Submit(hud, "add Sock to 小明"); plugin.Config.Enabled.Value = false; manager.Respond(); plugin.Config.Enabled.Value = true;
        Check(manager.Released == 2, "Disabling plugin cancels pending cheat");
    }

    private static void Native(string gameDir, string pluginPath)
    {
        using var resolver = new DefaultAssemblyResolver();
        resolver.AddSearchDirectory(Path.Combine(gameDir, "TheEscapists2_Data", "Managed"));
        resolver.AddSearchDirectory(Path.Combine(gameDir, "BepInEx", "core"));
        resolver.AddSearchDirectory(Path.Combine(TestPaths.RepoRoot, "src/TE2_ModMenu/bin/Release"));
        using var plugin = ModuleDefinition.ReadModule(pluginPath, new ReaderParameters { AssemblyResolver = resolver });
        using var game = ModuleDefinition.ReadModule(Path.Combine(gameDir, "TheEscapists2_Data", "Managed", "Assembly-CSharp.dll"));
        Check(plugin.AssemblyReferences.All(r => r.Name != "TE2_Qol" && r.Name != "te2_KeyboardTweak"), "Independent plugin");
        Check(plugin.AssemblyReferences.Single(r => r.Name == "mscorlib").Version.Major == 2, "Production targets legacy CLR");
        var patch = plugin.Types.Single(t => t.Name == "ChatSubmitPatch");
        var attribute = patch.CustomAttributes.Single(a => a.AttributeType.Name == "HarmonyPatch");
        Check(((TypeReference)attribute.ConstructorArguments[0].Value).FullName == "ChatFeedHUD" && (string)attribute.ConstructorArguments[1].Value == "InputSubmitted", "Class patch binds actual local submit method");
        var submit = game.Types.Single(t => t.Name == "ChatFeedHUD").Methods.Single(m => m.Name == "InputSubmitted");
        Check(submit.Parameters.Count == 1 && submit.Parameters[0].Name == "message" && submit.Parameters[0].ParameterType.FullName == "System.String", "Exact native Harmony parameter");
        Check(submit.Body.Instructions.Count(i => i.Operand is MethodReference method && method.Name == "SendChatMessage_RPC") == 1, "Intercept before native broadcast");
        var prefix = patch.Methods.Single(m => m.Name == "Prefix");
        Check(prefix.ReturnType.FullName == "System.Boolean" && prefix.Parameters[0].Name == "__instance" && prefix.Parameters[1].Name == "message", "Harmony prefix semantics and argument names");
        var startup = plugin.Types.Single(t => t.Name == "Plugin").Methods.Single(m => m.Name.EndsWith("IModLifecycle.Start"));
        var dependency = plugin.Types.Single(t => t.Name == "Plugin").CustomAttributes.Single(a => a.AttributeType.Name == "BepInDependency");
        Check(new Version((string)dependency.ConstructorArguments[1].Value) >= new Version("1.8.0"), "Session-aware lifecycle requires ModMenu 1.8.0 or newer");
        var textHelpers = plugin.Types.Single(t => t.Name == "ModText").Methods.Where(m => m.HasBody).SelectMany(m => m.Body.Instructions)
            .Where(i => i.Operand is MethodReference m && m.DeclaringType.FullName == "TE2_ModMenu.LocalizationApi").Select(i => (MethodReference)i.Operand).ToList();
        Check(textHelpers.Count == 2 && textHelpers.All(m => m.Resolve() != null), "Resolve GetText/FormatText against installed ModMenu API");
        var declaredKeys = new HashSet<string>(TestLocalization.Strings.Keys);
        foreach (var type in plugin.Types.Concat(plugin.Types.SelectMany(t => t.NestedTypes)))
        foreach (var method in type.Methods.Where(m => m.HasBody))
        foreach (var instruction in method.Body.Instructions.Where(i => i.OpCode == OpCodes.Ldstr))
        {
            string literal = (string)instruction.Operand;
            Check(!literal.Any(c => c >= '\u4e00' && c <= '\u9fff'), "No hardcoded Chinese left in production method " + method.Name);
            if (System.Text.RegularExpressions.Regex.IsMatch(literal, @"^(Candidates|Command|Error|Result|Stop|Settings|Catalog|List)\."))
                Check(declaredKeys.Contains(literal), "Production text key declared: " + literal);
        }
        var draw = plugin.Types.Single(t => t.Name == "ChatCompletionView").Methods.Single(m => m.Name == "Draw");
        Check(draw.Body.Instructions.Any(i => i.Operand is MethodReference m && m.DeclaringType.Name == "ModText"), "Candidate popup reads localized text on redraw");
        Check(startup.Body.Instructions.Any(i => i.Operand is MethodReference m && m.Name == "CreateClassProcessor" && m.Parameters.Count == 2), "Explicit Harmony registration overload");
        Check(startup.Body.Instructions.Count(i => i.Operand is MethodReference m && m.Name == "ApplyCompletion") == 2, "Both completion patches explicitly registered");
        var attach = plugin.Types.Single(t => t.Name == "ChatCompletionAttachPatch").CustomAttributes.Single(a => a.AttributeType.Name == "HarmonyPatch");
        Check((string)attach.ConstructorArguments[1].Value == "SingleTimeInitialize" &&
            game.Types.Single(t => t.Name == "ChatFeedHUD").Methods.Any(m => m.Name == "SingleTimeInitialize"), "Completion attaches after real HUD initialization");
        var keyPatch = plugin.Types.Single(t => t.Name == "ChatCompletionKeyPatch");
        var keyAttribute = keyPatch.CustomAttributes.Single(a => a.AttributeType.Name == "HarmonyPatch");
        var nativeField = game.Types.Single(t => t.FullName == "Peter.UnityEngine.UI.InputFieldFixedCaret");
        var nativeKey = nativeField.Methods.Single(m => m.Name == "KeyPressed");
        Check(((TypeReference)keyAttribute.ConstructorArguments[0].Value).FullName == nativeField.FullName &&
            (string)keyAttribute.ConstructorArguments[1].Value == "KeyPressed" && nativeKey.Parameters.Single().Name == "evt", "Exact native text key handler and Harmony parameter");
        Check((int)nativeField.NestedTypes.Single(t => t.Name == "EditState").Fields.Single(f => f.Name == "Continue").Constant == 0,
            "Suppressed Tab returns default Continue without closing input");
        Check(plugin.Resources.Any(r => r.Name == "TE2_ChatCheat.PinyinInitials") && plugin.Resources.Any(r => r.Name == "TE2_ChatCheat.PinyinLicense"), "Offline initials and license embedded in actual DLL");
        Check(keyPatch.Methods.Single(m => m.Name == "Prefix").ReturnType.FullName == "System.Boolean", "Native key hook uses suppress-or-continue semantics");
        int completing = prefix.Body.Instructions.ToList().FindIndex(i => i.Operand is MethodReference m && m.Name == "CompleteForSubmit");
        int submitting = prefix.Body.Instructions.ToList().FindIndex(i => i.Operand is MethodReference m && m.Name == "Submit");
        Check(completing >= 0 && submitting > completing, "Native chat dispatch completes before executing the command");
        var keyHandler = plugin.Types.Single(t => t.Name == "ChatCompletionView").Methods.Single(m => m.Name == "HandleKey");
        var view = plugin.Types.Single(t => t.Name == "ChatCompletionView");
        Check(keyHandler.Body.Instructions.Any(i => i.Operand is MethodReference m && m.Name == "MoveHistory"), "Native arrow event routes into history navigation");
        Check(view.Methods.Single(m => m.Name == "CompleteForSubmit").Body.Instructions.Any(i => i.Operand is MethodReference m && m.Name == "get_Browsing"), "Native Accept preserves recalled commands without auto-completing them again");
        Check(view.Methods.Single(m => m.Name == "Changed").Body.Instructions.Any(i => i.Operand is MethodReference m && m.DeclaringType.Name == "HistoryNavigation" && m.Name == "Reset"), "User edits exit history browsing");
        Check(view.Methods.Single(m => m.Name == "Refresh").Body.Instructions.Any(i => i.Operand is MethodReference m && m.Name == "get_Browsing"), "Candidate refresh respects active history browsing");
        Check(plugin.Types.Single(t => t.Name == "Plugin").Methods.Single(m => m.Name == "Submit").Body.Instructions.Any(i => i.Operand is MethodReference m && m.DeclaringType.Name == "CommandHistory" && m.Name == "Record"), "Executable native submission records the completed command");
        Check(!keyHandler.Body.Instructions.Any(i => i.Operand is MethodReference m && (m.Name == "InputSubmitted" || m.Name == "Invoke" || m.Name == "Submit")),
            "Enter handler does not add another submit invocation");
        var playerReader = plugin.Types.Single(t => t.Name == "ChatCompletionView").Methods.Single(m => m.Name == "ReadPlayers");
        Check(!playerReader.Body.Instructions.Any(i => i.Operand is MethodReference m && m.Name == "get_m_GamerName") &&
            playerReader.Body.Instructions.Any(i => i.Operand is FieldReference f && f.Name == "m_DisplayName"), "Player popup reads game character names only, never Steam gamer names");
        Check(game.Types.Single(t => t.Name == "T17InputField").Methods.Single(m => m.Name == "Update").Body.Instructions.Any(i => i.Operand is MethodReference m && m.Name == "get_onConfirmValue"),
            "Native Rewired Accept path dispatches independently of key-event order");
        var allTypes = plugin.Types.SelectMany(t => new[] { t }.Concat(t.NestedTypes));
        int resolved = 0;
        foreach (var type in allTypes)
        foreach (var method in type.Methods.Where(m => m.HasBody))
        foreach (var instruction in method.Body.Instructions)
        {
            if (instruction.Operand is MethodReference mr && mr.DeclaringType.Scope.Name == "Assembly-CSharp")
            { Check(mr.Resolve() != null, "Resolve native method " + mr.FullName); resolved++; }
            if (instruction.Operand is FieldReference fr && fr.DeclaringType.Scope.Name == "Assembly-CSharp")
            { Check(fr.Resolve() != null, "Resolve native field " + fr.FullName); resolved++; }
        }
        Check(resolved > 25, "Real production game API references checked");
        var manager = game.Types.Single(t => t.Name == "ItemManager");
        foreach (string field in new[] { "m_ExistingItemData", "m_AllowedItems" })
            Check(manager.Fields.Single(f => f.Name == field).FieldType.FullName == "System.Collections.Generic.List`1<ItemData>", "Reflected catalog source " + field);
        var increase = game.Types.Single(t => t.Name == "CharacterStats").Methods.Single(m => m.Name == "IncreaseMoney");
        Check(increase.Body.Instructions.Any(i => i.OpCode == OpCodes.Ldc_R4 && (float)i.Operand == 999f), "Shipped money cap is 999");
        Check(increase.Body.Instructions.Any(i => i.Operand is MethodReference m && m.Name == "get_isMine") &&
            increase.Body.Instructions.Any(i => i.OpCode == OpCodes.Ldstr && (string)i.Operand == "RPC_ModifyMoney"), "Native money path forwards to remote owner");
        var authorityChecks = allTypes.SelectMany(t => t.Methods).Where(m => m.HasBody).SelectMany(m => m.Body.Instructions)
            .Count(i => i.Operand is FieldReference f && f.DeclaringType.Name == "T17NetManager" && f.Name == "IsMasterClient");
        Check(authorityChecks >= 2, "Production checks host authority at submit and callback");
        var assign = manager.Methods.Single(m => m.Name == "AssignItemRPC");
        int store = assign.Body.Instructions.ToList().FindIndex(i => i.OpCode == OpCodes.Stind_I4);
        int send = assign.Body.Instructions.ToList().FindIndex(i => i.Operand is MethodReference m && m.Name == "RPCQuestion");
        Check(store >= 0 && store < send, "Native request ID assigned before synchronous RPC callback");
    }
}
