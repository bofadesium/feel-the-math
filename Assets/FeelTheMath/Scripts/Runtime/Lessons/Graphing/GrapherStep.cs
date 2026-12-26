using System.Collections.Generic;
using FeelTheMath.Core;
using FeelTheMath.Learning.Graphing;
using UnityEngine;

namespace FeelTheMath.Lessons.Graphing
{
    /// <summary>
    /// The 3D graphing calculator. Up to four lines (type, tap the keypad, or speak), each drawn in its
    /// own colour in a metre-wide cube of space straight ahead, above a tilted console. Turn the cube by grabbing it, walk around it,
    /// point at a surface to read its height and slopes, and move sliders for any extra letter in a line.
    /// </summary>
    public sealed class GrapherStep : LessonStep
    {
        public const int Slots = 4;
        private static readonly Color[] Colors = { Palette.Curve, Palette.Slope, Palette.Area, Palette.Solid };
        private static readonly double[] Ranges = { 1, 2, 5, 10, 20, 50 };
        private const int DefaultRange = 2;
        private const double SliderStep = 0.25;

        // Where things go, from the learner's eyes (metres).
        private const float DragDegrees = 168f;   // per metre dragged: about 170 degrees across the cube
        private const float CubeHalf = 0.5f, CubeReach = 0.8f, ConsoleScale = 0.48f, RightX = 0.62f;   // the turned cube's corners reach further than its half
        private static readonly Vector3 CubeOffset = new Vector3(0, 0.18f, 2.2f);
        private static readonly Vector3 ConsoleOffset = new Vector3(0, -0.65f, 1.12f);
        private static readonly Vector2 ConsoleSize = new Vector2(3.32f, 0.86f);

        internal static readonly (string label, string text)[] Examples =
        {
            ("Saddle", "z = (x^2 - y^2)/5"),
            ("Ripple", "z = 2cos(sqrt(x^2 + y^2))"),
            ("Helix", "(3cos t, 3sin t, t/2)"),
            ("Wave", "z = a sin(x) cos(y)"),
        };

        // Graphs survive leaving and coming back, for as long as the app runs.
        private static readonly GraphEntry[] Saved = new GraphEntry[Slots];
        private static int _rangeIndex = DefaultRange;

        private LessonContext _ctx;
        private GraphSpace _space;
        private AnswerPad _pad;
        private int _selected;
        private readonly WorldButton[] _rows = new WorldButton[Slots];
        private readonly WorldButton[] _deletes = new WorldButton[Slots];
        private Vector3 _eye;
        private Collider _console;
        private TextMesh _viewTitle, _readout;
        private WorldButton _spinButton;
        private Transform _sliderRoot;
        private readonly List<(string name, TextMesh text)> _sliderTexts = new List<(string, TextMesh)>();
        private Transform _traceDot;
        private bool _spin, _dragging, _haveLast;
        private Vector2 _lastDrag;
        private string _trace = "";

        public override string Title => "Graph anything in 3D";

        public override string Instructions =>
            "Type on the keypad or press Speak, then press Graph.\n\n" +
            "z = x^2 - y^2   a surface\n" +
            "y = sin x   a curve on the floor\n" +
            "(cos t, sin t, t/4)   a curve in space\n" +
            "(1, 2, 3)   a point\n\n" +
            "Other letters, like a, become sliders.\n\n" +
            "The graph floats in front of you. Hold the trigger on it to turn it, or walk around it. Point at a surface to read it.";

        public override string Readout
        {
            get
            {
                if (_trace.Length > 0) return _trace;
                int count = 0;
                foreach (var e in Saved) if (e != null) count++;
                string r = Draw.F(Ranges[_rangeIndex], 0);
                return count == 0 ? "Graph something to see it in 3D." : $"{count} graph{(count == 1 ? "" : "s")}   ·   every axis from -{r} to {r}";
            }
        }

        public override void Enter(LessonContext ctx)
        {
            _ctx = ctx;
            Completed = true;   // a tool, not a test: you can leave whenever you like
            _dragging = false;
            _trace = "";
            _sliderTexts.Clear();

            PlaceSpace(ctx);
            BuildConsole(ctx);
            ctx.Board.Root.gameObject.SetActive(false);   // nothing behind the graph; the console has the readout

            _selected = FirstEmpty() >= 0 ? FirstEmpty() : 0;
            for (int i = 0; i < Slots; i++) _space.Render(i, Saved[i], Colors[i]);
            Select(_selected);
            _space.Root.gameObject.SetActive(false);   // it stands where the board was; Tick shows it when the old page has slid past
        }

