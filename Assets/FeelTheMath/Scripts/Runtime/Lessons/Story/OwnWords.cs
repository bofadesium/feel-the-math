using System;
using System.Collections.Generic;
using FeelTheMath.Core;
using FeelTheMath.Lessons.Teaching;

namespace FeelTheMath.Lessons.Story
{
    /// <summary>
    /// An answer in the learner's own words, spoken or typed at the lectern. It runs the microphone, the keyboard on the
    /// lectern and a real one, and keeps the text. The exam that asked gets it through <see cref="Done"/>.
    /// </summary>
    internal sealed class OwnWords : IDisposable
    {
        private const string OneMoment = "One moment...";
        private static readonly string[] FirstWords = { "it", "the", "you", "a", "is" };
        private static readonly (int, int, bool)[] NoMarks = new (int, int, bool)[0];

        private readonly Lectern _lectern;
        private readonly LongSpeech _speech = new LongSpeech();
        private readonly TypedText _typed = new TypedText();
        private readonly IReadOnlyList<string> _dictionary;
        private bool _wasListening, _micReady, _finishing, _caret;
        private bool _spoken;   // the last word was spoken, not typed

        public string Text { get; private set; } = "";
        /// <summary>The learner begins to answer.</summary>
        public Action Began;
        /// <summary>The learner has finished, and the last spoken words are in.</summary>
        public Action Done;

        /// <param name="dictionary">Words to suggest while typing, the most common ones first.</param>
        public OwnWords(Lectern lectern, IReadOnlyList<string> dictionary)
        {
            _lectern = lectern;
            _dictionary = dictionary;
            lectern.OnWay = Choose;
            lectern.OnKey = PressKey;
            lectern.OnWord = PressWord;
        }

        /// <summary>Clears the lectern for the next answer.</summary>
        public void Next()
        {
            StopSpeech();
            _typed.Apply("", false, out _);   // keys pressed while there was nothing to type
            Text = "";
            _spoken = false;
            _lectern.Status = _lectern.Hint = "";
            _lectern.OfferOtherWays = false;
            Refresh();
        }

        /// <summary>"Answer" was pressed. The recognizer may still be working on the last words; <see cref="Tick"/> goes on once they are in.</summary>
        public void Finish()
        {
            if (!_speech.Listening) { Done(); return; }
            _finishing = true;
            Wait();
            _speech.Finish();
        }

        private void Wait()
        {
            _lectern.Status = OneMoment;
            if (_lectern.Current == Lectern.Way.Keys) _lectern.Hint = OneMoment;   // that page has no room for the status
        }

        // ---------------------------------------------------------------- speaking

        private void Choose(Lectern.Way way)
        {
            bool stop = _speech.Listening && !_speech.Finishing;
            _finishing = false;
            _lectern.Show(way);
            _lectern.OfferOtherWays = false;
            _lectern.Status = _lectern.Hint = "";
            PlayerInput.TextEntryActive = way == Lectern.Way.Keys;
            if (way == Lectern.Way.Keys) _typed.Open();
            if (stop)
            {
                _lectern.Listening = false;
                Wait();
                _speech.Finish();   // the last words are still coming
            }
            else if (way == Lectern.Way.Speak)
            {
                StopSpeech();
                Began();
                TextToSpeech.Hush();   // or the microphone hears the student's question
                _speech.Start(Text);
                _lectern.Listening = _wasListening = true;
                _micReady = false;
                _lectern.Status = OneMoment;
            }
            Refresh();
        }

        private void StopSpeech()
        {
            _wasListening = _finishing = false;
            if (_speech.Listening) { _speech.Stop(); Text = _speech.Text; }
            _lectern.Listening = false;
        }

        private void SpeechEnded()
        {
            bool finish = _finishing, silent = Text.Trim().Length == 0;
            StopSpeech();
            _lectern.Hint = "";
            _lectern.Status = _speech.Problem.Replace(" or the ready sentences", "");
            if (finish && !silent) { Done(); return; }
            if (silent && _speech.Problem.Length == 0) _lectern.Status = "No words came in. Press Speak and try again, or use the keyboard.";
            _lectern.OfferOtherWays = silent;
            Refresh();
        }

        // ---------------------------------------------------------------- typing

        /// <summary>The learner goes on by hand: the words that came in so far stay, and a new one follows.</summary>
        private void GoOnByHand()
        {
            StopSpeech();
            if (_spoken && Text.Length > 0) Text = Text.TrimEnd() + " ";
            _spoken = false;
        }

        private void PressKey(string key)
        {
            GoOnByHand();
            string t = Text;
            if (key == "clear") t = "";
            else if (key == "back") { if (t.Length > 0) t = t.Substring(0, t.Length - 1); }
            else if (key == "word") t = t.TrimEnd().Substring(0, t.TrimEnd().LastIndexOf(' ') + 1);
            else if (!(key == " " && (t.Length == 0 || t.EndsWith(" ", StringComparison.Ordinal)))) t += key;
            Typed(t);
        }

        private void PressWord(string word)
        {
            GoOnByHand();
            Typed(Text.Substring(0, Text.LastIndexOf(' ') + 1) + word + " ");
        }

        private void Typed(string text)
        {
            Text = text;
            Began();
            Refresh();
        }

        private IReadOnlyList<string> Suggestions()
        {
            string start = Text.Substring(Text.LastIndexOf(' ') + 1).ToLowerInvariant();
            if (start.Length == 0) return FirstWords;
            var found = new List<string>();
            foreach (var w in _dictionary)
            {
                if (w.Length <= start.Length || !w.StartsWith(start, StringComparison.Ordinal)) continue;
                found.Add(w);
                if (found.Count == 5) break;
            }
            return found;
        }

        // ---------------------------------------------------------------- every frame

        /// <param name="time">For the line that blinks where the next letter goes.</param>
        public void Tick(float time, float dt)
        {
            _speech.Tick(dt);
            if (_wasListening)
            {
                if (_speech.Text != Text) { Text = _speech.Text; _spoken = true; Refresh(); }
                if (!_speech.Listening) { SpeechEnded(); return; }
                if (!_speech.Finishing && _speech.Ready != _micReady)
                {
                    _micReady = _speech.Ready;
                    _lectern.Status = _micReady ? "Listening. Pauses are fine. Press Answer when you're done." : OneMoment;
                }
            }
            bool typing = _lectern.Current == Lectern.Way.Keys;
            if (typing && _spoken && !_wasListening) { GoOnByHand(); Refresh(); }
            string before = Text, typed = _typed.Apply(before, typing, out bool enter);
            if (typed != before)
            {
                GoOnByHand();
                Typed(typed.StartsWith(before, StringComparison.Ordinal) ? Text + typed.Substring(before.Length) : typed);
            }
            if (typing && enter) { Finish(); return; }
            bool caret = typing && time * 2f % 2f < 1.2f;
            if (caret != _caret) _lectern.Caret(_caret = caret);
        }

        private void Refresh()
        {
            _lectern.Write(Text, NoMarks);
            _lectern.Caret(_caret && _lectern.Current == Lectern.Way.Keys);
            if (_lectern.Current == Lectern.Way.Keys) _lectern.Suggest(Suggestions());
            bool words = Text.Trim().Length > 0;
            _lectern.Done(words || _speech.Listening ? "Answer" : "I don't know", true, words);
        }

        public void Dispose()
        {
            StopSpeech();
            _typed.Dispose();
            PlayerInput.TextEntryActive = false;
        }
    }
}
