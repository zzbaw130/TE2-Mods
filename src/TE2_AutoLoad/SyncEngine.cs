using System;
using System.Collections.Generic;
using System.IO;

namespace TE2_AutoLoad
{
    public sealed class SyncResult
    {
        public int Installed, Skipped, Deferred, Removed, CopiedFiles, DeletedFiles, BackedUpFiles, RestoredFiles;
        public override string ToString()
        { return "installed/updated=" + Installed + ", unchanged=" + Skipped + ", deferred=" + Deferred + ", unsubscribed=" + Removed + ", copied=" + CopiedFiles + ", deleted=" + DeletedFiles + ", backed up=" + BackedUpFiles + ", restored=" + RestoredFiles; }
    }

    public static class SyncEngine
    {
        private sealed class Plan
        { internal InstalledItem Item; internal string Source; internal bool Copy; }

        public static SyncResult Run(string gameRoot, string snapshotPath, string statePath, Action<object> log)
        { return Run(gameRoot, WorkshopSources.Mock(snapshotPath), statePath, log); }

        internal static SyncResult Run(string gameRoot, WorkshopSnapshot snapshot, string statePath, Action<object> log)
        {
            gameRoot = Path.GetFullPath(gameRoot);
            statePath = Path.GetFullPath(statePath);
            string gamePrefix = gameRoot.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar) + Path.DirectorySeparatorChar;
            if (!statePath.StartsWith(gamePrefix, StringComparison.OrdinalIgnoreCase)) throw new InvalidDataException("Installation records must stay inside the game root.");
            SafePaths.Resolve(gameRoot, statePath.Substring(gamePrefix.Length));
            string sourceRoot = Path.GetFullPath(snapshot.Root);
            string backupRoot = Path.Combine(Path.GetDirectoryName(statePath), "originals");
            if (!Directory.Exists(gameRoot)) throw new DirectoryNotFoundException(gameRoot);
            // Resolve the authoritative snapshot first. A missing/corrupt source
            // is never interpreted as an empty subscription list.
            var subscriptions = new List<WorkshopItem>();
            foreach (var item in snapshot.Items)
            {
                // Steam still lists the bootstrap after the user installs it manually.
                // Identify it by layout, before pending-download/source-switch checks;
                // Workshop IDs, folder names, versions and titles are not stable identities.
                if (item.Subscribed && File.Exists(SafePaths.Resolve(SafePaths.Resolve(sourceRoot, item.Folder), "BepInEx/patchers/TE2_AutoLoad.dll")))
                {
                    if (log != null) log("Ignored " + item.Id + ": AutoLoad bootstrap package must be installed manually.");
                    continue;
                }
                subscriptions.Add(item);
            }
            HashSet<string> originals;
            var old = WorkshopData.ReadInstalled(statePath, out originals);
            // A source switch must not remove the old profile before the selected
            // source's downloads are ready (mock IDs need not equal Steam IDs).
            bool switching = false, pending = false;
            foreach (var record in old.Values)
                if (!record.Id.StartsWith(snapshot.Origin, StringComparison.Ordinal)) switching = true;
            foreach (var item in subscriptions)
                if (item.Subscribed && !item.Ready) pending = true;
            if (switching && pending)
                throw new InvalidDataException("Selected source is still downloading; the previous installation is retained until next launch.");
            var owners = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            foreach (var record in old.Values)
            foreach (string file in record.Files)
            {
                SafePaths.Destination(gameRoot, file, sourceRoot, statePath);
                string owner;
                if (owners.TryGetValue(file, out owner)) throw new InvalidDataException("Conflicting old ownership: " + file);
                owners.Add(file, record.Id);
            }
            var oldOwners = new HashSet<string>(owners.Keys, StringComparer.OrdinalIgnoreCase);
            foreach (string original in originals)
            {
                SafePaths.Destination(gameRoot, original, sourceRoot, statePath);
                if (!oldOwners.Contains(original) || !File.Exists(SafePaths.Resolve(backupRoot, original)))
                    throw new InvalidDataException("An original-file backup is missing or unowned: " + original);
            }
            owners.Clear();
            var result = new SyncResult();
            var plans = new List<Plan>();
            var next = new Dictionary<string, InstalledItem>(StringComparer.Ordinal);
            foreach (var item in subscriptions)
            {
                if (!item.Subscribed) continue;
                InstalledItem previous;
                old.TryGetValue(item.Id, out previous);
                if (!item.Ready)
                {
                    result.Deferred++;
                    if (previous != null) plans.Add(new Plan { Item = previous });
                    continue;
                }
                string source = SafePaths.Resolve(sourceRoot, item.Folder);
                if (!Directory.Exists(source)) throw new DirectoryNotFoundException("Subscribed package is missing: " + item.Folder);
                if (!Directory.Exists(SafePaths.Resolve(source, "BepInEx")) && !Directory.Exists(SafePaths.Resolve(source, "TheEscapists2_Data")))
                {
                    result.Deferred++;
                    if (previous != null) plans.Add(new Plan { Item = previous });
                    if (log != null) log("Ignored " + item.Id + ": package root has neither BepInEx nor TheEscapists2_Data.");
                    continue;
                }
                bool unchanged = previous != null && previous.Complete && previous.Updated == item.Updated && previous.Folder == item.Folder &&
                    previous.Files.TrueForAll(SafePaths.IsPayload);
                if (unchanged)
                    foreach (string file in previous.Files)
                        if (!File.Exists(SafePaths.Destination(gameRoot, file, sourceRoot, statePath))) { unchanged = false; break; }
                if (unchanged)
                {
                    plans.Add(new Plan { Item = previous }); result.Skipped++;
                    continue;
                }
                var installed = new InstalledItem { Id = item.Id, Folder = item.Folder, Updated = item.Updated };
                // Workshop metadata and previews belong to the package, not the game.
                foreach (string directory in new[] { "BepInEx", "TheEscapists2_Data" })
                    if (Directory.Exists(SafePaths.Resolve(source, directory))) Collect(source, directory, installed.Files);
                if (installed.Files.Count == 0) throw new InvalidDataException("Empty package: " + item.Id);
                installed.Files.Sort(StringComparer.OrdinalIgnoreCase);
                plans.Add(new Plan { Item = installed, Source = source, Copy = true });
                result.Installed++;
            }
            // Validate all destinations and cross-package conflicts before any
            // copy or delete. Never recursively delete an installed directory.
            foreach (var plan in plans)
            {
                next.Add(plan.Item.Id, plan.Item);
                foreach (string file in plan.Item.Files)
                {
                    SafePaths.Destination(gameRoot, file, sourceRoot, statePath);
                    string owner;
                    if (owners.TryGetValue(file, out owner))
                        throw new InvalidDataException("Packages " + owner + " and " + plan.Item.Id + " both contain " + file);
                    owners.Add(file, plan.Item.Id);
                }
            }
            var deletes = new List<string>();
            foreach (var previous in old.Values)
            {
                if (!next.ContainsKey(previous.Id)) result.Removed++;
                foreach (string file in previous.Files)
                    if (!owners.ContainsKey(file)) deletes.Add(file);
            }
            if (result.Installed == 0 && result.Removed == 0 && deletes.Count == 0) return result;

