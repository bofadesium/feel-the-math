using System;
using System.Collections.Generic;
using FeelTheMath.Core;
using FeelTheMath.Lessons.RealWorld;
using UnityEngine;

namespace FeelTheMath.Lessons.Teaching
{
    /// <summary>
    /// The moving picture on the right half of the board while the learner is back at the source: one for every concept,
    /// with a line under it that says what is happening right now.
    /// </summary>
    internal abstract class SourcePicture
    {
        /// <summary>The part of the board it fills, board metres.</summary>
        private const float Left = 0.16f, Right = 1.02f, Bottom = -0.32f, Top = 0.54f;
        private const float CenterX = (Left + Right) / 2, CenterY = (Bottom + Top) / 2, Wide = Right - Left, Tall = Top - Bottom;

        private readonly Palette Palette;
        private readonly Transform Root;
        private readonly TextMesh _caption;
        private string _said;
        private float _start = -1;

        public static SourcePicture For(string concept, LessonContext ctx)
        {
            switch (concept)
            {
                case "limit": return new ClosingIn(ctx);
                case "derivative": return new ShrinkingStep(ctx);
                case "chain": return new Belts(ctx);
                case "implicit": return new RoundTheCircle(ctx);
                case "extrema": return new HillWalk(ctx);
                case "integral": return new ThinnerBlocks(ctx);
                case "ftc": return new GrowingTotal(ctx);
                case "usub": return new TwoRulers(ctx);
                default: return null;
            }
        }

        private SourcePicture(LessonContext ctx)
        {
            Palette = ctx.Palette;
            Root = new GameObject("Picture").transform;
            Root.SetParent(ctx.Board.Content, false);
            _caption = Draw.Text(Root, "", new Vector3(CenterX, -0.45f, -0.01f), 0.03f, Palette.Highlight);
        }

        public void Tick(float time)
        {
            if (_start < 0) _start = time;
            Move(time - _start);
        }

        protected abstract void Move(float time);

        private void Say(string text)
        {
            if (text == _said) return;
            _said = text;
            Draw.Fit(_caption, text, Wide + 0.08f, 0.03f, 0.024f, maxLines: 2);
        }

        /// <summary>A graph that fills the picture, or the part of its height between two fractions.</summary>
        private Plot2D Graph(Rect domain, string x, string y, double gridX, double gridY, bool numbers, float from = 0, float to = 1)
        {
            var plot = new Plot2D(Root, "Graph", new Vector3(CenterX, Bottom + Tall * (from + to) / 2, 0), new Vector2(Wide, Tall * (to - from)), domain);
            plot.Axes(x, y, gridX, gridY, numbers);
            return plot;
        }

        private Transform Dot(Transform parent, Color color, float size = 0.034f) =>
            Draw.Shape(PrimitiveType.Sphere, parent, Vector3.zero, new Vector3(size, size, 0.01f), Palette.Unlit(color)).transform;

        private static LineRenderer Ring(Transform parent, Color color, float width, Vector3 center, float radius)
        {
            var points = new Vector3[49];
            for (int i = 0; i < points.Length; i++) points[i] = center + Around(i * 7.5f) * radius;
            return Draw.Line(parent, color, width, points);
        }

        private static Vector3 Around(float degrees) => new Vector3(Mathf.Cos(degrees * Mathf.Deg2Rad), Mathf.Sin(degrees * Mathf.Deg2Rad), 0);

        private static void Between(LineRenderer line, Vector3 a, Vector3 b) => Draw.SetPoints(line, new[] { a, b });

        /// <summary>Which of a row of stops the picture is at, and how far on the way to the next one (0 to 1). It rests at each.</summary>
        private static (int stop, float on) Stops(float time, int count, float rest, float move)
        {
            float t = time % (count * (rest + move)), each = rest + move;
            int stop = Mathf.Min(count - 1, (int)(t / each));
            float on = Mathf.Clamp01((t - stop * each - rest) / move);
            return (stop, stop == count - 1 ? 0 : Mathf.SmoothStep(0, 1, on));
        }

        // ---------------------------------------------------------------- one for each concept

