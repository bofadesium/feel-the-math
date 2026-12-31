using UnityEngine;

namespace FeelTheMath.Lessons.Teaching
{
    /// <summary>What a student says, as it comes in, from where they sit.</summary>
    public interface IVoice
    {
        /// <summary>Everything handed over so far has been heard.</summary>
        bool Silent { get; }
        void Begin(Vector3 where, float pitch);
        void Add(float[] sound);
        void Stop();
    }

    /// <summary>Plays sound that is still arriving. Silence fills the gaps when the PC can't keep up.</summary>
    public sealed class StudentVoice : MonoBehaviour, IVoice
    {
        private const int Rate = Core.SpeechServer.Rate, Longest = Rate * 60;
        private const float Ahead = 0.2f;   // seconds to collect before it starts, so that it doesn't stutter

        private readonly object _lock = new object();
        private readonly float[] _sound = new float[Longest];
        private int _written, _played;   // samples of this reply
        private AudioSource _source;
        private AudioClip _clip;
        private float _tail, _waited;

        public static StudentVoice Create(Transform parent)
        {
            var go = new GameObject("Student's voice");
            go.transform.SetParent(parent, false);
            var voice = go.AddComponent<StudentVoice>();
            var s = voice._source = go.AddComponent<AudioSource>();
            s.playOnAwake = false;
            s.spatialBlend = 0.8f;
            s.minDistance = 5; s.maxDistance = 40;   // the hall is small and they speak up
            return voice;
        }

        public bool Silent { get { lock (_lock) return _played >= _written && _tail <= 0; } }

        public void Begin(Vector3 where, float pitch)
        {
            Stop();
            transform.localPosition = where;
            _source.pitch = Mathf.Lerp(1, pitch, 0.4f);   // it changes the pace, too: only a little
            if (FindFirstObjectByType<AudioListener>() == null && Camera.main != null) Camera.main.gameObject.AddComponent<AudioListener>();
        }

        public void Add(float[] sound)
        {
            lock (_lock)
                for (int i = 0; i < sound.Length && _written < Longest; i++) _sound[_written++] = sound[i];
            _tail = 0.35f;   // what the audio system holds is still to be heard
        }

        private void Update()
        {
            int written, played;
            lock (_lock) { written = _written; played = _played; }
            if (written == 0) return;
            if (!_source.isPlaying)
            {
                _waited += Time.deltaTime;
                if (written < Ahead * Rate && _waited < 2 * Ahead) return;
                if (_clip == null) _clip = AudioClip.Create("Student", Rate, 1, Rate, true, Fill);
                _source.clip = _clip;
                _source.loop = true;
                _source.Play();
                return;
            }
            if (played >= written) _tail -= Time.deltaTime;
        }

        /// <summary>Unity asks for the next samples, on its audio thread.</summary>
        private void Fill(float[] data)
        {
            lock (_lock)
                for (int i = 0; i < data.Length; i++) data[i] = _played < _written ? _sound[_played++] : 0;
        }

        public void Stop()
        {
            if (_source != null) _source.Stop();
            lock (_lock) _written = _played = 0;
            _tail = _waited = 0;
            if (_clip == null) return;
            Core.Draw.Discard(_clip);   // it holds sound that was already asked for
            _clip = null;
        }

        private void OnDestroy() => Stop();
    }
}
