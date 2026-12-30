using System;
using System.Text;
using FeelTheMath.Core;
using FeelTheMath.Learning;
using UnityEngine;

namespace FeelTheMath.Lessons.Teaching
{
    /// <summary>
    /// The spoken conversation with the class, through the <see cref="SpeechServer"/> on the learner's PC: a student answers
    /// out loud to what the learner has just said, and hears the answer to it. What to ask about is not up to the student:
    /// <see cref="Explanation"/> finds the gap and grades the answers, with or without the server.
    /// </summary>
    public sealed class ClassTalk : IDisposable
    {
        private const float Patience = 12;     // seconds until the first word
        private const int MostLetters = 190;   // that the speech bubble has room for

        private readonly SpeechServer _server;
        private readonly ServerEar _ear;
        private readonly IVoice _voice;
        private readonly StringBuilder _words = new StringBuilder();
        private Action<string> _show;
        private Action _then;
        private string _plain;
        private bool _asked, _done, _any;
        private float _waited, _lasts;

        public ClassTalk(SpeechServer server, ServerEar ear, IVoice voice)
        {
            _server = server; _ear = ear; _voice = voice;
            server.ReplyWords = Words;
            server.ReplySound = sound =>
            {
                if (!_asked) return;
                _any = true;
                _lasts += (float)sound.Length / SpeechServer.Rate;
                _voice.Add(sound);
            };
            server.ReplyDone = whole => { if (_asked) { _done = true; if (!whole && !_any) GiveUp(); } };
        }

        /// <summary>The server is there: students can talk.</summary>
        public bool Live => _server.Ready;
        /// <summary>A student is speaking, or about to.</summary>
        public bool Speaking => _asked;
        public IPhraseListener Ear => _ear;
        /// <summary>Seconds since the learner last said something; 0 while the app's own recognizer listens, which can't tell.</summary>
        public float Quiet => _ear.Remote ? _ear.Quiet : 0;

        /// <summary>Has a student speak. Should that fail, they say <paramref name="plain"/> the way they do without a server.</summary>
        /// <param name="show">Gets the words so far, each time there are more.</param>
        /// <param name="then">Called when the student has finished; not when something went wrong or the learner cut in.</param>
        public void Say(string who, string what, string plain, Vector3 from, float pitch, Action<string> show, Action then)
        {
            Hush();
            _plain = plain; _show = show; _then = then;
            _words.Clear();
            _asked = true;
            _done = _any = false;
            _waited = _lasts = 0;
            _voice.Begin(from, pitch);
            _show("...");
            _server.Ask(who, what);
        }

        /// <summary>The student stops talking. The bubble gets the plain words when theirs weren't complete.</summary>
        public void Hush()
        {
            if (!_asked) return;
            _asked = false;
            _server.Hush();
            _voice.Stop();
            if (!_done) _show(_plain);
        }

        public void Tick(float dt)
        {
            _server.Tick();
            _ear.Tick(dt);
            if (!_asked) return;
            _waited += dt;
            if (!_any) { if (_done || _waited > Patience) GiveUp(); return; }
            _lasts -= dt * 0.8f;   // a device without sound never plays anything
            if (!_done || !_voice.Silent && _lasts > -2) return;
            _asked = false;
            _voice.Stop();
            _then?.Invoke();
        }

        private void GiveUp()
        {
            _done = false;
            Hush();
            TextToSpeech.Say(_plain);
        }

        private void Words(string more)
        {
            if (!_asked) return;
            if (_words.Length > 0 && more.Length > 0 && !char.IsWhiteSpace(more[0]) && ".!?".IndexOf(_words[_words.Length - 1]) >= 0) _words.Append(' ');
            _words.Append(more);
            string text = Tidy(_words.ToString());
            if (text.Length > 0) _show(text);
        }

        /// <summary>Only what the letters on the bubble can show, and only the last sentences when there are too many.</summary>
        internal static string Tidy(string text)
        {
            var b = new StringBuilder();
            foreach (char c in text)
                if (!char.IsSurrogate(c) && c != '*' && c != '#' && c != '_' && c != '\uFE0F') b.Append(char.IsWhiteSpace(c) ? ' ' : c == '\u2019' ? '\'' : c);
            text = b.ToString().Trim();
            while (text.Length > MostLetters)
            {
                int end = text.IndexOfAny(new[] { '.', '!', '?' });
                if (end < 0 || end >= text.Length - 2) break;
                text = text.Substring(end + 1).TrimStart('.', '!', '?', ' ');
            }
            return text;
        }

        // ---------------------------------------------------------------- what the language model is told

        public static string Who(ExplainConcept concept) =>
            $"You are a student in a class, about sixteen, curious and friendly. You have never had calculus. Somebody in front of the class is explaining this to you: {concept.Question} " +
            "Your words are spoken out loud, so say one or two short sentences, at most thirty words in all, in plain everyday English. No lists, no symbols, no stage directions. " +
            "You are not the teacher: never explain the idea yourself, never give the answer to a question, and never say whether something is correct.";

        public static string Greet(string text) => $"The class is about to begin. Say exactly this, and nothing else: {text}";

        public static string AskAbout(string said, string question) =>
            $"The teacher has just said:\n\"{said}\"\n\nFirst react in a few words to something the teacher really said. Then ask this question, without answering it: {question}";

        public static string AskAgain(string said, string question) =>
            $"You asked the teacher: {question}\nThe teacher answered:\n\"{said}\"\n\nThat didn't make it clear to you. Say in a few words what still puzzles you about that answer. Then ask the same question again in other words, without answering it.";

        public static string Thank(string said, bool all) =>
            $"The teacher has just said:\n\"{said}\"\n\n" + (all ? "Now you get it. Say so, name one thing the teacher said that helped you, and thank them."
                : "Some of it still isn't clear to you, but the class is over. Say so kindly and thank them.") + " Don't ask anything.";

        public void Dispose()
        {
            _show = _ => { };
            Hush();
            _ear.Cancel();
            _server.Dispose();
        }
    }
}
