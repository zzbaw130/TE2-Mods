using System;
using System.Collections.Generic;
using System.IO;
using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using Mono.Cecil;

namespace TE2_AutoLoad
{
    // BepInEx 5 preloader contract. Runs before Chainloader discovers plugins;
    // deliberately references neither Unity nor game/Steam assemblies.
    public static class Patcher
    {
        public const string Version = "0.2.2";
        public static IEnumerable<string> TargetDLLs { get { return new string[0]; } }
        public static void Patch(AssemblyDefinition assembly) { }

        public static void Initialize()
        {
            var log = Logger.CreateLogSource("TE2_AutoLoad");
            try
            {
                var config = new ConfigFile(Path.Combine(Paths.ConfigPath, "TE2_AutoLoad.cfg"), true);
                if (!config.Bind("General", "Enabled", true, "Synchronize the selected Workshop source before plugins load.").Value) return;
                string root = Paths.GameRootPath;
                var options = SourceOptions.Read(config, root, Environment.GetEnvironmentVariable("TE2_AUTOLOAD_SOURCE"),
                    Environment.GetEnvironmentVariable("TE2_AUTOLOAD_MOCK_MANIFEST"));
                log.LogInfo("Selected source=" + options.Source + (options.Source == WorkshopSource.Mock ? "; manifest=" + options.MockManifest : ""));
                WorkshopSnapshot snapshot;
                if (options.Source == WorkshopSource.Mock)
                    snapshot = WorkshopSources.Mock(options.MockManifest);
                else
                    using (var steam = new NativeSteamCatalog(root)) snapshot = WorkshopSources.Steam(root, steam);
                log.LogInfo("Source=" + options.Source + "; packages=" + snapshot.Items.Count + "; root=" + snapshot.Root);
                var result = SyncEngine.Run(root, snapshot, Path.Combine(root, "BepInEx/TE2_AutoLoad/installed.xml"), log.LogInfo);
                log.LogInfo("TE2_AutoLoad " + Version + ": " + result);
            }
            catch (Exception error)
            {
                log.LogError("Workshop synchronization stopped: " + error.Message);
            }
        }
    }
}
