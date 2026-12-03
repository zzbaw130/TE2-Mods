using System;
using System.Collections.Generic;
using System.Globalization;

namespace TE2_ChatCheat
{
    internal enum CommandKind { Chat, Invalid, Item, Money }

    internal sealed class Command
    {
        internal CommandKind Kind;
        internal string Argument;
        internal string Target;
        internal int Amount;
        internal int Quantity = 1;
        internal static string Usage { get { return ModText.Get("Command.Usage"); } }

        internal static Command Parse(string message)
        {
            var result = new Command { Kind = CommandKind.Chat };
            string text = (message ?? "").Trim();
            if (text.StartsWith("/", StringComparison.Ordinal)) text = text.Substring(1);
            int offset = 0;
            string verb = NextWord(text, ref offset);
            if (!string.Equals(verb, "add", StringComparison.OrdinalIgnoreCase)) return result;
            result.Kind = CommandKind.Invalid;
            int argumentStart = offset, delimiter = -1, targetStart = -1;
            bool quoted = false;
            for (int i = argumentStart; i < text.Length; i++)
            {
                if (text[i] == '"') quoted = !quoted;
                if (!quoted && i > argumentStart && char.IsWhiteSpace(text[i - 1]) &&
                    i + 2 <= text.Length && string.Compare(text, i, "to", 0, 2, StringComparison.OrdinalIgnoreCase) == 0 &&
                    (i + 2 == text.Length || char.IsWhiteSpace(text[i + 2])))
                {
                    delimiter = i; targetStart = i + 2; break;
                }
            }
            if (quoted) return result;
            string argument;
            string rawArgument = text.Substring(argumentStart, (delimiter < 0 ? text.Length : delimiter) - argumentStart).Trim();
            bool hasQuantity = false;
            int quantityEnd = 0;
            string first = NextWord(rawArgument, ref quantityEnd);
            if (quantityEnd < rawArgument.Length && rawArgument.Length > 0 && rawArgument[0] != '"')
            {
                int quantity;
                if (int.TryParse(first, NumberStyles.None, CultureInfo.InvariantCulture, out quantity) && quantity > 0)
                {
                    result.Quantity = quantity;
                    hasQuantity = true;
                    rawArgument = rawArgument.Substring(quantityEnd).Trim();
                }
                else
                {
                    double invalidNumber;
                    if (double.TryParse(first, NumberStyles.Float | NumberStyles.AllowThousands, CultureInfo.InvariantCulture, out invalidNumber) || IsDigits(first))
                        return result;
                }
            }
            if (!Unquote(rawArgument, out argument)) return result;
            if (targetStart >= 0)
            {
                string target;
                if (!Unquote(text.Substring(targetStart), out target)) return result;
                result.Target = target;
            }
            if (int.TryParse(argument, NumberStyles.None, CultureInfo.InvariantCulture, out result.Amount) && result.Amount > 0)
            {
                if (hasQuantity) return result;
                result.Kind = CommandKind.Money;
            }
            else
            {
                // Invalid numeric amounts must not fall through to item lookup.
                double number;
                if (double.TryParse(argument, NumberStyles.Float | NumberStyles.AllowThousands, CultureInfo.InvariantCulture, out number) ||
                    IsDigits(argument)) return result;
                result.Argument = argument;
                result.Kind = CommandKind.Item;
            }
            return result;
        }

        private static bool Unquote(string value, out string text)
        {
            text = value.Trim();
            if (text.Length >= 2 && text[0] == '"' && text[text.Length - 1] == '"')
                text = text.Substring(1, text.Length - 2).Trim();
            return text.Length > 0 && text.IndexOf('"') < 0;
        }

        private static bool IsDigits(string value)
        {
            foreach (char c in value) if (!char.IsDigit(c)) return false;
            return true;
        }

        private static string NextWord(string text, ref int offset)
        {
            while (offset < text.Length && char.IsWhiteSpace(text[offset])) offset++;
            int start = offset;
            while (offset < text.Length && !char.IsWhiteSpace(text[offset])) offset++;
            return text.Substring(start, offset - start);
        }
    }

    internal sealed class ItemName
    {
        internal int Id;
        internal string Display;
        internal string[] Names;
    }

    internal static class ItemNames
    {
        internal static List<ItemName> Match(IList<ItemName> entries, string query)
        {
            var exact = new List<ItemName>();
            var partial = new List<ItemName>();
            for (int i = 0; i < entries.Count; i++)
            {
                var entry = entries[i];
                bool isExact = false, isPartial = false;
                foreach (string name in entry.Names)
                {
                    if (string.IsNullOrEmpty(name)) continue;
                    if (string.Equals(name, query, StringComparison.OrdinalIgnoreCase)) isExact = true;
                    else if (name.IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0) isPartial = true;
                }
                if (isExact) exact.Add(entry);
                else if (isPartial) partial.Add(entry);
            }
            return exact.Count > 0 ? exact : partial;
        }

        internal static string Escape(string text)
        {
            return (text ?? "").Replace("<", "＜").Replace(">", "＞").Replace("\r", " ").Replace("\n", " ");
        }
    }
}
