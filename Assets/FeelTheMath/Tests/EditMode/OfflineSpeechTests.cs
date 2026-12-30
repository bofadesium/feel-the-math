using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Threading;
using FeelTheMath.Core;
using NUnit.Framework;

namespace FeelTheMath.Tests
{
    /// <summary>The app's own speech recognizer, with a scripted ear in place of the real one, which only runs on the headset.</summary>
    public class OfflineSpeechTests
    {
        /// <summary>Every piece of sound is one word, its first sample; 0 is silence and ends the phrase.</summary>
        private sealed class Ear : IEar
        {
            private readonly List<int> _words = new List<int>(), _threads;
            private readonly Action _closed;
            public Ear(List<int> threads, Action closed) { _threads = threads; _closed = closed; Here(); }
            private void Here() { lock (_threads) _threads.Add(Thread.CurrentThread.ManagedThreadId); }
            private string Words() { Here(); return string.Join(" ", _words); }
            public bool Hear(short[] sound, int count) { Here(); if (sound[0] != 0) _words.Add(sound[0]); return sound[0] == 0; }
            public string Phrase() { string p = Words(); _words.Clear(); return p; }
            public string SoFar() => Words();
            public string Rest() => Phrase();
            public void Dispose() { Here(); _closed(); }
        }

        private readonly List<int> _threads = new List<int>();
        private readonly List<bool> _opened = new List<bool>();
        private readonly ManualResetEventSlim _loaded = new ManualResetEventSlim(true);
        private int _open, _unloaded;
        private bool _breaks;
        private OfflineSpeech _speech;

        [SetUp]
        public void SetUp()
        {
            _threads.Clear(); _opened.Clear(); _loaded.Set();
            _open = _unloaded = 0;
            _breaks = false;
            _speech = new OfflineSpeech(maths =>
            {
                _loaded.Wait();
                if (_breaks) throw new InvalidOperationException("no model");
                lock (_opened) _opened.Add(maths);
                Interlocked.Increment(ref _open);
                return new Ear(_threads, () => Interlocked.Decrement(ref _open));
            }, () => Interlocked.Increment(ref _unloaded));
        }

        [TearDown]
        public void TearDown()
        {
            _loaded.Set();
            _speech.Dispose();
            Assert.IsTrue(_speech.WaitUntilGone(5000), "Its last work would count in the next test");
        }

        private void Say(params int[] samples) { foreach (int s in samples) _speech.Hear(new[] { s / 32768f, 0 }, 2); }

        /// <summary>Waits for what comes next. Nothing takes longer than a moment here.</summary>
        private string Next()
        {
            for (int i = 0; i < 500; i++)
            {
                var news = _speech.Next(out string text);
                if (news != OfflineSpeech.News.Nothing) return news + ": " + text;
                Thread.Sleep(10);
            }
            return "nothing";
        }

        private static void Soon(Func<bool> what, string message)
        {
            bool so = what();   // asked again, it could be different: the other thread goes on
            for (int i = 0; i < 500 && !so; i++) { Thread.Sleep(10); so = what(); }
            Assert.IsTrue(so, message);
        }

        [Test]
        public void ItReportsWordsPhrasesAndTheEnd()
        {
            _speech.Listen(maths: false);
            Say(1, 2, 0, 0, 3);
            CollectionAssert.AreEqual(new[] { "Words: 1", "Words: 1 2", "Phrase: 1 2", "Phrase: ", "Words: 3" }, new[] { Next(), Next(), Next(), Next(), Next() });
            Say(4);
            _speech.Finish();
            CollectionAssert.AreEqual(new[] { "Words: 3 4", "End: 3 4" }, new[] { Next(), Next() });
            Soon(() => _open == 0, "The ear is closed at the end");
        }

        [Test]
        public void TheEndBringsAllPhrasesThatWereStillOnTheirWay()
        {
            _loaded.Reset();
            _speech.Listen(maths: false);
            Say(0, 1, 2, 0, 3);
            _speech.Finish();
            _loaded.Set();
            string last = "";
            for (int i = 0; i < 20 && !last.StartsWith("End"); i++)
            {
                last = Next();
                StringAssert.DoesNotStartWith("Phrase", last, "A phrase would be taken for the end");
            }
            Assert.AreEqual("End: 1 2 3", last);

            _speech.Listen(maths: false);
            Say(4, 0);
            CollectionAssert.AreEqual(new[] { "Words: 4", "Phrase: 4" }, new[] { Next(), Next() }, "The next talk starts afresh");
        }

        [Test]
        public void WhatIsSaidWhileItLoadsIsNotLost()
        {
            _loaded.Reset();
            _speech.Listen(maths: true);
            Say(5, 6);
            _speech.Finish();
            Thread.Sleep(30);
            Assert.AreEqual(OfflineSpeech.News.Nothing, _speech.Next(out _));
            _loaded.Set();
            CollectionAssert.AreEqual(new[] { "Words: 5", "Words: 5 6", "End: 5 6" }, new[] { Next(), Next(), Next() });
            CollectionAssert.AreEqual(new[] { true }, _opened, "For an answer in maths");
        }

        [Test]
        public void NothingOfAnEarlierTalkComesThrough()
        {
            _loaded.Reset();
            _speech.Listen(maths: false);
            Say(1, 2);
            _speech.Drop();
            _speech.Listen(maths: false);
            Say(7);
            _loaded.Set();
            Assert.AreEqual("Words: 7", Next());
            _speech.Drop();
            Soon(() => _open == 0, "Dropped: the ear is closed");
            Assert.AreEqual(OfflineSpeech.News.Nothing, _speech.Next(out _));
        }

