using System;
using System.Collections.Generic;
using UnityEngine;
#if UNITY_ANDROID && !UNITY_EDITOR
using UnityEngine.Android;
#endif

namespace FeelTheMath.Core
{
    /// <summary>Hands over what the microphone hears.</summary>
    public interface ISoundSource
    {
        /// <summary>Why it can't record, or null.</summary>
        string Problem { get; }
        void Open();
        void Close();
        /// <summary>Fills the piece with the next bit of sound. False while there isn't that much yet.</summary>
        bool Read(float[] piece);
    }

    /// <summary>
    /// Listens through the <see cref="SpeechServer"/> while that is there, and through the app's own recognizer when it
    /// isn't. Should the server go away in the middle of an explanation, <see cref="LongSpeech"/> starts the next phrase
    /// and this hands it to the other one: the words so far stay.
    /// </summary>
    public sealed class ServerEar : IPhraseListener
    {
        private const float FinishWait = 8, SilentWait = 40, JustNow = 1f;

        private readonly SpeechServer _server;
        private readonly ISoundSource _mic;
        private readonly Func<IPhraseListener> _own;
        private readonly Queue<string> _phrases = new Queue<string>();   // that came while nobody asked for one
        private readonly float[] _piece = new float[SpeechServer.Rate / 10];
        private Action<string> _onPartial, _onFinal, _onError;
        private string _now = "";
        private bool _speaking, _writing;   // the learner speaks; the server still writes it down
        private bool _recording, _finishing;
        private float _finishingFor, _idle;
        private SpeechToText.State _state = SpeechToText.State.Idle;
        private bool _canRetry;

        /// <param name="mic">For the tests, like <paramref name="own"/>; the app leaves them out.</param>
        public ServerEar(SpeechServer server, ISoundSource mic = null, Func<IPhraseListener> own = null)
        {
            _server = server;
            _mic = mic ?? new RoomMicrophone();
            _own = own ?? (() => SpeechToText.Instance);
            server.SpeechStarted = () => { _speaking = true; Quiet = 0; };
            server.SpeechStopped = () => { _speaking = false; _writing = true; Quiet = 0; };
            server.Words = words => { if (!_recording && !_finishing) return; _now += words; Quiet = 0; _onPartial?.Invoke(_now); };
            server.Phrase = text => { _writing = false; _now = ""; Quiet = 0; if (_recording || _finishing) _phrases.Enqueue(text); };
        }

        /// <summary>The server listens, not the app's own recognizer.</summary>
        public bool Remote { get; private set; }
        /// <summary>Seconds since the learner last spoke, or 0 while they do.</summary>
        public float Quiet { get; private set; }

        public SpeechToText.State Current => Remote ? _state : _own().Current;
        public bool CanRetry => Remote ? _canRetry : _own().CanRetry;

        public void Begin(Action<string> onPartial, Action<string> onFinal, Action<string> onError, bool patient)
        {
            bool remote = _server.Ready;
            if (remote && !Remote) _own().Cancel();
            if (!remote) { CloseMic(); Remote = false; _own().Begin(onPartial, onFinal, onError, patient); return; }
            Remote = true;
            _onPartial = onPartial; _onFinal = onFinal; _onError = onError;
            _finishing = false;
            _idle = 0;
            if (_recording) { _state = SpeechToText.State.Listening; return; }   // between two phrases it goes on
            _phrases.Clear();
            _now = "";
            _speaking = _writing = false;
            Quiet = 0;
            _state = SpeechToText.State.Starting;
            _recording = true;
            _mic.Open();
        }

        /// <summary>The learner is done. The server hears a moment of silence, so that it knows, and the last words still come.</summary>
        public void Finish()
        {
            if (!Remote) { _own().Finish(); return; }
            if (_state == SpeechToText.State.Idle || _finishing) return;
            while (_mic.Read(_piece)) _server.Hear(_piece, _piece.Length);
            bool nothingMore = !_speaking && !_writing && Quiet > JustNow;
            CloseMic();
            _finishing = true;
            _finishingFor = 0;
            Array.Clear(_piece, 0, _piece.Length);
            if (nothingMore) _finishingFor = FinishWait;
            else for (int i = 0; i < 12; i++) _server.Hear(_piece, _piece.Length);
        }