            // Journal the union before mutating files. Incomplete records force
            // a retry, and a canceled subscription can still clean a partial copy.
            var journal = new Dictionary<string, InstalledItem>(StringComparer.Ordinal);
            foreach (var previous in old.Values)
                journal.Add(previous.Id, new InstalledItem { Id = previous.Id, Folder = previous.Folder, Updated = previous.Updated, Complete = false });
            foreach (var plan in plans)
                if (!journal.ContainsKey(plan.Item.Id)) journal.Add(plan.Item.Id,
                    new InstalledItem { Id = plan.Item.Id, Folder = plan.Item.Folder, Updated = plan.Item.Updated, Complete = false });
            var journalPaths = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var plan in plans)
                foreach (string file in plan.Item.Files)
                    if (journalPaths.Add(file)) journal[plan.Item.Id].Files.Add(file);
            foreach (var previous in old.Values)
                foreach (string file in previous.Files)
                    if (journalPaths.Add(file)) journal[previous.Id].Files.Add(file);
            // The first takeover captures the pre-existing file exactly once.
            // Updates retain that original rather than backing up a mod version.
            var captured = new List<string>();
            try
            {
                foreach (var plan in plans)
                {
                    if (!plan.Copy) continue;
                    foreach (string file in plan.Item.Files)
                    {
                        if (oldOwners.Contains(file) || originals.Contains(file)) continue;
                        string target = SafePaths.Destination(gameRoot, file, sourceRoot, statePath);
                        if (!File.Exists(target)) continue;
                        string backup = SafePaths.Resolve(backupRoot, file);
                        if (File.Exists(backup)) throw new IOException("An untracked original backup already exists: " + file);
                        Directory.CreateDirectory(Path.GetDirectoryName(backup));
                        captured.Add(file);
                        File.Copy(target, backup);
                        File.SetLastWriteTimeUtc(backup, File.GetLastWriteTimeUtc(target));
                        originals.Add(file); result.BackedUpFiles++;
                    }
                }
                WorkshopData.Save(statePath, journal, originals);
            }
            catch
            {
                // No game payload was changed yet; remove only backups created
                // by this attempt if their ownership could not be recorded.
                foreach (string file in captured) File.Delete(SafePaths.Resolve(backupRoot, file));
                throw;
            }
            foreach (var plan in plans)
            {
                if (!plan.Copy) continue;
                foreach (string file in plan.Item.Files)
                {
                    string target = SafePaths.Destination(gameRoot, file, sourceRoot, statePath);
                    Copy(SafePaths.Resolve(plan.Source, file), target);
                    result.CopiedFiles++;
                }
                if (log != null) log("Installed " + plan.Item.Id + " from " + plan.Item.Folder);
            }
            var restored = new List<string>();
            foreach (string file in deletes)
            {
                string target = SafePaths.Destination(gameRoot, file, sourceRoot, statePath);
                if (originals.Contains(file))
                {
                    Copy(SafePaths.Resolve(backupRoot, file), target);
                    originals.Remove(file); restored.Add(file); result.RestoredFiles++;
                    continue;
                }
                if (!File.Exists(target)) continue;
                File.Delete(target); result.DeletedFiles++;
            }
            WorkshopData.Save(statePath, next, originals);
            foreach (string file in restored) File.Delete(SafePaths.Resolve(backupRoot, file));
            return result;
        }

        private static void Collect(string root, string relative, List<string> files)
        {
            string directory = relative == "" ? root : SafePaths.Resolve(root, relative);
            foreach (string file in Directory.GetFiles(directory))
            {
                string path = relative == "" ? Path.GetFileName(file) : relative + "/" + Path.GetFileName(file);
                SafePaths.Resolve(root, path); files.Add(SafePaths.Relative(path));
            }
            foreach (string child in Directory.GetDirectories(directory))
            {
                string path = relative == "" ? Path.GetFileName(child) : relative + "/" + Path.GetFileName(child);
                SafePaths.Resolve(root, path); Collect(root, path, files);
            }
        }

        private static void Copy(string source, string target)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(target));
            string temporary = target + ".autoload-" + Guid.NewGuid().ToString("N") + ".tmp";
            try
            {
                File.Copy(source, temporary);
                if (File.Exists(target)) File.Replace(temporary, target, null);
                else File.Move(temporary, target);
                File.SetLastWriteTimeUtc(target, File.GetLastWriteTimeUtc(source));
            }
            finally { if (File.Exists(temporary)) File.Delete(temporary); }
        }
    }
}
