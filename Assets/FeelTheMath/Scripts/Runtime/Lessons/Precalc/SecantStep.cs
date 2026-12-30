using System;
using System.Collections.Generic;
using FeelTheMath.Core;
using UnityEngine;

namespace FeelTheMath.Lessons.Precalc
{
    /// <summary>
    /// A hill f(x) = 4 - 0.4(x - 3)^2 with two points P and Q on it and the secant line through them.
    /// Explore mode: drag both points; the average rate of change is the secant's rise over run. Goal: an average
    /// rate of 0 even though the hill isn't flat in between.
    /// Squeeze mode: P stays put and you slide Q toward it. A table logs the gap and the average rate as the gap
    /// shrinks; the rates settle on one number and the secant turns into the tangent: the derivative.
    /// </summary>
    public sealed class SecantStep : LessonStep
    {
        internal const double XMin = 0, XMax = 6, YMax = 5;
        internal static double F(double x) => 4 - 0.4 * (x - 3) * (x - 3);
        internal static double Slope(double x) => -0.8 * (x - 3);
        private const double SqueezeP = 1.5;
        private static readonly double[] Gaps = { 1, 0.5, 0.1, 0.01, 0.001 };

        private readonly bool _squeeze;
        private Plot2D _plot;
        private LineRenderer _secant, _runLeg, _riseLeg, _tangent;
        private Transform _pDot, _qDot;
        private TextMesh _pLabel, _qLabel, _info, _note, _gapColumn, _rateColumn;
        private double _p, _q;
        private int _dragging, _nextGap;
        private readonly List<(double gap, double rate)> _log = new List<(double, double)>();

        public SecantStep(bool squeeze) { _squeeze = squeeze; }

        public override string Title => _squeeze ? "Squeeze the gap" : "Secant on a hill";
        public override string Instructions => _squeeze
            ? "P stays put. Hold the trigger on the graph and slide Q toward P. Then keep holding it on P: Q creeps closer and closer, but never arrives (the right stick works too).\n\n" +
              "Watch the table: as the gap shrinks, the average rate settles on one number.\n\nGet the gap below 0.01."
            : "On a curve the steepness keeps changing, so we measure it between two points.\n\n" +
              "Drag P and Q along the hill (hold the trigger near a point; the right stick moves Q). The straight line through them is the secant. " +
              "Its rise over run is the average rate of change.\n\nFind two points where the average rate is 0, but the hill is not flat between them.";

        private double Gap => _q - _p;
        private double AverageRate => (F(_q) - F(_p)) / (_q - _p);

        public override string Readout =>
            $"P at x = {Draw.F(_p, 3)}     Q at x = {Draw.F(_q, _squeeze ? 4 : 2)}     gap {Draw.F(Math.Abs(Gap), _squeeze ? 4 : 2)}     average rate {Draw.F(AverageRate, _squeeze ? 4 : 2)}";

        public override void Enter(LessonContext ctx)
        {
            Completed = false;
            _dragging = -1; _nextGap = 0; _log.Clear();
            _p = _squeeze ? SqueezeP : 1.0;
            _q = _squeeze ? SqueezeP + 2 : 2.5;

            _plot = ctx.Board.AddPlot("Hill", new Rect(0.05f, 0.08f, 0.57f, 0.86f), new Rect((float)XMin, 0, (float)(XMax - XMin), (float)YMax));
            _plot.Axes("x", "f(x)", 1, 1);
            _plot.Curve(F, Palette.Curve, 0.014f);
            _tangent = Draw.Line(_plot.Root, Palette.Slope, 0.014f);
            _secant = Draw.Line(_plot.Root, Palette.Highlight, 0.008f);
            _runLeg = Draw.Line(_plot.Root, Palette.Muted, 0.005f);
            _riseLeg = Draw.Line(_plot.Root, Palette.Muted, 0.005f);
            _pDot = Draw.Shape(PrimitiveType.Sphere, _plot.Root, Vector3.zero, Vector3.one * 0.055f, ctx.Palette.Unlit(Palette.Highlight)).transform;
            _qDot = Draw.Shape(PrimitiveType.Sphere, _plot.Root, Vector3.zero, Vector3.one * 0.055f, ctx.Palette.Unlit(Palette.Highlight)).transform;
            _pLabel = Draw.Text(_plot.Root, "P", Vector3.zero, 0.03f, Palette.Highlight);
            _qLabel = Draw.Text(_plot.Root, "Q", Vector3.zero, 0.03f, Palette.Highlight);

            var board = ctx.Board;
            float tx = board.Size.x * 0.14f;
            _info = Draw.Text(board.Content, "", new Vector3(tx, board.Size.y * 0.42f, -0.01f), 0.032f, Palette.Text, TextAnchor.UpperLeft);
            const float letters = 0.028f;
            var top = new Vector3(tx, board.Size.y * 0.02f, -0.01f);
            _gapColumn = Draw.Text(board.Content, "", top, letters, Palette.Text, TextAnchor.UpperLeft);
            _rateColumn = Draw.Text(board.Content, "", top + new Vector3(0.2f, 0, 0), letters, Palette.Text, TextAnchor.UpperLeft);
            int above = _squeeze ? Gaps.Length + 2 : 0;   // the table: its title, a line for each gap, and an empty one
            _note = Draw.Text(board.Content, "", top + Vector3.down * (above * letters * Draw.LineStep), letters, Palette.Area, TextAnchor.UpperLeft);
            Refresh(ctx);
        }

