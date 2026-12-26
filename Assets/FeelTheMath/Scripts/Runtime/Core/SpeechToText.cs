using System;
using System.Collections.Generic;
using UnityEngine;
#if UNITY_ANDROID && !UNITY_EDITOR
using UnityEngine.Android;
#endif
#if UNITY_EDITOR_WIN || UNITY_STANDALONE_WIN
using UnityEngine.Windows.Speech;
#endif

namespace FeelTheMath.Core
{
    /// <summary>
    /// Speech-to-text for answers and explanations, in English. On the headset it uses the recognizer that comes with the
    /// app (<see cref="OfflineSpeech"/>), which only needs the microphone; should that fail to start, it uses the device's own,
    /// if there is one. In the Windows Editor it uses Windows dictation. Where nothing works, <see cref="Begin"/> reports that
    /// speech isn't available so the learner types instead. Callbacks always arrive on Unity's main thread.
    /// </summary>
    public sealed class SpeechToText : MonoBehaviour, IPhraseListener
    {
        public enum State { Idle, Starting, Listening, Processing }

        // Seconds without a word from the speech service. Some never answer, and some stop halfway without saying so.
        private const float StartWait = 6, SilentWait = 45, ResultWait = 8, FinishWait = 2;
        // The app's own always comes to an end. It may have to work through some sound first, on a slow PC with the emulator for example.
        private const float OwnFinishWait = 15;

        private static SpeechToText _instance;
        public static SpeechToText Instance
        {
            get
            {
                if (_instance == null) _instance = new GameObject("SpeechToText").AddComponent<SpeechToText>();
                return _instance;
            }
        }

        public State Current { get; private set; } = State.Idle;

        /// <summary>True when the last error only means that nobody spoke, or that the service had a passing problem: starting again may work.</summary>
        public bool CanRetry { get; private set; }

        private readonly Queue<Action> _mainThread = new Queue<Action>();
        private Action<string> _onPartial, _onFinal, _onError;
        private bool _patient, _finishing, _asking;   // _asking: the question for the microphone permission is open
        private float _quiet;
        private volatile bool _alive;   // the service gave a sign of life

        /// <summary>Loads the recognizer in the background, so that it can listen as soon as the learner wants to speak.</summary>
        public static void Prepare() { if (Application.isPlaying) Instance.PreparePlatform(); }

        /// <summary>Starts listening for one phrase. Exactly one of onFinal / onError is called at the end.</summary>
        /// <param name="patient">
        /// True for an explanation: any words, longer pauses are fine, and the next phrase can follow at once. False for an
        /// answer in maths: the app's own recognizer then only expects numbers, letters and formulas.
        /// </param>
        public void Begin(Action<string> onPartial, Action<string> onFinal, Action<string> onError, bool patient = false)
        {
            if (Current != State.Idle || !patient) Cancel();
            _onPartial = onPartial; _onFinal = onFinal; _onError = onError;
            _patient = patient;
            _quiet = 0;
            Current = State.Starting;
            Debug.Log("[FeelTheMath] Speech: start listening");
            StartPlatform();
        }

        /// <summary>The learner has finished speaking: what was said so far is still worked out and delivered.</summary>
        public void Finish()
        {
            if (Current == State.Idle || _finishing) return;
            if (Current == State.Starting) { Final(""); return; }
            _finishing = true;
            _quiet = 0;
            FinishPlatform();
        }

        /// <summary>Stops listening without delivering a result.</summary>
        public void Cancel()
        {
            End();
            StopPlatform();
        }

        private void End()
        {
            _onPartial = null; _onFinal = null; _onError = null;
            _finishing = _asking = false;
            Current = State.Idle;
        }

        private void Post(Action a) { lock (_mainThread) _mainThread.Enqueue(a); }

