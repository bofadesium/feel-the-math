using System;
using System.Collections.Generic;
using FeelTheMath.Core;
using UnityEngine;

namespace FeelTheMath.Lessons.Calc2
{
    /// <summary>
    /// Add a series one term at a time. Left: 1/2 + 1/4 + 1/8 + ... fills a unit square, each term half of what's
    /// left, so the partial sums close in on 1. Right: the partial sums of that geometric series and of the
    /// harmonic series 1 + 1/2 + 1/3 + ... side by side. Both have terms shrinking to 0; only one converges.
    /// </summary>
    public sealed class PartialSumsStep : LessonStep
    {
        internal const int MaxTerms = 20, TermsToFinish = 12;

        internal static double Geometric(int n) { double s = 0; for (int k = 1; k <= n; k++) s += Math.Pow(0.5, k); return s; }
        internal static double Harmonic(int n) { double s = 0; for (int k = 1; k <= n; k++) s += 1.0 / k; return s; }

        private LessonContext _ctx;
        private Plot2D _square, _sums;
        private TextMesh _note;
        private int _n;
        private float _stickCooldown;
        private readonly List<GameObject> _pieces = new List<GameObject>();
        private readonly List<GameObject> _dots = new List<GameObject>();

        public override string Title => "Add it up: partial sums";
        public override string Instructions =>
            "Pull the trigger (or push the right stick up / up arrow) to add the next term. Stick down takes one away.\n\n" +
            "Left: 1/2 + 1/4 + 1/8 + ... Each term fills half of the empty part of a 1 by 1 square.\n\n" +
            $"Right: the partial sums S_n of that series (green) and of 1 + 1/2 + 1/3 + ... (orange). Add {TermsToFinish} terms. Which one settles down?";

        public override string Readout =>
            $"terms n = {_n}     geometric S_n = {Draw.F(Geometric(_n), 4)} (gap to 1: {Draw.F(1 - Geometric(_n), 4)})     harmonic S_n = {Draw.F(Harmonic(_n), 3)}";

        public override void Enter(LessonContext ctx)
        {
            _ctx = ctx;
            Completed = false; _n = 0;
            _pieces.Clear(); _dots.Clear();
            var board = ctx.Board;
            // A square: 0.26 of the board's 2.3 m width and 0.444 of its 1.35 m height are both about 0.6 m.
            _square = board.AddPlot("Square", new Rect(0.04f, 0.3f, 0.26f, 0.444f), new Rect(0, 0, 1, 1));
            Draw.SetPoints(Draw.Line(_square.Root, Palette.Axis, 0.004f),
                new[] { _square.Local(0, 0), _square.Local(1, 0), _square.Local(1, 1), _square.Local(0, 1), _square.Local(0, 0) });
            Draw.Text(board.Content, "area 1", new Vector3(-board.Size.x * 0.33f, -board.Size.y * 0.26f, -0.01f), 0.028f, Palette.Muted);

            _sums = board.AddPlot("PartialSums", new Rect(0.4f, 0.12f, 0.56f, 0.8f), new Rect(0, 0, MaxTerms, 4));
            _sums.Axes("n", "S_n", 2, 1);
            _sums.Curve(x => 1, Palette.Area, 0.003f);
            Draw.Text(_sums.Root, "1", _sums.Local(MaxTerms, 1) + new Vector3(0.03f, 0, 0), 0.024f, Palette.Area, TextAnchor.MiddleLeft);
            _note = Draw.Text(board.Content, "", new Vector3(-board.Size.x * 0.47f, -board.Size.y * 0.32f, -0.01f), 0.022f, Palette.Text, TextAnchor.UpperLeft);
        }

        public override void Tick(LessonContext ctx, float dt)
        {
            var input = ctx.Input;
            _stickCooldown -= dt;
            if (input.TriggerDown && !input.TriggerConsumed) SetTerms(_n >= MaxTerms ? 0 : _n + 1);
            else if (_stickCooldown <= 0 && input.Stick.y > 0.6f) { SetTerms(_n + 1); _stickCooldown = 0.35f; }
            else if (_stickCooldown <= 0 && input.Stick.y < -0.6f) { SetTerms(_n - 1); _stickCooldown = 0.35f; }
        }

        private void SetTerms(int n)
        {
            n = Mathf.Clamp(n, 0, MaxTerms);
            foreach (var go in _pieces) UnityEngine.Object.Destroy(go);
            foreach (var go in _dots) UnityEngine.Object.Destroy(go);
            _pieces.Clear(); _dots.Clear();
            _n = n;

            // Each term takes half of the empty rectangle, alternating a left half and a bottom half.
            double x0 = 0, y0 = 0, x1 = 1, y1 = 1;
            for (int k = 1; k <= n; k++)
            {
                double fx0 = x0, fy0 = y0, fx1, fy1;
                if (k % 2 == 1) { fx1 = (x0 + x1) / 2; fy1 = y1; x0 = fx1; }
                else { fx1 = x1; fy1 = (y0 + y1) / 2; y0 = fy1; }
                var a = _square.Local(fx0, fy0); var b = _square.Local(fx1, fy1);
                var color = k % 2 == 1 ? Palette.Area : Color.Lerp(Palette.Area, Palette.Curve, 0.5f);
                var piece = Draw.Shape(PrimitiveType.Cube, _square.Root, new Vector3((a.x + b.x) / 2, (a.y + b.y) / 2, -0.015f),
                    new Vector3(Mathf.Abs(b.x - a.x) * 0.97f, Mathf.Abs(b.y - a.y) * 0.97f, 0.01f), _ctx.Palette.Lit(color));
                _pieces.Add(piece);
                if (k <= 4)
                    _pieces.Add(Draw.Text(_square.Root, $"1/{1 << k}", new Vector3((a.x + b.x) / 2, (a.y + b.y) / 2, -0.03f), 0.022f / Mathf.Sqrt(k), Palette.Background).gameObject);
            }

            for (int k = 1; k <= n; k++)
            {
                _dots.Add(Draw.Shape(PrimitiveType.Sphere, _sums.Root, _sums.Local(k, Geometric(k), 3), Vector3.one * 0.022f, _ctx.Palette.Unlit(Palette.Area)));
                _dots.Add(Draw.Shape(PrimitiveType.Sphere, _sums.Root, _sums.Local(k, Math.Min(4, Harmonic(k)), 3), Vector3.one * 0.022f, _ctx.Palette.Unlit(Palette.Slope)));
            }

            if (n >= TermsToFinish) Completed = true;
            _note.text = Completed
                ? Draw.Wrap("Both series have terms that shrink to 0. The geometric one converges: its partial sums close in on 1. " +
                            "The harmonic one diverges: it slows down but never stops, passing every number eventually (like ln n).", 46)
                : "";
        }
    }
}
