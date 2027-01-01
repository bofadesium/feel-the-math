using System.Collections.Generic;
using FeelTheMath.Core;
using FeelTheMath.Maths;
using UnityEngine;

namespace FeelTheMath.Lessons.Calc1
{
    /// <summary>
    /// Walk toward and away from the board. The top graph is your distance over time, drawn live; the orange
    /// tangent at the newest point is your speed, which the bottom graph plots. Speed = slope of position.
    /// </summary>
    public sealed class MotionGraphStep : LessonStep
    {
        private const float Window = 12f;      // seconds visible
        private const float SampleRate = 20f;

        private Plot2D _pos, _vel;
        private LineRenderer _posLine, _velLine, _tangent;
        private Transform _dot;
        private readonly List<(float t, float d, float v)> _samples = new List<(float, float, float)>();
        private readonly SlopeEstimator _slope = new SlopeEstimator(0.6);
        private float _t0, _nextSample, _travelled, _maxSpeed, _lastD = float.NaN;
        private double _d, _v;

        public override Thumbstick Thumbstick => Thumbstick.Walk;
        public override string Title => "Speed is a slope";
        public override string Instructions =>
            "Walk toward the board, stop, then walk back (or push the left stick / W and S).\n\n" +
            "Top: your distance from the board, drawing itself. The orange line touching its newest point is your speed: " +
            "steep = fast, flat = standing still, tilted down = coming closer.\n\nBottom: that slope, plotted. That's speed.";

        public override string Readout =>
            $"distance {Draw.F(_d)} m     speed (slope) {Draw.F(_v)} m/s     {(System.Math.Abs(_v) < 0.08 ? "standing still: flat" : _v < 0 ? "coming closer: slope down" : "moving away: slope up")}";

        public override void Enter(LessonContext ctx)
        {
            Completed = false;
            _samples.Clear(); _slope.Clear();
            _travelled = 0; _maxSpeed = 0; _lastD = float.NaN;
            _t0 = ctx.Time; _nextSample = 0;

            _pos = ctx.Board.AddPlot("Position", new Rect(0.09f, 0.53f, 0.84f, 0.42f), new Rect(0, 0, Window, 4));
            _pos.Axes("time (s)", "distance from board (m)", 2, 1);
            _vel = ctx.Board.AddPlot("Speed", new Rect(0.09f, 0.06f, 0.84f, 0.36f), new Rect(0, -1.5f, Window, 3));
            _vel.Axes("time (s)", "speed = slope (m/s)", 2, 0.5, numbers: true);

            _posLine = Draw.Line(_pos.Root, Palette.Curve, 0.01f);
            _velLine = Draw.Line(_vel.Root, Palette.Slope, 0.008f);
            _tangent = Draw.Line(_pos.Root, Palette.Slope, 0.007f);
            _dot = Draw.Shape(PrimitiveType.Sphere, _pos.Root, Vector3.zero, Vector3.one * 0.04f, ctx.Palette.Unlit(Palette.Highlight)).transform;
        }

        public override void Tick(LessonContext ctx, float dt)
        {
            float t = ctx.Time - _t0;
            var board = ctx.Board.Root;
            _d = Mathf.Max(0, Vector3.Dot(board.position - ctx.Head.position, board.forward));
            _slope.Add(t, _d);
            _v = _slope.Slope;

            if (t >= _nextSample)
            {
                _nextSample = t + 1f / SampleRate;
                _samples.Add((t, (float)_d, (float)_v));
                while (_samples.Count > 0 && _samples[0].t < t - Window) _samples.RemoveAt(0);
                if (!float.IsNaN(_lastD)) _travelled += Mathf.Abs((float)_d - _lastD);
                _lastD = (float)_d;
            }
            _maxSpeed = Mathf.Max(_maxSpeed, Mathf.Abs((float)_v));
            if (_travelled > 1.0f && _maxSpeed > 0.3f) Completed = true;

            // Scroll: the newest sample sits at the right edge once the window is full.
            float offset = Mathf.Max(0, t - Window);
            var p = new List<Vector3>(_samples.Count);
            var q = new List<Vector3>(_samples.Count);
            foreach (var s in _samples)
            {
                p.Add(_pos.Local(s.t - offset, Mathf.Clamp(s.d, 0, 4), 2));
                q.Add(_vel.Local(s.t - offset, Mathf.Clamp(s.v, -1.5f, 1.5f), 2));
            }
            Draw.SetPoints(_posLine, p);
            Draw.SetPoints(_velLine, q);

            double x = t - offset;
            _dot.localPosition = _pos.Local(x, Mathf.Clamp((float)_d, 0, 4), 4);
            _pos.SetSlopeLine(_tangent, x, _d, _v, 1.6);
        }
    }
}
