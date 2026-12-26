using System;
using System.Collections.Generic;
using System.Threading;

namespace FeelTheMath.Core
{
    /// <summary>Turns sound into words, phrase by phrase: <see cref="VoskEar"/>, or a scripted one in the tests. It is only used from one thread.</summary>
    public interface IEar : IDisposable
    {
        /// <summary>Takes the next piece of sound. True when a phrase is over; <see cref="Phrase"/> then has its words, or none after a long silence.</summary>
        bool Hear(short[] sound, int count);
        string Phrase();
        /// <summary>The words so far of the phrase that is being spoken.</summary>
        string SoFar();
        /// <summary>No more sound will come: the words that were still on their way.</summary>
        string Rest();
    }

    /// <summary>
    /// The app's own speech recognizer. It works without a network and without a speech service on the device, and no sound
    /// leaves the headset. Loading takes a moment and listening takes a good part of a processor core, so all of it happens on
    /// a thread of its own; the main thread hands over the sound and picks up what is <see cref="News"/>. What is said while
    /// it still loads is kept and worked through afterwards.
    /// </summary>
    public sealed class OfflineSpeech : IDisposable
    {
        /// <summary>Samples a second, one channel.</summary>
        public const int Rate = 16000;

        public enum News { Nothing, Words, Phrase, End }

        /// <summary>Opens an ear for answers in maths, or for anything. The first time it loads what it needs, which is slow.</summary>
        public delegate IEar Open(bool maths);

        private readonly Open _open;
        private readonly Action _unload;
        private readonly Queue<Action> _work = new Queue<Action>();
        private readonly Queue<(int session, News news, string text)> _news = new Queue<(int, News, string)>();
        private readonly Stack<short[]> _used = new Stack<short[]>();
        private Thread _thread;
        private volatile int _session;     // work and news of an earlier one are dropped
        private volatile bool _closed;
        private volatile string _problem;
        private IEar _ear;                 // only the thread touches these two
        private string _said;
        private int _ending;               // the session that Finish was called for,
        private string _before = "";       // and its phrases since then

        /// <param name="unload">Frees what <paramref name="open"/> has loaded. It is called on the same thread, when no ear is open.</param>
        public OfflineSpeech(Open open, Action unload = null) { _open = open; _unload = unload; }

        /// <summary>Null, or why it failed. Then nothing more will come from it.</summary>
        public string Problem => _problem;

        /// <summary>Loads everything now, so that listening can start at once later on.</summary>
        public void Prepare() => Do(_session, () => { if (_ear == null) _open(false).Dispose(); });

        /// <summary>From now on it listens for something new.</summary>
        public void Listen(bool maths)
        {
            int session = ++_session;
            Do(session, () => { CloseEar(); _ear = _open(maths); _said = ""; });
        }

        /// <summary>The next piece of sound from the microphone, from -1 to 1.</summary>
        public void Hear(float[] sound, int count)
        {
            int session = _session;
            short[] piece = null;
            lock (_used) if (_used.Count > 0) piece = _used.Pop();
            if (piece == null || piece.Length < count) piece = new short[Math.Max(count, Rate / 10)];
            for (int i = 0; i < count; i++) piece[i] = (short)Math.Max(-32768, Math.Min(32767, sound[i] * 32768f));
            Do(session, () =>
            {
                if (_ear.Hear(piece, count)) { Tell(session, News.Phrase, _ear.Phrase()); _said = ""; }
                else
                {
                    string now = _ear.SoFar();
                    if (now != _said) Tell(session, News.Words, _said = now);
                }
                lock (_used) _used.Push(piece);
            });
        }

        /// <summary>
        /// No more sound will come. <see cref="News.End"/> brings everything that is still on its way, when all the sound is
        /// worked through. That can be several phrases, for example if it was still loading; none of them is reported before.
        /// </summary>
        public void Finish()
        {
            int session = _session;
            if (_ending != session) _before = "";
            _ending = session;
            Do(session, () => { string rest = _ear.Rest(); CloseEar(); Tell(session, News.End, rest); });
        }

        /// <summary>Stops listening. What was said is forgotten.</summary>
        public void Drop()
        {
            _session++;
            Do(_session, CloseEar);
        }

        /// <summary>Gives the memory back until it is needed again. Nothing happens while it listens.</summary>
        public void Unload() => Do(_session, () => { if (_ear == null) _unload?.Invoke(); });

        /// <summary>The oldest thing that happened since the last call, or <see cref="News.Nothing"/>.</summary>
        public News Next(out string text)
        {
            lock (_news)
                while (_news.Count > 0)
                {
                    var (session, news, words) = _news.Dequeue();
                    if (session != _session) continue;
                    text = words;
                    if (session != _ending) return news;
                    text = (_before + " " + words).Trim();
                    if (news != News.Phrase) return news;
                    _before = text;
                    return News.Words;
                }
            text = "";
            return News.Nothing;
        }

        /// <summary>After <see cref="Dispose"/>: waits until everything is freed. True when it is.</summary>
        public bool WaitUntilGone(int milliseconds) => _thread == null || _thread.Join(milliseconds);

        public void Dispose()
        {
            _session++;
            lock (_work)
            {
                _work.Clear();
                _work.Enqueue(() => { CloseEar(); _unload?.Invoke(); });
                _closed = true;
                Monitor.Pulse(_work);
            }
        }

        // ------------------------------------------------------------------ the thread

        private void Do(int session, Action what)
        {
            lock (_work)
            {
                if (_closed || _problem != null) return;
                _work.Enqueue(() => { if (session == _session) what(); });
                Monitor.Pulse(_work);
                if (_thread != null) return;
                _thread = new Thread(Work) { IsBackground = true, Name = "Speech", Priority = ThreadPriority.BelowNormal };
                _thread.Start();
            }
        }

        private void Work()
        {
            while (true)
            {
                Action next;
                lock (_work)
                {
                    while (_work.Count == 0)
                    {
                        if (_closed) return;
                        Monitor.Wait(_work);
                    }
                    next = _work.Dequeue();
                }
                try { next(); }
                catch (Exception e) { lock (_work) { _problem = e.GetType().Name + ": " + e.Message; _work.Clear(); } }
            }
        }

        private void Tell(int session, News news, string text) { lock (_news) _news.Enqueue((session, news, text ?? "")); }

        private void CloseEar()
        {
            _ear?.Dispose();
            _ear = null;
        }
    }
}