        /// <summary>Limits: from both sides toward a hole in the line.</summary>
        private sealed class ClosingIn : SourcePicture
        {
            private readonly Plot2D _plot;
            private readonly Transform _below, _above;
            private readonly LineRenderer _belowOut, _aboveOut;

            public ClosingIn(LessonContext ctx) : base(ctx)
            {
                _plot = Graph(new Rect(0, 0.6f, 4, 4.8f), "in", "out", 1, 1, true);
                _plot.Curve(x => x + 1, Palette.Curve);
                Vector3 hole = _plot.Local(2, 3, 5.5f);   // in front of the dots, which disappear into it
                Draw.Shape(PrimitiveType.Sphere, _plot.Root, hole, new Vector3(0.036f, 0.036f, 0.002f), Palette.Unlit(Palette.BoardColor));
                Ring(_plot.Root, Palette.Curve, 0.006f, hole + Vector3.back * 0.004f, 0.018f);
                _belowOut = Draw.Line(_plot.Root, Palette.Highlight, 0.004f, Vector3.zero, Vector3.right);
                _aboveOut = Draw.Line(_plot.Root, Palette.Highlight, 0.004f, Vector3.zero, Vector3.right);
                _below = Dot(_plot.Root, Palette.Highlight);
                _above = Dot(_plot.Root, Palette.Highlight);
            }

            protected override void Move(float time)
            {
                var (stop, on) = Stops(time, 4, 1.6f, 0.9f);
                double away = Math.Pow(10, -(stop + on));
                Vector3 a = _plot.Local(2 - away, 3 - away, 4), b = _plot.Local(2 + away, 3 + away, 4);
                _below.localPosition = a;
                _above.localPosition = b;
                Between(_belowOut, _plot.Local(0, 3 - away, 1.5f), new Vector3(a.x, a.y, -0.006f));
                Between(_aboveOut, _plot.Local(0, 3 + away, 1.5f), new Vector3(b.x, b.y, -0.006f));
                double step = Math.Pow(10, -stop);
                Say($"In {Draw.F(2 - step, stop)}, out {Draw.F(3 - step, stop)}.  In {Draw.F(2 + step, stop)}, out {Draw.F(3 + step, stop)}." + (stop == 3 ? " Both head for 3, though nothing is there." : ""));
            }
        }

        /// <summary>Derivatives: the steepness between two points, over a smaller and smaller step.</summary>
        private sealed class ShrinkingStep : SourcePicture
        {
            private readonly Plot2D _plot;
            private readonly Transform _from, _to;
            private readonly LineRenderer _slope, _run, _rise;

            public ShrinkingStep(LessonContext ctx) : base(ctx)
            {
                _plot = Graph(new Rect(0, 0, 2.5f, 5.2f), "time", "distance", 1, 1, false);
                _plot.Curve(t => t * t, Palette.Curve, to: Math.Sqrt(5.2));   // stops at the top of the graph
                _slope = Draw.Line(_plot.Root, Palette.Slope, 0.008f, Vector3.zero, Vector3.right);
                _run = Draw.Line(_plot.Root, Palette.Highlight, 0.005f, Vector3.zero, Vector3.right);
                _rise = Draw.Line(_plot.Root, Palette.Highlight, 0.005f, Vector3.zero, Vector3.right);
                _from = Dot(_plot.Root, Palette.Chalk);
                _to = Dot(_plot.Root, Palette.Highlight);
            }

            protected override void Move(float time)
            {
                var (stop, on) = Stops(time, 4, 1.6f, 0.9f);
                double h = Math.Pow(10, -(stop + on)), end = (1 + h) * (1 + h);
                _from.localPosition = _plot.Local(1, 1, 5);
                _to.localPosition = _plot.Local(1 + h, end, 5);
                Between(_run, _plot.Local(1, 1, 3), _plot.Local(1 + h, 1, 3));
                Between(_rise, _plot.Local(1 + h, 1, 3), _plot.Local(1 + h, end, 3));
                _plot.SetSlopeLine(_slope, 1, 1, 2 + h, 3);
                double step = Math.Pow(10, -stop);
                Say($"Over a step of {Draw.F(step, stop)}: speed {Draw.F(2 + step, stop)}." + (stop == 3 ? " It closes in on 2." : ""));
            }
        }

