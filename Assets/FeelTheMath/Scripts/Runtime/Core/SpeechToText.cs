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
    /// Speech-to-text for answers. On the headset it uses Android's built-in SpeechRecognizer (it needs the
    /// microphone permission and a speech service on the device); in the Windows Editor it uses Windows
    /// dictation. Anywhere else, or when no speech service is installed, <see cref="Begin"/> reports that
    /// speech isn't available so the learner types instead. Callbacks always arrive on Unity's main thread.
    /// </summary>
    public sealed class SpeechToText : MonoBehaviour
    {
        public enum State { Idle, Starting, Listening, Processing }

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

        private readonly Queue<Action> _mainThread = new Queue<Action>();
        private Action<string> _onPartial, _onFinal, _onError;

        /// <summary>Starts listening for one answer. Exactly one of onFinal / onError is called at the end.</summary>
        public void Begin(Action<string> onPartial, Action<string> onFinal, Action<string> onError)
        {
            Cancel();
            _onPartial = onPartial; _onFinal = onFinal; _onError = onError;
            Current = State.Starting;
            Debug.Log("[FeelTheMath] Speech: start listening");
            StartPlatform();
        }

        /// <summary>Stops listening without delivering a result.</summary>
        public void Cancel()
        {
            if (Current == State.Idle) return;
            _onPartial = null; _onFinal = null; _onError = null;
            Current = State.Idle;
            StopPlatform();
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
        }

        private void Partial(string text)
        {
            if (Current == State.Idle) return;
            Current = State.Listening;
            _onPartial?.Invoke(text);
        }

        private void Final(string text)
        {
            if (Current == State.Idle) return;
            var cb = _onFinal;
            Debug.Log($"[FeelTheMath] Speech heard: \"{text}\"");
            _onPartial = null; _onFinal = null; _onError = null;
            Current = State.Idle;
            StopPlatform();
            cb?.Invoke(text ?? "");
        }

        private void Fail(string message)
        {
            if (Current == State.Idle) return;
            var cb = _onError;
            Debug.Log("[FeelTheMath] Speech unavailable or failed: " + message);
            _onPartial = null; _onFinal = null; _onError = null;
            Current = State.Idle;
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

        private AndroidJavaObject _recognizer;

        private void StartPlatform()
        {
            if (!Permission.HasUserAuthorizedPermission(Permission.Microphone))
            {
                var callbacks = new PermissionCallbacks();
                callbacks.PermissionGranted += _ => Post(StartRecognizer);
                callbacks.PermissionDenied += _ => Post(() => Fail("Microphone permission was denied. Type your answer instead."));
                callbacks.PermissionDeniedAndDontAskAgain += _ => Post(() => Fail("Microphone permission is off for this app. Type your answer instead."));
                Permission.RequestUserPermission(Permission.Microphone, callbacks);
                return;
            }
            StartRecognizer();
        }

        private void StartRecognizer()
        {
            if (Current == State.Idle) return;
            try
            {
                var activity = new AndroidJavaClass("com.unity3d.player.UnityPlayer").GetStatic<AndroidJavaObject>("currentActivity");
                activity.Call("runOnUiThread", new AndroidJavaRunnable(() =>
                {
                    try
                    {
                        var sr = new AndroidJavaClass("android.speech.SpeechRecognizer");
                        if (!sr.CallStatic<bool>("isRecognitionAvailable", activity))
                        {
                            Post(() => Fail("This headset has no speech-to-text service. Type your answer instead."));
                            return;
                        }
                        _recognizer?.Call("destroy");
                        _recognizer = sr.CallStatic<AndroidJavaObject>("createSpeechRecognizer", activity);
                        _recognizer.Call("setRecognitionListener", new Listener(this));
                        var intent = new AndroidJavaObject("android.content.Intent", "android.speech.action.RECOGNIZE_SPEECH");
                        intent.Call<AndroidJavaObject>("putExtra", "android.speech.extra.LANGUAGE_MODEL", "free_form");
                        intent.Call<AndroidJavaObject>("putExtra", "android.speech.extra.PARTIAL_RESULTS", true);
                        intent.Call<AndroidJavaObject>("putExtra", "android.speech.extra.MAX_RESULTS", 1);
                        _recognizer.Call("startListening", intent);
                    }
                    catch (Exception e) { Post(() => Fail("Speech-to-text could not start: " + e.Message)); }
                }));
            }
            catch (Exception e) { Fail("Speech-to-text could not start: " + e.Message); }
        }

        private void StopPlatform()
        {
            var r = _recognizer;
            _recognizer = null;
            if (r == null) return;
            try
            {
                var activity = new AndroidJavaClass("com.unity3d.player.UnityPlayer").GetStatic<AndroidJavaObject>("currentActivity");
                activity.Call("runOnUiThread", new AndroidJavaRunnable(() =>
                {
                    try { r.Call("cancel"); r.Call("destroy"); } catch (Exception) { }
                }));
            }
            catch (Exception) { }
        }

        private static string ErrorText(int code)
        {
            switch (code)
            {
                case 1: case 2: return "Speech-to-text needs a network connection. Type your answer instead.";
                case 3: return "The microphone couldn't record. Type your answer instead.";
                case 6: return "I didn't hear anything. Press Speak and try again.";
                case 7: return "I couldn't make that out. Press Speak and try again.";
                case 8: return "Speech-to-text is busy. Try again in a moment.";
                case 9: return "Microphone permission is off for this app. Type your answer instead.";
                default: return $"Speech-to-text failed (error {code}). Type your answer instead.";
            }
        }

        /// <summary>android.speech.RecognitionListener. Calls arrive on the Android UI thread.</summary>
        private sealed class Listener : AndroidJavaProxy
        {
            private readonly SpeechToText _owner;
            public Listener(SpeechToText owner) : base("android.speech.RecognitionListener") { _owner = owner; }

            public override AndroidJavaObject Invoke(string methodName, object[] args)
            {
                switch (methodName)
                {
                    case "onReadyForSpeech": _owner.Post(() => { if (_owner.Current == State.Starting) _owner.Current = State.Listening; }); return null;
                    case "onEndOfSpeech": _owner.Post(() => { if (_owner.Current != State.Idle) _owner.Current = State.Processing; }); return null;
                    case "onError":
                    {
                        int code = args != null && args.Length > 0 && args[0] is int c ? c : -1;
                        _owner.Post(() => _owner.Fail(ErrorText(code)));
                        return null;
                    }
                    case "onResults":
                    {
                        string text = First(args);
                        _owner.Post(() => _owner.Final(text));
                        return null;
                    }
                    case "onPartialResults":
                    {
                        string text = First(args);
                        if (!string.IsNullOrEmpty(text)) _owner.Post(() => _owner.Partial(text));
                        return null;
                    }
                    case "onBeginningOfSpeech": case "onRmsChanged": case "onBufferReceived": case "onEvent":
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
                _dictation = new DictationRecognizer();
                _dictation.DictationHypothesis += text => Partial(text);
                _dictation.DictationResult += (text, confidence) => Final(text);
                _dictation.DictationComplete += cause =>
                {
                    if (cause != DictationCompletionCause.Complete) Fail("Dictation stopped (" + cause + "). Type your answer instead.");
                };
                _dictation.DictationError += (error, hresult) => Fail("Windows dictation failed: " + error + ". Type your answer instead.");
                _dictation.Start();
                Current = State.Listening;
            }
            catch (Exception e)
            {
                Fail("Windows dictation isn't available (turn on online speech recognition in Windows settings): " + e.Message);
            }
        }

        private void StopPlatform()
        {
            var d = _dictation;
            _dictation = null;
            if (d == null) return;
            try { if (d.Status == SpeechSystemStatus.Running) d.Stop(); d.Dispose(); } catch (Exception) { }
        }

#else
        private void StartPlatform() => Post(() => Fail("Speech-to-text works on the headset and in the Windows Editor. Type your answer instead."));
        private void StopPlatform() { }
#endif
    }
}