        // ------------------------------------------------------------------ layout

        /// <summary>
        /// The graph is the main thing: it floats at eye level straight ahead, with the console low in front of it.
        /// Both follow where the learner stands, but stay clear of the instruction panel on the left and the previous page on the right.
        /// </summary>
        private void PlaceSpace(LessonContext ctx)
        {
            _eye = ctx.Head != null ? ctx.Stage.InverseTransformPoint(ctx.Head.position) : new Vector3(0, 1.6f, 0);
            if (_eye.x > 1.2f) _eye.z = Mathf.Min(_eye.z, 0.5f);   // from the front right corner, the previous page would hide part of a graph further away
            _eye.x = Mathf.Clamp(_eye.x, -0.2f, ctx.MaxRightX);
            _eye.y = Mathf.Clamp(_eye.y, 1.1f, 1.9f);
            _space = new GraphSpace(ctx.StepRoot, ctx.Stage.TransformPoint(_eye + CubeOffset), ctx.Stage.rotation, ctx.Palette, Slots, CubeHalf);
            _space.SetRange(Ranges[_rangeIndex]);

            _traceDot = Draw.Shape(PrimitiveType.Sphere, _space.Pivot, Vector3.zero, Vector3.one * 0.026f, ctx.Palette.Unlit(Palette.Highlight)).transform;
            _traceDot.gameObject.SetActive(false);
        }

        /// <summary>A tilted desk below the graph: your graphs, the keypad, then view, sliders and examples.</summary>
        private void BuildConsole(LessonContext ctx)
        {
            var p = ctx.Palette;
            var c = new GameObject("Console").transform;
            c.SetParent(ctx.StepRoot, false);
            c.position = ctx.Stage.TransformPoint(_eye + ConsoleOffset);
            c.rotation = ctx.Stage.rotation * Quaternion.LookRotation(ConsoleOffset.normalized, Vector3.up);   // faces the eyes
            c.localScale = Vector3.one * ConsoleScale;
            _console = Draw.Shape(PrimitiveType.Quad, c, new Vector3(0, 0, 0.01f), new Vector3(ConsoleSize.x, ConsoleSize.y, 1), p.Chalkboard, keepCollider: true)
                .GetComponent<Collider>();

            _readout = Draw.Text(c, "", new Vector3(0, 0.39f, -0.01f), 0.034f, Palette.Highlight);

            // Left: the four graph lines.
            const float left = -1.6f, top = 0.29f;
            Draw.Text(c, "Your graphs", new Vector3(left, top, -0.01f), 0.028f, Palette.Muted, TextAnchor.MiddleLeft);
            for (int i = 0; i < Slots; i++)
            {
                int slot = i;
                float y = top - 0.11f - i * 0.115f;
                Draw.Shape(PrimitiveType.Quad, c, new Vector3(left + 0.018f, y, -0.012f), new Vector3(0.035f, 0.08f, 1), p.Unlit(Colors[i]));
                _rows[i] = WorldButton.Create(c, "", new Vector3(left + 0.36f, y, -0.02f), new Vector2(0.62f, 0.095f), p, () => Select(slot), 0.026f);
                _deletes[i] = WorldButton.Create(c, "x", new Vector3(left + 0.73f, y, -0.02f), new Vector2(0.095f, 0.095f), p, () => Delete(slot), 0.028f);
            }
            Draw.Text(c, "Press a graph to edit it.", new Vector3(left, top - 0.56f, -0.01f), 0.026f, Palette.Muted, TextAnchor.MiddleLeft);

            // Middle: the keypad.
            _pad = new AnswerPad(c, new Vector3(-0.74f, 0.33f, -0.01f), p, "Graph", Preview, equations: true);
            _pad.Submitted += OnSubmit;

            // Right: view controls, sliders and examples.
            _viewTitle = Draw.Text(c, "", new Vector3(RightX, top, -0.01f), 0.028f, Palette.Muted, TextAnchor.MiddleLeft);
            RightButton(c, 0, 0.2f, "Zoom in", () => Zoom(-1));
            RightButton(c, 1, 0.2f, "Zoom out", () => Zoom(+1));
            _spinButton = RightButton(c, 2, 0.2f, "", () => { _spin = !_spin; RefreshView(); });
            RightButton(c, 3, 0.2f, "Reset", () => _space.ResetView());
            RightButton(c, 0, 0.105f, "< Turn", () => _space.Rotate(20f, 0));
            RightButton(c, 1, 0.105f, "Turn >", () => _space.Rotate(-20f, 0));
            RightButton(c, 2, 0.105f, "Tilt up", () => _space.Rotate(0, 15f));
            RightButton(c, 3, 0.105f, "Tilt down", () => _space.Rotate(0, -15f));

            _sliderRoot = new GameObject("Sliders").transform;
            _sliderRoot.SetParent(c, false);

            Draw.Text(c, "Try one", new Vector3(RightX, -0.24f, -0.01f), 0.028f, Palette.Muted, TextAnchor.MiddleLeft);
            for (int i = 0; i < Examples.Length; i++)
            {
                var ex = Examples[i];
                RightButton(c, i, -0.325f, ex.label, () => TryExample(ex.text));
            }
            RefreshView();
        }

