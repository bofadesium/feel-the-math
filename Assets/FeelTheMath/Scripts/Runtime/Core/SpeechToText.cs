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
    /// Speech-to-text for answers and explanations, in English. On the headset it uses Android's built-in
    /// SpeechRecognizer (it needs the microphone permission and a speech service on the device); in the Windows Editor
    /// it uses Windows dictation. Anywhere else, or when no speech service is installed, <see cref="Begin"/> reports that
    /// speech isn't available so the learner types instead. Callbacks always arrive on Unity's main thread.
    /// </summary>
    public sealed class SpeechToText : MonoBehaviour, IPhraseListener
    {
        public enum State { Idle, Starting, Listening, Processing }

        // Seconds without a word from the speech service. Some never answer, and some stop halfway without saying so.
        private const float StartWait = 6, SilentWait = 45, ResultWait = 8, FinishWait = 2;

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

        /// <summary>Starts listening for one phrase. Exactly one of onFinal / onError is called at the end.</summary>
        /// <param name="patient">For a long explanation: longer pauses are fine, and the next phrase can follow at once.</param>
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
            if (Current == State.Idle || _asking) return;
            _quiet = _alive && !_finishing ? 0 : _quiet + Time.deltaTime;
            _alive = false;
            if (_finishing) { if (_quiet > FinishWait) Final(""); }
            else if (_quiet > (Current == State.Starting ? StartWait : Current == State.Processing ? ResultWait : SilentWait))
                Fail("Speech-to-text doesn't answer. Type your answer instead.", canRetry: Current != State.Starting);
        }

        /// <summary>The headset came off, or the learner opened the system menu.</summary>
        private void OnApplicationPause(bool paused)
        {
            if (paused && Current != State.Idle && !_asking) Fail("I stopped listening while you were away. Press Speak to go on.");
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
            if (_instance == this) _instance = null;
        }

#if UNITY_ANDROID && !UNITY_EDITOR
        // ------------------------------------------------------------------ Android SpeechRecognizer

        private AndroidJavaObject _recognizer;   // only touched on Android's UI thread, where all of these run in the order they were asked for
        private int _session;                    // events of an earlier recognizer are dropped

        private static AndroidJavaObject Activity
        {
            get { using (var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer")) return player.GetStatic<AndroidJavaObject>("currentActivity"); }
        }

        private void StartPlatform()
        {
            try
            {
                using (var sr = new AndroidJavaClass("android.speech.SpeechRecognizer"))
                    if (!sr.CallStatic<bool>("isRecognitionAvailable", Activity))
                    {
                        Post(() => Fail("This headset has no speech-to-text service. Type your answer instead."));
                        return;
                    }
            }
            catch (Exception e) { Post(() => Fail("Speech-to-text could not start: " + e.Message)); return; }

            if (!Permission.HasUserAuthorizedPermission(Permission.Microphone))
            {
                _asking = true;
                var callbacks = new PermissionCallbacks();
                callbacks.PermissionGranted += _ => Post(() => { _asking = false; StartRecognizer(); });
                callbacks.PermissionDenied += _ => Post(() => Fail("Microphone permission was denied. Type your answer instead."));
                callbacks.PermissionDeniedAndDontAskAgain += _ => Post(() => Fail("Microphone permission is off for this app. Type your answer instead."));
                callbacks.PermissionRequestDismissed += _ => Post(() => Fail("I can't hear you without the microphone. Press Speak to try again."));
                Permission.RequestUserPermission(Permission.Microphone, callbacks);
                return;
            }
            StartRecognizer();
        }

        private void StartRecognizer()
        {
            if (Current == State.Idle) return;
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

        private void FinishPlatform() => OnUiThread(_ => { try { _recognizer?.Call("stopListening"); } catch (Exception) { } });

        private void StopPlatform()
        {
            _session++;
            OnUiThread(_ =>
            {
                var r = _recognizer;
                _recognizer = null;
                try { r?.Call("cancel"); r?.Call("destroy"); } catch (Exception) { }
            });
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

        private DictationRecognizer _dictation;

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
        private void StartPlatform() => Post(() => Fail("Speech-to-text works on the headset and in the Windows Editor. Type your answer instead."));
        private void FinishPlatform() => Final("");
        private void StopPlatform() { }
#endif
    }
}