        /// <summary>The chain rule: three wheels joined by belts, 3 times as fast and then 2 times as fast.</summary>
        private sealed class Belts : SourcePicture
        {
            private readonly Transform _a, _b, _c;
            private readonly TextMesh _aTurns, _bTurns, _cTurns;

            public Belts(LessonContext ctx) : base(ctx)
            {
                Vector3 a = new Vector3(0.37f, 0.27f, -0.006f), b = new Vector3(0.84f, 0.27f, -0.006f), c = new Vector3(0.84f, -0.14f, -0.006f);
                const float big = 0.198f, small = 0.066f, wide = 0.13f, last = 0.065f;
                Belt(a, big, b, small);
                Belt(b, wide, c, last);
                _a = Wheel(a, big, Palette.Curve);
                Ring(Root, Palette.Curve, 0.005f, b, small);
                _b = Wheel(b, wide, Palette.Curve);
                _c = Wheel(c, last, Palette.Slope);
                _aTurns = Draw.Text(Root, "", new Vector3(a.x, a.y - big - 0.06f, -0.01f), 0.03f, Palette.Text);
                _bTurns = Draw.Text(Root, "", new Vector3(b.x, b.y + wide + 0.045f, -0.01f), 0.03f, Palette.Text);
                _cTurns = Draw.Text(Root, "", new Vector3(c.x, c.y - last - 0.045f, -0.01f), 0.03f, Palette.Slope);
                Draw.Text(Root, "x 3", new Vector3((a.x + b.x) / 2 + 0.03f, a.y, -0.01f), 0.036f, Palette.Highlight);
                Draw.Text(Root, "x 2", new Vector3(b.x, (b.y - wide + c.y + last) / 2, -0.01f), 0.03f, Palette.Highlight);
            }

            private Transform Wheel(Vector3 center, float radius, Color color)
            {
                var wheel = new GameObject("Wheel").transform;
                wheel.SetParent(Root, false);
                wheel.localPosition = center;
                Ring(wheel, color, 0.007f, Vector3.zero, radius);
                Draw.Line(wheel, color, 0.005f, Vector3.zero, Vector3.right * radius);
                var mark = Dot(wheel, Palette.Highlight, Mathf.Min(0.034f, radius * 0.45f));
                mark.localPosition = new Vector3(radius, 0, -0.004f);
                return wheel;
            }

            /// <summary>The two straight parts of a belt round two wheels.</summary>
            private void Belt(Vector3 p, float r, Vector3 q, float s)
            {
                float along = Mathf.Atan2(q.y - p.y, q.x - p.x) * Mathf.Rad2Deg, open = Mathf.Acos((r - s) / (q - p).magnitude) * Mathf.Rad2Deg;
                foreach (float at in new[] { along + open, along - open })
                    Draw.Line(Root, Palette.Muted, 0.006f, p + Around(at) * r, q + Around(at) * s);
            }

            protected override void Move(float time)
            {
                float turns = Mathf.Clamp01(time % 13 / 10);   // one turn of the first wheel, then a rest
                _a.localRotation = Quaternion.Euler(0, 0, 90 - 360 * turns);
                _b.localRotation = Quaternion.Euler(0, 0, 90 - 3 * 360 * turns);
                _c.localRotation = Quaternion.Euler(0, 0, 90 - 6 * 360 * turns);
                float shown = Mathf.Floor(turns * 10 + 1e-3f) / 10;   // cut first, so that the three numbers fit together
                Count(_aTurns, shown);
                Count(_bTurns, 3 * shown);
                Count(_cTurns, 6 * shown);
                Say("3 times as fast, then 2 times as fast: 3 x 2 = 6 times as fast.");
            }

            private static void Count(TextMesh text, float turns)
            {
                string s = turns == 1 ? "1 turn" : $"{Draw.F(Math.Floor(turns * 10 + 1e-3) / 10, turns == Mathf.Round(turns) ? 0 : 1)} turns";
                if (text.text != s) text.text = s;
            }
        }