        /// <summary>One of four buttons side by side in the console's right column.</summary>
        private WorldButton RightButton(Transform c, int column, float y, string label, System.Action press) =>
            WorldButton.Create(c, label, new Vector3(RightX + 0.12f + column * 0.25f, y, -0.02f), new Vector2(0.24f, 0.085f), _ctx.Palette, press, 0.026f);

        private void RefreshView()
        {
            string r = Draw.F(Ranges[_rangeIndex], 0);
            if (_viewTitle) _viewTitle.text = $"View   (axes from -{r} to {r})";
            if (_spinButton) _spinButton.Label = _spin ? "Spin: on" : "Spin: off";
        }

        private void RefreshRows()
        {
            for (int i = 0; i < Slots; i++)
            {
                var e = Saved[i];
                string label = e == null ? "+ add a graph" : e.Source;
                if (label.Length > 32) label = label.Substring(0, 30) + "...";
                _rows[i].Label = label;
                _rows[i].Ready = i == _selected;
                _deletes[i].Interactable = e != null;
            }
        }

        /// <summary>Sliders for the selected line's extra letters: "a = 1.00" with - and + buttons.</summary>
        private void BuildSliders()
        {
            Draw.Clear(_sliderRoot);
            _sliderTexts.Clear();
            var p = _ctx.Palette;
            Draw.Text(_sliderRoot, "Sliders", new Vector3(RightX, 0.02f, -0.01f), 0.028f, Palette.Muted, TextAnchor.MiddleLeft);
            var e = Saved[_selected];
            if (e == null || e.Parameters.Count == 0)
            {
                Draw.Text(_sliderRoot, Draw.Wrap("Use another letter, as in z = a x^2, and a slider for it appears here.", 48),
                    new Vector3(RightX, -0.03f, -0.01f), 0.026f, Palette.Muted, TextAnchor.UpperLeft);
                return;
            }
            // Two to a row; a line has at most four extra letters.
            for (int k = 0; k < e.Parameters.Count; k++)
            {
                string name = e.Parameters[k];
                float x = RightX + (k % 2) * 0.5f, y = -0.06f - (k / 2) * 0.09f;
                var text = Draw.Text(_sliderRoot, "", new Vector3(x, y, -0.01f), 0.028f, Colors[_selected], TextAnchor.MiddleLeft);
                _sliderTexts.Add((name, text));
                WorldButton.Create(_sliderRoot, "-", new Vector3(x + 0.29f, y, -0.02f), new Vector2(0.095f, 0.08f), p, () => Nudge(name, -SliderStep), 0.032f);
                WorldButton.Create(_sliderRoot, "+", new Vector3(x + 0.395f, y, -0.02f), new Vector2(0.095f, 0.08f), p, () => Nudge(name, +SliderStep), 0.032f);
            }
            RefreshSliders();
        }

        private void RefreshSliders()
        {
            var e = Saved[_selected];
            if (e == null) return;
            foreach (var (name, text) in _sliderTexts)
                if (text) text.text = $"{name} = {Draw.F(e.GetParameter(name), 2)}";
        }

        // ------------------------------------------------------------------ actions

        private static int FirstEmpty()
        {
            for (int i = 0; i < Slots; i++) if (Saved[i] == null) return i;
            return -1;
        }

        private void Select(int slot)
        {
            _selected = slot;
            _pad.SetText(Saved[slot]?.Source ?? "");
            _pad.SetStatus(Saved[slot] == null ? $"Graph {slot + 1}: type a line and press Graph." : $"Editing graph {slot + 1}.");
            RefreshRows();
            BuildSliders();
        }

        private void Delete(int slot)
        {
            Saved[slot] = null;
            _space.Clear(slot);
            if (slot == _selected) Select(slot); else RefreshRows();
        }

