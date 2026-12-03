using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Text;

namespace TE2_ChatCheat
{
    internal sealed class CompletionContext
    {
        internal bool Player;
        internal string Before, After, Query;

        internal static CompletionContext Read(string text, int caret)
        {
            if (text == null || caret < 0 || caret > text.Length) return null;
            int start = 0;
            while (start < text.Length && char.IsWhiteSpace(text[start])) start++;
            if (start < text.Length && text[start] == '/') start++;
            if (start + 3 >= text.Length || string.Compare(text, start, "add", 0, 3, StringComparison.OrdinalIgnoreCase) != 0 ||
                !char.IsWhiteSpace(text[start + 3])) return null;
            start += 3;
            int delimiter = -1, end = text.Length;
            bool quoted = false, player = false;
            for (int i = start; i < text.Length; i++)
            {
                if (text[i] == '"') quoted = !quoted;
                if (!quoted && i > start && char.IsWhiteSpace(text[i - 1]) && i + 2 <= text.Length &&
                    string.Compare(text, i, "to", 0, 2, StringComparison.OrdinalIgnoreCase) == 0 &&
                    (i + 2 == text.Length || char.IsWhiteSpace(text[i + 2]))) { delimiter = i; break; }
            }
            if (delimiter >= 0)
            {
                if (caret >= delimiter + 2) { start = delimiter + 2; player = true; }
                else if (caret > delimiter) return null;
                else end = delimiter;
            }
            while (start < end && char.IsWhiteSpace(text[start])) start++;
            if (!player)
            {
                int wordEnd = start;
                while (wordEnd < end && !char.IsWhiteSpace(text[wordEnd])) wordEnd++;
                int number;
                if (int.TryParse(text.Substring(start, wordEnd - start), NumberStyles.None, CultureInfo.InvariantCulture, out number))
                {
                    // A bare number is money; a following space starts an item quantity.
                    if (number <= 0 || wordEnd == end || caret <= wordEnd) return null;
                    start = wordEnd;
                    while (start < end && char.IsWhiteSpace(text[start])) start++;
                }
            }
            if (caret < start || caret > end) return null;
            int replaceEnd = end;
            while (replaceEnd > start && char.IsWhiteSpace(text[replaceEnd - 1])) replaceEnd--;
            // Keep the insertion point after whitespace for empty item/player prefixes.
            replaceEnd = Math.Max(start, replaceEnd);
            string query = text.Substring(start, Math.Min(caret, replaceEnd) - start).Trim().Trim('"');
            return new CompletionContext { Player = player, Before = text.Substring(0, start) + (player && start == delimiter + 2 ? " " : ""),
                After = text.Substring(replaceEnd), Query = query };
        }

        internal string Apply(string value, out int caret)
        {
            // Quote reserved delimiters and numeric-leading names so the completed
            // text round-trips through the same command parser.
            bool quote = value.IndexOf(' ') >= 0 || value.IndexOf('\t') >= 0 ||
                string.Equals(value, "to", StringComparison.OrdinalIgnoreCase) || (value.Length > 0 && char.IsDigit(value[0]));
            string inserted = quote ? "\"" + value + "\"" : value;
            caret = Before.Length + inserted.Length;
            return Before + inserted + After;
        }

        internal string ApplyForTab(string value, out int caret)
        {
            string completed = Apply(value, out caret);
            if (Player) return completed;
            string prefix = completed.Substring(0, caret);
            string target = "";
            string suffix = After.TrimStart();
            if (suffix.Length >= 2 && string.Compare(suffix, 0, "to", 0, 2, StringComparison.OrdinalIgnoreCase) == 0 &&
                (suffix.Length == 2 || char.IsWhiteSpace(suffix[2]))) target = suffix.Substring(2).TrimStart();
            // Retain an existing target while moving the caret to the start of
            // that field. Empty query then opens the whole player name list.
            caret = prefix.Length + 4;
            return prefix + " to " + target;
        }
    }

    internal sealed class CompletionChoice
    {
        internal string Value, Label;
        internal int Rank;
    }

    internal static class PinyinInitials
    {
        private static readonly Dictionary<int, string> Letters = Load();
        private static Dictionary<int, string> Load()
        {
            var result = new Dictionary<int, string>();
            using (Stream stream = typeof(PinyinInitials).Assembly.GetManifestResourceStream("TE2_ChatCheat.PinyinInitials"))
            {
                if (stream == null) throw new InvalidOperationException("Missing bundled pinyin initials");
                using (var reader = new StreamReader(stream, Encoding.UTF8))
                {
                    string line;
                    while ((line = reader.ReadLine()) != null)
                    {
                        int split = line.IndexOf(' ');
                        if (split > 0 && line[0] != '#') result[int.Parse(line.Substring(0, split), NumberStyles.HexNumber, CultureInfo.InvariantCulture)] = line.Substring(split + 1);
                    }
                }
            }
            return result;
        }

