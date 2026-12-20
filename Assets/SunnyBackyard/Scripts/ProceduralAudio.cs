using System;
using UnityEngine;

namespace SunnyBackyard
{
    /// <summary>
    /// Placeholder audio generated at runtime: warm chime, soft buzz, thunk, rustle and a
    /// completion chord, plus a quiet looped ambience. No external audio assets are required.
    /// </summary>
    public sealed class ProceduralAudio : MonoBehaviour
    {
        private AudioSource _ambient;
        private AudioSource[] _oneShots;
        private AudioClip _chime;
        private AudioClip _buzz;
        private AudioClip _thunk;
        private AudioClip _rustle;
        private AudioClip _completion;
        private AudioClip _ambientClip;
        private bool _ready;

        private void Awake()
        {
            _ambient = gameObject.AddComponent<AudioSource>();
            _ambient.loop = true;
            _ambient.playOnAwake = false;
            _ambient.volume = 0.32f;
            _ambient.spatialBlend = 0f;

            _oneShots = new AudioSource[4];
            for (var i = 0; i < _oneShots.Length; i++)
            {
                var go = new GameObject($"OneShot{i}");
                go.transform.SetParent(transform, false);
                var source = go.AddComponent<AudioSource>();
                source.playOnAwake = false;
                source.spatialBlend = 0f;
                _oneShots[i] = source;
            }

            BuildClips();
            _ready = true;
        }

        private void Start()
        {
            if (_ambientClip != null)
            {
                _ambient.clip = _ambientClip;
                _ambient.Play();
            }
        }

        private void BuildClips()
        {
            const int rate = 44100;
            _chime = MakeClip("SunnyChime", rate, 0.35f, (samples, n) =>
            {
                PlayNote(samples, n, rate, 523.25f, 0.0f, 0.18f, 0.55f);
                PlayNote(samples, n, rate, 659.25f, 0.13f, 0.26f, 0.42f);
            });
            _buzz = MakeClip("WrongBuzz", rate, 0.35f, (samples, n) =>
            {
                for (var i = 0; i < n; i++)
                {
                    var t = (float)i / rate;
                    var env = Mathf.Exp(-t * 22f);
                    var freq = Mathf.Lerp(180f, 120f, t / 0.18f);
                    var sample = Mathf.Sin(2f * Mathf.PI * freq * t) * 0.42f * env;
                    var r = ((UnityEngine.Random.value * 2f - 1f) * 0.035f) * env;
                    samples[i] = Clamp(sample + r);
                }
            });
            _thunk = MakeClip("BinThunk", rate, 0.35f, (samples, n) =>
            {
                for (var i = 0; i < n; i++)
                {
                    var t = (float)i / rate;
                    var env = Mathf.Exp(-t * 38f);
                    var body = Mathf.Sin(2f * Mathf.PI * 125f * t) * 0.5f * env;
                    var click = ((UnityEngine.Random.value * 2f - 1f) * 0.12f) * env;
                    samples[i] = Clamp(body + click);
                }
            });
            _rustle = MakeClip("PickupRustle", rate, 0.35f, (samples, n) =>
            {
                for (var i = 0; i < n; i++)
                {
                    var t = (float)i / rate;
                    var env = Mathf.Exp(-t * 70f);
                    var noise = (UnityEngine.Random.value * 2f - 1f) * 0.22f * env;
                    samples[i] = Clamp(noise);
                }
            });
            _completion = MakeClip("CompletionChord", rate, 0.9f, (samples, n) =>
            {
                PlayNote(samples, n, rate, 261.63f, 0.00f, 0.55f, 0.40f);
                PlayNote(samples, n, rate, 329.63f, 0.09f, 0.55f, 0.34f);
                PlayNote(samples, n, rate, 392.00f, 0.18f, 0.65f, 0.30f);
                PlayNote(samples, n, rate, 523.25f, 0.30f, 0.80f, 0.26f);
            });
            _ambientClip = MakeClip("BackyardAmbience", rate, 12f, (samples, n) =>
            {
                var seed = 1234f;
                for (var i = 0; i < n; i++)
                {
                    var t = (float)i / rate;
                    seed = Mathf.Sin(seed * 12.9898f + t * 0.7f) * 43758.5453f;
                    var noise = (seed - Mathf.Floor(seed)) * 2f - 1f;
                    var slow = 0.55f * Mathf.Sin(2f * Mathf.PI * 0.07f * t) + 0.25f;
                    var bird = 0f;
                    if (t > 1.2f && t < 1.8f) bird += Mathf.Sin(2f * Mathf.PI * 2400f * (t - 1.2f)) * 0.035f * Mathf.Exp(-((t - 1.2f) * 7f));
                    if (t > 4.1f && t < 4.6f) bird += Mathf.Sin(2f * Mathf.PI * 2100f * (t - 4.1f)) * 0.030f * Mathf.Exp(-((t - 4.1f) * 6f));
                    var value = (noise * 0.035f + slow * 0.018f + bird) * Mathf.Min(1f, t / 2f);
                    samples[i] = Clamp(value);
                }
            });
        }