        private void Update()
        {
            while (true)
            {
                Action a;
                lock (_mainThread)
                {
                    if (_mainThread.Count == 0) break;
                    a = _mainThread.Dequeue();
                }
                a();
            }
            TickPlatform();
            if (Current == State.Idle || _asking) return;
            _quiet = _alive && !_finishing ? 0 : _quiet + Time.deltaTime;
            _alive = false;
            if (_finishing) { if (_quiet > (OwnIsListening ? OwnFinishWait : FinishWait)) Final(""); }
            else if (_quiet > (Current == State.Starting || OwnIsListening ? StartWait : Current == State.Processing ? ResultWait : SilentWait))
                Fail("Speech-to-text doesn't answer. Type your answer instead.", canRetry: Current != State.Starting);
        }

        /// <summary>The headset came off, or the learner opened the system menu.</summary>
        private void OnApplicationPause(bool paused)
        {
            if (!paused || _asking) return;
            if (Current != State.Idle) Fail("I stopped listening while you were away. Press Speak to go on.");
            else StopPlatform();
        }

        private void Partial(string text)
        {
            if (Current == State.Idle) return;
            if (Current == State.Starting) Current = State.Listening;
            _onPartial?.Invoke(text);
        }

        private void Final(string text)
        {
            if (Current == State.Idle) return;
            var cb = _onFinal;
            bool keep = _patient && !_finishing;   // the next phrase of an explanation follows at once
            Debug.Log($"[FeelTheMath] Speech heard: \"{text}\"");
            End();
            if (!keep) StopPlatform();
            cb?.Invoke(text ?? "");
        }

        private void Fail(string message, bool canRetry = false)
        {
            if (Current == State.Idle) return;
            CanRetry = canRetry;
            var cb = _onError;
            Debug.Log("[FeelTheMath] Speech unavailable or failed: " + message);
            End();
            StopPlatform();
            cb?.Invoke(message);
        }

        private void OnDestroy()
        {
            Cancel();
            ReleasePlatform();
            if (_instance == this) _instance = null;
        }

#if UNITY_ANDROID && !UNITY_EDITOR
        // ------------------------------------------------------------------ the headset: the app's own recognizer

        private OfflineSpeech _own;
        private bool OwnIsListening { get; set; }
        private AudioClip _sound;   // what the microphone records, going round and round; null while it is off
        private int _read;          // so far it was handed over
        private float _loudest;     // sound so far, from 0 to 1
        private int _pauses;        // phrases without a word
        private float _unheard;     // seconds without anyone who wants to know what is said
        private readonly float[] _piece = new float[OfflineSpeech.Rate / 10];
        // Quieter than any room. A microphone that is switched off gives zeros, and the emulator without one a pattern of 8 in 32768.
        private const float DeadSilence = 0.0005f;

        private void PreparePlatform() => Own()?.Prepare();

        /// <summary>The app's own recognizer, or null if it doesn't work here.</summary>
        private OfflineSpeech Own()
        {
            if (_own?.Problem != null) ReleasePlatform();   // it failed the last time; perhaps there is enough space or memory by now
            try
            {
                if (_own == null)
                {
                    _own = VoskEar.Start();
                    Application.lowMemory += _own.Unload;
                }
                return _own;
            }
            catch (Exception e)
            {
                Debug.LogWarning("[FeelTheMath] No speech recognizer in the app: " + e.Message);
                return null;
            }
        }

        private void StartPlatform()
        {
            if (Permission.HasUserAuthorizedPermission(Permission.Microphone)) { StartRecognizer(); return; }
            _asking = true;
            var callbacks = new PermissionCallbacks();
            callbacks.PermissionGranted += _ => Post(() => { _asking = false; StartRecognizer(); });
            callbacks.PermissionDenied += _ => Post(() => Fail("Microphone permission was denied. Type your answer instead."));
            callbacks.PermissionDeniedAndDontAskAgain += _ => Post(() => Fail("Microphone permission is off for this app. Type your answer instead."));
            callbacks.PermissionRequestDismissed += _ => Post(() => Fail("I can't hear you without the microphone. Press Speak to try again."));
            Permission.RequestUserPermission(Permission.Microphone, callbacks);
        }