        /// <summary>Implicit differentiation: on a circle, when one of x and y moves the other has to.</summary>
        private sealed class RoundTheCircle : SourcePicture
        {
            private readonly Plot2D _plot;
            private readonly Transform _dot;
            private readonly LineRenderer _x, _y, _slope;

            public RoundTheCircle(LessonContext ctx) : base(ctx)
            {
                _plot = Graph(new Rect(-6.4f, -6.4f, 12.8f, 12.8f), "x", "y", 2, 2, false);
                Ring(_plot.Root, Palette.Curve, 0.008f, _plot.Local(0, 0, 2), 5 * _plot.Size.x / 12.8f);
                _x = Draw.Line(_plot.Root, Palette.Highlight, 0.005f, Vector3.zero, Vector3.right);
                _y = Draw.Line(_plot.Root, Palette.Highlight, 0.005f, Vector3.zero, Vector3.right);
                _slope = Draw.Line(_plot.Root, Palette.Slope, 0.008f, Vector3.zero, Vector3.right);
                _dot = Dot(_plot.Root, Palette.Chalk);
            }

            protected override void Move(float time)
            {
                // It rests at (3, 4), then goes round clockwise.
                float t = time % 27, angle = 53.13f - 360 * Mathf.Clamp01((t - 3) / 24);
                Vector3 at = Around(angle), along = Around(angle - 90) * 2.6f;
                double x = 5 * at.x, y = 5 * at.y;
                _dot.localPosition = _plot.Local(x, y, 5);
                Between(_x, _plot.Local(0, y, 2.5f), _plot.Local(x, y, 2.5f));
                Between(_y, _plot.Local(x, 0, 2.5f), _plot.Local(x, y, 2.5f));
                Between(_slope, _plot.Local(x - along.x, y - along.y, 3), _plot.Local(x + along.x, y + along.y, 3));
                string steep = Math.Abs(y) < 0.3 ? "straight up and down" : Draw.F(-x / y, 2);
                Say($"x = {Draw.F(x, 1)}, y = {Draw.F(y, 1)}. Both change. Steepness: {steep}");
            }
        }

        /// <summary>Highest and lowest points: a walk over a top, a flat spot that is neither, a bottom, and an end that beats them all.</summary>
        private sealed class HillWalk : SourcePicture
        {
            private static readonly double[] At = { 0.3, 1, 2.6, 4.2, 5 };
            private static readonly string[] There =
            {
                "The start: the lowest point of all, and it isn't flat.", "Flat, and up turns into down: a top.", "Flat, but it keeps going down: no top and no bottom.",
                "Flat, and down turns into up: a bottom.", "The end: the highest point of all, and it isn't flat."
            };
            private readonly Plot2D _plot;
            private readonly Transform _walker;
            private readonly LineRenderer _slope;

            public HillWalk(LessonContext ctx) : base(ctx)
            {
                _plot = Graph(new Rect(0, 5.2f, 5.3f, 8.4f), "", "height", 1, 2, false);
                _plot.Curve(Height, Palette.Curve, from: At[0], to: At[4]);
                _slope = Draw.Line(_plot.Root, Palette.Slope, 0.008f, Vector3.zero, Vector3.right);
                _walker = Dot(_plot.Root, Palette.Highlight);
            }

            // Its steepness is (x - 1)(x - 2.6)^2(x - 4.2): zero at the three flat spots, without a change of sign at the middle one.
            private static double Height(double x) => ((((x / 5 - 2.6) * x + 38 / 3.0) * x - 28.496) * x + 28.392) * x;
            private static double Steepness(double x) => (x - 1) * (x - 2.6) * (x - 2.6) * (x - 4.2);

            protected override void Move(float time)
            {
                var (stop, on) = Stops(time, 5, 2.4f, 2.2f);
                double x = stop == 4 ? At[4] : At[stop] + (At[stop + 1] - At[stop]) * on, m = Steepness(x);
                _walker.localPosition = _plot.Local(x, Height(x), 5);
                float w = 0.11f / Mathf.Sqrt(1 + Mathf.Pow((float)m * _plot.Size.y / _plot.Domain.height * _plot.Domain.width / _plot.Size.x, 2));   // as long as it is when flat
                double half = w * _plot.Domain.width / _plot.Size.x;
                Between(_slope, _plot.Local(x - half, Height(x) - m * half, 3), _plot.Local(x + half, Height(x) + m * half, 3));
                Say(on > 0 && on < 1 ? (m > 0 ? "Going up." : "Going down.") : There[on < 1 ? stop : stop + 1]);   // easing can reach 1 just before the next leg
            }
        }

