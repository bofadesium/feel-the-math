using System;
using System.Collections.Generic;
using FeelTheMath.Core;
using UnityEngine;

namespace FeelTheMath.Lessons.Calc2
{
    /// <summary>
    /// Throw a ball at a basket. Aim by pointing on the board (direction and distance from the launcher set the
    /// angle and speed), or with the right stick / arrow keys, and pull the trigger to throw. The ball flies along
    /// x(t) = v cos(a) t, y(t) = v sin(a) t - 4.9 t^2, leaving its path, with its velocity vector drawn on it:
    /// the slope of the path is dy/dx = (dy/dt)/(dx/dt), and the top of the throw is where dy/dt = 0.
    /// </summary>
    public sealed class ThrowStep : LessonStep
    {
        internal const double G = 9.8;
        private const float XMax = 13f, YMax = 6.5f;
        private const double MinSpeed = 4, MaxSpeed = 11;
        private const double TargetX = 9, TargetHalfWidth = 0.6;
        private const int ThrowsToFinish = 3;

        private static readonly Color[] PathColors = { Palette.Curve, Palette.Area, Palette.Solid, Palette.Slope };

        private LessonContext _ctx;
        private Plot2D _plot;
        private LineRenderer _aim, _velocity, _path;
        private Transform _ball;
        private TextMesh _note;
        private readonly List<Vector3> _pathPoints = new List<Vector3>();

        private double _angle = 50 * Math.PI / 180, _speed = 9;
        private bool _flying;
        private double _t, _flightAngle, _flightSpeed;
        private int _throws;
        private bool _hit;
        /// <summary>After the stick moves, the pointer is ignored for a moment, so gaze doesn't undo the stick.</summary>
        private float _stickHold;

        public override string Title => "Throw it: a parametric path";
        public override string Instructions =>
            "Land the ball in the green basket at x = 9 m.\n\n" +
            "Aim: point on the board. The yellow arrow from the launcher sets the angle, and its length sets the speed. " +
            "(Or: right stick / arrow keys, left-right for angle, up-down for speed.) Pull the trigger (T) to throw.\n\n" +
            "In flight, x and y are both functions of time t. The orange arrow is the velocity <dx/dt, dy/dt>; " +
            "the path's slope is dy/dx = (dy/dt)/(dx/dt). At the top, dy/dt = 0.";

        public override string Readout
        {
            get
            {
                if (!_flying)
                    return $"angle {Draw.F(_angle * 180 / Math.PI, 0)} deg     speed {Draw.F(_speed, 1)} m/s     throws {_throws}" + (_hit ? "     in the basket!" : "");
                var (x, y) = Position(_flightSpeed, _flightAngle, _t);
                var (dx, dy) = Velocity(_flightSpeed, _flightAngle, _t);
                return $"t {Draw.F(_t)} s   x {Draw.F(x, 1)}  y {Draw.F(y, 1)}   dx/dt {Draw.F(dx, 1)}  dy/dt {Draw.F(dy, 1)}   dy/dx {Draw.F(dy / dx)}   speed {Draw.F(Math.Sqrt(dx * dx + dy * dy), 1)}";
            }
        }

        internal static (double x, double y) Position(double v, double a, double t) => (v * Math.Cos(a) * t, v * Math.Sin(a) * t - G / 2 * t * t);
        internal static (double dx, double dy) Velocity(double v, double a, double t) => (v * Math.Cos(a), v * Math.Sin(a) - G * t);
        /// <summary>Where a throw lands: x when y returns to 0.</summary>
        internal static double Range(double v, double a) => v * v * Math.Sin(2 * a) / G;

        public override void Enter(LessonContext ctx)
        {
            _ctx = ctx;
            Completed = false; _flying = false; _throws = 0; _hit = false;
            _pathPoints.Clear();
            var board = ctx.Board;
            _plot = board.AddPlot("Throw", new Rect(0.05f, 0.1f, 0.64f, 0.84f), new Rect(0, 0, XMax, YMax));
            _plot.Axes("x (m)", "y (m)", 1, 1);

            // The basket: a green cup on the ground at x = 9.
            var cup = ctx.Palette.Lit(Palette.Area);
            Draw.Shape(PrimitiveType.Cube, _plot.Root, _plot.Local(TargetX, 0.12, 2), new Vector3((float)(TargetHalfWidth * 2) * _plot.Size.x / XMax, 0.02f, 0.03f), cup);
            Draw.Shape(PrimitiveType.Cube, _plot.Root, _plot.Local(TargetX - TargetHalfWidth, 0.35, 2), new Vector3(0.008f, 0.35f * _plot.Size.y / YMax * 2, 0.03f), cup);
            Draw.Shape(PrimitiveType.Cube, _plot.Root, _plot.Local(TargetX + TargetHalfWidth, 0.35, 2), new Vector3(0.008f, 0.35f * _plot.Size.y / YMax * 2, 0.03f), cup);

            Draw.Text(board.Content, "x(t) = v cos(a) t\ny(t) = v sin(a) t - 4.9 t^2\n\ndy/dx = (dy/dt) / (dx/dt)",
                new Vector3(board.Size.x * 0.22f, board.Size.y * 0.38f, -0.01f), 0.03f, Palette.Text, TextAnchor.UpperLeft);
            _note = Draw.Text(board.Content, "", new Vector3(board.Size.x * 0.22f, board.Size.y * 0.02f, -0.01f), 0.026f, Palette.Text, TextAnchor.UpperLeft);

            _aim = Draw.Line(_plot.Root, Palette.Highlight, 0.008f);
            _velocity = Draw.Line(_plot.Root, Palette.Slope, 0.008f);
            _ball = Draw.Shape(PrimitiveType.Sphere, _plot.Root, _plot.Local(0, 0, 4), Vector3.one * 0.045f, ctx.Palette.Unlit(Palette.Highlight)).transform;
            UpdateAim();
        }

