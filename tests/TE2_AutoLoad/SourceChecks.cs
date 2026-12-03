using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Xml.Linq;
using BepInEx.Configuration;
using TE2_AutoLoad;

internal static partial class SourceChecks
{
    private static int checks;
    private static void Check(bool condition, string message)
    { if (!condition) throw new Exception(message); checks++; }
    private static void Fails(Action action, string message)
    { try { action(); } catch (InvalidDataException) { checks++; return; } catch (IOException) { checks++; return; } throw new Exception(message); }
    private static void Write(string path, string value)
    { Directory.CreateDirectory(Path.GetDirectoryName(path)); File.WriteAllText(path, value); }
    private const string Plugin = "BepInEx/plugins/Example/Example.dll";
    private static string Mock(string root, string payload)
    {
        string xml = Path.Combine(root, "workshop.mock.xml");
        Write(Path.Combine(root, "package", Plugin), payload);
        new XDocument(new XElement("workshop", new XAttribute("schema", "1"), new XAttribute("complete", "true"),
            new XElement("item", new XAttribute("id", "101"), new XAttribute("folder", "package"), new XAttribute("kind", "mod"),
                new XAttribute("updated", "1"), new XAttribute("subscribed", "true"), new XAttribute("installed", "true"),
                new XAttribute("needsUpdate", "false")))).Save(xml);
        return xml;
    }
    private sealed class Catalog : ISteamCatalog
    {
        internal bool Online = true, Changing, ChangingIds;
        internal uint Game = 641990;
        internal ulong[] Ids = { 101 };
        internal Dictionary<ulong, SteamItem> Data = new Dictionary<ulong, SteamItem>();
        private uint reads, enumerations;
        public bool LoggedOn { get { return Online; } }
        public uint AppId { get { return Game; } }
        public uint Count { get { return (uint)Ids.Length + (Changing && reads++ > 0 ? 1U : 0U); } }
        public ulong[] Subscriptions(uint count) { return ChangingIds && enumerations++ > 0 ? new ulong[] { 202 } : Ids; }
        public SteamItem Item(ulong id) { return Data[id]; }
    }

