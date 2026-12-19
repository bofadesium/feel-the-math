using System.Collections.Generic;
using FeelTheMath.Core;
using FeelTheMath.Learning.Graphing;
using UnityEngine;

namespace FeelTheMath.Lessons.Graphing
{
    /// <summary>
    /// The 3D graphing calculator. Up to four lines on the board (type, tap the keypad, or speak), each drawn in its
    /// own colour in a cube of space that floats to the learner's right. Turn the cube by grabbing it, walk around it,
    /// point at a surface to read its height and slopes, and move sliders for any extra letter in a line.
    /// Step inside grows the cube to room size and stands you on the first surface (<see cref="GraphWorld"/>).
    /// </summary>
    public sealed class GrapherStep : LessonStep
    {
        public const int Slots = 4;
        private static readonly Color[] Colors = { Palette.Curve, Palette.Slope, Palette.Area, Palette.Solid };
        private static readonly double[] Ranges = { 1, 2, 5, 10, 20, 50 };
        private const int DefaultRange = 2;
        private const double SliderStep = 0.25;

        internal static readonly (string label, string text)[] Examples =
        {
            ("Saddle", "z = (x^2 - y^2)/5"),
            ("Ripple", "z = 2cos(sqrt(x^2 + y^2))"),
            ("Helix", "(3cos t, 3sin t, t/2)"),
            ("Slider wave", "z = a sin(x) cos(y)"),
        };

        // Graphs survive leaving and coming back, for as long as the app runs.
        private static readonly GraphEntry[] Saved = new GraphEntry[Slots];
        private static int _savedRangeIndex = DefaultRange;

        private readonly GraphEntry[] _entries;
        private readonly string[] _presetLines;
        private readonly string _intro;
        private int _presetRangeIndex;
        private int RangeIndex => _presetLines == null ? _savedRangeIndex : _presetRangeIndex;

        private LessonContext _ctx;
        private GraphSpace _space;
        private AnswerPad _pad;
        private int _selected;
        private readonly WorldButton[] _rows = new WorldButton[Slots];
        private readonly WorldButton[] _deletes = new WorldButton[Slots];
        private TextMesh _viewTitle;
        private WorldButton _spinButton;
        private Transform _sliderRoot;
        private readonly List<(string name, TextMesh text)> _sliderTexts = new List<(string, TextMesh)>();
        private Transform _traceDot;
        private bool _spin, _dragging, _haveLast;
        private Vector2 _lastDrag;
        private string _trace = "";
        private GraphWorld _world;
        private WorldButton _insideButton;

        /// <summary>Where Step inside stands you (math x, y), and which way you face; default: the origin, facing uphill.</summary>
        public (double x, double y) WorldStart { get; set; }
        public (double x, double y) WorldFacing { get; set; }

        public GrapherStep()
        {
            Title = "Graph anything in 3D";
            _intro = "Type on the keypad or keyboard, or press Speak, then press Graph.";
            _entries = Saved;
        }

        public GrapherStep(string title, string intro, params string[] presetLines)
        {
            Title = title;
            _intro = intro;
            _presetLines = presetLines ?? System.Array.Empty<string>();
            _entries = new GraphEntry[Slots];
            _presetRangeIndex = DefaultRange;
            Completed = true;
        }

        public override string Title { get; }

        // A lesson preset shows only its own text; the syntax help is for free play.
        public override string Instructions => _presetLines != null ? _intro :
            _intro + "\n\n" +
            "z = x^2 - y^2   a surface\n" +
            "y = sin x   a curve on the floor\n" +
            "(cos t, sin t, t/4)   a curve in space\n" +
            "(1, 2, 3)   a point\n\n" +
            "Other letters, like a, become sliders.\n\n" +
            "The graph floats on your right. Hold the trigger on it to turn it, or walk around it. Point at a surface to read it.\n\n" +
            "Step inside grows it to room size and stands you on your first surface.";

        public override string Readout
        {
            get
            {
                if (_trace.Length > 0) return _trace;
                int count = 0;
                foreach (var e in _entries) if (e != null) count++;
                string r = Draw.F(Ranges[RangeIndex], 0);
                return count == 0 ? "Graph something to see it in 3D." : $"{count} graph{(count == 1 ? "" : "s")}      every axis from -{r} to {r}";
            }
        }

