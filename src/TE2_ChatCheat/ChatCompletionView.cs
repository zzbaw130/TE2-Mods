using System;
using System.Collections.Generic;
using System.Text;
using HarmonyLib;
using Peter.UnityEngine.UI;
using UnityEngine;
using UnityEngine.UI;

namespace TE2_ChatCheat
{
    // A single component on the chat field. No global scene searches, and no
    // input polling: candidate keys use the native text event path below.
    internal sealed class ChatCompletionView : MonoBehaviour
    {
        private static readonly Dictionary<InputFieldFixedCaret, ChatCompletionView> Views = new Dictionary<InputFieldFixedCaret, ChatCompletionView>();
        private ChatFeedHUD _hud;
        private T17InputField _field;
        private RectTransform _popup, _surface;
        private Text _text;
        private CompletionCatalog _catalog;
        private ItemManager _manager;
        private readonly CompletionSelection _selection = new CompletionSelection();
        private HistoryNavigation _history;
        private readonly List<string> _players = new List<string>();
        private readonly List<string> _nextPlayers = new List<string>();
        private readonly Vector3[] _corners = new Vector3[4];
        private string _lastText;
        private int _lastCaret = -1;
        private float _nextRoster;
        private bool _dirty = true, _applying;

        internal static void Attach(ChatFeedHUD hud)
        {
            if (hud == null || hud.m_InputField == null || Views.ContainsKey(hud.m_InputField)) return;
            var view = hud.m_InputField.gameObject.AddComponent<ChatCompletionView>();
            view._hud = hud;
            view._field = hud.m_InputField;
            view._history = new HistoryNavigation(Plugin.Instance.History);
            Views.Add(view._field, view);
            view._field.onValueChanged.AddListener(view.Changed);
            Localization.OnLanguageChanged += view.LanguageChanged;
        }

        internal static void Shutdown()
        {
            // Destroy schedules OnDestroy; clear the registry immediately so
            // a disabled plugin cannot keep intercepting text input this frame.
            var old = new List<ChatCompletionView>(Views.Values);
            Views.Clear();
            foreach (var view in old) if (view != null) { view.Hide(); Destroy(view); }
        }

        internal static bool HandleKey(InputFieldFixedCaret field, Event evt)
        {
            ChatCompletionView view;
            if (evt == null || evt.type != EventType.KeyDown ||
                (evt.keyCode != KeyCode.Tab && evt.keyCode != KeyCode.UpArrow && evt.keyCode != KeyCode.DownArrow &&
                    evt.keyCode != KeyCode.Return && evt.keyCode != KeyCode.KeypadEnter) ||
                evt.control || evt.alt || evt.command || evt.shift ||
                !Views.TryGetValue(field, out view) || view == null || !view.CanComplete()) return false;
            view.Refresh(false);
            if (evt.keyCode == KeyCode.UpArrow || evt.keyCode == KeyCode.DownArrow)
            {
                int direction = evt.keyCode == KeyCode.DownArrow ? 1 : -1;
                if (view._history.Browsing || view._selection.Choices.Count == 0)
                {
                    if (!view.MoveHistory(direction)) return false;
                }
                else
                {
                    if (!view._selection.Move(direction)) return false;
                    view.Draw();
                }
                evt.Use();
                return true;
            }
            // Recalled commands submit verbatim. Tab explicitly resumes completion.
            if (view._history.Browsing)
            {
                if (evt.keyCode != KeyCode.Tab) return false;
                view._history.Reset();
                view._dirty = true;
                view.Refresh(true);
            }
            // Consume Tab even with zero matches inside an add command. It
            // must neither insert a tab nor move focus away from the chat field.
            if (view._selection.Context == null) return false;
            view.ApplySelection(evt.keyCode == KeyCode.Tab);
            // Let the native Enter path submit and release focus. Never invoke
            // onConfirmValue or InputSubmitted here: that would send twice.
            if (evt.keyCode != KeyCode.Tab) return false;
            evt.Use();
            return true;
        }

        internal static string CompleteForSubmit(ChatFeedHUD hud, string message)
        {
            ChatCompletionView view;
            if (hud == null || hud.m_InputField == null || !Views.TryGetValue(hud.m_InputField, out view) ||
                view == null || !view.CanComplete() || view._history.Browsing || message != view._field.text) return message;
            // T17InputField.Update may dispatch the Rewired Accept event before
            // Unity processes KeyPressed(Return). Complete in that same native
            // submission too, so script execution order cannot send a prefix.
            view.Refresh(false);
            return view.ApplySelection() ?? message;
        }

        private string ApplySelection(bool forTab = false)
        {
            bool enterPlayer = forTab && _selection.Context != null && !_selection.Context.Player;
            int caret;
            string completed = forTab ? _selection.CompleteForTab(out caret) : _selection.Complete(out caret);
            if (completed == null || (_field.characterLimit > 0 && completed.Length > _field.characterLimit)) return null;
            _applying = true;
            try { _field.text = completed; _field.caretPosition = caret; }
            finally { _applying = false; }
            _lastText = _field.text;
            _lastCaret = _field.caretPosition;
            if (enterPlayer)
            {
                _dirty = true;
                _nextRoster = 0;
                Refresh(true);
            }
            else Draw();
            return _field.text;
        }

