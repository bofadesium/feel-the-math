using System;
using System.Collections.Generic;
using FeelTheMath.Core;
using FeelTheMath.Maths;
using UnityEngine;

namespace FeelTheMath.Lessons.Precalc
{
    public sealed class WalkTheGraphStep : LessonStep
    {
        private static readonly (int from, int to, string action)[] Parts =
        {
            (0, WalkTheGraphMath.StopTime, "Walk away"),
            (WalkTheGraphMath.StopTime, WalkTheGraphMath.ReturnTime, "Stand still"),
            (WalkTheGraphMath.ReturnTime, WalkTheGraphMath.Duration, "Walk back")
        };

        private readonly List<(double time, double distance)> _samples = new List<(double, double)>();
        private readonly List<Vector3> _path = new List<Vector3>();   // the blue trace
        private readonly TextMesh[] _rows = new TextMesh[Parts.Length];
        private Plot2D _plot;
        private LineRenderer _trace;
        private Transform _dot;
        private TextMesh _prompt;
        private double _startDistance;
        private float _triggerTime;
        private bool _running;
        private string _readout;

        public override Thumbstick Thumbstick => Thumbstick.Walk;
        public override string Title => "Walk the graph";
        public override string Instructions =>
            "Match the pale line with your blue trace. Time runs to the right. Height is your distance from the board.\n\n" +
            "Move to the start distance. Press the trigger and wait for 3, 2, 1.\n\n" +
            "Walk if you have room, or push the left stick / W and S.\n\n" +
            "Keep your average distance error under 0.25 m in each part.";

        public override string Readout => _readout;

        public override void Enter(LessonContext ctx)
        {
            Completed = false;
            _running = false;
            _samples.Clear();
            float distance = Distance(ctx);
            _startDistance = WalkTheGraphMath.FitStart(distance);
            DrawGraph(ctx);
            DrawGuide(ctx.Board);
            ShowStart(distance);
        }

        private static float Distance(LessonContext ctx)
        {
            // The board is upright. Moving sideways or changing head height should have no effect.
            var board = ctx.Board.Root;
            return Mathf.Abs(Vector3.Dot(ctx.Head.position - board.position, board.forward));
        }

        private void DrawGraph(LessonContext ctx)
        {
            _plot = ctx.Board.AddPlot("Walk", new Rect(0.06f, 0.12f, 0.54f, 0.78f),
                new Rect(0, 0, WalkTheGraphMath.Duration, WalkTheGraphMath.MaxDistance));
            _plot.Axes("", "", 1, 1);
            Draw.Text(_plot.Root, "Distance from board (m)", _plot.Local(0, WalkTheGraphMath.MaxDistance) + new Vector3(0, 0.06f, 0),
                0.032f, Palette.Axis, TextAnchor.MiddleLeft);
            Draw.Text(_plot.Root, "Time (s)", _plot.Local(WalkTheGraphMath.Duration / 2.0, 0) + new Vector3(0, -0.1f, 0), 0.032f, Palette.Axis);

            // One sample per second lands exactly on both turns of the target line.
            _plot.Curve(t => WalkTheGraphMath.Target(_startDistance, t), Palette.Muted, 0.009f, WalkTheGraphMath.Duration);
            _trace = Draw.Line(_plot.Root, Palette.Curve, 0.013f);
            _dot = Draw.Shape(PrimitiveType.Sphere, _plot.Root, Vector3.zero, Vector3.one * 0.045f,
                ctx.Palette.Unlit(Palette.Curve)).transform;
        }

        private void DrawGuide(Board board)
        {
            float x = board.Size.x * 0.14f;
            _prompt = Draw.Text(board.Content, "", new Vector3(x, 0.56f, -0.01f), 0.042f, Palette.Highlight, TextAnchor.MiddleLeft);
            for (int i = 0; i < Parts.Length; i++)
                _rows[i] = Draw.Text(board.Content, "", new Vector3(x, 0.43f - i * 0.26f, -0.01f), 0.029f, Palette.Text, TextAnchor.UpperLeft);
            ShowTargets();
            Draw.Text(board.Content, "Slope is speed with a sign.\nPositive = moving away\nZero = standing still\nNegative = coming back",
                new Vector3(x, -0.38f, -0.01f), 0.029f, Palette.Text, TextAnchor.UpperLeft);
        }

        private void ShowTargets()
        {
            for (int i = 0; i < Parts.Length; i++)
            {
                var (from, to, action) = Parts[i];
                _rows[i].color = Palette.Text;
                _rows[i].text = $"{from}-{to} s   {action}\nTarget {Rate(WalkTheGraphMath.TargetSlope(from, to))}";
            }
            _prompt.text = Draw.Words("Press the trigger");
        }

