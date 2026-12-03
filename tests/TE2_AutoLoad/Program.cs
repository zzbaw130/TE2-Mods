using System;
using System.IO;
using System.Linq;
using System.Xml.Linq;
using Mono.Cecil;
using TE2_AutoLoad;

internal static class Program
{
    private static int _checks;
    private static void Check(bool value, string reason) { if (!value) throw new Exception(reason); _checks++; }
    private static string Write(string path, string text)
    { Directory.CreateDirectory(Path.GetDirectoryName(path)); File.WriteAllText(path, text); return path; }
    private static void Fails(Action action, string reason)
    {
        bool failed = false;
        try { action(); } catch (InvalidDataException) { failed = true; } catch (IOException) { failed = true; }
        Check(failed, reason);
    }

    private static void Snapshot(string path, string updated, bool subscribed = true, bool ready = true, string folder = "101", bool extra = false)
    {
        var root = new XElement("workshop", new XAttribute("schema", "1"), new XAttribute("complete", "true"));
        root.Add(new XElement("item", new XAttribute("id", "101"), new XAttribute("folder", folder), new XAttribute("updated", updated),
            new XAttribute("kind", "mod"), new XAttribute("subscribed", subscribed ? "true" : "false"),
            new XAttribute("installed", ready ? "true" : "false"), new XAttribute("needsUpdate", ready ? "false" : "true")));
        if (extra) root.Add(new XElement("item", new XAttribute("id", "102"), new XAttribute("folder", "102"), new XAttribute("updated", "1"),
            new XAttribute("kind", "mod"), new XAttribute("subscribed", "true"), new XAttribute("installed", "true"), new XAttribute("needsUpdate", "false")));
        new XDocument(root).Save(path);
    }