        internal static string[] Build(string text)
        {
            var result = new List<string>();
            foreach (char c in text ?? "")
            {
                string letters;
                if (Letters.TryGetValue(c, out letters)) result.Add(letters);
                else if (c < 128 && char.IsLetterOrDigit(c)) result.Add(char.ToLowerInvariant(c).ToString());
                else if (char.IsLetterOrDigit(c)) return new string[0];
            }
            return result.ToArray();
        }

        internal static bool Matches(string[] initials, string query)
        {
            if (query.Length == 0 || query.Length > initials.Length) return false;
            for (int i = 0; i < query.Length; i++)
                if (initials[i].IndexOf(char.ToLowerInvariant(query[i])) < 0) return false;
            return true;
        }
    }

    internal sealed class CompletionCatalog
    {
        private sealed class Alias
        {
            internal string Text;
            internal string[] Initials;
            internal int Item;
        }
        private readonly List<Alias> _aliases = new List<Alias>();
        private readonly Dictionary<string, int> _unique = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        private readonly IList<ItemName> _items;

        internal CompletionCatalog(IList<ItemName> items)
        {
            _items = items;
            for (int i = 0; i < items.Count; i++)
            {
                var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                foreach (string alias in items[i].Names)
                {
                    if (string.IsNullOrEmpty(alias) || alias.IndexOf('"') >= 0 || !seen.Add(alias)) continue;
                    int owner;
                    _unique[alias] = _unique.TryGetValue(alias, out owner) && owner != i ? -1 : i;
                    _aliases.Add(new Alias { Item = i, Text = alias, Initials = PinyinInitials.Build(alias) });
                }
            }
        }

        internal List<CompletionChoice> Items(string query)
        {
            var best = new Dictionary<int, CompletionChoice>();
            foreach (Alias alias in _aliases)
            {
                int rank = Rank(alias.Text, alias.Initials, query);
                if (rank < 0) continue;
                CompletionChoice previous;
                if (best.TryGetValue(alias.Item, out previous) && previous.Rank <= rank) continue;
                string value = alias.Text;
                if (_unique[value] < 0)
                {
                    value = null;
                    foreach (string alternative in _items[alias.Item].Names)
                    {
                        int owner;
                        if (alternative != null && _unique.TryGetValue(alternative, out owner) && owner == alias.Item) { value = alternative; break; }
                    }
                    if (value == null) continue;
                }
                string display = _items[alias.Item].Display;
                best[alias.Item] = new CompletionChoice { Value = value, Rank = rank,
                    Label = string.Equals(value, display, StringComparison.OrdinalIgnoreCase) ? value : ModText.Format("List.Alias", value, display) };
            }
            var result = new List<CompletionChoice>(best.Values);
            Sort(result);
            return result;
        }

        internal static List<CompletionChoice> Players(IList<string> names, string query)
        {
            var result = new List<CompletionChoice>();
            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (string name in names)
            {
                if (string.IsNullOrEmpty(name) || name.IndexOf('"') >= 0 || !seen.Add(name)) continue;
                int rank = Rank(name, PinyinInitials.Build(name), query);
                if (rank >= 0) result.Add(new CompletionChoice { Value = name, Label = name, Rank = rank });
            }
            Sort(result);
            return result;
        }

        private static int Rank(string name, string[] initials, string query)
        {
            if (string.Equals(name, query, StringComparison.OrdinalIgnoreCase)) return 0;
            if (name.StartsWith(query, StringComparison.OrdinalIgnoreCase)) return 1;
            if (name.IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0) return 2;
            return PinyinInitials.Matches(initials, query) ? 3 : -1;
        }

        private static void Sort(List<CompletionChoice> choices)
        {
            choices.Sort(delegate(CompletionChoice a, CompletionChoice b) {
                int rank = a.Rank.CompareTo(b.Rank);
                return rank != 0 ? rank : StringComparer.OrdinalIgnoreCase.Compare(a.Value, b.Value);
            });
        }
    }

    internal sealed class CompletionSelection
    {
        internal CompletionContext Context;
        internal List<CompletionChoice> Choices = new List<CompletionChoice>();
        internal int Selected = -1;
        private string _applied;
        private int _caret;

        internal bool Owns(string text, int caret) { return _applied == text && _caret == caret; }
        internal void Reset(CompletionContext context, List<CompletionChoice> choices)
        { Context = context; Choices = choices; Selected = -1; _applied = null; }
        internal bool Move(int direction)
        {
            if (Context == null || Choices.Count == 0) return false;
            // The first row is highlighted before any key is pressed.
            Selected = (Math.Max(0, Selected) + direction + Choices.Count) % Choices.Count;
            return true;
        }
        internal string Complete(out int caret) { return Complete(false, out caret); }
        internal string CompleteForTab(out int caret) { return Complete(true, out caret); }

        private string Complete(bool forTab, out int caret)
        {
            caret = 0;
            if (Context == null || Choices.Count == 0) return null;
            Selected = Math.Max(0, Selected);
            _applied = forTab ? Context.ApplyForTab(Choices[Selected].Value, out _caret) : Context.Apply(Choices[Selected].Value, out _caret);
            caret = _caret;
            return _applied;
        }
    }
}
