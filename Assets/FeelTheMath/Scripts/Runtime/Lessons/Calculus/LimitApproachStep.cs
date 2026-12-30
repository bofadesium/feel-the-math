using System;
using FeelTheMath.Core;
using FeelTheMath.Maths;
using UnityEngine;

namespace FeelTheMath.Lessons.Calc1
{
    /// <summary>
    /// Feel a limit: f(x) = (x^3 - 1)/(x - 1) has a hole at x = 1, and f(1) has been defined as 1 (a separate dot).
    /// The learner slides a point along the curve toward x = 1 from each side. The outputs head to 3 from both
    /// sides, so the limit is 3, even though f(1) is 1.
    /// </summary>
    public sealed class LimitApproachStep : LessonStep
    {
        internal const double A = 1, Limit = 3, ValueAtA = 1, XMin = -0.5, XMax = 2.5;
        internal const double Goal = 0.01;
        internal static double F(double x) => Math.Abs(x - A) < 1e-12 ? ValueAtA : (x * x * x - 1) / (x - 1);

        private Plot2D _plot;
        private Transform _dot;
        private LineRenderer _toX, _toY;
        private TextMesh _table, _verdict;
        private double _x = 0.2, _left = double.MaxValue, _right = double.MaxValue, _fLeft = double.NaN, _fRight = double.NaN;

        public override Thumbstick Thumbstick => Thumbstick.Adjust;
        public override string Title => "Sneak up on a limit";
        public override string Instructions =>
            "The curve is f(x) = (x^3 - 1)/(x - 1). At x = 1 it has a hole, and someone defined f(1) = 1: the orange dot.\n\n" +
            "Hold the trigger on the graph and slide toward x = 1 (or use the right stick; it slows down near 1 so you can creep in).\n\n" +
            "Get within 0.01 of x = 1 from the left AND from the right. Watch what f(x) heads toward.";

        public override string Readout => $"x = {Draw.F(_x, 4)}     f(x) = {Draw.F(F(_x), 4)}     distance to 1: {Draw.F(Math.Abs(_x - A), 4)}";

        public override void Enter(LessonContext ctx)
        {
            Completed = false;
            _x = 0.2; _left = _right = double.MaxValue; _fLeft = _fRight = double.NaN;
            var board = ctx.Board;
            _plot = board.AddPlot("Limit", new Rect(0.06f, 0.1f, 0.56f, 0.84f), new Rect((float)XMin, 0, (float)(XMax - XMin), 10));
            _plot.Axes("x", "f(x)", 0.5, 1);
            // Drawn from x^2 + x + 1, which equals f everywhere except at the hole (a sample may land exactly on x = 1).
            _plot.Curve(x => x * x + x + 1, Palette.Curve, 0.012f);

            // The hole at (1, 3): a ring drawn as a curve-coloured disc with a board-coloured centre in front.
            var hole = _plot.Local(A, Limit, 3);
            Draw.Shape(PrimitiveType.Sphere, _plot.Root, hole, Vector3.one * 0.048f, ctx.Palette.Unlit(Palette.Curve));
            Draw.Shape(PrimitiveType.Sphere, _plot.Root, hole + new Vector3(0, 0, -0.02f), new Vector3(0.028f, 0.028f, 0.01f), ctx.Palette.Unlit(Palette.BoardColor));
            // The defined value f(1) = 1.
            Draw.Shape(PrimitiveType.Sphere, _plot.Root, _plot.Local(A, ValueAtA, 3), Vector3.one * 0.045f, ctx.Palette.Unlit(Palette.Slope));
            Draw.Text(_plot.Root, "f(1) = 1", _plot.Local(A, ValueAtA, 3) + new Vector3(0.04f, -0.02f, 0), 0.022f, Palette.Slope, TextAnchor.MiddleLeft);
            Draw.Line(_plot.Root, Palette.Grid, 0.003f, _plot.Local(A, 0, 1.5f), _plot.Local(A, 10, 1.5f));

            _toX = Draw.Line(_plot.Root, Palette.Muted, 0.003f);
            _toY = Draw.Line(_plot.Root, Palette.Muted, 0.003f);
            _dot = Draw.Shape(PrimitiveType.Sphere, _plot.Root, Vector3.zero, Vector3.one * 0.05f, ctx.Palette.Unlit(Palette.Highlight)).transform;

            float tx = board.Size.x * 0.17f;
            Draw.Text(board.Content, "Closest you've been to x = 1", new Vector3(tx, board.Size.y * 0.4f, -0.01f), 0.028f, Palette.Muted, TextAnchor.MiddleLeft);
            _table = Draw.Text(board.Content, "", new Vector3(tx, board.Size.y * 0.32f, -0.01f), 0.03f, Palette.Text, TextAnchor.UpperLeft);
            _verdict = Draw.Text(board.Content, "", new Vector3(tx, -board.Size.y * 0.05f, -0.01f), 0.03f, Palette.Area, TextAnchor.UpperLeft);
            Refresh();
        }

        public override void Tick(LessonContext ctx, float dt)
        {
            var input = ctx.Input;
            double before = _x;
            if (input.TriggerHeld && !input.TriggerConsumed && _plot.TryPointer(input, out var p, 0.3f)) _x = p.x;
            // Slower as you get close, so the last hundredth can be crept up on.
            double speed = Math.Max(0.002, Math.Abs(_x - A)) * 1.5;
            _x += input.Stick.x * speed * dt;
            _x = Calculus.Clamp(_x, XMin, XMax);
            // Never land on the hole itself, but let the stick push the point across it.
            double push = Math.Abs(input.Stick.x) > 0.1f ? input.Stick.x : before - A;
            if (Math.Abs(_x - A) < 1e-4) _x = A + (push < 0 ? -1e-4 : 1e-4);
            Refresh();
        }

        private void Refresh()
        {
            double y = F(_x);
            if (_x < A && A - _x < _left) { _left = A - _x; _fLeft = y; }
            if (_x > A && _x - A < _right) { _right = _x - A; _fRight = y; }

            _dot.localPosition = _plot.Local(_x, Math.Min(10, y), 4);
            Draw.SetPoints(_toX, new[] { _plot.Local(_x, 0, 2), _plot.Local(_x, Math.Min(10, y), 2) });
            Draw.SetPoints(_toY, new[] { _plot.Local(XMin, Math.Min(10, y), 2), _plot.Local(_x, Math.Min(10, y), 2) });

            string Side(string name, double d, double fx, bool done) => double.IsNaN(fx)
                ? $"From the {name}: not yet"
                : $"From the {name}: x = {Draw.F(name == "left" ? A - d : A + d, 4)}\n   f(x) = {Draw.F(fx, 4)}{(done ? "   (close enough)" : "")}";
            bool leftDone = _left <= Goal, rightDone = _right <= Goal;
            _table.text = Side("left", _left, _fLeft, leftDone) + "\n\n" + Side("right", _right, _fRight, rightDone);

            if (leftDone && rightDone && !Completed)
            {
                Completed = true;
                _verdict.text = Draw.Wrap("Both sides head to 3, so lim x->1 f(x) = 3.\n\nBut f(1) = 1. The limit only cares about what happens NEAR x = 1, never AT it.", 40);
            }
        }
    }
}
