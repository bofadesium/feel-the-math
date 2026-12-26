using System;
using System.Text;
using FeelTheMath.Core;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace FeelTheMath.Lessons.Teaching
{
    /// <summary>
    /// What is typed on a real keyboard, when there is one: a Bluetooth keyboard on the headset, or the PC's in the Editor.
    /// The keyboard on the lectern does not need it.
    /// </summary>
    internal sealed class TypedText : IDisposable
    {
        private readonly StringBuilder _typed = new StringBuilder();
        private bool _sendsText, _opening;
#if ENABLE_INPUT_SYSTEM
        private Keyboard _keyboard;   // the one whose text comes in; another may become the current one
#endif

        public TypedText()
        {
#if ENABLE_INPUT_SYSTEM
            ListenTo(Keyboard.current);
#endif
        }

        public void Dispose()
        {
#if ENABLE_INPUT_SYSTEM
            ListenTo(null);
#endif
        }

#if ENABLE_INPUT_SYSTEM
        private void ListenTo(Keyboard keyboard)
        {
            if (_keyboard != null) _keyboard.onTextInput -= Add;
            _keyboard = keyboard;
            _sendsText = false;
            if (_keyboard != null) _keyboard.onTextInput += Add;
        }
#endif

        private void Add(char c)
        {
            _sendsText = true;
            if (!char.IsControl(c) && c != '<' && c != '>') lock (_typed) _typed.Append(c);
        }

        /// <summary>Typing starts here. On a PC, T and F are the trigger: the key that got the learner here isn't text, however long it is held.</summary>
        public void Open() => _opening = true;

        /// <summary>The text after the keys pressed since the last call. Keys pressed while <paramref name="use"/> is false are dropped.</summary>
        public string Apply(string text, bool use, out bool enter)
        {
            enter = false;
            string added;
            lock (_typed) { added = _typed.ToString(); _typed.Clear(); }
#if ENABLE_INPUT_SYSTEM
            var k = Keyboard.current;
            if (k != null && k != _keyboard) ListenTo(k);
#endif
            if (!use) return text;
#if ENABLE_INPUT_SYSTEM
            if (k == null) return text + added;
            if (_opening)
            {
                _opening = k.anyKey.isPressed || k.anyKey.wasPressedThisFrame;
                return text;
            }
            if (k.backspaceKey.wasPressedThisFrame && text.Length > 0) text = text.Substring(0, text.Length - 1);
            enter = k.enterKey.wasPressedThisFrame || k.numpadEnterKey.wasPressedThisFrame;
            if (!_sendsText)
            {
                // Some injected or remote keyboards send keys but no text.
                for (int i = 0; i < 26; i++) if (k[(Key)((int)Key.A + i)].wasPressedThisFrame) added += (char)('a' + i);
                if (k.spaceKey.wasPressedThisFrame) added += " ";
                if (k.quoteKey.wasPressedThisFrame) added += "'";
                if (k.commaKey.wasPressedThisFrame) added += ",";
                if (k.periodKey.wasPressedThisFrame) added += ".";
            }
#endif
            return text + added;
        }
    }
}
