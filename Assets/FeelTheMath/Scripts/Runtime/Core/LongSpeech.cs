using System;
using UnityEngine;

namespace FeelTheMath.Core
{
    /// <summary>Listens to one phrase at a time: the device's recognizer (<see cref="SpeechToText"/>), or a scripted one in the tests.</summary>
    public interface IPhraseListener
    {
        SpeechToText.State Current { get; }
        /// <summary>After an error: starting again may work.</summary>
        bool CanRetry { get; }
        void Begin(Action<string> onPartial, Action<string> onFinal, Action<string> onError, bool patient);
        void Finish();
        void Cancel();
    }

    /// <summary>
    /// Listens to a whole explanation. The device's recognizer stops at every pause, so this starts it again and joins
    /// the pieces, until the learner stops it or it fails for good. Call <see cref="Tick"/> every frame.
    /// </summary>
    public sealed class LongSpeech
    {
        private const float RetryAfter = 0.15f;
        private const int MaxSilences = 5;   // phrases in a row without a word: about half a minute

        private readonly IPhraseListener _given;
        private string _said = "", _now = "";
        private float _restartIn = -1f, _deaf;
        private int _silences;

        /// <param name="listener">For the tests; the app leaves it out and gets the device's recognizer.</param>
        public LongSpeech(IPhraseListener listener = null) { _given = listener; }

        private IPhraseListener Listener => _given ?? SpeechToText.Instance;

        public bool Listening { get; private set; }
        /// <summary>The learner has finished, but the last words may still be on their way.</summary>
        public bool Finishing { get; private set; }
        /// <summary>False while the microphone isn't open yet: what is said now would be lost.</summary>
        public bool Ready => _deaf < 0.7f;
        /// <summary>Everything said so far, with the words being said right now.</summary>
        public string Text { get; private set; } = "";
        /// <summary>Why it stopped by itself, or empty.</summary>
        public string Problem { get; private set; } = "";

        /// <summary>Starts listening; what is said goes after <paramref name="before"/>.</summary>
        public void Start(string before)
        {
            Keep(before ?? "", "");
            _silences = 0;
            _deaf = 1;
            Problem = "";
            Listening = true;
            Listen();
        }

        /// <summary>Stops listening at once. The words so far stay in <see cref="Text"/>.</summary>
        public void Stop()
        {
            if (!Listening) return;
            Keep(Text, "");
            End();
        }

        /// <summary>
        /// The learner has finished. The recognizer may still be working on the last words, so <see cref="Listening"/>
        /// stays true until they are in, two seconds at most.
        /// </summary>
        public void Finish()
        {
            if (!Listening || Finishing) return;
            if (_restartIn >= 0) { Stop(); return; }   // between two phrases: nothing is on its way
            Finishing = true;
            Listener.Finish();
        }

        public void Tick(float dt)
        {
            if (!Listening) return;
            _deaf = Listener.Current == SpeechToText.State.Listening ? 0 : _deaf + dt;
            if (_restartIn < 0) return;
            _restartIn -= dt;
            if (_restartIn < 0) Listen();
        }

        private void Listen()
        {
            _restartIn = -1f;
            Listener.Begin(partial => { if (Listening) Keep(_said, partial); },
                           final => Next(string.IsNullOrWhiteSpace(final) ? _now : final, null),
                           error => Next(_now, error), patient: true);
        }

        /// <summary>A phrase is over, for better or worse: keeps its words and listens for the next one.</summary>
        private void Next(string words, string error)
        {
            if (!Listening) return;
            _silences = string.IsNullOrWhiteSpace(words) ? _silences + 1 : 0;
            Keep(Join(_said, words), "");
            if (!Finishing)
            {
                if (_silences < MaxSilences && (error == null || Listener.CanRetry))
                {
                    _restartIn = error == null ? 0 : RetryAfter * (1 + _silences);
                    return;
                }
                Problem = (error ?? "I didn't hear anything. Press Speak and try again.").Replace("Type your answer instead.", "Use the keyboard or the ready sentences instead.");
                Debug.Log("[FeelTheMath] Stopped listening: " + Problem);
            }
            End();
        }

        private void End()
        {
            Listening = Finishing = false;
            _restartIn = -1f;
            Listener.Cancel();
        }

        private void Keep(string said, string now) { _said = said; _now = now; Text = Join(said, now); }

        private static string Join(string a, string b)
        {
            a = (a ?? "").Trim(); b = (b ?? "").Trim();
            return a.Length == 0 ? b : b.Length == 0 ? a : a + " " + b;
        }
    }
}