        private bool CanComplete()
        {
            return Plugin.Instance != null && Plugin.Instance.CompletionEnabled && _hud != null &&
                _field != null && _field.isActiveAndEnabled && _field.isFocused &&
                _field.selectionAnchorPosition == _field.selectionFocusPosition &&
                string.IsNullOrEmpty(Input.compositionString);
        }

        private bool MoveHistory(int direction)
        {
            string text;
            int caret;
            if (!_history.Move(direction, _field.text, _field.caretPosition, out text, out caret)) return false;
            _applying = true;
            try { _field.text = text; _field.caretPosition = caret; }
            finally { _applying = false; }
            _selection.Reset(null, new List<CompletionChoice>());
            _dirty = true;
            Hide();
            return true;
        }

        private void Changed(string value)
        {
            if (_applying) return;
            _history.Reset();
            _dirty = true;
        }
        private void LanguageChanged() { _catalog = null; _dirty = true; }

        private void LateUpdate()
        {
            if (!CanComplete())
            {
                Hide(); _dirty = true;
                // Selection and IME composition temporarily suspend input; only
                // losing focus/availability ends a history browsing session.
                if (_history != null && (_field == null || !_field.isFocused || !_field.isActiveAndEnabled ||
                    Plugin.Instance == null || !Plugin.Instance.CompletionEnabled)) _history.Reset();
                return;
            }
            Refresh(false);
            if (_popup != null && _popup.gameObject.activeSelf) Position();
        }

        private void Refresh(bool force)
        {
            if (_history.Browsing) { Hide(); return; }
            string input = _field.text;
            int caret = _field.caretPosition;
            if (!force && !_dirty && input == _lastText && caret == _lastCaret && _manager == ItemManager.GetInstance() &&
                !(_selection.Context != null && _selection.Context.Player && Time.unscaledTime >= _nextRoster)) return;
            CompletionContext context = CompletionContext.Read(input, caret);
            if (context == null) { _selection.Reset(null, new List<CompletionChoice>()); Hide(); _lastText = input; _lastCaret = caret; _dirty = false; return; }
            bool rosterChanged = false;
            if (context.Player && Time.unscaledTime >= _nextRoster)
            {
                _nextRoster = Time.unscaledTime + 0.5f;
                ReadPlayers(_nextPlayers);
                rosterChanged = _nextPlayers.Count != _players.Count;
                for (int i = 0; !rosterChanged && i < _players.Count; i++) rosterChanged = _players[i] != _nextPlayers[i];
                if (rosterChanged) { _players.Clear(); _players.AddRange(_nextPlayers); }
            }
            if (_manager != ItemManager.GetInstance()) { _manager = ItemManager.GetInstance(); _catalog = null; _dirty = true; }
            if (!_dirty && !force && !rosterChanged && input == _lastText && caret == _lastCaret) return;
            if (!_dirty && !rosterChanged && _selection.Owns(input, caret)) { Draw(); return; }
            List<CompletionChoice> choices;
            if (context.Player)
                choices = CompletionCatalog.Players(_players, context.Query);
            else
            {
                if (_catalog == null && _manager != null && _manager.DataInitialised)
                    _catalog = new CompletionCatalog(Catalog.Read(_manager));
                choices = _catalog != null ? _catalog.Items(context.Query) : new List<CompletionChoice>();
            }
            // Do not offer candidates which the native input would silently truncate.
            if (_field.characterLimit > 0)
            {
                for (int i = choices.Count - 1; i >= 0; i--)
                {
                    int ignored;
                    if (context.Apply(choices[i].Value, out ignored).Length > _field.characterLimit) choices.RemoveAt(i);
                }
            }
            _selection.Reset(context, choices);
            _dirty = false; _lastText = input; _lastCaret = caret;
            Draw();
        }

        private static void ReadPlayers(List<string> names)
        {
            names.Clear();
            Gamer[] gamers = Gamer.GetAllGamers();
            if (gamers == null) return;
            foreach (Gamer gamer in gamers)
            {
                if (gamer == null || !gamer.m_bActive || gamer.m_PlayerObject == null || gamer.m_PlayerObject.m_NetView == null) continue;
                var appearance = gamer.m_PlayerObject.m_CharacterCustomisation;
                if (appearance != null && !string.IsNullOrEmpty(appearance.m_DisplayName)) names.Add(appearance.m_DisplayName);
            }
        }