        private void StartRecognizer()
        {
            if (Current == State.Idle) return;
            if (_sound != null) { Current = State.Listening; return; }   // between two phrases of an explanation it goes on listening
            if (_androids || Own() == null) { StartAndroids(); return; }   // it stays with Android's until the learner stops
            _own.Listen(maths: !_patient);   // the sound waits while it still loads
            OwnIsListening = true;
            _read = _pauses = 0;
            _loudest = 0;
            _sound = Microphone.devices.Length > 0 ? Microphone.Start(null, true, 4, OfflineSpeech.Rate) : null;
            if (_sound == null) Post(() => Fail("The microphone couldn't record. Type your answer instead."));
        }

        /// <summary>Hands over what the microphone has recorded, and delivers what was understood.</summary>
        private void TickPlatform()
        {
            if (!OwnIsListening) return;
            _unheard = Current == State.Idle ? _unheard + Time.deltaTime : 0;
            if (_unheard > 1) { StopOwn(); return; }   // the next phrase of an explanation follows at once; else nobody wants to know, and the microphone must not stay on
            if (_own.Problem != null)
            {
                Debug.LogWarning("[FeelTheMath] The app's own speech recognizer failed: " + _own.Problem);
                StopOwn();
                if (Current == State.Idle) return;      // the next phrase will find out
                if (_finishing) { Final(""); return; }
                Current = State.Starting;
                _quiet = 0;
                StartAndroids();
                return;
            }
            ReadMicrophone(_piece);
            while (Current != State.Idle)   // the next phrase waits until someone listens again
            {
                var news = _own.Next(out string text);
                if (news == OfflineSpeech.News.Nothing) return;
                if (news == OfflineSpeech.News.Words) { Partial(text); continue; }
                if (news == OfflineSpeech.News.Phrase && text.Length == 0)   // about five seconds without a word
                {
                    _pauses++;
                    if (_loudest < DeadSilence && _pauses > 1) { Fail("No sound comes from the microphone. Is it switched off? Type your answer instead."); return; }
                    if (!_patient && _pauses < 2) continue;                  // time to think
                }
                Final(text);
            }
        }

        /// <summary>Hands over the sound in pieces of this size, as far as there are any.</summary>
        private void ReadMicrophone(float[] piece)
        {
            if (_sound == null || piece.Length == 0) return;
            int size = _sound.samples, ready = (Microphone.GetPosition(null) - _read + size) % size;
            for (; ready >= piece.Length; ready -= piece.Length)
            {
                _sound.GetData(piece, _read);
                _read = (_read + piece.Length) % size;
                _own.Hear(piece, piece.Length);
                foreach (float x in piece) _loudest = Math.Max(_loudest, Math.Abs(x));
                if (Current == State.Starting) Current = State.Listening;
                _alive = true;
            }
        }

        private void StopMicrophone()
        {
            if (_sound == null) return;
            Microphone.End(null);
            Destroy(_sound);
            _sound = null;
        }

        private void StopOwn()
        {
            if (!OwnIsListening) return;
            OwnIsListening = false;
            StopMicrophone();
            _own.Drop();
        }

        private void FinishPlatform()
        {
            if (!OwnIsListening) { OnUiThread(_ => { try { _recognizer?.Call("stopListening"); } catch (Exception) { } }); return; }
            if (_sound != null)
            {
                ReadMicrophone(_piece);
                ReadMicrophone(new float[(Microphone.GetPosition(null) - _read + _sound.samples) % _sound.samples]);   // the last bit
                StopMicrophone();
            }
            _own.Finish();
        }

        private void StopPlatform()
        {
            StopOwn();
            _session++;
            if (!_androids) return;
            _androids = false;
            OnUiThread(_ =>
            {
                var r = _recognizer;
                _recognizer = null;
                try { r?.Call("cancel"); r?.Call("destroy"); } catch (Exception) { }
            });
        }

        private void ReleasePlatform()
        {
            if (_own == null) return;
            Application.lowMemory -= _own.Unload;
            _own.Dispose();
            _own = null;
        }

        // ------------------------------------------------------------------ the headset: Android's SpeechRecognizer, if ours can't start

        private AndroidJavaObject _recognizer;   // only touched on Android's UI thread, where all of these run in the order they were asked for
        private bool _androids;                  // it was asked to start
        private int _session;                    // events of an earlier recognizer are dropped

