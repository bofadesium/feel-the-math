using System.Globalization;
using FeelTheMath.Core;
using UnityEngine;

namespace FeelTheMath.Lessons.Precalc
{
    /// <summary>
    /// Two sliders, m and b, drive the line y = mx + b live. Changing b slides the line up and down; changing m
    /// tilts it around the point (0, b). Goal: make the line pass through both stars, three rounds.
    /// </summary>
    public sealed class LineMatchStep : LessonStep
    {
        private const float Range = 5f, MMin = -3, MMax = 3, BMin = -4, BMax = 4, Snap = 0.5f;
        private static readonly (Vector2 first, Vector2 second)[] Rounds =
        {
            (new Vector2(0, 1), new Vector2(2, 5)),     // y = 2x + 1
            (new Vector2(-2, 4), new Vector2(2, 2)),    // y = -x/2 + 3
            (new Vector2(-2, -3), new Vector2(2, 3)),   // y = 1.5x
        };

        private Plot2D _plot, _mSlider, _bSlider;
        private LineRenderer _line, _runLeg, _riseLeg;
        private Transform _star1, _star2, _interceptDot, _mKnob, _bKnob;
        private Renderer _star1Renderer, _star2Renderer;
        private TextMesh _equation, _goal;
        private float _m, _b, _matchedAt, _stickWait;
        private int _dragging, _round;

        public override string Title => "Dial in the line";
        public override string Instructions =>
            "Every line is y = mx + b.\n\nm is the slope: it tilts the line.\nb is where the line crosses the y-axis: it slides the line up and down.\n\n" +
            "Point at a slider, hold the trigger and drag (or use the right stick: left and right for m, up and down for b).\n\n" +
            "Make the line go through both stars.";

        public override string Readout => $"m = {Num(_m)}     b = {Num(_b)}     round {Mathf.Min(_round + 1, Rounds.Length)} of {Rounds.Length}";

        public override void Enter(LessonContext ctx)
        {
            Completed = false;
            _m = 0.5f; _b = -1f; _round = 0; _matchedAt = -1; _dragging = -1;

            _plot = ctx.Board.AddPlot("Line", new Rect(0.05f, 0.08f, 0.55f, 0.86f), new Rect(-Range, -Range, 2 * Range, 2 * Range));
            _plot.Axes("x", "y", 1, 1);
            _line = Draw.Line(_plot.Root, Palette.Curve, 0.012f);
            _runLeg = Draw.Line(_plot.Root, Palette.Muted, 0.006f);
            _riseLeg = Draw.Line(_plot.Root, Palette.Slope, 0.008f);
            _interceptDot = Draw.Shape(PrimitiveType.Sphere, _plot.Root, Vector3.zero, Vector3.one * 0.04f, ctx.Palette.Unlit(Palette.Slope)).transform;
            var s1 = Draw.Shape(PrimitiveType.Sphere, _plot.Root, Vector3.zero, Vector3.one * 0.07f, ctx.Palette.Unlit(Palette.Highlight));
            var s2 = Draw.Shape(PrimitiveType.Sphere, _plot.Root, Vector3.zero, Vector3.one * 0.07f, ctx.Palette.Unlit(Palette.Highlight));
            _star1 = s1.transform; _star2 = s2.transform;
            _star1Renderer = s1.GetComponent<Renderer>(); _star2Renderer = s2.GetComponent<Renderer>();

            var board = ctx.Board;
            float tx = board.Size.x * 0.12f;
            _equation = Draw.Text(board.Content, "", new Vector3(tx, board.Size.y * 0.4f, -0.01f), 0.05f, Palette.Text, TextAnchor.MiddleLeft);
            _mSlider = Slider(ctx, "slope m (tilt)", 0.6f, MMin, MMax, Palette.Slope, out _mKnob);
            _bSlider = Slider(ctx, "intercept b (slide)", 0.38f, BMin, BMax, Palette.Curve, out _bKnob);
            _goal = Draw.Text(board.Content, "", new Vector3(tx, -board.Size.y * 0.22f, -0.01f), 0.028f, Palette.Highlight, TextAnchor.UpperLeft);
            Refresh(ctx);
        }

        private static Plot2D Slider(LessonContext ctx, string label, float y, float min, float max, Color color, out Transform knob)
        {
            var s = ctx.Board.AddPlot(label, new Rect(0.66f, y, 0.3f, 0.08f), new Rect(min, 0, max - min, 1));
            Draw.Line(s.Root, Palette.Axis, 0.006f, s.Local(min, 0.5), s.Local(max, 0.5));
            for (int i = Mathf.CeilToInt(min); i <= max; i++)
            {
                Draw.Line(s.Root, Palette.Grid, 0.003f, s.Local(i, 0.3), s.Local(i, 0.7));
                Draw.Text(s.Root, i.ToString(CultureInfo.InvariantCulture), s.Local(i, 0) + new Vector3(0, -0.02f, 0), 0.024f, Palette.Muted);
            }
            Draw.Text(s.Root, label, s.Local(min, 1) + new Vector3(0, 0.025f, 0), 0.026f, color, TextAnchor.MiddleLeft);
            knob = Draw.Shape(PrimitiveType.Sphere, s.Root, s.Local(0, 0.5, 3), Vector3.one * 0.055f, ctx.Palette.Unlit(color)).transform;
            return s;
        }

