using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Xml.Linq;
using TE2_AutoLoad;

internal static partial class SourceChecks
{
    private static void BootstrapPackages(string work)
    {
        string game = Path.Combine(work, "bootstrap-game"), content = Path.Combine(work, "bootstrap-content");
        string state = Path.Combine(game, "BepInEx/TE2_AutoLoad/installed.xml");
        string bootstrap = Path.Combine(content, "901");
        string release = Path.Combine(TestPaths.RepoRoot, "release/steam/TE2_AutoLoad");
        // Use the actual combined release, under a numeric Steam ID unrelated to its title.
        foreach (string file in Directory.GetFiles(release, "*", SearchOption.AllDirectories))
        {
            string target = Path.Combine(bootstrap, file.Substring(release.Length + 1));
            Directory.CreateDirectory(Path.GetDirectoryName(target)); File.Copy(file, target);
        }
        const string loader = "BepInEx/patchers/TE2_AutoLoad.dll";
        const string core = "BepInEx/core/BepInEx.dll", preloader = "BepInEx/core/BepInEx.Preloader.dll";
        const string menu = "BepInEx/plugins/TE2_ModMenu/TE2_ModMenu.dll";
        const string qol = "BepInEx/plugins/TE2_Qol/TE2_Qol.dll", lan = "BepInEx/plugins/TE2_Lan/TE2_Lan.dll";
        const string native = "TheEscapists2_Data/Managed/Example.dll", bundled = "BepInEx/plugins/Bundled/DoNotCopy.dll";
        string[] protectedFiles = { loader, core, preloader, "winhttp.dll", "doorstop_config.ini", "BepInEx/config/personal.cfg" };
        foreach (string file in protectedFiles) Write(Path.Combine(game, file), "installed " + file);
        Write(Path.Combine(game, native), "original native");
        Write(Path.Combine(bootstrap, bundled), "ignore the whole bootstrap package");
        Write(Path.Combine(content, "902", menu), "menu");
        Write(Path.Combine(content, "903", qol), "qol");
        Write(Path.Combine(content, "903", native), "modded native");
        Write(Path.Combine(content, "904", lan), "lan");
        var catalog = new Catalog { Ids = new ulong[] { 901, 902, 903, 904 } };
        foreach (ulong id in catalog.Ids)
            catalog.Data[id] = new SteamItem { Folder = Path.Combine(content, id.ToString()), State = 1 | 4, Updated = 1 };
        var messages = new List<string>();
        Func<WorkshopSnapshot, SyncResult> sync = snapshot => SyncEngine.Run(game, snapshot, state, o => messages.Add(o.ToString()));
        var result = sync(WorkshopSources.Steam(game, catalog));
        Check(result.Installed == 3 && File.ReadAllText(Path.Combine(game, menu)) == "menu" &&
            File.ReadAllText(Path.Combine(game, qol)) == "qol" && File.ReadAllText(Path.Combine(game, lan)) == "lan",
            "real bootstrap subscription does not block ModMenu, QoL and LAN installation");
        Check(!File.Exists(Path.Combine(game, bundled)) && protectedFiles.All(f => File.ReadAllText(Path.Combine(game, f)) == "installed " + f),
            "entire bootstrap is skipped without replacing installed environment, loader or config");
        Check(XDocument.Load(state).Root.Elements("item").Count() == 3 &&
            !XDocument.Load(state).Root.Elements("item").Any(e => (string)e.Attribute("id") == "steam:901") &&
            messages.Any(m => m.Contains("steam:901") && m.Contains("bootstrap")),
            "ignored bootstrap is logged and never recorded as managed payload");
        catalog.Data[901].Updated = 99;
        result = sync(WorkshopSources.Steam(game, catalog));
        Check(result.Skipped == 3 && result.CopiedFiles == 0, "new bootstrap version is ignored while unchanged mods remain skipped");

        string mock = Mock(Path.Combine(work, "bootstrap-mock"), "mock-active");
        sync(WorkshopSources.Mock(mock));
        catalog.Data[901].State = 1 | 4 | 8 | 16;
        result = sync(WorkshopSources.Steam(game, catalog));
        Check(result.Installed == 3 && result.Removed == 1 && !File.Exists(Path.Combine(game, Plugin)),
            "recognized downloading bootstrap does not delay switching from mock to ready Steam mods");
        Write(Path.Combine(content, "903", qol), "qol-v2"); catalog.Data[903].Updated = 2;
        result = sync(WorkshopSources.Steam(game, catalog));
        Check(result.Installed == 1 && File.ReadAllText(Path.Combine(game, qol)) == "qol-v2", "ordinary update proceeds while bootstrap is downloading");
        catalog.Ids = new ulong[] { 901, 902, 904 };
        result = sync(WorkshopSources.Steam(game, catalog));
        Check(result.Removed == 1 && result.RestoredFiles == 1 && !File.Exists(Path.Combine(game, qol)) &&
            File.ReadAllText(Path.Combine(game, native)) == "original native" && File.Exists(Path.Combine(game, menu)) && File.Exists(Path.Combine(game, lan)),
            "ordinary unsubscribe still removes its files and restores originals beside the ignored bootstrap");
        catalog.Ids = new ulong[] { 901 };
        result = sync(WorkshopSources.Steam(game, catalog));
        Check(result.Removed == 2 && !XDocument.Load(state).Root.Elements("item").Any() &&
            protectedFiles.All(f => File.ReadAllText(Path.Combine(game, f)) == "installed " + f),
            "bootstrap-only subscriptions uninstall managed mods and retain manual prerequisites");
        catalog.Ids = new ulong[0];
        result = sync(WorkshopSources.Steam(game, catalog));
        Check(result.Removed == 0 && File.ReadAllText(Path.Combine(game, loader)) == "installed " + loader,
            "unsubscribing bootstrap never uninstalls the manually installed loader");

        const string ordinary = "BepInEx/plugins/TE2_AutoLoad.dll";
        Write(Path.Combine(content, "905", ordinary), "same name in plugins is an ordinary mod");
        catalog.Data[905] = new SteamItem { Folder = Path.Combine(content, "905"), State = 1 | 4, Updated = 1 };
        catalog.Ids = new ulong[] { 905 };
        result = sync(WorkshopSources.Steam(game, catalog));
        Check(result.Installed == 1 && File.Exists(Path.Combine(game, ordinary)), "a DLL with the same filename outside patchers is not misidentified");
        string before = File.ReadAllText(state);
        catalog.Data[906] = new SteamItem { Folder = Path.Combine(content, "906"), State = 1 | 4, Updated = 1 };
        catalog.Ids = new ulong[] { 905, 906 };
        foreach (string forbidden in new[] { core, "BepInEx/patchers/Other.dll", "BepInEx/config/personal.cfg" })
        {
            string path = Path.Combine(content, "906", forbidden); Write(path, "forbidden payload");
            Fails(() => sync(WorkshopSources.Steam(game, catalog)), "ordinary protected payload remains rejected: " + forbidden);
            File.Delete(path);
        }
        Check(File.ReadAllText(state) == before && protectedFiles.All(f => File.ReadAllText(Path.Combine(game, f)) == "installed " + f),
            "rejected ordinary packages leave ownership and protected files unchanged");

        // The shared engine also tolerates an accidentally listed bootstrap in a mock.
        var xml = new XElement("workshop", new XAttribute("schema", "1"), new XAttribute("complete", "true"));
        foreach (string id in new[] { "901", "902" })
            xml.Add(new XElement("item", new XAttribute("id", id), new XAttribute("folder", id), new XAttribute("kind", "mod"),
                new XAttribute("subscribed", "true"), new XAttribute("installed", "true"), new XAttribute("needsUpdate", "false"), new XAttribute("updated", "1")));
        string mockPath = Path.Combine(content, "workshop.mock.xml"); new XDocument(xml).Save(mockPath);
        result = sync(WorkshopSources.Mock(mockPath));
        Check(result.Installed == 1 && !File.Exists(Path.Combine(game, ordinary)) && File.Exists(Path.Combine(game, menu)) &&
            XDocument.Load(state).Root.Elements("item").Count() == 1 && File.ReadAllText(Path.Combine(game, loader)) == "installed " + loader,
            "shared mock filtering ignores the bootstrap and synchronizes ordinary entries");
    }
}
