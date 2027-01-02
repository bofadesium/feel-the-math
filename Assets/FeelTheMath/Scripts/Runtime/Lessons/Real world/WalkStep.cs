using System;
using System.Collections.Generic;
using FeelTheMath.Core;
using FeelTheMath.Maths;
using UnityEngine;

namespace FeelTheMath.Lessons.RealWorld
{
    /// <summary>
    /// The learner is the moving object. A track on the floor runs from where they stand to a gate; three graphs draw
    /// their displacement, velocity and acceleration as they walk, two arrows in the room show the last two as they are
    /// now, and four small goals show how the three differ.
    /// </summary>
    public sealed class WalkStep : LessonStep
    {
        private const float Window = 12f, SampleRate = 20f;
        private const double GoalDistance = 0.8, Near = 0.12;
        private const float ArrowsAhead = 1.2f, BoardEdge = 2.15f;   // the arrows stay on this side of the board
        private const float Close = 1f, Far = 3f;   // the displacement graph shows 1 m each way, or 3 m for a longer walk

        private LessonContext _ctx;
        private Plot2D _x, _v, _a, _line;
        private LineRenderer _xCurve, _vCurve, _aCurve, _vArrow, _aArrow;
        private Transform _you, _ahead;
        private RoomArrow _vRoom, _aRoom;
        private readonly TextMesh[] _goals = new TextMesh[4];
        private readonly bool[] _done = new bool[4];
        private readonly MotionEstimator _motion = new MotionEstimator(0.8);
        private readonly List<(float t, float x, float v, float a)> _samples = new List<(float, float, float, float)>();
        private readonly List<Vector3> _points = new List<Vector3>();
        private float _t0, _nextSample, _startX, _startZ, _eyes;
        private double _goal, _displacement, _distance, _lastCounted;

        public override string Title => "Walk it: position, velocity, acceleration";
        public override string Instructions =>
            "You are the moving object. Walk to the green gate and back. No room? Push the left stick, or hold W and S in the emulator.\n\n" +
            "Displacement: how far you are from the start line, + toward the board.\n" +
            "Velocity: the slope of displacement. Walking back makes it negative.\n" +
            "Acceleration: the slope of velocity. It is only there while you start, stop or turn.\n\n" +
            "Tick off the four goals on the board.";

        public override string Readout =>
            $"displacement {Signed(_displacement)} m     walked {Draw.F(_distance)} m     v {Signed(_motion.Velocity)} m/s     a {Signed(_motion.Acceleration)} m/s^2";

        private static string Signed(double v)
        {
            v = Math.Round(v, 2);
            return v == 0 ? Draw.F(0) : v > 0 ? "+" + Draw.F(v) : Draw.F(v);
        }

        public override Thumbstick Thumbstick => Thumbstick.Walk;

        /// <summary>The arrows go along with the learner. The gates don't: they pass by on the way to the board.</summary>
        public override bool PhonePoints(LessonContext ctx, List<Vector3> points)
        {
            if (_ahead == null) return false;
            foreach (float x in new[] { -0.3f, 0.3f }) points.Add(_ahead.TransformPoint(new Vector3(x, -0.08f, 0)));
            return true;
        }