        public void Cancel()
        {
            if (!Remote) { _own().Cancel(); return; }
            CloseMic();
            _phrases.Clear();
            End();
        }

        /// <summary>Call it every frame.</summary>
        public void Tick(float dt)
        {
            if (!Remote || !_recording && !_finishing) return;
            if (!_server.Ready)
            {
                CloseMic();
                Fail("I lost the connection to your PC. Press Speak to go on.", canRetry: true);
                return;
            }
            if (_recording)
            {
                if (_mic.Problem != null) { string why = _mic.Problem; CloseMic(); Fail(why, canRetry: false); return; }
                while (_mic.Read(_piece))
                {
                    _server.Hear(_piece, _piece.Length);
                    if (_state == SpeechToText.State.Starting) _state = SpeechToText.State.Listening;
                }
            }
            if (!_speaking && !_writing) Quiet += dt;
            if (_state == SpeechToText.State.Idle)
            {
                _idle += dt;
                if (_idle > 1) CloseMic();   // the next phrase follows at once; else nobody wants to know, and the microphone must not stay on
                return;
            }
            if (_phrases.Count > 0 && !(_finishing && (_speaking || _writing)))
            {
                string text = string.Join(" ", _phrases).Trim();
                _phrases.Clear();
                if (text.Length > 0 || _finishing) Final(text);
                return;
            }
            if (_finishing)
            {
                _finishingFor += dt;
                if (_finishingFor > (_speaking || _writing ? FinishWait : JustNow)) Final(_now);
            }
            else if (Quiet > SilentWait) { CloseMic(); Fail("I didn't hear anything. Press Speak and try again.", canRetry: false); }
        }

        private void Final(string text)
        {
            var tell = _onFinal;
            Debug.Log($"[FeelTheMath] Speech server heard: \"{text}\"");
            _finishing = false;
            _now = "";
            End();
            tell?.Invoke(text);
        }

        private void Fail(string message, bool canRetry)
        {
            var tell = _onError;
            _canRetry = canRetry;
            _finishing = false;
            End();
            tell?.Invoke(message);
        }

        private void End()
        {
            _onPartial = _onFinal = _onError = null;
            _state = SpeechToText.State.Idle;
            _idle = 0;
        }

        private void CloseMic()
        {
            if (!_recording) return;
            _recording = false;
            _mic.Close();
        }
    }

    /// <summary>The device's microphone. On the headset it asks for the permission first.</summary>
    internal sealed class RoomMicrophone : ISoundSource
    {
        private AudioClip _sound;   // going round and round; null while it is off
        private int _read;
        private bool _open;
        private volatile string _problem;

        public string Problem => _problem;

        public void Open()
        {
            _problem = null;
            _open = true;
#if UNITY_ANDROID && !UNITY_EDITOR
            if (!Permission.HasUserAuthorizedPermission(Permission.Microphone))
            {
                const string why = "I can't hear you without the microphone. Use the keyboard or the ready sentences instead.";
                var answer = new PermissionCallbacks();
                answer.PermissionDenied += _ => _problem = why;
                answer.PermissionDeniedAndDontAskAgain += _ => _problem = why;
                answer.PermissionRequestDismissed += _ => _problem = why;
                Permission.RequestUserPermission(Permission.Microphone, answer);   // Read starts it once it is granted
            }
#endif
        }

        private bool Start()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            if (!Permission.HasUserAuthorizedPermission(Permission.Microphone)) return false;
#endif
            _read = 0;
            _sound = Microphone.devices.Length > 0 ? Microphone.Start(null, true, 4, SpeechServer.Rate) : null;
            if (_sound == null) _problem = "The microphone couldn't record. Use the keyboard or the ready sentences instead.";
            return _sound != null;
        }

        public bool Read(float[] piece)
        {
            if (!_open || _problem != null || _sound == null && !Start()) return false;
            int size = _sound.samples;
            if ((Microphone.GetPosition(null) - _read + size) % size < piece.Length) return false;
            _sound.GetData(piece, _read);
            _read = (_read + piece.Length) % size;
            return true;
        }

        public void Close()
        {
            _open = false;
            if (_sound == null) return;
            Microphone.End(null);
            UnityEngine.Object.Destroy(_sound);
            _sound = null;
        }
    }
}