        public override void Enter(LessonContext ctx)
        {
            _ctx = ctx;
            Completed = true;   // a tool, not a test: you can leave whenever you like
            _dragging = false;
            _trace = "";
            _sliderTexts.Clear();
            _world = new GraphWorld(ctx);
            _world.Left += () => { if (_pad != null) _pad.Locked = false; };

            // Rebuild the lesson on each visit so edits and slider changes stay temporary.
            if (_presetLines != null)
            {
                _presetRangeIndex = DefaultRange;
                for (int i = 0; i < Slots; i++)
                    _entries[i] = i < _presetLines.Length ? GraphEntry.Parse(_presetLines[i]) : null;
            }

            PlaceSpace(ctx);
            BuildBoard(ctx);

            _selected = FirstEmpty() >= 0 ? FirstEmpty() : 0;
            for (int i = 0; i < Slots; i++) _space.Render(i, _entries[i], Colors[i]);
            Select(_selected);
        }

        // ------------------------------------------------------------------ layout

        /// <summary>The cube goes to the right of where the learner stands, a little below eye level, facing them.</summary>
        private void PlaceSpace(LessonContext ctx)
        {
            Vector3 at = ctx.Head != null ? ctx.Stage.InverseTransformPoint(ctx.Head.position) : Vector3.zero;
            float z = Mathf.Min(at.z + 1.3f, ctx.MaxFrontZ - GraphSpace.HalfSize);
            var local = new Vector3(at.x + 1.05f, 1.15f, z);
            var toCube = local - new Vector3(at.x, local.y, at.z);
            var rot = ctx.Stage.rotation * Quaternion.LookRotation(toCube.normalized, Vector3.up);
            _space = new GraphSpace(ctx.StepRoot, ctx.Stage.TransformPoint(local), rot, ctx.Palette, Slots);
            _space.SetRange(Ranges[RangeIndex]);

            _traceDot = Draw.Shape(PrimitiveType.Sphere, _space.Pivot, Vector3.zero, Vector3.one * 0.016f, ctx.Palette.Unlit(Palette.Highlight)).transform;
            _traceDot.gameObject.SetActive(false);
        }

        private void BuildBoard(LessonContext ctx)
        {
            var c = ctx.Board.Content;
            var p = ctx.Palette;

            // Left: the four graph lines, then the keypad.
            Draw.Text(c, "Your graphs   (press one to edit it)", new Vector3(-1.1f, 0.62f, -0.01f), 0.026f, Palette.Muted, TextAnchor.MiddleLeft);
            for (int i = 0; i < Slots; i++)
            {
                int slot = i;
                float y = 0.54f - i * 0.095f;
                Draw.Shape(PrimitiveType.Quad, c, new Vector3(-1.085f, y, -0.012f), new Vector3(0.035f, 0.06f, 1), p.Unlit(Colors[i]));
                _rows[i] = WorldButton.Create(c, "", new Vector3(-0.63f, y, -0.02f), new Vector2(0.84f, 0.08f), p, () => Select(slot), 0.024f);
                _deletes[i] = WorldButton.Create(c, "x", new Vector3(-0.15f, y, -0.02f), new Vector2(0.08f, 0.08f), p, () => Delete(slot), 0.026f);
            }

            _pad = new AnswerPad(c, new Vector3(-1.1f, 0.135f, -0.01f), p, "Graph", Preview);
            _pad.Submitted += OnSubmit;

            // Right: view controls, sliders and examples.
            const float x0 = 0.3f, colA = 0.49f, colB = 0.89f, w = 0.37f, bh = 0.08f;
            _viewTitle = Draw.Text(c, "", new Vector3(x0, 0.62f, -0.01f), 0.026f, Palette.Muted, TextAnchor.MiddleLeft);
            WorldButton.Create(c, "Zoom in", new Vector3(colA, 0.53f, -0.02f), new Vector2(w, bh), p, () => Zoom(-1), 0.024f);
            WorldButton.Create(c, "Zoom out", new Vector3(colB, 0.53f, -0.02f), new Vector2(w, bh), p, () => Zoom(+1), 0.024f);
            WorldButton.Create(c, "< Turn", new Vector3(colA, 0.435f, -0.02f), new Vector2(w, bh), p, () => _space.Rotate(20f, 0), 0.024f);
            WorldButton.Create(c, "Turn >", new Vector3(colB, 0.435f, -0.02f), new Vector2(w, bh), p, () => _space.Rotate(-20f, 0), 0.024f);
            WorldButton.Create(c, "Tilt up", new Vector3(colA, 0.34f, -0.02f), new Vector2(w, bh), p, () => _space.Rotate(0, 15f), 0.024f);
            WorldButton.Create(c, "Tilt down", new Vector3(colB, 0.34f, -0.02f), new Vector2(w, bh), p, () => _space.Rotate(0, -15f), 0.024f);
            _spinButton = WorldButton.Create(c, "", new Vector3(colA, 0.245f, -0.02f), new Vector2(w, bh), p, () => { _spin = !_spin; RefreshView(); }, 0.024f);
            WorldButton.Create(c, "Reset view", new Vector3(colB, 0.245f, -0.02f), new Vector2(w, bh), p, () => _space.ResetView(), 0.024f);

            _sliderRoot = new GameObject("Sliders").transform;
            _sliderRoot.SetParent(c, false);

            Draw.Text(c, "Try one", new Vector3(x0, -0.32f, -0.01f), 0.026f, Palette.Muted, TextAnchor.MiddleLeft);
            for (int i = 0; i < Examples.Length; i++)
            {
                var ex = Examples[i];
                var pos = new Vector3(i % 2 == 0 ? colA : colB, -0.4f - (i / 2) * 0.09f, -0.02f);
                WorldButton.Create(c, ex.label, pos, new Vector2(w, bh), p, () => TryExample(ex.text), 0.024f);
            }
            // The big one: step into the graph.
            _insideButton = WorldButton.Create(c, "Step inside", new Vector3((colA + colB) / 2, 0.15f, -0.02f), new Vector2(colB - colA + w, 0.085f), p, StepInside, 0.03f);
            RefreshView();
        }