    internal static int Run(string work)
    {
        string game = Path.Combine(work, "game"), state = Path.Combine(game, "BepInEx/TE2_AutoLoad/installed.xml");
        Directory.CreateDirectory(game);
        var config = new ConfigFile(Path.Combine(work, "new.cfg"), true);
        var options = SourceOptions.Read(config, game, null, null);
        Check(options.Source == WorkshopSource.Steam && options.MockManifest == "", "new installations default Steam with no machine-specific path");
        string xmlA = Mock(Path.Combine(work, "mock-a"), "mock-a");
        string xmlB = Mock(Path.Combine(work, "mock-b"), "mock-b");
        string beforeConfig = File.ReadAllText(config.ConfigFilePath);
        options = SourceOptions.Read(config, game, "mock", xmlA);
        Check(options.Source == WorkshopSource.Mock && options.MockManifest == xmlA && File.ReadAllText(config.ConfigFilePath) == beforeConfig,
            "temporary environment selection does not persist over the formal Steam config");
        config.Bind("General", "MockWorkshopManifest", "").Value = xmlA;
        Check(SourceOptions.Read(config, game, null, null).Source == WorkshopSource.Steam, "stored explicit Steam mode ignores the optional mock path");
        Check(SourceOptions.Read(config, game, "Mock", "../mock-a/workshop.mock.xml").MockManifest == xmlA, "relative mock path resolves from game root");
        Fails(() => SourceOptions.Read(config, game, "invalid", null), "invalid source rejected");
        Fails(() => SourceOptions.Read(config, game, "12", null), "numeric unknown source rejected");
        var empty = new ConfigFile(Path.Combine(work, "empty.cfg"), true);
        Fails(() => SourceOptions.Read(empty, game, "Mock", null), "mock mode without a path is rejected");
        string legacyPath = Path.Combine(work, "legacy.cfg");
        Write(legacyPath, "[General]\nMockWorkshopManifest = " + xmlA + "\n");
        Check(SourceOptions.Read(new ConfigFile(legacyPath, false), game, null, null).Source == WorkshopSource.Mock,
            "legacy explicit mock configuration stays in mock mode on upgrade");

        string content = Path.Combine(work, "steam-content"), folder = Path.Combine(content, "101");
        Write(Path.Combine(folder, Plugin), "steam-1");
        var catalog = new Catalog(); catalog.Data[101] = new SteamItem { Folder = folder, State = 1 | 4, Updated = 1 };
        Func<WorkshopSnapshot, SyncResult> sync = snapshot => SyncEngine.Run(game, snapshot, state, null);
        var result = sync(WorkshopSources.Steam(game, catalog));
        Check(result.Installed == 1 && File.ReadAllText(Path.Combine(game, Plugin)) == "steam-1", "Steam installed package uses the shared sync engine");
        result = sync(WorkshopSources.Steam(game, catalog));
        Check(result.Skipped == 1 && result.CopiedFiles == 0, "unchanged Steam package does not recopy");
        result = sync(WorkshopSources.Mock(xmlA));
        Check(File.ReadAllText(Path.Combine(game, Plugin)) == "mock-a" && result.BackedUpFiles == 0, "switch Steam to mock replaces content without backing up another mod version");
        sync(WorkshopSources.Mock(xmlB));
        Check(File.ReadAllText(Path.Combine(game, Plugin)) == "mock-b", "different mock root forces update despite identical id/folder/stamp");
        string beforeSwitch = File.ReadAllText(state);
        catalog.Data[101].State = 1 | 4 | 8;
        Fails(() => sync(WorkshopSources.Steam(game, catalog)), "unfinished selected source cannot remove the active mock profile");
        Check(File.ReadAllText(state) == beforeSwitch && File.ReadAllText(Path.Combine(game, Plugin)) == "mock-b", "deferred cross-source switch leaves the active journal and files unchanged");
        catalog.Data[101].State = 1 | 4;
        sync(WorkshopSources.Steam(game, catalog));
        Check(File.ReadAllText(Path.Combine(game, Plugin)) == "steam-1", "switch back to Steam restores its package even with identical public id/stamp");
        Check(XDocument.Load(state).Root.Elements("item").Single().Attribute("id").Value == "steam:101", "one shared installation journal identifies the selected source");
        Write(Path.Combine(folder, Plugin), "steam-2");
        catalog.Data[101].State = 1 | 4 | 8 | 16;
        result = sync(WorkshopSources.Steam(game, catalog));
        Check(result.Deferred == 1 && File.ReadAllText(Path.Combine(game, Plugin)) == "steam-1", "unfinished Steam update keeps old installed content");
        catalog.Data[101].State = 1 | 4; catalog.Data[101].Updated = 2;
        sync(WorkshopSources.Steam(game, catalog));
        Check(File.ReadAllText(Path.Combine(game, Plugin)) == "steam-2", "completed Steam update replaces old content");
        string journal = File.ReadAllText(state);
        catalog.Online = false;
        Fails(() => sync(WorkshopSources.Steam(game, catalog)), "offline Steam is not an empty authoritative list"); catalog.Online = true;
        catalog.Game = 480;
        Fails(() => sync(WorkshopSources.Steam(game, catalog)), "wrong Steam application is rejected"); catalog.Game = 641990;
        catalog.Changing = true;
        Fails(() => sync(WorkshopSources.Steam(game, catalog)), "changing subscription list is rejected"); catalog.Changing = false;
        catalog.ChangingIds = true;
        Fails(() => sync(WorkshopSources.Steam(game, catalog)), "same-count subscription replacement is rejected"); catalog.ChangingIds = false;
        catalog.Ids = new ulong[] { 101, 101 };
        Fails(() => sync(WorkshopSources.Steam(game, catalog)), "duplicate Steam ids rejected"); catalog.Ids = new ulong[] { 101 };
        catalog.Data[101].State = 4;
        Fails(() => sync(WorkshopSources.Steam(game, catalog)), "unsubscribed state during enumeration rejected"); catalog.Data[101].State = 1 | 4;
        Fails(() => sync(WorkshopSources.Mock(Path.Combine(work, "missing.xml"))), "missing mock snapshot rejected");
        Check(File.ReadAllText(state) == journal && File.ReadAllText(Path.Combine(game, Plugin)) == "steam-2", "source failures preserve the journal and managed files");
        catalog.Ids = new ulong[0];
        result = sync(WorkshopSources.Steam(game, catalog));
        Check(result.Removed == 1 && !File.Exists(Path.Combine(game, Plugin)), "confirmed online empty Steam subscription list removes managed files");

        Write(Path.Combine(game, Plugin), "manual-original");
        result = sync(WorkshopSources.Mock(xmlA));
        Check(result.BackedUpFiles == 1, "first managed takeover still captures the pre-existing original once");
        catalog.Ids = new ulong[] { 101 };
        result = sync(WorkshopSources.Steam(game, catalog));
        Check(result.BackedUpFiles == 0 && File.ReadAllText(Path.Combine(game, Plugin)) == "steam-2", "source switch retains original restoration mapping without backing up a mod version");
        catalog.Ids = new ulong[0];
        result = sync(WorkshopSources.Steam(game, catalog));
        Check(result.RestoredFiles == 1 && File.ReadAllText(Path.Combine(game, Plugin)) == "manual-original", "final unsubscribe after switching restores the original baseline");

        // Editing the complete mock XML is the subscription UI: absent entries uninstall.
        const string secondPlugin = "BepInEx/plugins/Second/Second.dll";
        const string native = "TheEscapists2_Data/Managed/Example.dll";
        const string resource = "BepInEx/plugins/Example/resource.json";
        const string core = "BepInEx/core/BepInEx.dll", loader = "BepInEx/patchers/TE2_AutoLoad.dll";
        Write(Path.Combine(game, native), "original native");
        Write(Path.Combine(game, core), "installed environment");
        Write(Path.Combine(game, loader), "installed loader");
        Write(Path.Combine(work, "mock-a/package", native), "mock native");
        Write(Path.Combine(work, "mock-a/package", resource), "{}");
        Write(Path.Combine(work, "mock-a/second", secondPlugin), "second mod");
        var mock = XDocument.Load(xmlA);
        var second = new XElement(mock.Root.Element("item"));
        second.SetAttributeValue("id", "202"); second.SetAttributeValue("folder", "second");
        mock.Root.Add(second); mock.Save(xmlA);
        result = sync(WorkshopSources.Mock(xmlA));
        Check(result.Installed == 2 && File.ReadAllText(Path.Combine(game, native)) == "mock native" && File.Exists(Path.Combine(game, secondPlugin)),
            "two mock mods install without listing the existing environment or loader");
        mock.Root.Elements("item").Single(e => (string)e.Attribute("id") == "101").Remove();
        second.SetAttributeValue("needsUpdate", "true"); mock.Save(xmlA);
        result = sync(WorkshopSources.Mock(xmlA));
        Check(result.Removed == 1 && result.Deferred == 1 && result.RestoredFiles == 2 &&
            File.ReadAllText(Path.Combine(game, Plugin)) == "manual-original" && File.ReadAllText(Path.Combine(game, native)) == "original native" &&
            !File.Exists(Path.Combine(game, resource)), "deleting a mock entry uninstalls its files and restores originals even while another mod is pending");
        Check(File.ReadAllText(Path.Combine(game, secondPlugin)) == "second mod" &&
            XDocument.Load(state).Root.Elements("item").Single().Attribute("id").Value.EndsWith("|202") &&
            File.Exists(Path.Combine(work, "mock-a/package", resource)),
            "remaining mod and source package survive removal; ownership forgets the deleted item");
        mock.Root.RemoveNodes(); mock.Save(xmlA);
        result = sync(WorkshopSources.Mock(xmlA));
        Check(result.Removed == 1 && !File.Exists(Path.Combine(game, secondPlugin)) && !XDocument.Load(state).Root.Elements("item").Any(),
            "valid empty mock snapshot removes every remaining managed mod");
        Check(File.ReadAllText(Path.Combine(game, core)) == "installed environment" && File.ReadAllText(Path.Combine(game, loader)) == "installed loader" &&
            File.ReadAllText(Path.Combine(game, Plugin)) == "manual-original" && File.ReadAllText(Path.Combine(game, native)) == "original native",
            "empty mock preserves the preinstalled environment, loader and restored originals");
        result = sync(WorkshopSources.Mock(xmlA));
        Check(result.Removed == 0 && result.CopiedFiles == 0 && result.DeletedFiles == 0, "unchanged empty mock needs no further file operations");

        BootstrapPackages(work);

        // Validate the ABI without initializing native Steam or starting the game.
        NativeSignatures();
        Console.WriteLine("PASS " + checks + " source/config/switch checks; no native Steam session or game was started");
        return 0;
    }

