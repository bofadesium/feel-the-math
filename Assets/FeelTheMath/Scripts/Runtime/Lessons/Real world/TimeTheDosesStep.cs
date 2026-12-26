using System;
using System.Collections.Generic;
using FeelTheMath.Core;
using FeelTheMath.Maths;
using UnityEngine;

namespace FeelTheMath.Lessons.RealWorld
{
    /// <summary>
    /// A pill at regular hours while the body keeps breaking the medicine down. What is left of all earlier doses is a
    /// geometric series, so the peaks level off at D / (1 - r). The learner keeps the level in a safe range.
    /// </summary>
    public sealed class TimeTheDosesStep : LessonStep
    {
        internal const double Low = 150, High = 400;
        private const float Hours = 72, Top = 1000, HoursPerSecond = 6;

        private Dial _dose, _interval, _halfLife;
        private Plot2D _plot;
        private LineRenderer _curve;
        private Transform _dot;
        private GlassTank _body;
        private TextMesh _sum, _note;
        private double _t;

        private Dosing Now => new Dosing(_dose.Value, _interval.Value, _halfLife.Value);

        public override string Title => "Time the doses";
        public override string Instructions =>
            "Someone takes a pill every few hours. Their body removes half of what is left in every half-life.\n\n" +
            "Right after a dose the body holds D + Dr + Dr^2 + ...: a geometric series, where r is the part left when the next pill comes.\n\n" +
            $"Goal: once the peaks level off, stay between the green lines, {Low:F0} to {High:F0} mg.\n\nThe medicine and its numbers are made up.";

        public override string Readout => _plot == null ? "" :
            $"hour {Draw.F(_t, 0)}     in the body {Draw.F(Now.Amount(_t), 0)} mg     r = {Draw.F(Now.Kept)}     peaks head for {Draw.F(Now.HighestPeak, 0)} mg";

        public override void Enter(LessonContext ctx)
        {
            Completed = false; _t = 0;
            var c = ctx.Board.Content;
            _plot = ctx.Board.AddPlot("Level", new Rect(0.07f, 0.1f, 0.41f, 0.78f), new Rect(0, 0, Hours, Top));
            _plot.Axes("t (h)", "", 12, 200);
            Draw.Text(_plot.Root, "medicine in the body (mg)", new Vector3(-_plot.Size.x / 2, _plot.Size.y / 2 + 0.045f, -0.004f), 0.03f, Palette.Axis, TextAnchor.MiddleLeft);
            foreach (double y in new[] { Low, High }) Draw.Line(_plot.Root, Palette.Area, 0.006f, _plot.Local(0, y), _plot.Local(Hours, y));
            _curve = Draw.Line(_plot.Root, Palette.Curve, 0.008f);
            _dot = Draw.Shape(PrimitiveType.Sphere, _plot.Root, Vector3.zero, Vector3.one * 0.035f, ctx.Palette.Unlit(Palette.Highlight)).transform;

            _dose = new Dial(ctx, new Vector2(Scene.Right, 0.58f), 200, 50, 400, 50, v => $"dose D   {v:F0} mg", Refresh);
            _interval = new Dial(ctx, new Vector2(Scene.Right, 0.46f), 12, 4, 24, 2, v => $"one every   {v:F0} h", Refresh);
            _halfLife = new Dial(ctx, new Vector2(Scene.Right, 0.34f), 6, 2, 12, 1, v => $"half-life   {v:F0} h", Refresh);
            _sum = Draw.Text(c, "", new Vector3(Scene.Right, 0.24f, -0.01f), 0.027f, Palette.Text, TextAnchor.UpperLeft);
            _note = Draw.Text(c, "", new Vector3(Scene.Right, 0.02f, -0.01f), 0.027f, Palette.Text, TextAnchor.UpperLeft);

            _body = new GlassTank(Scene.Bench(ctx), ctx.Palette, Vector3.zero, new Vector3(0.3f, 0.24f, 0.2f), 600, Palette.Solid);
            _body.Mark(ctx.Palette, Low, $"{Low:F0} mg", Palette.Area);
            _body.Mark(ctx.Palette, High, $"{High:F0} mg", Palette.Area);
            Refresh();
        }

        private void Refresh()
        {
            var now = Now;
            _t = 0;
            // Straight up at each dose, then down in small steps. A corner this sharp loses its tip when it is drawn, so
            // each peak is a line's width flat.
            double flat = 0.0045 / _plot.Size.x * Hours;
            var points = new List<Vector3>();
            for (int n = 0; n * now.Interval < Hours; n++)
            {
                double from = n * now.Interval, to = Math.Min(Hours, from + now.Interval);
                if (n == 0) points.Add(_plot.Local(0, 0, 2));
                points.Add(_plot.Local(from, Math.Min(Top, now.Peak(n + 1)), 2));
                for (int k = 0; k <= 10; k++)
                {
                    double u = flat + (to - from - flat) * k / 10;
                    points.Add(_plot.Local(from + u, Math.Min(Top, now.Peak(n + 1) * (k == 0 ? 1 : Math.Pow(0.5, u / now.HalfLife))), 2));
                }
            }
            Draw.SetPoints(_curve, points);

            double high = now.HighestPeak, low = now.SteadyLow;
            _sum.text = $"r = (1/2)^({now.Interval:F0}/{now.HalfLife:F0}) = {Draw.F(now.Kept)}\npeaks: D / (1 - r) = {Draw.F(high, 0)} mg\nlows: peak - D = {Draw.F(low, 0)} mg";
            bool safe = low >= Low && high <= High;
            if (safe) Completed = true;
            _note.text = Draw.Wrap(safe ? "Safe: it never runs too low or too high. Now change the half-life and find a new plan."
                : low < Low && high > High ? "Too high after a pill and too low before the next. Smaller doses, closer together, swing less."
                : low < Low ? "It runs too low before the next pill. Try pills closer together (a larger r) or a larger dose."
                : "It builds up too high. Try a smaller dose, or more time between pills.", 44);
            _note.color = safe ? Palette.Area : Palette.Text;
            Show();
        }

        private void Show()
        {
            double amount = Now.Amount(_t);
            _dot.localPosition = _plot.Local(_t, Math.Min(Top, amount), 4);
            _body.Set(amount);
        }

        public override void Tick(LessonContext ctx, float dt)
        {
            _t += dt * HoursPerSecond;
            if (_t > Hours) _t = 0;   // three days, again and again
            Show();
        }
    }
}
