using System.Collections.Generic;

namespace TE2_ChatCheat
{
    // Owned by the plugin, so records survive HUD/map recreation for this run.
    internal sealed class CommandHistory
    {
        private const int Capacity = 5;
        private readonly List<string> _entries = new List<string>(Capacity);
        internal int Count { get { return _entries.Count; } }
        internal string this[int index] { get { return _entries[index]; } }

        internal void Record(string message)
        {
            CommandKind kind = Command.Parse(message).Kind;
            if (kind != CommandKind.Item && kind != CommandKind.Money) return;
            if (_entries.Count == Capacity) _entries.RemoveAt(0);
            _entries.Add(message);
        }
    }

    // Each chat field has its own browsing position and unsent draft.
    internal sealed class HistoryNavigation
    {
        private readonly CommandHistory _history;
        private int _index = -1, _draftCaret;
        private string _draft;
        internal bool Browsing { get { return _index >= 0; } }

        internal HistoryNavigation(CommandHistory history) { _history = history; }

        internal bool Move(int direction, string current, int currentCaret, out string text, out int caret)
        {
            text = current; caret = currentCaret;
            if (_history.Count == 0 || (direction != -1 && direction != 1)) return false;
            if (!Browsing)
            {
                if (direction > 0) return false;
                _draft = current; _draftCaret = currentCaret;
                _index = _history.Count - 1;
            }
            else if (direction < 0)
            {
                if (_index > 0) _index--;
            }
            else if (++_index >= _history.Count)
            {
                text = _draft; caret = _draftCaret;
                Reset();
                return true;
            }
            text = _history[_index]; caret = text.Length;
            return true;
        }

        internal void Reset() { _index = -1; _draft = null; _draftCaret = 0; }
    }
}
