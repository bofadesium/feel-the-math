using System;
using FeelTheMath.Core;
using FeelTheMath.Maths;
using UnityEngine;

namespace FeelTheMath.Lessons.RealWorld
{
    /// <summary>
    /// A car drives toward a crossing 40 m away. The learner sets its speed, its brakes and the driver's reaction time.
    /// The area under the velocity graph is the distance the car needs, and it grows with the square of the speed.
    /// </summary>
    public sealed class StopTheCarStep : LessonStep
    {
        internal const double Crossing = 40, RoadEnd = 80, CloseEnough = 8;
        private const double Seconds = 8;
        private const float RoadStart = -0.6f, RoadMetres = 1.3f;   // the model road on the bench: 0 m, and how long 80 m are
        private const int Blocks = 40;

        private Dial _speed, _brakes, _reaction;
        private Plot2D _v;
        private LineRenderer _curve;
        private AreaBlocks _area;
        private Transform _car, _covered;
        private TextMesh _result;
        private WorldButton _drive;
        private double _t;
        private bool _driving;

        private Braking Now => new Braking(_speed.Value / 3.6, _brakes.Value, _reaction.Value);

        public override string Title => "Stop the car";
        public override string Instructions =>
            "Someone steps onto the crossing 40 m ahead. The car keeps its speed while the driver reacts, then brakes.\n\n" +
            "Change the numbers and press Drive. The green area under the velocity graph is the distance covered: the green stripe on the road.\n\n" +
            $"Goal: stop before the crossing with less than {CloseEnough:F0} m to spare.";

        public override string Readout => _v == null ? "" :
            $"t {Draw.F(_t, 1)} s     distance {Draw.F(Now.Position(_t), 1)} m     v {Draw.F(Now.Velocity(_t), 1)} m/s     a {(_t > Now.Reaction && _t < Now.StopTime ? "-" + Draw.F(_brakes.Value, 1) : "0.0")} m/s^2";

        public override void Enter(LessonContext ctx)
        {
            Completed = false; _driving = false; _t = 0;
            var c = ctx.Board.Content;
            _v = ctx.Board.AddPlot("Velocity", new Rect(0.06f, 0.1f, 0.42f, 0.78f), new Rect(0, 0, (float)Seconds, 35));
            _v.Axes("t (s)", "", 1, 5);
            Draw.Text(_v.Root, "velocity v (m/s)", new Vector3(-_v.Size.x / 2, _v.Size.y / 2 + 0.045f, -0.004f), 0.03f, Palette.Axis, TextAnchor.MiddleLeft);
            _area = new AreaBlocks(_v, ctx.Palette, Blocks);
            _curve = Draw.Line(_v.Root, Palette.Slope, 0.01f);

            _speed = new Dial(ctx, new Vector2(Scene.Right, 0.58f), 90, 10, 120, 10, v => $"speed   {v:F0} km/h", Reset);
            _brakes = new Dial(ctx, new Vector2(Scene.Right, 0.46f), 7, 3, 9, 1, v => $"brakes   {v:F0} m/s^2 ({Road(v)})", Reset);
            _reaction = new Dial(ctx, new Vector2(Scene.Right, 0.34f), 1, 0, 2, 0.5, v => $"reaction   {Draw.F(v, 1)} s", Reset);
            _drive = WorldButton.Create(c, "Drive", new Vector3(Scene.Right + 0.425f, 0.2f, -0.02f), new Vector2(0.85f, 0.12f), ctx.Palette, Drive, 0.036f);
            _result = Draw.Text(c, "", new Vector3(Scene.Right, 0.09f, -0.01f), 0.027f, Palette.Text, TextAnchor.UpperLeft);

            BuildRoad(ctx);
            Reset();
        }

        private static string Road(double brakes) => brakes >= 7 ? "dry" : brakes >= 5 ? "wet" : "snow";

        private static float OnRoad(double x) => RoadStart + (float)(x / RoadEnd) * RoadMetres;

