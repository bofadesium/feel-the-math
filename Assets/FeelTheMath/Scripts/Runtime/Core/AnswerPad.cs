using System;
using System.Collections.Generic;
using System.Text;
using FeelTheMath.Learning;
using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace FeelTheMath.Core
{
    /// <summary>
    /// Typed and spoken answers on the board. An answer box with a "reads as" line, a math keypad you press with
    /// the pointer, any physical keyboard (Enter submits, Tab presses the pointed button), and a Speak key for
    /// speech-to-text. While it is open, keyboard shortcuts type instead of navigating.
    /// </summary>
    public sealed class AnswerPad
    {
        public const int MaxLength = 64;
        public const float Width = 1.3f, Height = 0.66f;
        private const float KeyPitchX = 0.13f, KeyPitchY = 0.11f, KeyW = 0.12f, KeyH = 0.095f;

        public readonly Transform Root;
        public string Text => _text.ToString();
        /// <summary>Called with the text when the learner submits (Enter or the submit key).</summary>
        public event Action<string> Submitted;
        /// <summary>The learner is speaking right now.</summary>
        public bool Listening => _listening;
        /// <summary>When true the pad shows its text but takes no input (after an answer is graded).</summary>
        public bool Locked { get => _locked; set { _locked = value; RefreshActive(); } }

        private readonly StringBuilder _text = new StringBuilder();
        private readonly TextMesh _field, _readAs, _status;
        private readonly WorldButton _speak, _submit;
        private readonly List<WorldButton> _keys = new List<WorldButton>();
        private readonly Func<string, string> _preview;
        private readonly List<char> _typed = new List<char>();
        private readonly PhoneCloseUp _closeUp;   // only on a phone
        private bool _locked, _disposed, _listening;
        private string _soFar = "";   // the words that came in since it listens
        private Action _then;         // the button that was pressed while it listened
        private string _statusText = "";
        private static AnswerPad _active;
        private static bool _textEventsSeen;

        /// <param name="topLeft">Top-left corner in the parent's local space.</param>
        /// <param name="preview">Turns the current text into a "reads as" line; null uses the math reader.</param>
        /// <param name="equations">For whole equations: keys =, z and a in place of C, inf and DNE, which only answers need.</param>
        public AnswerPad(Transform parent, Vector3 topLeft, Palette palette, string submitLabel = "Submit", Func<string, string> preview = null, bool equations = false)
        {
            _preview = preview ?? DefaultPreview;
            Root = new GameObject("AnswerPad").transform;
            Root.SetParent(parent, false);
            Root.localPosition = topLeft;

            // Answer box.
            Draw.Shape(PrimitiveType.Quad, Root, new Vector3(Width / 2, -0.045f, 0.002f), new Vector3(Width, 0.085f, 1), palette.Unlit(Palette.Background));
            Draw.Text(Root, "Answer", new Vector3(0.02f, -0.045f, -0.004f), 0.022f, Palette.Muted, TextAnchor.MiddleLeft);
            _field = Draw.Text(Root, "", new Vector3(0.17f, -0.045f, -0.004f), 0.036f, Palette.Highlight, TextAnchor.MiddleLeft);
            _readAs = Draw.Text(Root, "", new Vector3(0.02f, -0.115f, -0.004f), 0.024f, Palette.Muted, TextAnchor.MiddleLeft);
            _status = Draw.Text(Root, "", new Vector3(0.02f, -0.16f, -0.004f), 0.024f, Palette.Slope, TextAnchor.MiddleLeft);

            // Keypad: (label, text inserted, width in keys).
            var rows = new[]
            {
                new[] { K("7"), K("8"), K("9"), K("("), K(")"), K("^"), K("sqrt", "sqrt("), K("sin", "sin("), K("cos", "cos("), K("tan", "tan(") },
                new[] { K("4"), K("5"), K("6"), K("*"), K("/"), K("x"), K("y"), K("t"), K("ln", "ln("), K("e") },
                equations
                    ? new[] { K("1"), K("2"), K("3"), K("+"), K("-"), K("pi"), K("="), K(","), K("z"), K("a") }
                    : new[] { K("1"), K("2"), K("3"), K("+"), K("-"), K("pi"), K("C"), K(","), K("inf"), K("DNE") },
            };
            float top = -0.215f;
            for (int r = 0; r < rows.Length; r++)
            {
                float x = 0;
                foreach (var (label, insert, w) in rows[r])
                {
                    var b = AddKey(palette, label, new Vector3(x + KeyPitchX * w / 2 - (KeyPitchX - KeyW) / 2, top - r * KeyPitchY - KeyH / 2, -0.01f), w, () => PressKey(insert));
                    _keys.Add(b);
                    x += KeyPitchX * w;
                }
            }
            float y4 = top - 3 * KeyPitchY - KeyH / 2;
            float cx = 0;
            _keys.Add(AddKey(palette, "0", new Vector3(cx + KeyW / 2, y4, -0.01f), 1, () => Insert("0"))); cx += KeyPitchX;
            _keys.Add(AddKey(palette, ".", new Vector3(cx + KeyW / 2, y4, -0.01f), 1, () => Insert("."))); cx += KeyPitchX;
            _keys.Add(AddKey(palette, "Delete", new Vector3(cx + KeyPitchX * 0.75f - 0.005f, y4, -0.01f), 1.5f, Backspace)); cx += KeyPitchX * 1.5f;
            _keys.Add(AddKey(palette, "Clear", new Vector3(cx + KeyPitchX * 0.75f - 0.005f, y4, -0.01f), 1.5f, Clear)); cx += KeyPitchX * 1.5f;
            _keys.Add(AddKey(palette, "arc", new Vector3(cx + KeyW / 2, y4, -0.01f), 1, () => Insert("arc"))); cx += KeyPitchX;   // arc, then sin(: arcsin(
            _speak = AddKey(palette, "Speak", new Vector3(cx + KeyPitchX - 0.005f, y4, -0.01f), 2, ToggleSpeech); cx += KeyPitchX * 2;
            _closeUp = PhoneCloseUp.Mark(Root, new Rect(-0.02f, -Height - 0.01f, Width + 0.04f, Height + 0.03f));
            _submit = AddKey(palette, submitLabel, new Vector3(cx + KeyPitchX - 0.005f, y4, -0.01f), 2, Submit);
            _keys.Add(_speak); _keys.Add(_submit);

#if ENABLE_INPUT_SYSTEM
            if (Keyboard.current != null) Keyboard.current.onTextInput += OnTextInput;
#endif
            if (_active != null && _active != this) _active.Dispose();
            _active = this;
            RefreshActive();
            Refresh();
        }

        private static (string, string, float) K(string label, string insert = null) => (label, insert ?? label, 1f);

        private WorldButton AddKey(Palette palette, string label, Vector3 pos, float widthInKeys, Action onPress)
        {
            float w = KeyPitchX * widthInKeys - (KeyPitchX - KeyW);
            return WorldButton.Create(Root, label, pos, new Vector2(w, KeyH), palette, onPress, label.Length > 4 ? 0.026f : 0.032f);
        }

        // ------------------------------------------------------------------ editing

        public void SetText(string text)
        {
            _text.Clear();
            if (!string.IsNullOrEmpty(text)) _text.Append(text.Length > MaxLength ? text.Substring(0, MaxLength) : text);
            Refresh();
        }

        /// <summary>Types what a keypad key stands for. The pad has no space key, so a function after an a gets one: a sin(, not asin(.</summary>
        private void PressKey(string s)
        {
            bool function = s == "sin(" || s == "cos(" || s == "tan(";
            Insert(function && _text.Length > 0 && _text[_text.Length - 1] == 'a' ? " " + s : s);
        }

        /// <summary>Who types doesn't want what was heard to replace it.</summary>
        private void StopForTyping() { if (_listening) StopSpeech(); }

        private void Insert(string s)
        {
            if (_locked) return;
            StopForTyping();
            if (_text.Length + s.Length > MaxLength) return;
            _text.Append(s);
            Refresh();
        }

        private void Backspace()
        {
            if (_locked || _text.Length == 0) return;
            StopForTyping();
            // Remove a whole function name like "sqrt(" in one go, with the space before it.
            int cut = 1;
            foreach (var fn in new[] { "sqrt(", "sin(", "cos(", "tan(", "ln(", "DNE", "inf", "arc", "pi" })
            {
                if (_text.Length < fn.Length || _text.ToString(_text.Length - fn.Length, fn.Length) != fn) continue;
                cut = fn.Length;
                if (_text.Length > cut && _text[_text.Length - cut - 1] == ' ') cut++;
                break;
            }
            _text.Length -= cut;
            Refresh();
        }

        private void Clear()
        {
            if (_locked) return;
            StopForTyping();
            _text.Clear();
            Refresh();
        }

        public void Submit()
        {
            if (_locked || FinishSpeaking(Submit)) return;
            SetStatus("");
            Submitted?.Invoke(Text);
        }

        // ------------------------------------------------------------------ speech

        /// <summary>
        /// For the buttons that take the answer. False if the pad isn't listening, and the button can do its work. Otherwise
        /// listening is finished first: the learner gets to check the words that were said, and if there were none, the button
        /// does its work after all.
        /// </summary>
        public bool FinishSpeaking(Action button)
        {
            if (!_listening) return false;
            _then = button;
            ToggleSpeech();
            return true;
        }

        /// <summary>The time is up. What was heard so far has to do.</summary>
        public void TakeWhatWasHeard()
        {
            if (!_listening) return;
            string typed = SpokenMath.Normalize(_soFar, heard: true);
            StopSpeech();
            if (typed.Length > 0) SetText(typed);
        }

        private void ToggleSpeech()
        {
            if (_locked) return;
            if (_listening)   // the learner has finished: what they said still counts
            {
                SetStatus("One moment...");
                SpeechToText.Instance.Finish();
                return;
            }
            _listening = true;
            _soFar = "";
            _then = null;
            _speak.Label = "Stop";
            SetStatus("Listening... say the answer, like \"two x plus three\".");
            SpeechToText.Instance.Begin(
                partial => { if (_listening) SetStatus("Heard: " + (_soFar = partial)); },
                final => TakeWords(final.Length > 0 ? final : _soFar, "I didn't catch that. Try again."),
                error => TakeWords(_soFar, error));
        }

        /// <summary>Listening is over. If there are no words, the answer that was there before stays, and the problem is shown.</summary>
        private void TakeWords(string said, string problem)
        {
            var then = _then;
            _then = null;
            _listening = false;
            if (_speak) _speak.Label = "Speak";
            var typed = SpokenMath.Normalize(said, heard: true);
            if (typed.Length == 0)
            {
                SetStatus(then == null ? problem : "");
                then?.Invoke();
                return;
            }
            SetText(typed);
            SetStatus($"Heard \"{said}\". Check it, then submit.");
        }

        private void StopSpeech()
        {
            _then = null;
            _listening = false;
            if (_speak) _speak.Label = "Speak";
            SetStatus("");
            SpeechToText.Instance.Cancel();
        }

        public void SetStatus(string text)
        {
            _statusText = text ?? "";
            if (_status) SetLine(_status, _statusText.Length > 92 ? _statusText.Substring(0, 90) + "..." : _statusText);
        }

        /// <summary>One line under the answer box; long ones shrink to stay on the pad.</summary>
        private static void SetLine(TextMesh line, string text)
        {
            line.text = text = Draw.Words(text);
            line.characterSize = (text.Length > 72 ? 0.019f : 0.024f) * 14f / line.fontSize;
        }

        // ------------------------------------------------------------------ keyboard

        private void OnTextInput(char c)
        {
            _textEventsSeen = true;
            if (_locked || _active != this) return;
            if (char.IsControl(c)) return;
            lock (_typed) _typed.Add(c);
        }

        /// <summary>Call every frame while the pad is shown.</summary>
        public void Tick()
        {
            if (_disposed) return;
            List<char> chars;
            lock (_typed) { chars = new List<char>(_typed); _typed.Clear(); }
            if (!_locked)
            {
                foreach (var c in chars) Insert(c.ToString());
#if ENABLE_INPUT_SYSTEM
                var kb = Keyboard.current;
                if (kb != null)
                {
                    if (kb.backspaceKey.wasPressedThisFrame) Backspace();
                    if (kb.deleteKey.wasPressedThisFrame || (kb.escapeKey.wasPressedThisFrame && !PhoneMode.On)) Clear();   // a phone's Back is Escape
                    if (kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame) Submit();
                    if (!_textEventsSeen && chars.Count == 0) TypeFromKeys(kb);
                }
#endif
            }
            if (_field)
            {
                bool caret = !_locked && (Time.time * 2f) % 2f < 1.2f;
                _field.text = Text + (caret ? "|" : "");
                // Long answers shrink to stay inside the box.
                float h = _text.Length > 44 ? 0.02f : _text.Length > 30 ? 0.026f : 0.036f;
                _field.characterSize = h * 14f / _field.fontSize;
            }
        }

#if ENABLE_INPUT_SYSTEM
        /// <summary>
        /// Fallback for platforms that send key presses but no text events (some injected or remote keyboards):
        /// digits, letters and the common math symbols, read straight from the keys.
        /// </summary>
        private void TypeFromKeys(Keyboard kb)
        {
            bool shift = kb.shiftKey.isPressed;
            for (int d = 0; d <= 9; d++)
            {
                var key = kb[(Key)((int)Key.Digit1 + (d == 0 ? 9 : d - 1))];
                if (key == null || !key.wasPressedThisFrame) continue;
                if (!shift) Insert(d.ToString());
                else if (d == 6) Insert("^");
                else if (d == 8) Insert("*");
                else if (d == 9) Insert("(");
                else if (d == 0) Insert(")");
            }
            for (int i = 0; i < 26; i++)
            {
                var key = kb[(Key)((int)Key.A + i)];
                if (key != null && key.wasPressedThisFrame)
                {
                    char c = (char)('a' + i);
                    Insert((shift ? char.ToUpperInvariant(c) : c).ToString());
                }
            }
            if (kb.minusKey.wasPressedThisFrame || kb.numpadMinusKey.wasPressedThisFrame) Insert("-");
            if (kb.equalsKey.wasPressedThisFrame) Insert(shift ? "+" : "=");
            if (kb.numpadPlusKey.wasPressedThisFrame) Insert("+");
            if (kb.slashKey.wasPressedThisFrame || kb.numpadDivideKey.wasPressedThisFrame) Insert("/");
            if (kb.numpadMultiplyKey.wasPressedThisFrame) Insert("*");
            if (kb.periodKey.wasPressedThisFrame || kb.numpadPeriodKey.wasPressedThisFrame) Insert(".");
            if (kb.commaKey.wasPressedThisFrame) Insert(",");
            if (kb.spaceKey.wasPressedThisFrame) Insert(" ");
        }
#endif

        // ------------------------------------------------------------------ display

        private void Refresh()
        {
            if (_disposed) return;
            if (_readAs)
            {
                var p = _text.Length == 0 ? "Press the keys, or press Speak." : _preview(Text);
                SetLine(_readAs, p ?? "");
            }
        }

        internal static string DefaultPreview(string text)
        {
            var s = SpokenMath.Normalize(text);
            if (s.Length == 0) return "";
            var rhs = s.Contains("=") ? s.Substring(s.LastIndexOf('=') + 1) : s;
            var t = rhs.Replace(" ", "").ToLowerInvariant();
            if (t == "dne") return "Reads as: does not exist";
            if (t == "inf" || t == "+inf") return "Reads as: infinity";
            if (t == "-inf") return "Reads as: negative infinity";
            if (rhs.Contains(","))
            {
                var parts = new List<string>();
                foreach (var part in rhs.Split(','))
                {
                    if (string.IsNullOrWhiteSpace(part)) continue;
                    var p = part.Contains("=") ? part.Substring(part.LastIndexOf('=') + 1) : part;
                    if (!MathExpression.TryParse(p, out var e, out var err)) return "Can't read yet: " + err;
                    parts.Add(e.ToString());
                }
                return "Reads as: " + string.Join(", ", parts);
            }
            return MathExpression.TryParse(rhs, out var expr, out var error) ? "Reads as: " + expr : "Can't read yet: " + error;
        }

        private void RefreshActive()
        {
            PlayerInput.TextEntryActive = !_locked && !_disposed && _active == this;
            foreach (var k in _keys) if (k) k.Interactable = !_locked;
            if (_closeUp) _closeUp.enabled = !_locked;
            if (_locked && _listening) StopSpeech();
        }

        /// <summary>Removes the pad and gives the keyboard back to navigation.</summary>
        public void Dispose()
        {
            if (_disposed) return;
            _disposed = true;
#if ENABLE_INPUT_SYSTEM
            if (Keyboard.current != null) Keyboard.current.onTextInput -= OnTextInput;
#endif
            if (_listening) StopSpeech();
            if (_active == this) { _active = null; PlayerInput.TextEntryActive = false; }
            if (Root) UnityEngine.Object.Destroy(Root.gameObject);
        }
    }
}