        [Test]
        public void EverythingHappensOnOneThread()   // the library crashes on two calls at once
        {
            _speech.Prepare();
            for (int i = 0; i < 20; i++)
            {
                _speech.Listen(maths: i % 2 == 0);
                Say(1, 2, 0);
                if (i % 3 == 0) _speech.Drop(); else _speech.Finish();
                _speech.Unload();
            }
            Soon(() => _open == 0 && _opened.Count > 0, "All ears are closed");
            _speech.Listen(maths: false);
            Say(3);
            Assert.AreEqual("Words: 3", Next(), "It still listens");
            lock (_threads)
            {
                Assert.AreEqual(1, _threads.Distinct().Count());
                Assert.AreNotEqual(Thread.CurrentThread.ManagedThreadId, _threads[0]);
            }
        }

        [Test]
        public void ItSaysWhenItCannotWork()
        {
            _breaks = true;
            Assert.IsNull(_speech.Problem);
            _speech.Prepare();
            Soon(() => _speech.Problem != null, "The problem is known");
            StringAssert.Contains("no model", _speech.Problem);
            _speech.Listen(maths: false);
            Say(1);
            _speech.Finish();
            Assert.AreEqual(OfflineSpeech.News.Nothing, _speech.Next(out _));
        }

        [Test]
        public void MemoryIsOnlyGivenBackWhenNobodySpeaks()
        {
            _speech.Listen(maths: false);
            Say(1);
            _speech.Unload();
            Say(2);
            Assert.AreEqual("Words: 1", Next());
            Assert.AreEqual("Words: 1 2", Next());
            Assert.AreEqual(0, _unloaded);
            _speech.Drop();
            Soon(() => _open == 0, "Dropped");
            _speech.Unload();
            Soon(() => _unloaded == 1, "Unloaded");
        }

        [Test]
        public void TheNextOneCanWaitUntilItIsGone()   // both would use the same model
        {
            bool freed = false;
            var first = new OfflineSpeech(maths => new Ear(_threads, () => { }), () => { Thread.Sleep(200); freed = true; });
            Assert.IsTrue(first.WaitUntilGone(0), "It has never done anything");
            first.Listen(true);
            Assert.IsFalse(first.WaitUntilGone(50), "It listens");
            first.Dispose();
            Assert.IsTrue(first.WaitUntilGone(5000));
            Assert.IsTrue(freed);
        }

        [Test]
        public void LoudSoundIsCutOffNotTurnedRound()
        {
            _speech.Listen(maths: false);
            Say(40000, -40000);
            _speech.Finish();
            Next(); Next();
            Assert.AreEqual("End: 32767 -32768", Next());
        }

        // ---------------------------------------------------------------- unpacking the model

        private string _home, _package;

        private void Package(params (string path, string text)[] files)
        {
            _home = Path.Combine(Path.GetTempPath(), "ftm-speech-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(_home);
            _package = Path.Combine(_home, "app.apk");
            var model = new MemoryStream();
            using (var zip = new ZipArchive(model, ZipArchiveMode.Create, true))
                foreach (var (path, text) in files)
                    using (var w = new StreamWriter(zip.CreateEntry(path).Open())) w.Write(text);
            using (var zip = ZipFile.Open(_package, ZipArchiveMode.Create))
            using (var to = zip.CreateEntry("assets/model.zip", CompressionLevel.NoCompression).Open())
                to.Write(model.ToArray(), 0, (int)model.Length);
        }

        private string Unpack(string entry = "assets/model.zip") => SpeechModelFiles.Unpack(_package, entry, _home);

        [Test]
        public void TheModelIsUnpackedOnce()
        {
            Package((SpeechModelFiles.Name + "/am/final.mdl", "sounds"), (SpeechModelFiles.Name + "/README", "hello"));
            try
            {
                string folder = Unpack(), sounds = Path.Combine(folder, "am", "final.mdl");
                Assert.AreEqual("sounds", File.ReadAllText(sounds));
                Assert.AreEqual("hello", File.ReadAllText(Path.Combine(folder, "README")));
                Assert.IsFalse(File.Exists(folder + ".zip"), "The copy of the zip file is gone");
                File.WriteAllText(sounds, "still here");
                Assert.AreEqual(folder, Unpack());
                Assert.AreEqual("still here", File.ReadAllText(sounds), "The second time it is only found");
                File.Delete(Path.Combine(folder, "complete"));   // as if the app had been closed halfway
                Unpack();
                Assert.AreEqual("sounds", File.ReadAllText(sounds));
            }
            finally { Directory.Delete(_home, true); }
        }

        [Test]
        public void HalfAModelIsNeverLeftBehind()
        {
            Package((SpeechModelFiles.Name + "/README", "hello"), ("elsewhere/README", "not here"));
            try
            {
                Assert.Throws<InvalidDataException>(() => Unpack(), "Files outside of the model's folder are refused");
                Assert.IsFalse(File.Exists(Path.Combine(_home, "elsewhere", "README")));
                Assert.Throws<FileNotFoundException>(() => Unpack("assets/other.zip"));
                CollectionAssert.AreEqual(new[] { _package }, Directory.GetFileSystemEntries(_home));
            }
            finally { Directory.Delete(_home, true); }
        }
    }
}