        /// <summary>Integrals: the same area with 4, 8, 16 and 32 blocks.</summary>
        private sealed class ThinnerBlocks : SourcePicture
        {
            private readonly Plot2D _plot;
            private readonly AreaBlocks[] _blocks = new AreaBlocks[4];
            private readonly LineRenderer _edges;
            private readonly double[] _sums = new double[4];
            private int _shown = -1;

            private static double Speed(double t) => 2.2 + 1.5 * Math.Sin(1.1 * t - 0.6) + 0.3 * t;
            private static double Distance(double t) => 2.2 * t - 1.5 / 1.1 * Math.Cos(1.1 * t - 0.6) + 0.15 * t * t;

            public ThinnerBlocks(LessonContext ctx) : base(ctx)
            {
                _plot = Graph(new Rect(0, 0, 6, 5.6f), "time", "speed", 1, 1, false);
                for (int k = 0; k < 4; k++)
                {
                    _blocks[k] = new AreaBlocks(_plot, Palette, 4 << k);
                    for (int i = 0; i < _blocks[k].Count; i++) _sums[k] += Speed(i * _blocks[k].Width) * _blocks[k].Width;
                }
                _plot.Curve(Speed, Palette.Curve);
                _edges = Draw.Line(_plot.Root, Palette.Area, 0.004f, Vector3.zero, Vector3.right);
            }

            protected override void Move(float time)
            {
                int k = (int)(time % 9.6f / 2.4f);
                if (k == _shown) return;
                _shown = k;
                foreach (var b in _blocks) b.Clear();
                var blocks = _blocks[k];
                var edge = new List<Vector3>();
                for (int i = 0; i < blocks.Count; i++)
                {
                    double from = i * blocks.Width, v = Speed(from);
                    blocks.Set(i, double.MaxValue, v);
                    edge.Add(_plot.Local(from, 0, 1.2f)); edge.Add(_plot.Local(from, v, 1.2f)); edge.Add(_plot.Local(from + blocks.Width, v, 1.2f)); edge.Add(_plot.Local(from + blocks.Width, 0, 1.2f));
                }
                Draw.SetPoints(_edges, edge);
                Say($"{blocks.Count} blocks add up to {Draw.F(_sums[k], 1)}. The exact area is {Draw.F(Distance(6) - Distance(0), 1)}.");
            }
        }

        /// <summary>The fundamental theorem: the area so far, and its total, which grows as fast as the graph is high.</summary>
        private sealed class GrowingTotal : SourcePicture
        {
            private const int Blocks = 48;
            private readonly Plot2D _rate, _total;
            private readonly AreaBlocks _area;
            private readonly LineRenderer _height, _sofar, _slope;
            private readonly Transform _dot;

            private static double Rate(double x) => 1.7 + 1.2 * Math.Sin(1.15 * x);
            private static double Total(double x) => 1.7 * x + 1.2 / 1.15 * (1 - Math.Cos(1.15 * x));

            public GrowingTotal(LessonContext ctx) : base(ctx)
            {
                _rate = Graph(new Rect(0, 0, 6, 3.3f), "", "speed", 1, 1, false, 0.56f, 1);
                _total = Graph(new Rect(0, 0, 6, 11.5f), "time", "distance so far", 1, 1, false, 0, 0.42f);
                _area = new AreaBlocks(_rate, Palette, Blocks);
                _rate.Curve(Rate, Palette.Curve);
                _total.Curve(Total, Palette.Grid, 0.005f);
                _height = Draw.Line(_rate.Root, Palette.Highlight, 0.008f, Vector3.zero, Vector3.right);
                _sofar = Draw.Line(_total.Root, Palette.Area, 0.008f, Vector3.zero, Vector3.right);
                _sofar.transform.localPosition = new Vector3(0, 0, -0.002f);   // in front of the grey curve
                _slope = Draw.Line(_total.Root, Palette.Slope, 0.008f, Vector3.zero, Vector3.right);
                _dot = Dot(_total.Root, Palette.Highlight);
            }