        public override void Tick(LessonContext ctx, float dt)
        {
            var input = ctx.Input;
            if (input.TriggerDown && !input.TriggerConsumed)
                _dragging = _mSlider.TryPointer(input, out _, 0.4f) ? 0 : _bSlider.TryPointer(input, out _, 0.4f) ? 1 : -1;
            if (!input.TriggerHeld) _dragging = -1;
            if (_dragging == 0 && _mSlider.TryPointer(input, out var pm, 0.6f)) _m = Snapped(pm.x, MMin, MMax);
            if (_dragging == 1 && _bSlider.TryPointer(input, out var pb, 0.6f)) _b = Snapped(pb.x, BMin, BMax);

            _stickWait -= dt;
            if (input.Stick.magnitude < 0.2f) _stickWait = 0;
            else if (input.Stick.magnitude > 0.5f && _stickWait <= 0)
            {
                if (Mathf.Abs(input.Stick.x) >= Mathf.Abs(input.Stick.y)) _m = Mathf.Clamp(_m + Mathf.Sign(input.Stick.x) * Snap, MMin, MMax);
                else _b = Mathf.Clamp(_b + Mathf.Sign(input.Stick.y) * Snap, BMin, BMax);
                _stickWait = 0.2f;
            }

            Refresh(ctx);
        }

        private void Refresh(LessonContext ctx)
        {
            _plot.SetSlopeLine(_line, 0, _b, _m, 20);
            _interceptDot.localPosition = _plot.Local(0, _b, 5);
            // The slope triangle at the intercept: run 1, rise m.
            Draw.SetPoints(_runLeg, new[] { _plot.Local(0, _b, 4), _plot.Local(1, _b, 4) });
            Draw.SetPoints(_riseLeg, new[] { _plot.Local(1, _b, 4), _plot.Local(1, Mathf.Clamp(_b + _m, -Range, Range), 4) });
            _mKnob.localPosition = _mSlider.Local(_m, 0.5, 3);
            _bKnob.localPosition = _bSlider.Local(_b, 0.5, 3);
            _equation.text = Equation(_m, _b);

            int r = Mathf.Min(_round, Rounds.Length - 1);
            var (first, second) = Rounds[r];
            _star1.localPosition = _plot.Local(first.x, first.y, 5);
            _star2.localPosition = _plot.Local(second.x, second.y, 5);
            bool on1 = OnLine(first), on2 = OnLine(second);
            _star1Renderer.sharedMaterial = ctx.Palette.Unlit(on1 ? Palette.Area : Palette.Highlight);
            _star2Renderer.sharedMaterial = ctx.Palette.Unlit(on2 ? Palette.Area : Palette.Highlight);

            if (Completed)
            {
                _goal.color = Palette.Area;
                _goal.text = Draw.Wrap("All three lines matched! You found m from the tilt between the stars and b from where the line crosses the y-axis.", 40);
                return;
            }
            bool through = on1 && on2;
            if (through != (_matchedAt >= 0))   // it counts once the line has stayed there for a moment
            {
                _matchedAt = through ? ctx.Time : -1;
                _line.sharedMaterial = ctx.Palette.Unlit(through ? Palette.Area : Palette.Curve);
            }
            if (_matchedAt >= 0)
            {
                _goal.color = Palette.Area;
                _goal.text = $"Through both stars: {Equation(_m, _b)}";
                if (ctx.Time - _matchedAt > 1.5f)
                {
                    _matchedAt = -1;
                    _line.sharedMaterial = ctx.Palette.Unlit(Palette.Curve);
                    _round++;
                    if (_round >= Rounds.Length) Completed = true;
                }
                return;
            }
            _goal.color = Palette.Highlight;
            _goal.text = Draw.Wrap($"Round {_round + 1} of {Rounds.Length}: stars at ({Num(first.x)}, {Num(first.y)}) and ({Num(second.x)}, {Num(second.y)}).\n" +
                (on1 || on2 ? "One star is on the line. Now tilt or slide to catch the other." : "Tip: rise over run between the stars gives m."), 40);
        }

        private bool OnLine(Vector2 p) => Mathf.Abs(_m * p.x + _b - p.y) < 1e-3f;

        private static float Snapped(float v, float min, float max) => Mathf.Clamp(Mathf.Round(v / Snap) * Snap, min, max);

        /// <summary>"y = 2x + 1", "y = -x + 3", "y = 0.5x", "y = -2".</summary>
        private static string Equation(float m, float b)
        {
            string mx = Mathf.Approximately(m, 0) ? "" : Mathf.Approximately(m, 1) ? "x" : Mathf.Approximately(m, -1) ? "-x" : Num(m) + "x";
            if (mx == "") return $"y = {Num(b)}";
            if (Mathf.Approximately(b, 0)) return $"y = {mx}";
            return b > 0 ? $"y = {mx} + {Num(b)}" : $"y = {mx} - {Num(-b)}";
        }

        private static string Num(float v) => Mathf.Approximately(v, Mathf.Round(v))
            ? Mathf.RoundToInt(v).ToString(CultureInfo.InvariantCulture)
            : v.ToString("0.0", CultureInfo.InvariantCulture);
    }
}