        private static AndroidJavaObject Activity
        {
            get { using (var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer")) return player.GetStatic<AndroidJavaObject>("currentActivity"); }
        }

        private void StartAndroids()
        {
            try
            {
                using (var sr = new AndroidJavaClass("android.speech.SpeechRecognizer"))
                    if (!sr.CallStatic<bool>("isRecognitionAvailable", Activity))
                    {
                        Post(() => Fail(_own?.Problem != null ? "The speech recognizer can't start. Is there free space on the headset? Type your answer instead."
                                                              : "This headset has no speech-to-text service. Type your answer instead."));
                        return;
                    }
            }
            catch (Exception e) { Post(() => Fail("Speech-to-text could not start: " + e.Message)); return; }

            _androids = true;
            int session = _session;
            bool patient = _patient;
            OnUiThread(activity =>
            {
                try
                {
                    if (_recognizer == null)
                    {
                        using (var sr = new AndroidJavaClass("android.speech.SpeechRecognizer"))
                            _recognizer = sr.CallStatic<AndroidJavaObject>("createSpeechRecognizer", activity);
                        _recognizer.Call("setRecognitionListener", new Listener(this, session));
                    }
                    using (var intent = new AndroidJavaObject("android.content.Intent", "android.speech.action.RECOGNIZE_SPEECH"))
                    {
                        intent.Call<AndroidJavaObject>("putExtra", "android.speech.extra.LANGUAGE_MODEL", "free_form");
                        intent.Call<AndroidJavaObject>("putExtra", "android.speech.extra.LANGUAGE", English());
                        intent.Call<AndroidJavaObject>("putExtra", "android.speech.extra.PARTIAL_RESULTS", true);
                        intent.Call<AndroidJavaObject>("putExtra", "android.speech.extra.MAX_RESULTS", 1);
                        // Room to think. Not every service listens to this.
                        if (patient) intent.Call<AndroidJavaObject>("putExtra", "android.speech.extras.SPEECH_INPUT_COMPLETE_SILENCE_LENGTH_MILLIS", 2500);
                        _recognizer.Call("startListening", intent);
                    }
                }
                catch (Exception e) { Post(() => { if (session == _session) Fail("Speech-to-text could not start: " + e.Message); }); }
            });
        }

        /// <summary>The headset's own English (British, Indian...), or American English when it is set to another language.</summary>
        private static string English()
        {
            using (var locales = new AndroidJavaClass("java.util.Locale"))
            using (var own = locales.CallStatic<AndroidJavaObject>("getDefault"))
            {
                string country = own.Call<string>("getCountry");
                bool known = own.Call<string>("getLanguage") == "en" && Array.IndexOf(new[] { "GB", "AU", "CA", "IN", "IE", "NZ", "ZA" }, country) >= 0;
                return known ? "en-" + country : "en-US";
            }
        }

        private void OnUiThread(Action<AndroidJavaObject> what)
        {
            try
            {
                var activity = Activity;
                activity.Call("runOnUiThread", new AndroidJavaRunnable(() => what(activity)));
            }
            catch (Exception e) { Post(() => Fail("Speech-to-text could not start: " + e.Message)); }
        }

        private static string ErrorText(int code)
        {
            switch (code)
            {
                case 1: case 2: return "Speech-to-text needs a network connection. Type your answer instead.";
                case 3: return "The microphone couldn't record. Type your answer instead.";
                case 6: return "I didn't hear anything. Press Speak and try again.";
                case 7: return "I couldn't make that out. Press Speak and try again.";
                case 8: case 10: return "Speech-to-text is busy. Try again in a moment.";
                case 9: return "Microphone permission is off for this app. Type your answer instead.";
                case 12: case 13: return "Speech-to-text has no English on this headset. Type your answer instead.";
                default: return $"Speech-to-text failed (error {code}). Type your answer instead.";
            }
        }

        /// <summary>Silence, words it couldn't make out, or a hiccup of the service (client, busy, too many requests, disconnected).</summary>
        private static bool Passing(int code) => code == 5 || code == 6 || code == 7 || code == 8 || code == 10 || code == 11;

        /// <summary>android.speech.RecognitionListener. Calls arrive on the Android UI thread.</summary>
        private sealed class Listener : AndroidJavaProxy
        {
            private readonly SpeechToText _owner;
            private readonly int _session;

            public Listener(SpeechToText owner, int session) : base("android.speech.RecognitionListener") { _owner = owner; _session = session; }

            private void Tell(Action what) => _owner.Post(() =>
            {
                if (_owner._session != _session || _owner.Current == State.Idle) return;
                _owner._alive = true;
                what();
            });

            public override AndroidJavaObject Invoke(string methodName, object[] args)
            {
                switch (methodName)
                {
                    case "onReadyForSpeech": case "onBeginningOfSpeech":
                        Tell(() => { if (_owner.Current == State.Starting) _owner.Current = State.Listening; });
                        return null;
                    case "onEndOfSpeech": Tell(() => _owner.Current = State.Processing); return null;
                    case "onError":
                    {
                        int code = args != null && args.Length > 0 && args[0] is int c ? c : -1;
                        Tell(() => _owner.Fail(ErrorText(code), canRetry: Passing(code)));
                        return null;
                    }
                    case "onResults":
                    {
                        string text = First(args);
                        Tell(() => _owner.Final(text));
                        return null;
                    }
                    case "onPartialResults":
                    {
                        string text = First(args);
                        if (!string.IsNullOrEmpty(text)) Tell(() => _owner.Partial(text));
                        return null;
                    }
                    case "onRmsChanged": _owner._alive = true; return null;   // many times a second
                    case "onBufferReceived": case "onEvent":
                    case "onSegmentResults": case "onEndOfSegmentedSession": case "onLanguageDetection":
                        return null;
                    default:
                        return base.Invoke(methodName, args);
                }
            }

            private static string First(object[] args)
            {
                try
                {
                    if (args == null || args.Length == 0 || !(args[0] is AndroidJavaObject bundle)) return "";
                    using (var list = bundle.Call<AndroidJavaObject>("getStringArrayList", "results_recognition"))
                    {
                        if (list == null || list.Call<int>("size") == 0) return "";
                        return list.Call<string>("get", 0);
                    }
                }
                catch (Exception) { return ""; }
            }
        }

#elif UNITY_EDITOR_WIN || UNITY_STANDALONE_WIN
        // ------------------------------------------------------------------ Windows dictation (Editor and desktop)

        private bool OwnIsListening => false;
        private DictationRecognizer _dictation;

        private void PreparePlatform() { }
        private void TickPlatform() { }
        private void ReleasePlatform() { }

        private void StartPlatform()
        {
            try
            {
                if (_dictation == null || _dictation.Status != SpeechSystemStatus.Running)
                {
                    StopPlatform();
                    _dictation = new DictationRecognizer();
                    _dictation.DictationHypothesis += text => { _alive = true; Partial(text); };
                    _dictation.DictationResult += (text, confidence) => Final(text);
                    _dictation.DictationComplete += cause =>
                    {
                        if (cause != DictationCompletionCause.Complete)
                            Fail("Dictation stopped (" + cause + "). Type your answer instead.", canRetry: cause == DictationCompletionCause.TimeoutExceeded);
                    };
                    _dictation.DictationError += (error, hresult) => Fail("Windows dictation failed: " + error + ". Type your answer instead.");
                    _dictation.Start();
                }
                Current = State.Listening;
            }
            catch (Exception e)
            {
                Fail("Windows dictation isn't available (turn on online speech recognition in Windows settings): " + e.Message);
            }
        }

        private void FinishPlatform() => Final("");

        private void StopPlatform()
        {
            var d = _dictation;
            _dictation = null;
            if (d == null) return;
            try { if (d.Status == SpeechSystemStatus.Running) d.Stop(); d.Dispose(); } catch (Exception) { }
        }

#else
        private bool OwnIsListening => false;
        private void PreparePlatform() { }
        private void TickPlatform() { }
        private void ReleasePlatform() { }
        private void StartPlatform() => Post(() => Fail("Speech-to-text works on the headset and in the Windows Editor. Type your answer instead."));
        private void FinishPlatform() => Final("");
        private void StopPlatform() { }
#endif
    }
}