        private void StepInside()
        {
            if (_world == null || _world.Active) return;
            if (_world.Enter(_entries, Colors, Ranges[RangeIndex], WorldStart.x, WorldStart.y, WorldFacing.x, WorldFacing.y))
            {
                _pad.Locked = true;   // the keypad gives the keyboard back: WASD walks, B comes home
                _trace = "";
                _traceDot.gameObject.SetActive(false);
            }
            else _pad.SetStatus("Graph a surface (z = ...) first, then step inside it.");
        }

        public override bool OnBackPressed() => _world != null && _world.OnBack();

        private void RefreshView()
        {
            string r = Draw.F(Ranges[RangeIndex], 0);
            if (_viewTitle) _viewTitle.text = $"View   (axes from -{r} to {r})";
            if (_spinButton) _spinButton.Label = _spin ? "Spin: on" : "Spin: off";
            RefreshInside();
        }

        private void RefreshInside()
        {
            if (!_insideButton) return;
            bool can = GraphWorld.GroundSlot(_entries) >= 0;
            _insideButton.Interactable = can;
            _insideButton.Ready = can;
        }

        private void RefreshRows()
        {
            for (int i = 0; i < Slots; i++)
            {
                var e = _entries[i];
                string label = e == null ? "+ add a graph" : e.Source;
                if (label.Length > 34) label = label.Substring(0, 32) + "...";
                _rows[i].Label = label;
                _rows[i].Ready = i == _selected;
                _deletes[i].Interactable = e != null;
            }
            RefreshInside();
        }

        /// <summary>Sliders for the selected line's extra letters: "a = 1.00" with - and + buttons.</summary>
        private void BuildSliders()
        {
            Draw.Clear(_sliderRoot);
            _sliderTexts.Clear();
            var p = _ctx.Palette;
            const float x0 = 0.3f;
            Draw.Text(_sliderRoot, "Sliders", new Vector3(x0, 0.065f, -0.01f), 0.026f, Palette.Muted, TextAnchor.MiddleLeft);
            var e = _entries[_selected];
            if (e == null || e.Parameters.Count == 0)
            {
                Draw.Text(_sliderRoot, Draw.Wrap("Use a letter other than x, y, z or t, like z = a x^2, and a slider for it appears here.", 46),
                    new Vector3(x0, 0.02f, -0.01f), 0.019f, Palette.Muted, TextAnchor.UpperLeft);
                return;
            }
            for (int k = 0; k < e.Parameters.Count; k++)
            {
                string name = e.Parameters[k];
                float y = -0.01f - k * 0.085f;
                var text = Draw.Text(_sliderRoot, "", new Vector3(x0, y, -0.01f), 0.028f, Colors[_selected], TextAnchor.MiddleLeft);
                _sliderTexts.Add((name, text));
                WorldButton.Create(_sliderRoot, "-", new Vector3(0.79f, y, -0.02f), new Vector2(0.14f, 0.075f), p, () => Nudge(name, -SliderStep), 0.032f);
                WorldButton.Create(_sliderRoot, "+", new Vector3(0.96f, y, -0.02f), new Vector2(0.14f, 0.075f), p, () => Nudge(name, +SliderStep), 0.032f);
            }
            RefreshSliders();
        }