        private void BuildRoad(LessonContext ctx)
        {
            var bench = Scene.Bench(ctx);
            var p = ctx.Palette;
            Scene.Block(bench, p.Lit(new Color(0.16f, 0.17f, 0.19f)), new Vector3(0, 0.004f, 0), new Vector3(Scene.BenchWidth, 0.008f, 0.2f));
            for (int x = 0; x <= RoadEnd; x += 10)
            {
                Scene.Block(bench, p.Unlit(Palette.Muted), new Vector3(OnRoad(x), 0.009f, -0.09f), new Vector3(0.004f, 0.002f, 0.03f));
                Scene.Label(bench, x + " m", new Vector3(OnRoad(x), 0.014f, -0.16f), 0.026f, Palette.Text);
            }
            float crossing = OnRoad(Crossing) + 0.035f;
            var stripes = new (Vector3, Vector3)[5];
            for (int i = 0; i < stripes.Length; i++) stripes[i] = (new Vector3(crossing, 0.009f, -0.076f + i * 0.038f), new Vector3(0.06f, 0.003f, 0.02f));
            Draw.Boxes(bench, p.Unlit(Palette.Chalk), stripes);
            // The person on the crossing.
            var coat = p.Lit(Palette.Highlight);
            Scene.Block(bench, coat, new Vector3(crossing, 0.045f, 0.06f), new Vector3(0.024f, 0.07f, 0.03f));
            Draw.Shape(PrimitiveType.Sphere, bench, new Vector3(crossing, 0.095f, 0.06f), Vector3.one * 0.03f, coat);

            _covered = Scene.Block(bench, p.Unlit(Palette.Area), Vector3.zero, Vector3.one);
            // The car: its nose is at the root, so the distance is where the nose is. It keeps to the near side of the road.
            _car = new GameObject("Car").transform;
            _car.SetParent(bench, false);
            Draw.Boxes(_car, p.Lit(Palette.Curve),
                (new Vector3(-0.055f, 0.034f, -0.035f), new Vector3(0.11f, 0.028f, 0.056f)),
                (new Vector3(-0.06f, 0.059f, -0.035f), new Vector3(0.055f, 0.024f, 0.048f)));
            var wheels = new (Vector3, Vector3)[4];
            for (int i = 0; i < 4; i++) wheels[i] = (new Vector3(i < 2 ? -0.022f : -0.088f, 0.019f, -0.035f + (i % 2 == 0 ? 0.027f : -0.027f)), new Vector3(0.022f, 0.022f, 0.01f));
            Draw.Boxes(_car, p.Lit(new Color(0.08f, 0.08f, 0.09f)), wheels);
        }

        /// <summary>A number changed: the car goes back to the start.</summary>
        private void Reset()
        {
            _driving = false; _t = 0;
            var now = Now;
            _v.SetCurve(_curve, now.Velocity, 160, 0, Math.Min(Seconds, End(now)));
            _result.text = "distance = area under v\n= speed x reaction + speed^2 / (2 x brakes)\n\nPress Drive to find out.";
            _result.color = Palette.Text;
            Show();
        }

        /// <summary>The model ends when the car stops or runs out of road.</summary>
        private static double End(Braking b) => Math.Min(b.StopTime, b.TimeAt(RoadEnd));

        private void Drive()
        {
            _t = 0; _driving = true;
            Debug.Log($"[FeelTheMath] Car: {_speed.Value:F0} km/h, brakes {_brakes.Value:F0}, reaction {_reaction.Value:F1} s, needs {Now.StopDistance:F1} m");
        }

        private void Show()
        {
            var now = Now;
            float at = OnRoad(Math.Min(now.Position(_t), RoadEnd)), gone = at - RoadStart;
            _car.localPosition = new Vector3(at, 0, 0);
            _covered.gameObject.SetActive(gone > 0.001f);
            _covered.localPosition = new Vector3(RoadStart + gone / 2, 0.009f, -0.035f);
            _covered.localScale = new Vector3(Mathf.Max(gone, 0.001f), 0.002f, 0.022f);
            // Blocks as high as the graph at their middle.
            for (int i = 0; i < _area.Count; i++)
            {
                double from = i * _area.Width, to = Math.Min(from + _area.Width, _t);
                _area.Set(i, _t, to > from ? now.Velocity((from + to) / 2) : 0);
            }
        }

        public override void Tick(LessonContext ctx, float dt)
        {
            if (!_driving) return;
            var now = Now;
            double end = End(now);
            _t = Math.Min(end, _t + dt);
            Show();
            if (_t >= end) Finish(now);
        }

        private void Finish(Braking now)
        {
            _driving = false;
            double spare = Crossing - now.StopDistance;
            string parts = $"reaction {Draw.F(now.ReactionDistance, 1)} m + braking {Draw.F(now.BrakingDistance, 1)} m = {Draw.F(now.StopDistance, 1)} m";
            string verdict = spare < 0
                ? $"Too far: at the crossing it was still doing {Draw.F(now.Velocity(now.TimeAt(Crossing)) * 3.6, 0)} km/h."
                : spare < CloseEnough ? $"Stopped {Draw.F(spare, 1)} m before the crossing. Now halve the speed: the braking part shrinks to a quarter, not a half."
                : $"Safe, with {Draw.F(spare, 1)} m to spare. Find the fastest speed that still stops in time.";
            _result.text = Draw.Wrap(parts, 44) + "\n\n" + Draw.Wrap(verdict, 44);
            _result.color = spare < 0 ? Palette.Slope : Palette.Area;
            if (spare >= 0 && spare < CloseEnough) Completed = true;
        }
    }
}