        private void OnSubmit(string text)
        {
            if (!GraphEntry.TryParse(text, out var entry, out var error))
            {
                _pad.SetStatus(error);
                return;
            }
            entry.CopyParametersFrom(Saved[_selected]);
            Saved[_selected] = entry;
            _space.Render(_selected, entry, Colors[_selected]);
            Debug.Log($"[FeelTheMath] Graph {_selected + 1}: {entry.Pretty} ({entry.KindName})");
            _pad.SetStatus($"Graphed as a {entry.KindName}." + (FirstEmpty() >= 0 ? " Press + add a graph for another." : ""));
            RefreshRows();
            BuildSliders();
        }

        private void TryExample(string text)
        {
            int slot = Saved[_selected] == null ? _selected : FirstEmpty() >= 0 ? FirstEmpty() : _selected;
            Select(slot);
            _pad.SetText(text);
            OnSubmit(text);
        }

        private void Nudge(string name, double by)
        {
            var e = Saved[_selected];
            if (e == null) return;
            double v = System.Math.Round((e.GetParameter(name) + by) / SliderStep) * SliderStep;
            e.SetParameter(name, v);
            _space.Render(_selected, e);
            RefreshSliders();
        }

        private void Zoom(int direction)
        {
            int next = Mathf.Clamp(_rangeIndex + direction, 0, Ranges.Length - 1);
            if (next == _rangeIndex) return;
            _rangeIndex = next;
            _space.SetRange(Ranges[_rangeIndex]);
            RefreshView();
        }

        private static string Preview(string text)
        {
            if (string.IsNullOrWhiteSpace(text)) return "";
            return GraphEntry.TryParse(text, out var e, out var error)
                ? $"Reads as: {e.Pretty}   ({e.KindName})"
                : "Can't graph yet: " + error;
        }

        // ------------------------------------------------------------------ every frame

        public override void Tick(LessonContext ctx, float dt)
        {
            _pad?.Tick();
            if (!_space.Root.gameObject.activeSelf) _space.Root.gameObject.SetActive(!ctx.Pages.Covers(_eye.x + CubeReach));
            var input = ctx.Input;

            // Grab the cube with the trigger and drag to turn it, like turning a globe.
            if (input.TriggerDown && !input.TriggerConsumed && _space.RayHitsCube(input.PointerRay)
                && !_console.Raycast(input.PointerRay, out _, 10f)) { _dragging = true; _haveLast = false; }
            if (!input.TriggerHeld) _dragging = false;
            if (_dragging)
            {
                var plane = new Plane((ctx.Head.position - _space.Root.position).normalized, _space.Root.position);
                if (input.RaycastPlane(plane, out var hit))
                {
                    Vector2 l = _space.Root.InverseTransformPoint(hit);
                    if (!_haveLast) { _lastDrag = l; _haveLast = true; }
                    var d = l - _lastDrag;
                    _space.Rotate(-d.x * DragDegrees, d.y * DragDegrees);
                    _lastDrag = l;
                }
            }

            // A controller's right stick turns and tilts it too.
            if (input.Stick.sqrMagnitude > 0.04f) _space.Rotate(-input.Stick.x * 70f * dt, input.Stick.y * 50f * dt);
            if (_spin && !_dragging) _space.Rotate(-18f * dt, 0);

            _space.FaceLabels(ctx.Head.position);
            UpdateTrace();
            _readout.text = Readout;
        }

        /// <summary>Pointing at a surface shows the point, its height and the slopes along x and y there.</summary>
        private void UpdateTrace()
        {
            _trace = "";
            if (!_dragging && _space.TryTrace(_ctx.Input.PointerRay, out int slot, out Vector3 spot, out double x, out double y) && Saved[slot] != null)
            {
                var e = Saved[slot];
                double z = e.Height(x, y);
                if (!double.IsNaN(z))
                {
                    var (sx, sy) = e.Slopes(x, y);
                    _traceDot.localPosition = spot;
                    _traceDot.gameObject.SetActive(true);
                    _trace = $"Graph {slot + 1}:  x = {Draw.F(x)}   y = {Draw.F(y)}   z = {Draw.F(z)}      slope along x {Draw.F(sx)}   along y {Draw.F(sy)}";
                    return;
                }
            }
            _traceDot.gameObject.SetActive(false);
        }

        public override void Exit(LessonContext ctx)
        {
            if (_pad != null) { _pad.Submitted -= OnSubmit; _pad.Dispose(); _pad = null; }
            _space?.Dispose();
            _space = null;
            _dragging = false;
            ctx.Board.Root.gameObject.SetActive(true);
        }
    }
}