        private void CreatePopup()
        {
            if (_popup != null) return;
            var canvas = _field.GetComponentInParent<Canvas>();
            if (canvas == null || _field.textComponent == null) return;
            _surface = canvas.transform as RectTransform;
            // Prefer the existing SafeZone so split-screen and canvas scaling
            // use the same bounds as the native HUD.
            for (Transform parent = _field.transform.parent; parent != null && parent != canvas.transform; parent = parent.parent)
                if (parent.name == "SafeZone") { _surface = parent as RectTransform; break; }
            if (_surface == null) return;
            var root = new GameObject("TE2_ChatCheat Candidates", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            root.SetActive(false);
            _popup = (RectTransform)root.transform;
            _popup.SetParent(_surface, false);
            _popup.anchorMin = _popup.anchorMax = new Vector2(0.5f, 0.5f);
            _popup.pivot = Vector2.zero;
            root.GetComponent<Image>().color = new Color(0.035f, 0.055f, 0.08f, 0.96f);
            root.GetComponent<Image>().raycastTarget = false;
            var label = new GameObject("Candidates", typeof(RectTransform), typeof(CanvasRenderer), typeof(Text));
            var rect = (RectTransform)label.transform;
            rect.SetParent(_popup, false);
            rect.anchorMin = Vector2.zero; rect.anchorMax = Vector2.one;
            float padding = Math.Max(1, _field.textComponent.fontSize) * 0.5f;
            rect.offsetMin = new Vector2(padding, padding); rect.offsetMax = new Vector2(-padding, -padding);
            _text = label.GetComponent<Text>();
            _text.font = _field.textComponent.font;
            _text.fontSize = Math.Max(1, _field.textComponent.fontSize);
            _text.fontStyle = _field.textComponent.fontStyle;
            _text.alignment = TextAnchor.UpperLeft;
            _text.color = Color.white;
            _text.supportRichText = true;
            _text.horizontalOverflow = HorizontalWrapMode.Wrap;
            _text.verticalOverflow = VerticalWrapMode.Truncate;
            _text.raycastTarget = false;
        }

        private void Draw()
        {
            if (_selection.Choices.Count == 0) { Hide(); return; }
            CreatePopup();
            if (_popup == null) return;
            int selected = Math.Max(0, _selection.Selected);
            int rows = Math.Max(1, Math.Min(8, (int)(_surface.rect.height / (_text.fontSize * 1.4f)) - 3));
            int start = selected / rows * rows;
            var lines = new StringBuilder(ModText.Get(_selection.Context.Player ? "Candidates.Players" : "Candidates.Items"));
            lines.Append("  ").Append(selected + 1).Append('/').Append(_selection.Choices.Count)
                .Append("  ").Append(ModText.Get(_selection.Context.Player ? "Candidates.PlayerHelp" : "Candidates.ItemHelp"));
            int end = Math.Min(start + rows, _selection.Choices.Count);
            for (int i = start; i < end; i++)
            {
                lines.Append('\n');
                if (i == selected) lines.Append("<color=#80E8FF>› "); else lines.Append("  ");
                lines.Append(ItemNames.Escape(_selection.Choices[i].Label));
                if (i == selected) lines.Append("</color>");
            }
            _text.text = lines.ToString();
            float font = _text.fontSize;
            _popup.sizeDelta = new Vector2(Math.Min(_surface.rect.width, Math.Max(((RectTransform)_field.transform).rect.width, font * 28)), 0);
            _popup.sizeDelta = new Vector2(_popup.sizeDelta.x, Math.Min(_surface.rect.height, _text.preferredHeight + font));
            _popup.SetAsLastSibling();
            Position();
            _popup.gameObject.SetActive(true);
        }

        private void Position()
        {
            if (_surface == null || _popup == null || _field == null) return;
            ((RectTransform)_field.transform).GetWorldCorners(_corners);
            Vector3 top = _surface.InverseTransformPoint(_corners[1]);
            Vector3 bottom = _surface.InverseTransformPoint(_corners[0]);
            Rect bounds = _surface.rect;
            float width = _popup.rect.width, height = _popup.rect.height;
            float y = top.y;
            if (y + height > bounds.yMax) y = bottom.y - height;
            _popup.localPosition = new Vector3(Mathf.Clamp(top.x, bounds.xMin, bounds.xMax - width),
                Mathf.Clamp(y, bounds.yMin, bounds.yMax - height), 0);
        }

        private void Hide() { if (_popup != null) _popup.gameObject.SetActive(false); }
        private void OnDisable() { Hide(); _dirty = true; if (_history != null) _history.Reset(); }
        private void OnDestroy()
        {
            if (_field != null) _field.onValueChanged.RemoveListener(Changed);
            ChatCompletionView current;
            if (!ReferenceEquals(_field, null) && Views.TryGetValue(_field, out current) && current == this) Views.Remove(_field);
            Localization.OnLanguageChanged -= LanguageChanged;
            if (_popup != null) Destroy(_popup.gameObject);
        }
    }

    [HarmonyPatch(typeof(ChatFeedHUD), "SingleTimeInitialize")]
    internal static class ChatCompletionAttachPatch
    {
        private static void Postfix(ChatFeedHUD __instance) { ChatCompletionView.Attach(__instance); }
    }

    [HarmonyPatch(typeof(InputFieldFixedCaret), "KeyPressed", new Type[] { typeof(Event) })]
    internal static class ChatCompletionKeyPatch
    {
        // Skipping this enum-returning method yields default(EditState), which
        // is Continue=0 in the shipped DLL. All non-completion keys stay native.
        private static bool Prefix(InputFieldFixedCaret __instance, Event evt) { return !ChatCompletionView.HandleKey(__instance, evt); }
    }
}