        private void RefreshSliders()
        {
            var e = _entries[_selected];
            if (e == null) return;
            foreach (var (name, text) in _sliderTexts)
                if (text) text.text = $"{name} = {Draw.F(e.GetParameter(name), 2)}";
        }

        // ------------------------------------------------------------------ actions

        private int FirstEmpty()
        {
            for (int i = 0; i < Slots; i++) if (_entries[i] == null) return i;
            return -1;
        }

        private void Select(int slot)
        {
            _selected = slot;
            _pad.SetText(_entries[slot]?.Source ?? "");
            _pad.SetStatus(_entries[slot] == null ? $"Graph {slot + 1}: type a line and press Graph." : $"Editing graph {slot + 1}.");
            RefreshRows();
            BuildSliders();
        }

        private void Delete(int slot)
        {
            _entries[slot] = null;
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
            entry.CopyParametersFrom(_entries[_selected]);
            _entries[_selected] = entry;
            _space.Render(_selected, entry, Colors[_selected]);
            Debug.Log($"[FeelTheMath] Graph {_selected + 1}: {entry.Pretty} ({entry.KindName})");
            _pad.SetStatus($"Graphed as a {entry.KindName}." + (FirstEmpty() >= 0 ? " Press + add a graph for another." : ""));
            RefreshRows();
            BuildSliders();
        }

        private void TryExample(string text)
        {
            int slot = _entries[_selected] == null ? _selected : FirstEmpty() >= 0 ? FirstEmpty() : _selected;
            Select(slot);
            _pad.SetText(text);
            OnSubmit(text);
        }

        private void Nudge(string name, double by)
        {
            var e = _entries[_selected];
            if (e == null) return;
            double v = System.Math.Round((e.GetParameter(name) + by) / SliderStep) * SliderStep;
            e.SetParameter(name, v);
            _space.Render(_selected, e);
            RefreshSliders();
        }

        private void Zoom(int direction)
        {
            int next = Mathf.Clamp(RangeIndex + direction, 0, Ranges.Length - 1);
            if (next == RangeIndex) return;
            if (_presetLines == null) _savedRangeIndex = next;
            else _presetRangeIndex = next;
            _space.SetRange(Ranges[RangeIndex]);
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
            if (_world != null && _world.Active) { _world.Tick(dt); return; }
            _pad?.Tick();
            var input = ctx.Input;

            // Grab the cube with the trigger and drag to turn it, like turning a globe.
            if (input.TriggerDown && !input.TriggerConsumed && _space.RayHitsCube(input.PointerRay)) { _dragging = true; _haveLast = false; }
            if (!input.TriggerHeld) _dragging = false;
            if (_dragging)
            {
                var plane = new Plane((ctx.Head.position - _space.Root.position).normalized, _space.Root.position);
                if (input.RaycastPlane(plane, out var hit))
                {
                    Vector2 l = _space.Root.InverseTransformPoint(hit);
                    if (!_haveLast) { _lastDrag = l; _haveLast = true; }
                    var d = l - _lastDrag;
                    _space.Rotate(-d.x * 300f, d.y * 300f);
                    _lastDrag = l;
                }
            }

            // A controller's right stick turns and tilts it too.
            if (input.Stick.sqrMagnitude > 0.04f) _space.Rotate(-input.Stick.x * 70f * dt, input.Stick.y * 50f * dt);
            if (_spin && !_dragging) _space.Rotate(-18f * dt, 0);

            _space.FaceLabels(ctx.Head.position);
            UpdateTrace();
        }

        /// <summary>Pointing at a surface shows the point, its height and the slopes along x and y there.</summary>
        private void UpdateTrace()
        {
            _trace = "";
            if (!_dragging && _space.TryTrace(_ctx.Input.PointerRay, out int slot, out double x, out double y) && _entries[slot] != null)
            {
                var e = _entries[slot];
                double z = e.Height(x, y);
                if (!double.IsNaN(z))
                {
                    var (sx, sy) = e.Slopes(x, y);
                    _traceDot.localPosition = _space.ToLocal(x, y, z);
                    _traceDot.gameObject.SetActive(true);
                    _trace = $"Graph {slot + 1}:  x = {Draw.F(x)}   y = {Draw.F(y)}   z = {Draw.F(z)}      slope along x {Draw.F(sx)}   along y {Draw.F(sy)}";
                    return;
                }
            }
            _traceDot.gameObject.SetActive(false);
        }

        public override void Exit(LessonContext ctx)
        {
            _world?.Abort();
            _world = null;
            if (_pad != null) { _pad.Submitted -= OnSubmit; _pad.Dispose(); _pad = null; }
            _space?.Dispose();
            _space = null;
            _dragging = false;
        }
    }
}