        public override void Tick(LessonContext ctx, float dt)
        {
            var input = ctx.Input;
            if (_flying) { Fly(dt); return; }

            _stickHold -= dt;
            if (_stickHold <= 0 && _plot.TryPointer(input, out var p, 0f) && p.x > 0.2f && p.y > 0.05f)
            {
                _angle = Math.Atan2(p.y, p.x);
                _speed = Clamp(MinSpeed + (MaxSpeed - MinSpeed) * Math.Sqrt(p.x * p.x + p.y * p.y) / 8.0, MinSpeed, MaxSpeed);
            }
            if (input.Stick.sqrMagnitude > 0.01f)
            {
                _angle = Clamp(_angle + input.Stick.x * dt * -0.8, 5 * Math.PI / 180, 85 * Math.PI / 180);
                _speed = Clamp(_speed + input.Stick.y * dt * 3, MinSpeed, MaxSpeed);
                _stickHold = 1.5f;
            }
            UpdateAim();
            if (input.TriggerDown && !input.TriggerConsumed) Throw();
        }

        private static double Clamp(double v, double lo, double hi) => v < lo ? lo : v > hi ? hi : v;

        private void UpdateAim()
        {
            double len = 0.5 + 2.5 * (_speed - MinSpeed) / (MaxSpeed - MinSpeed);
            Draw.SetPoints(_aim, new[] { _plot.Local(0, 0, 3), _plot.Local(len * Math.Cos(_angle), len * Math.Sin(_angle), 3) });
        }

        private void Throw()
        {
            _flying = true;
            _t = 0; _flightAngle = _angle; _flightSpeed = _speed;
            _pathPoints.Clear();
            _path = Draw.Line(_plot.Root, PathColors[_throws % PathColors.Length], 0.008f);
            Draw.SetPoints(_aim, new Vector3[0]);
            Debug.Log($"[FeelTheMath] Throw {_throws + 1}: {_speed:F1} m/s at {_angle * 180 / Math.PI:F0} deg");
        }

        private void Fly(float dt)
        {
            _t += dt;
            double tLand = 2 * _flightSpeed * Math.Sin(_flightAngle) / G;
            bool landed = _t >= tLand;
            if (landed) _t = tLand;
            var (x, y) = Position(_flightSpeed, _flightAngle, _t);
            y = Math.Max(0, y);
            var at = _plot.Local(Math.Min(x, XMax), Math.Min(y, YMax), 4);
            _ball.localPosition = at;
            _pathPoints.Add(_plot.Local(Math.Min(x, XMax), Math.Min(y, YMax), 3));
            Draw.SetPoints(_path, _pathPoints);
            var (dx, dy) = Velocity(_flightSpeed, _flightAngle, _t);
            const double arrowSeconds = 0.25;
            Draw.SetPoints(_velocity, new[] { at, _plot.Local(Math.Min(x + dx * arrowSeconds, XMax), Clamp(y + dy * arrowSeconds, 0, YMax), 4) });
            if (!landed) return;

            _flying = false;
            _throws++;
            double land = Range(_flightSpeed, _flightAngle), tTop = _flightSpeed * Math.Sin(_flightAngle) / G;
            var (_, top) = Position(_flightSpeed, _flightAngle, tTop);
            bool inBasket = Math.Abs(land - TargetX) <= TargetHalfWidth;
            _hit |= inBasket;
            string verdict = inBasket ? "In the basket!" : land < TargetX ? $"Short by {Draw.F(TargetX - land, 1)} m." : $"Long by {Draw.F(land - TargetX, 1)} m.";
            _note.text = Draw.Wrap($"{verdict} Landed at x = {Draw.F(land, 1)} m after t = {Draw.F(tLand)} s.\n" +
                $"Top: t = {Draw.F(tTop)} s, where dy/dt = 0 and the path is flat; height {Draw.F(top, 1)} m.", 30);
            Debug.Log($"[FeelTheMath] Throw {_throws} landed at {land:F2} m ({(inBasket ? "hit" : "miss")})");
            if (_hit || _throws >= ThrowsToFinish) Completed = true;
            Draw.SetPoints(_velocity, new Vector3[0]);
            _ball.localPosition = _plot.Local(0, 0, 4);
            UpdateAim();
        }
    }
}