        public override void Tick(LessonContext ctx, float dt)
        {
            var input = ctx.Input;
            bool onPlot = _plot.TryPointer(input, out var at, 0.2f);
            if (_squeeze)
            {
                // The pointer brings Q to within 0.1 of P. Held there, it makes Q creep closer, as the stick does.
                double creep = input.Stick.x;
                if (input.TriggerHeld && !input.TriggerConsumed && onPlot)
                {
                    _q = Math.Max(at.x, Math.Min(_q, _p + 0.1));
                    if (at.x < _p + 0.1) creep = -1;
                }
                double speed = Math.Max(0.0005, Gap) * 1.5;   // slower near P
                _q += creep * speed * dt;
                _q = Math.Min(Math.Max(_q, _p + 0.0002), XMax);
                LogGaps();
            }
            else
            {
                if (input.TriggerDown && !input.TriggerConsumed && onPlot)
                {
                    double dp = Math.Abs(at.x - _p), dq = Math.Abs(at.x - _q);
                    _dragging = Math.Min(dp, dq) < 0.8 ? (dp <= dq ? 0 : 1) : -1;
                }
                if (!input.TriggerHeld) _dragging = -1;
                // Snap to 0.05 so exactly matching heights can be found.
                if (_dragging == 0 && onPlot) _p = Snap(at.x);
                if (_dragging == 1 && onPlot) _q = Snap(at.x);
                _q = Math.Min(Math.Max(_q + input.Stick.x * 1.2 * dt, XMin), XMax);
                if (Math.Abs(_q - _p) < 0.05) _q = _p + (_q >= _p && _p + 0.05 <= XMax || _p - 0.05 < XMin ? 0.05 : -0.05);
                if (!Completed && Math.Abs(AverageRate) < 0.03 && Math.Abs(Gap) > 1) Completed = true;
            }
            Refresh(ctx);
        }

        private static double Snap(double x) => Math.Min(Math.Max(Math.Round(x * 20) / 20, XMin), XMax);

        private void LogGaps()
        {
            // Log the average rate at each round gap Q has passed (exactly at that gap, so a fast drag still gives a clean table).
            while (_nextGap < Gaps.Length && Gap <= Gaps[_nextGap] + 1e-12)
            {
                double g = Gaps[_nextGap];
                _log.Add((g, (F(_p + g) - F(_p)) / g));
                _nextGap++;
            }
            if (!Completed && Gap <= 0.01 + 1e-12) Completed = true;
        }

        private void Refresh(LessonContext ctx)
        {
            double fp = F(_p), fq = F(_q), rate = AverageRate;
            _pDot.localPosition = _plot.Local(_p, fp, 5);
            _qDot.localPosition = _plot.Local(_q, fq, 5);
            // P above the secant and Q below it, so the line never crosses the letters.
            Vector3 along = _plot.Local(1, rate) - _plot.Local(0, 0), above = new Vector3(-along.y, along.x, 0).normalized * 0.06f;
            _pLabel.transform.localPosition = _plot.Local(_p, fp, 5) + above;
            _qLabel.transform.localPosition = _plot.Local(_q, fq, 5) - above;
            _plot.SetSlopeLine(_secant, _p, fp, rate, 10);
            Draw.SetPoints(_runLeg, new[] { _plot.Local(_p, fp, 4), _plot.Local(_q, fp, 4) });
            Draw.SetPoints(_riseLeg, new[] { _plot.Local(_q, fp, 4), _plot.Local(_q, fq, 4) });

            if (_squeeze) RefreshSqueeze(fp, fq, rate);
            else RefreshExplore(fp, fq, rate);
        }

        private void RefreshExplore(double fp, double fq, double rate)
        {
            _tangent.positionCount = 0;
            _info.text = $"average rate of change\n= rise / run\n= ({Draw.F(fq)} - {Draw.F(fp)}) / ({Draw.F(_q)} - {Draw.F(_p)})\n= {Draw.F(rate)}";
            if (Completed)
            {
                _note.color = Palette.Area;
                _note.text = Draw.Wrap("Average rate 0, but the hill climbs and falls in between! An average hides what happens inside. " +
                                       "To know the steepness AT one point, we'll shrink the gap. Press Next.", 38);
            }
            else
            {
                _note.color = Palette.Highlight;
                _note.text = Draw.Wrap(rate > 0.03 ? "From left to right, the secant goes uphill: the average rate is positive." :
                                       rate < -0.03 ? "From left to right, the secant goes downhill: the average rate is negative." :
                                       "Flat secant! Now spread P and Q more than 1 apart.", 38);
            }
        }

        private void RefreshSqueeze(double fp, double fq, double rate)
        {
            _info.text = $"gap = {Draw.F(Gap, 4)}\naverage rate = {Draw.F(rate, 4)}";
            string gaps = "gap", rates = "average rate";
            foreach (var (gap, r) in _log) { gaps += "\n" + Draw.F(gap, 3); rates += "\n" + Draw.F(r, 4); }
            _gapColumn.text = gaps;
            _rateColumn.text = rates;
            if (!Completed) { _tangent.positionCount = 0; return; }
            double m = Slope(_p);
            _plot.SetSlopeLine(_tangent, _p, fp, m, 0.9, 4);   // short and over the secant: by now they are almost the same line
            _note.text = Draw.Wrap($"The rates settle on {Draw.F(m)}: the slope of the orange tangent at P. " +
                                   "That number is the derivative, and the settling is a limit. Welcome to Calculus 1.", 38);
        }
    }
}