    private static void NativeSignatures()
    {
        using (var assembly = Mono.Cecil.AssemblyDefinition.ReadAssembly(Path.Combine(TestPaths.GameRoot, "TheEscapists2_Data/Managed/Assembly-CSharp-firstpass.dll")))
        {
            var methods = assembly.MainModule.Types.Single(t => t.FullName == "Steamworks.NativeMethods").Methods;
            foreach (string entry in new[] { "Init", "Shutdown", "GetHSteamUser_", "ISteamUser_BLoggedOn", "ISteamUtils_GetAppID", "ISteamUGC_GetNumSubscribedItems", "ISteamUGC_GetSubscribedItems", "ISteamUGC_GetItemState", "ISteamUGC_GetItemInstallInfo" })
                Check(methods.Any(m => m.HasPInvokeInfo && m.PInvokeInfo.Module.Name == "CSteamworks" && m.PInvokeInfo.EntryPoint == entry && m.PInvokeInfo.IsCallConvCdecl), "existing native SDK entry: " + entry);
            var info = methods.Single(m => m.Name == "ISteamUGC_GetItemInstallInfo");
            Check(info.Parameters.Count == 5 && info.Parameters[0].ParameterType.Name == "PublishedFileId_t" && info.Parameters[2].ParameterType.FullName == "System.IntPtr" && info.MethodReturnType.MarshalInfo.NativeType == Mono.Cecil.NativeType.I1,
                "real native folder reader has the expected pointer/uint64/bool ABI");
        }
    }
}