        public override void Enter(LessonContext ctx)
        {
            _ctx = ctx;
            Completed = false;
            Array.Clear(_done, 0, _done.Length);
            _samples.Clear(); _motion.Clear();
            _t0 = ctx.Time; _nextSample = 0; _distance = _lastCounted = _displacement = 0;
            var at = ctx.Stage.InverseTransformPoint(ctx.Head.position);
            _startX = at.x; _startZ = at.z; _eyes = at.y;
            // The goal is toward the board when there is room for it.
            _goal = _startZ + GoalDistance <= ctx.Input.PlayArea.yMax - 0.1 ? GoalDistance : -GoalDistance;

            var c = ctx.Board.Content;
            _x = null;
            ShowDisplacement(Close);
            _v = Graph("Velocity", 0.395f, 0.21f, 1.5f, 0.5, "velocity v (m/s) = slope of x");
            _a = Graph("Acceleration", 0.11f, 0.21f, 3, 1, "acceleration a (m/s^2) = slope of v");
            _vCurve = Curve(_v, Palette.Slope);
            _aCurve = Curve(_a, Palette.Solid);
            // One time axis for all three, counted back from now.
            for (int ago = 10; ago >= 0; ago -= 2)
                Draw.Text(_a.Root, ago == 0 ? "now" : $"-{ago} s", _a.Local(Window - ago, _a.Domain.yMin) + new Vector3(0, -0.03f, 0), 0.026f, Palette.Muted);

            Draw.Text(c, "Goals", new Vector3(Scene.Right, 0.61f, -0.01f), 0.03f, Palette.Muted, TextAnchor.MiddleLeft);
            for (int i = 0; i < _goals.Length; i++)
                _goals[i] = Draw.Text(c, "", new Vector3(Scene.Right, 0.56f - i * 0.15f, -0.01f), 0.027f, Palette.Text, TextAnchor.UpperLeft);
            ShowGoals();

            // You, on a number line: how far, which way, and which way that is changing.
            _line = ctx.Board.AddPlot("You", new Rect(0.62f, 0.08f, 0.34f, 0.2f), new Rect(-3, -1, 6, 2));
            Draw.Line(_line.Root, Palette.Axis, 0.005f, _line.Local(-3, 0), _line.Local(3, 0));
            for (int i = -3; i <= 3; i++)
            {
                Draw.Line(_line.Root, Palette.Axis, 0.004f, _line.Local(i, -0.15), _line.Local(i, 0.15));
                Draw.Text(_line.Root, i.ToString(), _line.Local(i, -0.45), 0.024f, Palette.Muted);
            }
            Draw.Text(_line.Root, "v", _line.Local(-3, 0.95), 0.028f, Palette.Slope);
            Draw.Text(_line.Root, "a", _line.Local(-3, 0.5), 0.028f, Palette.Solid);
            Draw.Line(_line.Root, Palette.Area, 0.01f, _line.Local(_goal, -0.2, 2), _line.Local(_goal, 0.2, 2));
            _vArrow = Draw.Line(_line.Root, Palette.Slope, 0.009f);
            _aArrow = Draw.Line(_line.Root, Palette.Solid, 0.009f);
            _you = Draw.Shape(PrimitiveType.Sphere, _line.Root, _line.Local(0, 0, 4), Vector3.one * 0.04f, ctx.Palette.Unlit(Palette.Highlight)).transform;

            BuildTrack(ctx);
            _ahead = new GameObject("Arrows").transform;
            _ahead.SetParent(ctx.StepRoot, false);
            Scene.Block(_ahead, ctx.Palette.Unlit(Palette.Chalk), Vector3.zero, new Vector3(0.3f, 0.005f, 0.005f));   // zero
            _vRoom = new RoomArrow(_ahead, ctx.Palette, new Vector3(-0.08f, 0, 0), Palette.Slope, "velocity v", "m/s", 0.35f);
            _aRoom = new RoomArrow(_ahead, ctx.Palette, new Vector3(0.08f, 0, 0), Palette.Solid, "acceleration a", "m/s^2", 0.2f);
            MoveArrows(at);
            ShowArrows();
        }

        /// <summary>The arrows go along with the learner, at waist height: under the board as they look at it.</summary>
        private void MoveArrows(Vector3 head) =>
            _ahead.localPosition = new Vector3(Mathf.Clamp(head.x, -0.6f, 0.6f), _eyes * 0.6f, Mathf.Min(head.z + ArrowsAhead, BoardEdge - 0.4f));

        private void ShowArrows()
        {
            float room = BoardEdge - _ahead.localPosition.z;
            _vRoom.Set(_motion.Velocity, Signed(_motion.Velocity), room);
            _aRoom.Set(_motion.Acceleration, Signed(_motion.Acceleration), room);
        }

