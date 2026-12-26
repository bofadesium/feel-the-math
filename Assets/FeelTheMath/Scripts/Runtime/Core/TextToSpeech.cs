using System;
using UnityEngine;

namespace FeelTheMath.Core
{
    /// <summary>
    /// Reads a line out loud with Android's built-in text-to-speech, so the students in the class can ask their
    /// questions. Devices without a voice (the PICO Emulator, the Editor) stay silent: everything said is also on
    /// screen, so nothing depends on it.
    /// </summary>
    public sealed class TextToSpeech : MonoBehaviour
    {
        private static TextToSpeech _instance;

        /// <summary>Says the line, in place of anything being said. A pitch above 1 is a higher voice.</summary>
        public static void Say(string text, float pitch = 1f)
        {
            if (!Application.isPlaying) return;   // the tests
            if (_instance == null) _instance = new GameObject("TextToSpeech").AddComponent<TextToSpeech>();
            _instance.Speak(text, pitch);
        }

        /// <summary>Stops what is being said.</summary>
        public static void Hush() { if (_instance != null) _instance.Stop(); }

        private void OnApplicationPause(bool paused) { if (paused) Stop(); }

        private void OnDestroy()
        {
            Release();
            if (_instance == this) _instance = null;
        }

#if UNITY_ANDROID && !UNITY_EDITOR
        private AndroidJavaObject _voice;
        private bool _asked;
        private volatile int _state;   // 0 = starting, 1 = ready, -1 = there is no voice
        private string _waiting;
        private float _waitingPitch;

        private void Speak(string text, float pitch)
        {
            if (_state < 0) return;
            _waiting = text; _waitingPitch = pitch;
            if (_asked) return;
            _asked = true;
            try
            {
                var activity = new AndroidJavaClass("com.unity3d.player.UnityPlayer").GetStatic<AndroidJavaObject>("currentActivity");
                _voice = new AndroidJavaObject("android.speech.tts.TextToSpeech", activity, new Started(this));
            }
            catch (Exception e) { NoVoice(e.Message); }
        }

        private void Stop()
        {
            _waiting = null;
            if (_state != 1) return;
            try { _voice.Call<int>("stop"); } catch (Exception e) { NoVoice(e.Message); }
        }

        private void Update()
        {
            if (_state != 1 || _waiting == null) return;
            string text = _waiting;
            _waiting = null;
            try
            {
                _voice.Call<int>("setPitch", _waitingPitch);
                using (var options = new AndroidJavaObject("android.os.Bundle"))
                    _voice.Call<int>("speak", text, 0, options, "class");   // 0 = in place of what is being said
            }
            catch (Exception e) { NoVoice(e.Message); }
        }

        private void NoVoice(string why)
        {
            _state = -1;
            Debug.Log("[FeelTheMath] The students stay silent, this device has no text-to-speech: " + why);
        }

        private void Release()
        {
            _state = -1;
            try { _voice?.Call("shutdown"); } catch (Exception) { }
            _voice = null;
        }

        /// <summary>android.speech.tts.TextToSpeech.OnInitListener. The call arrives on the Android UI thread.</summary>
        private sealed class Started : AndroidJavaProxy
        {
            private readonly TextToSpeech _owner;
            public Started(TextToSpeech owner) : base("android.speech.tts.TextToSpeech$OnInitListener") { _owner = owner; }

            // ReSharper disable once InconsistentNaming
            private void onInit(int status)
            {
                if (status != 0) { _owner.NoVoice("status " + status); return; }
                try
                {
                    using (var locale = new AndroidJavaClass("java.util.Locale"))
                        if (_owner._voice != null && _owner._voice.Call<int>("setLanguage", locale.GetStatic<AndroidJavaObject>("US")) < 0) { _owner.NoVoice("no English voice"); return; }
                    _owner._state = 1;
                    Debug.Log("[FeelTheMath] Text-to-speech is ready");
                }
                catch (Exception e) { _owner.NoVoice(e.Message); }
            }
        }
#else
        private void Speak(string text, float pitch) { }
        private void Stop() { }
        private void Release() { }
#endif
    }
}
