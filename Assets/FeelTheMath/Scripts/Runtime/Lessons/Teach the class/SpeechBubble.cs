using System.Collections.Generic;
using FeelTheMath.Core;
using UnityEngine;

namespace FeelTheMath.Lessons.Teaching
{
    /// <summary>What a student says, in a light panel over the class with a tail that points at whoever is speaking.</summary>
    public sealed class SpeechBubble
    {
        private const float MaxWidth = 2.5f, LetterHeight = 0.074f, MinLetters = 0.055f, Margin = 0.11f, Corner = 0.12f, Tail = 0.1f;
        private static readonly Color Ink = new Color(0.05f, 0.09f, 0.08f);

        public readonly Transform Root;
        private readonly TextMesh _text;
        private readonly Mesh _mesh = new Mesh { name = "Speech bubble" };
        private readonly List<Vector3> _points = new List<Vector3>();
        private readonly List<int> _triangles = new List<int>();

        /// <param name="bottom">Where the middle of its lower edge is. It faces the learner, like everything on this side.</param>
        public SpeechBubble(Transform parent, Vector3 bottom, Palette palette)
        {
            Root = new GameObject("Speech bubble").transform;
            Root.SetParent(parent, false);
            Root.localPosition = bottom;
            var panel = new GameObject("Panel");
            panel.transform.SetParent(Root, false);
            panel.AddComponent<MeshFilter>().sharedMesh = _mesh;
            var r = panel.AddComponent<MeshRenderer>();
            r.sharedMaterial = palette.Unlit(Palette.Chalk);
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            _text = Draw.Text(Root, "", Vector3.zero, LetterHeight, Ink);
            Hide();
        }

        public string Text => Root.gameObject.activeSelf ? _text.text : "";

        public void Hide() => Root.gameObject.SetActive(false);

        /// <param name="eye">Where the learner's eyes are, and <paramref name="speaker"/> the top of the speaker's head, both in the parent's space.</param>
        public void Show(string text, Vector3 eye, Vector3 speaker)
        {
            Root.gameObject.SetActive(true);
            float tall = Draw.Fit(_text, text, MaxWidth, LetterHeight, MinLetters, maxLines: 3);
            float wide = 0, letters = _text.characterSize * _text.fontSize / 14f;
            foreach (var line in _text.text.Split('\n')) wide = Mathf.Max(wide, Draw.LineWidth(line, letters));
            float w = wide + 2 * Margin, h = tall + 1.5f * Margin;
            _text.transform.localPosition = new Vector3(0, h / 2, -0.012f);

            // The tail ends just above the speaker's head, as the learner sees it.
            Vector3 at = Root.localPosition;
            Vector3 seen = eye + (speaker - eye) * ((at.z - eye.z) / Mathf.Max(0.1f, speaker.z - eye.z)) - at;
            var tip = new Vector2(seen.x, Mathf.Min(seen.y + 0.03f, -0.14f));
            float foot = Mathf.Clamp(seen.x * 0.45f, -w / 2 + Corner + Tail, w / 2 - Corner - Tail);
            Shape(w, h, foot, tip);
        }

        private void Shape(float w, float h, float foot, Vector2 tip)
        {
            _points.Clear(); _triangles.Clear();
            _points.Add(new Vector3(0, h / 2, 0));
            // Round the edge, clockwise from the top left.
            const int steps = 7;
            for (int corner = 0; corner < 4; corner++)
            {
                float x = (corner == 1 || corner == 2 ? 1 : -1) * (w / 2 - Corner), y = corner < 2 ? h - Corner : Corner, from = 180 - 90 * corner;
                for (int i = 0; i <= steps; i++)
                {
                    float a = (from - 90f * i / steps) * Mathf.Deg2Rad;
                    _points.Add(new Vector3(x + Corner * Mathf.Cos(a), y + Corner * Mathf.Sin(a), 0));
                }
            }
            int n = _points.Count - 1;
            for (int i = 1; i <= n; i++) { _triangles.Add(0); _triangles.Add(i); _triangles.Add(i % n + 1); }
            int t = _points.Count;
            _points.Add(new Vector3(foot - Tail / 2, 0.01f, 0)); _points.Add(new Vector3(foot + Tail / 2, 0.01f, 0)); _points.Add(new Vector3(tip.x, tip.y, 0));
            _triangles.Add(t); _triangles.Add(t + 1); _triangles.Add(t + 2);
            _mesh.Clear();
            _mesh.SetVertices(_points);
            _mesh.SetTriangles(_triangles, 0);
            _mesh.RecalculateBounds();
        }

        public void Dispose() => Draw.Discard(_mesh);
    }
}