        private Plot2D Graph(string name, float bottom, float height, float range, double grid, string label)
        {
            var plot = _ctx.Board.AddPlot(name, new Rect(0.06f, bottom, 0.44f, height), new Rect(0, -range, Window, 2 * range));
            plot.Axes("", "", 2, grid, numbers: false);
            for (double y = -range; y <= range + 1e-9; y += grid)
                Draw.Text(plot.Root, y == 0 ? "0" : Draw.F(y, grid < 1 ? 1 : 0), plot.Local(0, y) + new Vector3(-0.03f, 0, 0), 0.026f, Palette.Muted, TextAnchor.MiddleRight);
            Draw.Text(plot.Root, label, new Vector3(-plot.Size.x / 2, plot.Size.y / 2 + 0.035f, -0.004f), 0.027f, Palette.Axis, TextAnchor.MiddleLeft);
            return plot;
        }

        /// <summary>Draws the displacement graph again when it has to show more metres, or fewer.</summary>
        private void ShowDisplacement(float range)
        {
            if (_x != null && _x.Domain.yMax == range) return;
            if (_x != null) Draw.Discard(_x.Root.gameObject);
            _x = Graph("Displacement", 0.68f, 0.25f, range, range > Close ? 1 : 0.5, "displacement x (m)");
            Draw.Line(_x.Root, Palette.Area, 0.005f, _x.Local(0, _goal, 1.5f), _x.Local(Window, _goal, 1.5f));   // the green gate
            _xCurve = Curve(_x, Palette.Curve);
        }

        /// <summary>A line with a point every few millimetres. Round corners between those can't be seen, and cost time in every frame.</summary>
        private static LineRenderer Curve(Plot2D plot, Color color)
        {
            var line = Draw.Line(plot.Root, color, 0.009f);
            line.numCornerVertices = 0;
            return line;
        }

        /// <summary>Half-metre marks on the floor, and a gate at the start and at the goal. Its posts are tall enough to see while looking at the board.</summary>
        private void BuildTrack(LessonContext ctx)
        {
            var root = new GameObject("Track").transform;
            root.SetParent(ctx.StepRoot, false);
            root.localPosition = new Vector3(_startX, 0.004f, _startZ);
            var chalk = ctx.Palette.Unlit(Palette.Muted);
            var area = ctx.Input.PlayArea;
            float back = Mathf.Min(area.yMin - _startZ, 0), front = Mathf.Max(area.yMax - _startZ, 0);
            Scene.Block(root, chalk, new Vector3(0, 0, (back + front) / 2), new Vector3(0.012f, 0.004f, front - back));
            for (int half = Mathf.CeilToInt(back * 2); half <= front * 2; half++)
            {
                if (half == 0) continue;
                bool whole = half % 2 == 0;
                Scene.Block(root, chalk, new Vector3(0, 0, half / 2f), new Vector3(whole ? 0.4f : 0.2f, 0.004f, 0.012f));
                if (whole) Scene.Label(root, half / 2 + " m", new Vector3(0.34f, 0.01f, half / 2f), 0.05f, Palette.Muted, 80);
            }
            const float post = 0.014f;
            float tall = _eyes * 0.76f;
            foreach (var (z, name, color) in new[] { (0f, "start", Palette.Chalk), ((float)_goal, Signed(_goal) + " m", Palette.Area) })
            {
                Draw.Boxes(root, ctx.Palette.Unlit(color), (new Vector3(0, 0, z), new Vector3(1, 0.006f, 0.04f)),
                    (new Vector3(-0.5f, tall / 2, z), new Vector3(post, tall, post)), (new Vector3(0.5f, tall / 2, z), new Vector3(post, tall, post)));
                var label = Scene.Label(root, name, new Vector3(0.48f, tall - 0.02f, z), 0.028f, color, 25);
                label.anchor = TextAnchor.MiddleRight;   // on the inside, clear of the board's frame
            }
        }