    private static int Main(string[] args)
    {
        try
        {
            if (args.Length == 3 && args[0] == "--sync")
            {
                if (System.Diagnostics.Process.GetProcessesByName("TheEscapists2").Length != 0)
                    throw new InvalidOperationException("Close the game before a manual synchronization.");
                var sync = SyncEngine.Run(args[1], args[2], Path.Combine(args[1], "BepInEx/TE2_AutoLoad/installed.xml"), Console.WriteLine);
                Console.WriteLine(sync);
                return 0;
            }
            string work = TestPaths.Work("TE2_AutoLoad", "checks");
            if (args.Length == 1 && args[0] == "--sources") return SourceChecks.Run(work);
            if (args.Length == 1 && args[0] == "--release-paths")
            {
                string releaseSnapshot = Path.Combine(TestPaths.RepoRoot, "release", "steam", "workshop.mock.xml");
                Check(File.Exists(releaseSnapshot), "Development mock source is explicitly supplied outside the DLL");
                var entries = XDocument.Load(releaseSnapshot).Root.Elements("item").ToArray();
                Check(entries.All(e => (string)e.Attribute("kind") == "mod" &&
                    !new[] { "BepInEx", "TE2_AutoLoad", "TE2_LanServer" }.Contains((string)e.Attribute("folder"), StringComparer.OrdinalIgnoreCase)),
                    "Mock lists ordinary mods without environment, bootstrap or server entries");
                var items = entries.Where(e => (string)e.Attribute("subscribed") == "true").ToArray();
                var first = SyncEngine.Run(work, releaseSnapshot, Path.Combine(work, "BepInEx/TE2_AutoLoad/installed.xml"), null);
                Check(first.Installed == items.Length && (items.Length == 0 ? first.CopiedFiles == 0 : first.CopiedFiles > 0),
                    "Selected external release packages install into an isolated sandbox, including an empty selection");
                Check(!Directory.EnumerateFiles(work).Any(), "Package layout leaves sandbox game root free of loose files");
                var second = SyncEngine.Run(work, releaseSnapshot, Path.Combine(work, "BepInEx/TE2_AutoLoad/installed.xml"), null);
                Check(second.Skipped == items.Length && second.CopiedFiles == 0, "Unchanged relocated packages skip copying");
                Console.WriteLine("PASS " + _checks + " release path checks; sandbox: " + work);
                return 0;
            }
            string game = Path.Combine(work, "game"), workshop = Path.Combine(work, "workshop");
            Directory.CreateDirectory(game); Directory.CreateDirectory(workshop);
            string snapshot = Path.Combine(workshop, "workshop.mock.xml"), state = Path.Combine(game, "BepInEx/TE2_AutoLoad/installed.xml");
            string dll = "BepInEx/plugins/Example/Example.dll", native = "TheEscapists2_Data/Managed/Example.dll";
            Write(Path.Combine(workshop, "101", dll), "plugin-v1");
            Write(Path.Combine(workshop, "101", native), "native-v1");
            const string obsolete = "BepInEx/plugins/Example/obsolete.txt", fresh = "BepInEx/plugins/Example/new.txt";
            const string declaration = "BepInEx/plugins/Example/Example.modmenu.json", image = "TheEscapists2_Data/Example/icon.png";
            Write(Path.Combine(workshop, "101", obsolete), "old resource");
            Write(Path.Combine(workshop, "101", declaration), "{}");
            Write(Path.Combine(workshop, "101", image), "runtime image");
            Write(Path.Combine(workshop, "101/metadata.json"), "workshop metadata");
            Write(Path.Combine(workshop, "101/preview.png"), "workshop preview");
            Write(Path.Combine(workshop, "101/SDK/example.json"), "unrelated directory");
            string unrelated = Write(Path.Combine(game, "metadata.json"), "unrelated game file");
            Write(Path.Combine(game, native), "original-game-file");
            string config = Write(Path.Combine(game, "BepInEx/config/Example.cfg"), "personal config");
            string runtime = Write(Path.Combine(game, "BepInEx/plugins/Example/runtime.log"), "runtime data");
            Snapshot(snapshot, "1");
            Func<SyncResult> run = () => SyncEngine.Run(game, snapshot, state, null);
            var result = run();
            string backup = Path.Combine(game, "BepInEx/TE2_AutoLoad/originals", native);
            Check(result.Installed == 1 && result.CopiedFiles == 5 && File.ReadAllText(Path.Combine(game, dll)) == "plugin-v1", "Install retains allowed package directory structure");
            Check(!File.Exists(Path.Combine(game, "preview.png")) && !Directory.Exists(Path.Combine(game, "SDK")) && File.ReadAllText(unrelated) == "unrelated game file",
                "Root metadata, previews and unrelated directories are ignored without touching untracked files");
            Check(File.ReadAllText(Path.Combine(game, declaration)) == "{}" && File.ReadAllText(Path.Combine(game, image)) == "runtime image",
                "Runtime JSON and images inside allowed directories are copied");
            Check(result.BackedUpFiles == 1 && File.ReadAllText(backup) == "original-game-file", "Conflicting original file backed up before replacement");
            DateTime stamp = File.GetLastWriteTimeUtc(Path.Combine(game, dll));
            result = run();
            Check(result.Skipped == 1 && result.CopiedFiles == 0 && result.BackedUpFiles == 0 && File.GetLastWriteTimeUtc(Path.Combine(game, dll)) == stamp,
                "Unchanged subscriptions perform no copy or repeated backup");
            // Simulate an older loader that copied loose files, with the same update stamp.
            var legacy = XDocument.Load(state);
            var legacyItem = legacy.Root.Element("item");
            foreach (string file in new[] { "preview.png", "SDK/example.json", "description.txt" })
            {
                legacyItem.Add(new XElement("file", new XAttribute("path", file)));
                Write(Path.Combine(game, file), "legacy payload");
            }
            legacy.Root.Add(new XElement("original", new XAttribute("path", "description.txt")));
            Write(Path.Combine(game, "BepInEx/TE2_AutoLoad/originals/description.txt"), "original description");
            legacy.Save(state);
            result = run();
            Check(result.Installed == 1 && result.DeletedFiles == 2 && result.RestoredFiles == 1 &&
                !File.Exists(Path.Combine(game, "preview.png")) && !File.Exists(Path.Combine(game, "SDK/example.json")) &&
                File.ReadAllText(Path.Combine(game, "description.txt")) == "original description" && File.ReadAllText(unrelated) == "unrelated game file",
                "Unchanged source cleans only legacy tracked extras and restores originals");
            Check(XDocument.Load(state).Root.Element("item").Elements("file").All(e => SafePaths.IsPayload((string)e.Attribute("path"))),
                "Migrated ownership contains only allowed payload directories");
            Write(Path.Combine(workshop, "101", native), "native-v2");
            File.Delete(Path.Combine(workshop, "101", obsolete));
            Write(Path.Combine(workshop, "101", fresh), "new resource");
            Snapshot(snapshot, "2"); result = run();
            Check(result.Installed == 1 && result.DeletedFiles == 1 && File.ReadAllText(Path.Combine(game, native)) == "native-v2" && !File.Exists(Path.Combine(game, obsolete)),
                "Updated stamp installs new payload and removes retired package files");
            Check(result.BackedUpFiles == 0 && File.ReadAllText(backup) == "original-game-file", "Update preserves the original baseline backup");
            Snapshot(snapshot, "3", true, false); result = run();
            Check(result.Deferred == 1 && result.CopiedFiles == 0 && File.ReadAllText(Path.Combine(game, native)) == "native-v2", "Downloading update keeps installed package intact");
            Fails(() => SyncEngine.Run(game, Path.Combine(workshop, "missing.xml"), state, null), "Missing subscription snapshot does not trigger uninstall");
            Snapshot(snapshot, "2", false); result = run();
            Check(result.Removed == 1 && result.RestoredFiles == 1 && File.ReadAllText(Path.Combine(game, native)) == "original-game-file" && !File.Exists(Path.Combine(game, dll)),
                "Unsubscribe restores conflicting original and deletes package-only files");
            Check(File.ReadAllText(config) == "personal config" && File.ReadAllText(runtime) == "runtime data", "Generated config/log files survive uninstall");
            Check(!File.Exists(backup), "Consumed backup is removed after successful restoration");
            Snapshot(snapshot, "2"); run(); File.Delete(Path.Combine(game, dll)); result = run();
            Check(result.Installed == 1 && File.Exists(Path.Combine(game, dll)), "Missing installed file repaired with unchanged source stamp");
            Write(Path.Combine(workshop, "102", dll), "conflict");
            Snapshot(snapshot, "2", extra: true);
            Fails(() => run(), "Two subscribed packages cannot overwrite the same path");
            Check(File.ReadAllText(Path.Combine(game, native)) == "native-v2", "Conflicting plan makes no payload changes");
            Snapshot(snapshot, "2", folder: "../escape"); Fails(() => run(), "Package folder traversal rejected");
            Write(Path.Combine(workshop, "plain/readme.txt"), "not a root mod");
            Snapshot(snapshot, "3", folder: "plain"); result = run();
            Check(result.Deferred == 1 && File.ReadAllText(Path.Combine(game, native)) == "native-v2", "Non-root package is ignored without removing the installed version");
            Snapshot(snapshot, "4");
            Write(Path.Combine(workshop, "101/BepInEx/plugins/blocked/file.txt"), "new data");
            string blocked = Write(Path.Combine(game, "BepInEx/plugins/blocked"), "unrelated file");
            Fails(() => run(), "Failed copy retains a recoverable ownership record");
            Snapshot(snapshot, "4", false); result = run();
            Check(File.ReadAllText(Path.Combine(game, native)) == "original-game-file" && !File.Exists(Path.Combine(game, dll)) && File.ReadAllText(blocked) == "unrelated file",
                "Unsubscribe after partial failure restores original and leaves unrelated files intact");

            // Use the real extracted releases, but always target a disposable game.
            string realGame = Path.Combine(work, "real-packages-game"); Directory.CreateDirectory(realGame);
            string realState = Path.Combine(realGame, "BepInEx/TE2_AutoLoad/installed.xml");
            string realSnapshot = Path.Combine(TestPaths.RepoRoot, "release/steam/workshop.mock.xml");
            int subscribed = XDocument.Load(realSnapshot).Root.Elements("item").Count(e => (string)e.Attribute("subscribed") == "true");
            result = SyncEngine.Run(realGame, realSnapshot, realState, null);
            Check(result.Installed == subscribed && result.CopiedFiles > 0 && !File.Exists(Path.Combine(realGame, "winhttp.dll")),
                "Subscribed releases load; environment and aggregate packages remain excluded");
            result = SyncEngine.Run(realGame, realSnapshot, realState, null);
            Check(result.Skipped == subscribed && result.CopiedFiles == 0, "Real packages skip copying on second startup");
            using var module = ModuleDefinition.ReadModule(args[1]);
            var patcher = module.Types.Single(t => t.Name == "Patcher");
            Check(patcher.Methods.Any(m => m.Name == "Initialize" && m.IsPublic && m.IsStatic && m.Parameters.Count == 0) &&
                patcher.Methods.Any(m => m.Name == "Patch" && m.IsPublic && m.IsStatic && m.Parameters.Single().ParameterType.FullName == "Mono.Cecil.AssemblyDefinition") &&
                !Patcher.TargetDLLs.Any(), "Valid BepInEx 5 early preloader contract with no game assembly patch");
            Check(module.AssemblyReferences.All(r => r.Name != "UnityEngine" && r.Name != "Assembly-CSharp" && r.Name != "TE2_ModMenu"),
                "Preloader stays independent of game/Steam/ModMenu initialization");
            Console.WriteLine("PASS " + _checks + " core checks; sandbox: " + work);
            return 0;
        }
        catch (Exception error) { Console.Error.WriteLine(error); return 1; }
    }
}
