using System;
using System.Collections.Generic;
using System.IO;
using System.Xml;

namespace TE2_AutoLoad
{
    internal sealed class WorkshopItem
    {
        internal string Id, Folder, Updated, Kind;
        internal bool Subscribed, Ready;
    }

    internal sealed class InstalledItem
    {
        internal string Id, Folder, Updated;
        internal bool Complete = true;
        internal readonly List<string> Files = new List<string>();
    }

    internal static class WorkshopData
    {
        internal static XmlDocument Read(string path, string root)
        {
            var document = new XmlDocument { XmlResolver = null };
            // A local mock snapshot/state needs no DTD or external resources.
#pragma warning disable 0618
            var settings = new XmlReaderSettings { ProhibitDtd = true, XmlResolver = null };
#pragma warning restore 0618
            using (var reader = XmlReader.Create(path, settings)) document.Load(reader);
            if (document.DocumentElement == null || document.DocumentElement.Name != root ||
                document.DocumentElement.GetAttribute("schema") != "1") throw new InvalidDataException("Invalid " + root + " document: " + path);
            return document;
        }

        internal static List<WorkshopItem> ReadSubscriptions(string path)
        {
            var document = Read(path, "workshop");
            if (document.DocumentElement.GetAttribute("complete") != "true")
                throw new InvalidDataException("Subscription snapshot is incomplete; installed files were left in place.");
            var result = new List<WorkshopItem>();
            var ids = new HashSet<string>(StringComparer.Ordinal);
            foreach (XmlNode node in document.DocumentElement.ChildNodes)
            {
                var element = node as XmlElement;
                if (element == null) continue;
                if (element.Name != "item") throw new InvalidDataException("Unknown subscription element.");
                string id = Required(element, "id");
                if (!ids.Add(id)) throw new InvalidDataException("Duplicate Workshop ID: " + id);
                string kind = Required(element, "kind");
                bool subscribed = Boolean(element, "subscribed");
                if (subscribed && kind != "mod") throw new InvalidDataException("Environment, bundle and bootstrap packages cannot be auto-installed: " + id);
                result.Add(new WorkshopItem { Id = id, Kind = kind, Subscribed = subscribed,
                    Folder = Required(element, "folder"), Updated = Required(element, "updated"),
                    Ready = Boolean(element, "installed") && !Boolean(element, "needsUpdate") });
            }
            return result;
        }

        internal static Dictionary<string, InstalledItem> ReadInstalled(string path, out HashSet<string> originals)
        {
            var result = new Dictionary<string, InstalledItem>(StringComparer.Ordinal);
            originals = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            if (!File.Exists(path)) return result;
            var document = Read(path, "installed");
            foreach (XmlNode node in document.DocumentElement.ChildNodes)
            {
                var element = node as XmlElement;
                if (element == null) continue;
                if (element.Name == "original")
                {
                    if (!originals.Add(SafePaths.Relative(Required(element, "path")))) throw new InvalidDataException("Duplicate original-file record.");
                    continue;
                }
                if (element.Name != "item") throw new InvalidDataException("Unknown installation record.");
                var item = new InstalledItem { Id = Required(element, "id"), Folder = Required(element, "folder"),
                    Updated = Required(element, "updated"), Complete = Boolean(element, "complete") };
                foreach (XmlNode child in element.ChildNodes)
                {
                    var file = child as XmlElement;
                    if (file == null) continue;
                    if (file.Name != "file") throw new InvalidDataException("Unknown installed file record.");
                    item.Files.Add(SafePaths.Relative(Required(file, "path")));
                }
                if (result.ContainsKey(item.Id)) throw new InvalidDataException("Duplicate installation record: " + item.Id);
                result.Add(item.Id, item);
            }
            return result;
        }

        internal static void Save(string path, Dictionary<string, InstalledItem> items, HashSet<string> originals)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            string temporary = path + ".new";
            try
            {
                using (var writer = XmlWriter.Create(temporary, new XmlWriterSettings { Indent = true }))
                {
                    writer.WriteStartElement("installed"); writer.WriteAttributeString("schema", "1");
                    var originalPaths = new List<string>(originals); originalPaths.Sort(StringComparer.OrdinalIgnoreCase);
                    foreach (string original in originalPaths)
                    { writer.WriteStartElement("original"); writer.WriteAttributeString("path", original); writer.WriteEndElement(); }
                    var ids = new List<string>(items.Keys); ids.Sort(StringComparer.Ordinal);
                    foreach (string id in ids)
                    {
                        var item = items[id];
                        writer.WriteStartElement("item"); writer.WriteAttributeString("id", item.Id);
                        writer.WriteAttributeString("folder", item.Folder); writer.WriteAttributeString("updated", item.Updated);
                        writer.WriteAttributeString("complete", item.Complete ? "true" : "false");
                        foreach (string file in item.Files)
                        { writer.WriteStartElement("file"); writer.WriteAttributeString("path", file); writer.WriteEndElement(); }
                        writer.WriteEndElement();
                    }
                    writer.WriteEndElement();
                }
                if (File.Exists(path)) File.Replace(temporary, path, null);
                else File.Move(temporary, path);
            }
            finally { if (File.Exists(temporary)) File.Delete(temporary); }
        }

        private static string Required(XmlElement element, string name)
        {
            string value = element.GetAttribute(name);
            if (string.IsNullOrEmpty(value)) throw new InvalidDataException("Missing " + name + " in " + element.Name);
            return value;
        }
        private static bool Boolean(XmlElement element, string name)
        {
            string value = Required(element, name);
            if (value != "true" && value != "false") throw new InvalidDataException("Expected true/false: " + name);
            return value == "true";
        }
    }
}