        private void ShowGoals()
        {
            var words = new[]
            {
                $"Walk {(_goal > 0 ? "forward" : "back")} to the green gate: displacement {Signed(_goal)} m.",
                "Go back to the start. Displacement is 0 again, but the distance walked is not.",
                "Reach a velocity below -0.4 m/s by walking away from the board.",
                "Slow down: v and a then have opposite signs.",
            };
            for (int i = 0; i < _goals.Length; i++)
            {
                _goals[i].text = Draw.Wrap((_done[i] ? "Done: " : $"{i + 1}. ") + words[i], 44);
                _goals[i].color = _done[i] ? Palette.Area : Palette.Text;
            }
        }

        public override void Tick(LessonContext ctx, float dt)
        {
            float t = ctx.Time - _t0;
            var head = ctx.Stage.InverseTransformPoint(ctx.Head.position);
            _displacement = head.z - _startZ;
            MoveArrows(head);
            // Small sways of the head are not walking.
            double moved = Math.Abs(_displacement - _lastCounted);
            if (moved > 0.03) { _distance += moved; _lastCounted = _displacement; }

            if (t >= _nextSample)
            {
                _nextSample = t + 1f / SampleRate;
                _motion.Add(t, _displacement);
                if (_motion.Ready) _samples.Add(((float)_motion.Time, (float)_motion.Position, (float)_motion.Velocity, (float)_motion.Acceleration));
                // Now is the right edge; what is older than the graph falls off the left.
                float offset = t - Window, far = 0;
                while (_samples.Count > 0 && _samples[0].t < offset) _samples.RemoveAt(0);
                foreach (var s in _samples) far = Mathf.Max(far, Mathf.Abs(s.x));
                if (far > Close * 1.03f) ShowDisplacement(Far); else if (far < Close) ShowDisplacement(Close);
                Trace(_xCurve, _x, offset, s => s.x);
                Trace(_vCurve, _v, offset, s => s.v);
                Trace(_aCurve, _a, offset, s => s.a);
                ShowArrows();
                CheckGoals();
            }

            double x = Calculus.Clamp(_displacement, -3, 3);
            _you.localPosition = _line.Local(x, 0, 4);
            Draw.SetPoints(_vArrow, Scene.Arrow(_line.Local(x, 0.95, 3), _line.Local(Calculus.Clamp(x + _motion.Velocity, -3, 3), 0.95, 3)));
            Draw.SetPoints(_aArrow, Scene.Arrow(_line.Local(x, 0.5, 3), _line.Local(Calculus.Clamp(x + _motion.Acceleration, -3, 3), 0.5, 3)));
        }

        private void Trace(LineRenderer line, Plot2D plot, float offset, Func<(float t, float x, float v, float a), float> value)
        {
            _points.Clear();
            foreach (var s in _samples) _points.Add(plot.Local(s.t - offset, Mathf.Clamp(value(s), plot.Domain.yMin, plot.Domain.yMax), 2));
            Draw.SetPoints(line, _points);
        }

        private void CheckGoals()
        {
            double v = _motion.Velocity, a = _motion.Acceleration;
            Reach(0, Math.Abs(_displacement - _goal) < Near);
            Reach(1, _done[0] && Math.Abs(_displacement) < Near);
            Reach(2, _motion.Ready && v < -0.4);
            Reach(3, _motion.Ready && Math.Abs(v) > 0.2 && Math.Abs(a) > 0.4 && v * a < 0);
        }

        private void Reach(int goal, bool reached)
        {
            if (_done[goal] || !reached) return;
            _done[goal] = true;
            Debug.Log($"[FeelTheMath] Walk goal {goal + 1} reached at x = {_displacement:F2}, v = {_motion.Velocity:F2}, a = {_motion.Acceleration:F2}");
            ShowGoals();
            Completed = Array.TrueForAll(_done, d => d);
        }
    }
}
