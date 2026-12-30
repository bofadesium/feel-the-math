using System;
using System.Text;
using System.Text.RegularExpressions;
using FeelTheMath.Core;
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
        public void Say(Prompt prompt, string plain, Vector3 from, float pitch, Action<string> show, Action then)
        {
            Hush();
            _plain = plain; _show = show; _then = then;
            _words.Clear();
            _asked = true;
            _done = _any = false;
            _waited = _lasts = 0;
            _voice.Begin(from, pitch);
            _show("...");
            _server.Ask(prompt.Who, prompt.What);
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
            text = Regex.Replace(b.ToString().Trim(), "n' ?n?t\\b", "n't");   // the small model stumbles over "haven't"
            while (text.Length > MostLetters)
            {
                int end = text.IndexOfAny(new[] { '.', '!', '?' });
                if (end < 0 || end >= text.Length - 2) break;
                text = text.Substring(end + 1).TrimStart('.', '!', '?', ' ');
            }
            return text;
        }

        // ---------------------------------------------------------------- what the language model is told

        // Written for a small model (Nemotron 3 Nano 4B): it follows examples better than rules, and loses the question when it has to
        // keep many things in mind.

        /// <summary>Who speaks and how, and what about.</summary>
        public readonly struct Prompt
        {
            public readonly string Who, What;
            public Prompt(string who, string what) { Who = who; What = what; }
        }

        private const string Student =
            "You play a friendly sixteen-year-old student who is talking to the person teaching the class. You write only the words the student says out loud: " +
            "plain everyday English, at most thirty words. You always speak to the teacher as \"you\". You have never had calculus, so you never explain anything and never answer a question yourself.\n\n" +
            "Example 1\nTeacher said: \"a fraction is like cutting a pizza into equal slices\"\nQuestion to ask: What does the bottom number tell me?\n" +
            "Student: Pizza slices, that helps! But what does the bottom number tell me?\n\n" +
            "Example 2\nTeacher said: \"um you just count them\"\nQuestion to ask: Why do the slices have to be the same size?\n" +
            "Student: You said to just count them, hmm. Why do the slices have to be the same size, though?";

        /// <summary>Exactly this.</summary>
        public static Prompt Read(string text) => new Prompt("You read text out loud. Answer with exactly the text you are given, word for word, and nothing else.", text);

        public static Prompt AskAbout(string said, string question) =>
            new Prompt(Student, $"Teacher said: \"{said}\"\nQuestion to ask: {question}\nStudent:");

        public static Prompt AskAgain(string said, string question) =>
            new Prompt(Student, "The student has asked this before and is still puzzled by what the teacher said, so they start with \"Hmm\" and ask again.\n" +
                                $"Teacher said: \"{said}\"\nQuestion to ask: {question}\nStudent:");

        public static Prompt Thank(string said, bool all) =>
            new Prompt(Student, $"Teacher said: \"{said}\"\n" + (all ? "The student understands it now, says which words of the teacher helped, and says thank you."
                : "The class is over. Some of it is still not clear to the student, who says so kindly and says thank you.") + " No question.\nStudent:");

        public void Dispose()
        {
            _show = _ => { };
            Hush();
            _ear.Cancel();
            _server.Dispose();
        }
    }
}
