using System;
using System.Collections.Generic;
using FeelTheMath.Core;
using FeelTheMath.Maths;
using UnityEngine;

namespace FeelTheMath.Lessons.Calc1
{
    /// <summary>
    /// Drag a point along a curve; the tangent line rides with it and a rise-over-run triangle shows its slope.
    /// Everywhere you drag, the slope is plotted below, so you draw the derivative curve yourself.
    /// </summary>
    public sealed class TangentStep : LessonStep
    {
        internal const double A = 0, B = 6.2;
        internal static double F(double x) => Math.Sin(x) + 0.3 * x - 0.9;

        private Plot2D _top, _bottom;
        private LineRenderer _tangent, _run, _rise, _trace, _guide;
        private Transform _dot, _slopeDot;
        private TextMesh _riseLabel;
        private const float RiseLabelWidth = 0.15f;
        private double _x = 1.0, _m;
        private readonly SortedDictionary<int, double> _traced = new SortedDictionary<int, double>();
        private CoverageTracker _coverage = new CoverageTracker(A, B, 20);
        private bool _revealed;

        public override string Title => "The slope at a point";
        public override string Instructions =>
            "Point at the top graph and hold the trigger, then drag left and right (or use the right stick).\n\n" +
            "The orange tangent line just touches the curve. Its steepness is the derivative at that point.\n\n" +
            "Sweep the whole curve: below, you are drawing the slope everywhere. Find where it's flat: the hilltops and valleys.";

        public override string Readout
        {
            get
            {
                string where = Math.Abs(_m) < 0.08 ? "flat: a top or a bottom" : _m > 0 ? "uphill" : "downhill";
                return $"x = {Draw.F(_x)}     height f(x) = {Draw.F(F(_x))}     slope f'(x) = {Draw.F(_m)}   ({where})     explored {Mathf.RoundToInt((float)_coverage.Fraction * 100)}%";
            }
        }

        public override void Enter(LessonContext ctx)
        {
            Completed = false; _revealed = false;
            _traced.Clear();
            _coverage = new CoverageTracker(A, B, 20);
            _top = ctx.Board.AddPlot("Function", new Rect(0.07f, 0.5f, 0.86f, 0.46f), new Rect((float)A, -1.5f, (float)(B - A), 3.5f));
            _top.Axes("x", "f(x)", 1, 1);
            _top.Curve(F, Palette.Curve, 0.012f);

            _bottom = ctx.Board.AddPlot("Derivative", new Rect(0.07f, 0.05f, 0.86f, 0.36f), new Rect((float)A, -1.0f, (float)(B - A), 2.6f));
            _bottom.Axes("x", "slope f'(x)", 1, 0.5);
            _guide = _bottom.Curve(x => Calculus.Derivative(F, x), new Color(Palette.Slope.r, Palette.Slope.g, Palette.Slope.b) * 0.45f, 0.004f);
            _guide.enabled = false;
            _trace = Draw.Line(_bottom.Root, Palette.Slope, 0.01f);

            _tangent = Draw.Line(_top.Root, Palette.Slope, 0.008f);
            _run = Draw.Line(_top.Root, Palette.Muted, 0.004f);
            _rise = Draw.Line(_top.Root, Palette.Highlight, 0.006f);
            _riseLabel = Draw.Text(_top.Root, "", Vector3.zero, 0.024f, Palette.Highlight, TextAnchor.MiddleLeft);
            _dot = Draw.Shape(PrimitiveType.Sphere, _top.Root, Vector3.zero, Vector3.one * 0.05f, ctx.Palette.Unlit(Palette.Highlight)).transform;
            _slopeDot = Draw.Shape(PrimitiveType.Sphere, _bottom.Root, Vector3.zero, Vector3.one * 0.035f, ctx.Palette.Unlit(Palette.Slope)).transform;
            Refresh();
        }

        public override void Tick(LessonContext ctx, float dt)
        {
            var input = ctx.Input;
            if (input.TriggerHeld && !input.TriggerConsumed && _top.TryPointer(input, out var p, 0.3f))
                _x = p.x;
            _x += input.Stick.x * 1.5 * dt;
            _x = Calculus.Clamp(_x, A, B);
            Refresh();
            if (_coverage.Fraction >= 0.7 && !_revealed)
            {
                _revealed = true;
                _guide.enabled = true; // show the true derivative so they can compare with what they drew
                Completed = true;
            }
        }

        private void Refresh()
        {
            double y = F(_x);
            _m = Calculus.Derivative(F, _x);
            _coverage.Visit(_x);
            _traced[(int)Math.Round(_x * 40)] = _m;

            _dot.localPosition = _top.Local(_x, y, 4);
            _top.SetSlopeLine(_tangent, _x, y, _m, 1.4);

            // Rise over run triangle with a run of 1.
            double x1 = Math.Min(_x + 1, B);
            double run = x1 - _x;
            Draw.SetPoints(_run, new[] { _top.Local(_x, y, 3), _top.Local(x1, y, 3) });
            Draw.SetPoints(_rise, new[] { _top.Local(x1, y, 3), _top.Local(x1, y + _m * run, 3) });
            var at = _top.Local(x1, y + _m * run * 0.5, 3) + new Vector3(0.02f, 0, 0);
            // Near the right end the label would cover the axis name, x: stay above it.
            var axisEnd = _top.Local(B, 0);
            if (at.x + RiseLabelWidth > axisEnd.x && Mathf.Abs(at.y - axisEnd.y) < 0.065f) at.y = axisEnd.y + 0.065f;
            _riseLabel.transform.localPosition = at;
            _riseLabel.text = $"rise {Draw.F(_m * run)}\nrun {Draw.F(run)}";   // two short lines: one long one ran off the board there

            _slopeDot.localPosition = _bottom.Local(_x, Calculus.Clamp(_m, -1.0, 1.6), 4);
            var pts = new List<Vector3>(_traced.Count);
            foreach (var kv in _traced) pts.Add(_bottom.Local(kv.Key / 40.0, Calculus.Clamp(kv.Value, -1.0, 1.6), 3));
            Draw.SetPoints(_trace, pts);
        }
    }
}