        private static AudioClip MakeClip(string name, int rate, float seconds, Action<float[], int> fill)
        {
            var clip = AudioClip.Create(name, Mathf.Max(1, Mathf.RoundToInt(rate * seconds)), 1, rate, false);
            var samples = new float[clip.samples];
            fill(samples, samples.Length);
            clip.SetData(samples, 0);
            return clip;
        }

        private static void PlayNote(float[] samples, int total, int rate, float frequency,
            float startSeconds, float lengthSeconds, float amplitude)
        {
            var start = Mathf.RoundToInt(startSeconds * rate);
            var count = Mathf.RoundToInt(lengthSeconds * rate);
            for (var i = 0; i < count && start + i < total; i++)
            {
                var t = (float)i / rate;
                var env = Mathf.Exp(-t * 5.5f) * Mathf.Min(1f, t / 0.008f);
                var sample = Mathf.Sin(2f * Mathf.PI * frequency * t) * amplitude * env;
                samples[start + i] = Clamp(samples[start + i] + sample);
            }
        }

        private static float Clamp(float value) => Mathf.Clamp(value, -0.9f, 0.9f);

        public void PlayGrab()
        {
            if (!_ready) return;
            PlayOne(_rustle, 0.35f);
            Debug.Log($"[Audio] t={Time.unscaledTime:F2} event=grab clip=PickupRustle volume=0.35");
        }

        public void PlayValid(TrashBin bin)
        {
            if (!_ready) return;
            PlayOne(_chime, 0.7f);
            Debug.Log($"[Audio] t={Time.unscaledTime:F2} event=valid_bin={bin?.Label} clip=TwoNoteChime volume=0.70");
        }

        public void PlayWrong()
        {
            if (!_ready) return;
            PlayOne(_buzz, 0.45f);
            Debug.Log($"[Audio] t={Time.unscaledTime:F2} event=wrong clip=BuzzSweep volume=0.45");
        }

        public void PlayOutside()
        {
            if (!_ready) return;
            PlayOne(_thunk, 0.30f);
            Debug.Log($"[Audio] t={Time.unscaledTime:F2} event=outside clip=BinThunk volume=0.30");
        }

        public void PlayCompletion()
        {
            if (!_ready) return;
            PlayOne(_completion, 0.65f);
            Debug.Log($"[Audio] t={Time.unscaledTime:F2} event=completion clip=Chord volume=0.65");
        }

        private void PlayOne(AudioClip clip, float volume)
        {
            if (clip == null) return;
            foreach (var source in _oneShots)
            {
                if (source == null || source.isPlaying) continue;
                source.clip = clip;
                source.volume = volume;
                source.Play();
                return;
            }
            var fallback = _oneShots[0];
            fallback.clip = clip;
            fallback.volume = volume;
            fallback.Play();
        }
    }
}