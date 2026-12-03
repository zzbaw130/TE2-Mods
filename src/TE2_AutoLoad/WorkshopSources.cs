using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using BepInEx.Configuration;

namespace TE2_AutoLoad
{
    public enum WorkshopSource { Steam, Mock }

    internal sealed class SourceOptions
    {
        internal WorkshopSource Source;
        internal string MockManifest;

        internal static SourceOptions Read(ConfigFile config, string gameRoot, string sourceOverride, string manifestOverride)
        {
            string manifest = config.Bind("General", "MockWorkshopManifest", "",
                "Mock XML path. Absolute, or relative to the game root. Used only with Source=Mock.").Value;
            // Preserve an explicitly configured legacy mock installation on upgrade.
            string configuredSource = config.Bind("General", "Source", string.IsNullOrEmpty(manifest) ? "Steam" : "Mock",
                "Steam reads real subscriptions; Mock reads the local XML. Changes apply next launch.").Value;
            WorkshopSource source;
            try { source = (WorkshopSource)Enum.Parse(typeof(WorkshopSource), string.IsNullOrEmpty(sourceOverride) ? configuredSource : sourceOverride, true); }
            catch (ArgumentException) { throw new InvalidDataException("Unknown AutoLoad source; use Steam or Mock."); }
            if (!Enum.IsDefined(typeof(WorkshopSource), source)) throw new InvalidDataException("Unknown AutoLoad source.");
            if (!string.IsNullOrEmpty(manifestOverride)) manifest = manifestOverride;
            if (source == WorkshopSource.Mock)
            {
                if (string.IsNullOrEmpty(manifest)) throw new InvalidDataException("Source=Mock requires MockWorkshopManifest or TE2_AUTOLOAD_MOCK_MANIFEST.");
                manifest = Path.GetFullPath(Path.IsPathRooted(manifest) ? manifest : Path.Combine(gameRoot, manifest));
            }
            return new SourceOptions { Source = source, MockManifest = manifest };
        }
    }

    internal sealed class WorkshopSnapshot
    {
        internal string Root, Origin;
        internal readonly List<WorkshopItem> Items = new List<WorkshopItem>();
    }

    internal sealed class SteamItem
    {
        internal uint State, Updated;
        internal string Folder;
    }

    internal interface ISteamCatalog
    {
        bool LoggedOn { get; }
        uint AppId { get; }
        uint Count { get; }
        ulong[] Subscriptions(uint count);
        SteamItem Item(ulong id);
    }

    internal static class WorkshopSources
    {
        internal const uint AppId = 641990;

        internal static WorkshopSnapshot Mock(string path)
        {
            path = Path.GetFullPath(path);
            var snapshot = new WorkshopSnapshot { Root = Path.GetDirectoryName(path), Origin = "mock:" + path + "|" };
            foreach (var item in WorkshopData.ReadSubscriptions(path))
            {
                item.Id = snapshot.Origin + item.Id;
                snapshot.Items.Add(item);
            }
            return snapshot;
        }

        internal static WorkshopSnapshot Steam(string gameRoot, ISteamCatalog catalog)
        {
            if (!catalog.LoggedOn || catalog.AppId != AppId)
                throw new InvalidDataException("Steam must be logged on for The Escapists 2; subscription state is unavailable.");
            uint count = catalog.Count;
            if (count > 100000) throw new InvalidDataException("Invalid Steam subscription count.");
            var ids = catalog.Subscriptions(count);
            if (ids == null || ids.Length != count || catalog.Count != count)
                throw new InvalidDataException("Steam subscription list changed or was incomplete. Retry next launch.");
            var snapshot = new WorkshopSnapshot { Origin = "steam:" };
            var seen = new HashSet<ulong>();
            foreach (ulong id in ids)
            {
                if (id == 0 || !seen.Add(id)) throw new InvalidDataException("Invalid or duplicate Steam subscription ID.");
                var native = catalog.Item(id);
                if (native == null || (native.State & 1) == 0)
                    throw new InvalidDataException("Steam subscription changed while reading its installation state.");
                string folder = id.ToString(CultureInfo.InvariantCulture);
                bool installed = (native.State & 4) != 0 && !string.IsNullOrEmpty(native.Folder);
                if (installed)
                {
                    if (!Path.IsPathRooted(native.Folder)) throw new InvalidDataException("Steam returned a relative install folder.");
                    string full = Path.GetFullPath(native.Folder).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
                    string parent = Path.GetDirectoryName(full);
                    if (Path.GetFileName(full) != folder || (snapshot.Root != null && !snapshot.Root.Equals(parent, StringComparison.OrdinalIgnoreCase)))
                        throw new InvalidDataException("Steam returned inconsistent Workshop install roots.");
                    snapshot.Root = parent;
                }
                snapshot.Items.Add(new WorkshopItem { Id = "steam:" + folder, Kind = "mod", Folder = folder,
                    Subscribed = true, Ready = installed && (native.State & (8 | 16 | 32)) == 0 && Directory.Exists(native.Folder),
                    Updated = native.Updated.ToString(CultureInfo.InvariantCulture) });
            }
            var confirmed = catalog.Subscriptions(count);
            if (!catalog.LoggedOn || catalog.Count != count || confirmed == null || confirmed.Length != count || !seen.SetEquals(confirmed))
                throw new InvalidDataException("Steam became unavailable while reading subscriptions.");
            if (snapshot.Root == null)
                snapshot.Root = Path.GetFullPath(Path.Combine(gameRoot, "../../workshop/content/641990"));
            foreach (var item in snapshot.Items) item.Updated = "steam:" + snapshot.Root + "|" + item.Updated;
            return snapshot;
        }
    }
}