        private void ShowStart(float distance)
        {
            _dot.localPosition = _plot.Local(0, Mathf.Min(distance, WalkTheGraphMath.MaxDistance), 4);
            _readout = $"Start at {Draw.F(_startDistance)} m     You are {Draw.F(distance)} m from the board";
        }

        public override void Tick(LessonContext ctx, float dt)
        {
            if (Completed) return;
            float distance = Distance(ctx);
            if (!_running)
            {
                ShowStart(distance);
                if (!ctx.Input.TriggerDown || ctx.Input.TriggerConsumed) return;
                _running = true;
                _triggerTime = ctx.Time;
                _samples.Clear();
                _path.Clear();
                Draw.SetPoints(_trace, _path);
                ShowTargets();
            }

            float time = ctx.Time - _triggerTime - 3f;
            if (time < 0)
            {
                ShowStart(distance);
                _prompt.text = $"Start in {Mathf.CeilToInt(-time)}";
                return;
            }

            Record(Mathf.Min(time, WalkTheGraphMath.Duration), distance);
            if (time >= WalkTheGraphMath.Duration) ShowResults();
        }

        private void Record(float time, float distance)
        {
            // Only clip the drawing. Walking past the top of the plot still counts toward the error.
            _samples.Add((time, distance));
            float height = Mathf.Min(distance, WalkTheGraphMath.MaxDistance);
            _path.Add(_plot.Local(time, height, 3));
            Draw.SetPoints(_trace, _path);
            _dot.localPosition = _plot.Local(time, height, 4);

            int part = time < Parts[0].to ? 0 : time < Parts[1].to ? 1 : 2;
            _prompt.text = Parts[part].action;
            double target = WalkTheGraphMath.Target(_startDistance, time);
            _readout = $"{Draw.F(time, 1)} s     You {Draw.F(distance)} m     Target {Draw.F(target)} m";
        }

        private void ShowResults()
        {
            _running = false;
            int matches = 0;
            for (int i = 0; i < Parts.Length; i++)
            {
                var (from, to, action) = Parts[i];
                var result = WalkTheGraphMath.Score(_samples, _startDistance, from, to);
                if (result.matched) matches++;
                _rows[i].color = result.matched ? Palette.Area : Palette.Slope;
                _rows[i].text = $"{from}-{to} s   {action}   {(result.matched ? "Matched" : "Missed")}\n" +
                    $"You {Rate(result.slope)}   Target {Rate(WalkTheGraphMath.TargetSlope(from, to))}\n" +
                    $"Mean error {Draw.F(result.error)} m";
            }

            Completed = matches == Parts.Length;
            _prompt.text = Completed ? "All three matched!" : Draw.Words("Press trigger to retry");
            if (Completed) _readout = "You matched the rise, the flat line and the fall.";
        }

        private static string Rate(double slope)
        {
            // Tiny head movements should read as zero, without a misleading sign.
            if (Math.Abs(slope) < 0.005) return "0.00 m/s";
            return (slope > 0 ? "+" : "") + Draw.F(slope) + " m/s";
        }
    }

    /// <summary>Target and scoring in seconds and metres, independent of the VR scene.</summary>
    public static class WalkTheGraphMath
    {
        public const int StopTime = 3;
        public const int ReturnTime = 5;
        public const int Duration = 9;
        public const int MaxDistance = 3;
        private const double Rise = 0.90;

        public static double FitStart(double distance)
        {
            // Shift the whole graph to keep its slopes. It rises 0.90 m and ends 0.10 m below the start.
            return Math.Max(0.10, Math.Min(distance, MaxDistance - Rise));
        }

        public static double Target(double start, double time)
        {
            if (time < StopTime) return start + 0.30 * time;
            if (time < ReturnTime) return start + Rise;
            return start + Rise - 0.25 * (time - ReturnTime);
        }

        public static double TargetSlope(int from, int to) =>
            (Target(0, to) - Target(0, from)) / (to - from);

        public static (double slope, double error, bool matched) Score(
            IReadOnlyList<(double time, double distance)> samples, double start, int from, int to)
        {
            // Fit the whole segment so a wobble at either end doesn't decide the reported slope.
            var fit = new SlopeEstimator(to - from);
            double totalError = 0;
            foreach (var (time, distance) in samples)
            {
                // Count a turn once, in the next segment. Keep the final sample at 9 seconds.
                if (time < from || time > to || (time == to && to != Duration)) continue;
                fit.Add(time, distance);
                totalError += Math.Abs(distance - Target(start, time));
            }
            if (fit.Count < 2) return (0, double.PositiveInfinity, false);
            double error = totalError / fit.Count;
            return (fit.Slope, error, error < 0.25);
        }
    }
}