            protected override void Move(float time)
            {
                double x = 6 * Mathf.Clamp(time % 15 / 12, 0.02f, 1);
                for (int i = 0; i < Blocks; i++) _area.Set(i, x, Rate((i + 0.5) * _area.Width));
                Between(_height, _rate.Local(x, 0, 3), _rate.Local(x, Rate(x), 3));
                _total.SetCurve(_sofar, Total, 60, 0, x);
                _total.SetSlopeLine(_slope, x, Total(x), Rate(x), 0.8);
                _dot.localPosition = _total.Local(x, Total(x), 5);
                Say(x < 6 ? $"Speed {Draw.F(Rate(x), 1)} up here is steepness {Draw.F(Rate(x), 1)} down there." : $"All the area: {Draw.F(Total(6), 1)}. The end minus the start: {Draw.F(Total(6), 1)} - 0.");
            }
        }

        /// <summary>Substitution: a ruler for x and one for its new name u = x^2. The same small step is longer on one than on the other.</summary>
        private sealed class TwoRulers : SourcePicture
        {
            private const float OldY = 0.36f, NewY = -0.06f;
            private const double Step = 0.25;
            private readonly LineRenderer _old, _new, _left, _right;

            private static Vector3 Old(double x) => new Vector3(Left + (float)(x / 4) * Wide, OldY, -0.008f);
            private static Vector3 New(double u) => new Vector3(Left + (float)(u / 4) * Wide, NewY, -0.008f);

            public TwoRulers(LessonContext ctx) : base(ctx)
            {
                Draw.Line(Root, Palette.Axis, 0.006f, Old(0), Old(2));
                Draw.Line(Root, Palette.Axis, 0.006f, New(0), New(4));
                for (int i = 0; i <= 8; i++)
                {
                    double x = i * 0.25;
                    Draw.Line(Root, Palette.Grid, 0.004f, Old(x) + Vector3.forward * 0.003f, New(x * x) + Vector3.forward * 0.003f);
                    if (i % 2 == 0) Draw.Text(Root, Draw.F(x, i % 4 == 0 ? 0 : 1), Old(x) + new Vector3(0, 0.045f, 0), 0.026f, Palette.Muted);
                    if (i % 2 == 0) Draw.Text(Root, Draw.F(x * x, i % 4 == 0 ? 0 : 2), New(x * x) - new Vector3(0, 0.045f, 0), 0.026f, Palette.Muted);
                }
                Draw.Text(Root, "the old name: x", new Vector3(Left, OldY + 0.12f, -0.01f), 0.03f, Palette.Text, TextAnchor.MiddleLeft);
                Draw.Text(Root, "the new name: u = x^2", new Vector3(Left, NewY - 0.12f, -0.01f), 0.03f, Palette.Text, TextAnchor.MiddleLeft);
                _left = Draw.Line(Root, Palette.Highlight, 0.004f, Old(0), New(0));
                _right = Draw.Line(Root, Palette.Highlight, 0.004f, Old(1), New(1));
                _old = Draw.Line(Root, Palette.Highlight, 0.022f, Old(0), Old(1));
                _new = Draw.Line(Root, Palette.Highlight, 0.022f, New(0), New(1));
            }

            protected override void Move(float time)
            {
                var (stop, on) = Stops(time, 4, 1.8f, 1.2f);
                double x = 0.25 + 0.5 * (stop + on), to = x + Step;
                Vector3 up = Vector3.back * 0.003f;
                Between(_old, Old(x) + up, Old(to) + up);
                Between(_new, New(x * x) + up, New(to * to) + up);
                Between(_left, Old(x), New(x * x));
                Between(_right, Old(to), New(to * to));
                double at = 0.25 + 0.5 * stop;
                Say($"From {Draw.F(at, 2)}, a step of 0.25 up here is a step of {Draw.F((at + Step) * (at + Step) - at * at, 2)} down there.");
            }
        }
    }
}
