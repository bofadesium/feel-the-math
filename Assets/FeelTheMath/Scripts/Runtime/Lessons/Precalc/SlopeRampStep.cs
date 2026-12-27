using FeelTheMath.Core;
using UnityEngine;

namespace FeelTheMath.Lessons.Precalc
{
    /// <summary>
    /// Grab the two ends of a line and set its slope. Rise and run are counted in grid squares, and a 3D ramp in
    /// front of you tilts to the same slope with a ball rolling down it: steeper rolls faster, flat stays put,
    /// vertical just drops. Three target slopes to hit: 2, -1/2 and 0.
    /// </summary>
    public sealed class SlopeRampStep : LessonStep
    {
        private const int XMin = -1, XMax = 7, YMin = -1, YMax = 7;
        private static readonly (int rise, int run, string name, string hint)[] Targets =
        {
            (2, 1, "2", "up 2 for every 1 step right"),
            (-1, 2, "-1/2", "down 1 for every 2 steps right"),
            (0, 1, "0", "no rise at all"),
        };

        private Plot2D _plot;
        private LineRenderer _line, _runLeg, _riseLeg;
        private Transform _handleA, _handleB;
        private TextMesh _runLabel, _riseLabel, _slopeText, _goalText;
        private Vector2Int _a, _b;
        private int _dragging = -1;   // 0 = end A, 1 = end B, -1 = none
        private int _target;
        private float _matchedAt = -1, _stickWait;
        private int _rise, _run;

        // The 3D ramp in front of the learner.
        private Transform _pivot, _ball;
        private TextMesh _rampLabel;
        private float _ballPos, _ballSpeed;
        private int _ballRise = int.MinValue, _ballRun;   // the slope the ball last started rolling on
        private const float RampLength = 0.8f, PlankThickness = 0.025f, BallRadius = 0.035f;

        public override string Title => "Build a ramp";
        public override string Instructions =>
            "Slope is steepness: how far a line rises for each step it runs to the right.\n\n" +
            "Point at a yellow end of the line, hold the trigger and drag it (or use the right stick to move the right end).\n\n" +
            "Count the squares: rise over run. The ramp in front of you tilts the same way, and the ball shows it: steeper rolls faster.";

        public override string Readout => _run == 0
            ? $"rise {_rise}     run 0     slope undefined (vertical)"
            : $"rise {_rise}     run {_run}     slope = {_rise}/{_run} = {Fraction(_rise, _run)}";

        public override void Enter(LessonContext ctx)
        {
            Completed = false;
            _target = 0; _matchedAt = -1; _dragging = -1;
            _a = new Vector2Int(1, 1); _b = new Vector2Int(4, 2);
            _ballPos = 0; _ballSpeed = 0;

            _plot = ctx.Board.AddPlot("Slope", new Rect(0.05f, 0.08f, 0.55f, 0.86f), new Rect(XMin, YMin, XMax - XMin, YMax - YMin));
            _plot.Axes("x", "y", 1, 1);
            _line = Draw.Line(_plot.Root, Palette.Curve, 0.012f);
            _runLeg = Draw.Line(_plot.Root, Palette.Muted, 0.008f);
            _riseLeg = Draw.Line(_plot.Root, Palette.Slope, 0.01f);
            _runLabel = Draw.Text(_plot.Root, "", Vector3.zero, 0.026f, Palette.Muted);
            _riseLabel = Draw.Text(_plot.Root, "", Vector3.zero, 0.026f, Palette.Slope, TextAnchor.MiddleLeft);
            _handleA = Draw.Shape(PrimitiveType.Sphere, _plot.Root, Vector3.zero, Vector3.one * 0.06f, ctx.Palette.Unlit(Palette.Highlight)).transform;
            _handleB = Draw.Shape(PrimitiveType.Sphere, _plot.Root, Vector3.zero, Vector3.one * 0.06f, ctx.Palette.Unlit(Palette.Highlight)).transform;

            var board = ctx.Board;
            float tx = board.Size.x * 0.12f;
            _slopeText = Draw.Text(board.Content, "", new Vector3(tx, board.Size.y * 0.4f, -0.01f), 0.04f, Palette.Text, TextAnchor.UpperLeft);
            _goalText = Draw.Text(board.Content, "", new Vector3(tx, board.Size.y * 0.02f, -0.01f), 0.03f, Palette.Highlight, TextAnchor.UpperLeft);

            BuildRamp(ctx);
            Refresh(ctx);
        }

        private void BuildRamp(LessonContext ctx)
        {
            // Below the board's writing and a little to the right, all of it in view when you look at the board, also in
            // the emulator's window, which shows 40 degrees down. The page that slides off the board passes behind it.
            const float height = 0.59f, ahead = 1.75f, size = 0.85f;
            var root = new GameObject("Ramp").transform;
            root.SetParent(ctx.StepRoot, false);
            Vector3 at = ctx.Stage.InverseTransformPoint(ctx.InFront(ahead, height));
            root.position = ctx.Stage.TransformPoint(new Vector3(Mathf.Min(at.x, 0.3f) + 0.45f, height, Mathf.Min(at.z, ahead)));
            root.rotation = ctx.Stage.rotation;
            root.localScale = Vector3.one * size;

            float post = height / size;   // down to the floor
            Draw.Shape(PrimitiveType.Cylinder, root, new Vector3(0, -post / 2, 0), new Vector3(0.03f, post / 2, 0.03f), ctx.Palette.Lit(Palette.Button)).name = "Post";
            _pivot = new GameObject("Pivot").transform;
            _pivot.SetParent(root, false);
            Draw.Shape(PrimitiveType.Cube, _pivot, Vector3.zero, new Vector3(RampLength, PlankThickness, 0.16f), ctx.Palette.Lit(Palette.Curve));
            foreach (float end in new[] { -RampLength / 2, RampLength / 2 })
                Draw.Shape(PrimitiveType.Cube, _pivot, new Vector3(end, PlankThickness / 2 + 0.025f, 0), new Vector3(0.015f, 0.05f, 0.16f), ctx.Palette.Lit(Palette.Axis));
            _ball = Draw.Shape(PrimitiveType.Sphere, _pivot, Vector3.zero, Vector3.one * BallRadius * 2, ctx.Palette.Lit(Palette.Highlight)).transform;
            _rampLabel = Draw.Text(root, "", Vector3.zero, 0.035f, Palette.Text);
        }

        public override void Tick(LessonContext ctx, float dt)
        {
            var input = ctx.Input;
            bool onPlot = _plot.TryPointer(input, out var at, 0.1f);

            // Grab whichever end is nearer the pointer.
            if (input.TriggerDown && !input.TriggerConsumed && onPlot)
            {
                float da = Vector2.Distance(at, _a), db = Vector2.Distance(at, _b);
                _dragging = Mathf.Min(da, db) < 1.2f ? (da <= db ? 0 : 1) : -1;
            }
            if (!input.TriggerHeld) _dragging = -1;
            if (_dragging >= 0 && onPlot)
            {
                var snapped = new Vector2Int(Mathf.Clamp(Mathf.RoundToInt(at.x), XMin, XMax), Mathf.Clamp(Mathf.RoundToInt(at.y), YMin, YMax));
                if (_dragging == 0 && snapped != _b) _a = snapped;
                if (_dragging == 1 && snapped != _a) _b = snapped;
            }

            // The stick moves end B one square at a time.
            _stickWait -= dt;
            if (input.Stick.magnitude < 0.2f) _stickWait = 0;
            else if (input.Stick.magnitude > 0.5f && _stickWait <= 0)
            {
                var step = Mathf.Abs(input.Stick.x) >= Mathf.Abs(input.Stick.y)
                    ? new Vector2Int(input.Stick.x > 0 ? 1 : -1, 0)
                    : new Vector2Int(0, input.Stick.y > 0 ? 1 : -1);
                var moved = new Vector2Int(Mathf.Clamp(_b.x + step.x, XMin, XMax), Mathf.Clamp(_b.y + step.y, YMin, YMax));
                if (moved != _a) _b = moved;
                _stickWait = 0.22f;
            }

            Refresh(ctx);
            CheckTarget(ctx);
            MoveBall(dt);
        }

        private void Refresh(LessonContext ctx)
        {
            // Measure from the left end so run is never negative.
            var left = _a.x <= _b.x ? _a : _b;
            var right = _a.x <= _b.x ? _b : _a;
            _rise = right.y - left.y;
            _run = right.x - left.x;

            _handleA.localPosition = _plot.Local(_a.x, _a.y, 5);
            _handleB.localPosition = _plot.Local(_b.x, _b.y, 5);

            if (_run == 0)
            {
                Draw.SetPoints(_line, new[] { _plot.Local(left.x, YMin, 3), _plot.Local(left.x, YMax, 3) });
                _runLeg.positionCount = 0; _riseLeg.positionCount = 0;
                _runLabel.text = ""; _riseLabel.text = "";
                _slopeText.text = $"rise = {_rise}, run = 0\nslope = {_rise} / 0\n\nYou can't divide by 0:\na vertical line has\nno slope (undefined).";
            }
            else
            {
                double m = (double)_rise / _run;
                _plot.SetSlopeLine(_line, left.x, left.y, m, 20);
                Draw.SetPoints(_runLeg, new[] { _plot.Local(left.x, left.y, 4), _plot.Local(right.x, left.y, 4) });
                Draw.SetPoints(_riseLeg, new[] { _plot.Local(right.x, left.y, 4), _plot.Local(right.x, right.y, 4) });
                _runLabel.text = $"run = {_run}";
                _runLabel.transform.localPosition = _plot.Local((left.x + right.x) / 2.0, left.y, 4) + new Vector3(0, _rise >= 0 ? -0.04f : 0.04f, 0);
                _riseLabel.text = _rise == 0 ? "" : $"rise = {_rise}";
                _riseLabel.transform.localPosition = _plot.Local(right.x, (left.y + right.y) / 2.0, 4) + new Vector3(0.03f, 0, 0);
                string reduced = Fraction(_rise, _run);
                string feel = _rise == 0 ? "flat" : m > 0 ? (m >= 2 ? "steep uphill" : "uphill") : (m <= -2 ? "steep downhill" : "downhill");
                _slopeText.text = $"slope = rise / run\n      = {_rise} / {_run}{(reduced != $"{_rise}/{_run}" ? $" = {reduced}" : "")}\n\n{feel}";
            }

            if (Completed)
            {
                _goalText.color = Palette.Area;
                _goalText.text = Draw.Wrap("All three slopes done!\n\nBonus: drag both ends to the same x. A vertical line has run 0, so its slope is undefined. Watch what the ball does.", 36);
            }
            else if (_matchedAt >= 0)
            {
                _goalText.color = Palette.Area;
                _goalText.text = $"Yes! That's slope {Targets[_target].name}.";
            }
            else
            {
                var t = Targets[_target];
                _goalText.color = Palette.Highlight;
                _goalText.text = Draw.Wrap($"Target {_target + 1} of {Targets.Length}: make the slope {t.name}\n({t.hint})", 36);
            }
        }

        private void CheckTarget(LessonContext ctx)
        {
            if (Completed) return;
            var t = Targets[_target];
            bool hit = _run != 0 && _rise * t.run == t.rise * _run;
            if (hit != (_matchedAt >= 0))   // it counts once the slope has stayed there for a moment
            {
                _matchedAt = hit ? ctx.Time : -1;
                _line.sharedMaterial = ctx.Palette.Unlit(hit ? Palette.Area : Palette.Curve);
            }
            else if (_matchedAt >= 0 && ctx.Time - _matchedAt > 1.2f)
            {
                _matchedAt = -1;
                _line.sharedMaterial = ctx.Palette.Unlit(Palette.Curve);
                _target++;
                if (_target >= Targets.Length) { _target = Targets.Length - 1; Completed = true; }
            }
        }

        private void MoveBall(float dt)
        {
            float angle = _run == 0 ? 90f : Mathf.Atan((float)_rise / _run) * Mathf.Rad2Deg;
            _pivot.localRotation = Quaternion.Euler(0, 0, angle);

            // Roll downhill along the plank; gravity is scaled down so the motion is easy to watch.
            float accel = -3.5f * Mathf.Sin(angle * Mathf.Deg2Rad);
            float half = RampLength / 2 - BallRadius;
            if (Mathf.Abs(accel) < 1e-3f)
            {
                _ballSpeed *= Mathf.Max(0, 1 - 4 * dt);   // flat: the ball slows to a stop
                _ballPos = Mathf.Clamp(_ballPos + _ballSpeed * dt, -half, half);
            }
            else
            {
                // A new slope: put the ball back at the top of the ramp so you can watch it roll again.
                if (_rise != _ballRise || _run != _ballRun) { _ballPos = accel < 0 ? half : -half; _ballSpeed = 0; }
                _ballSpeed += accel * dt;
                _ballPos += _ballSpeed * dt;
                // Reached the bottom: it rests against the end stop instead of leaving the ramp.
                if (_ballPos < -half || _ballPos > half) { _ballPos = Mathf.Clamp(_ballPos, -half, half); _ballSpeed = 0; }
            }
            _ballRise = _rise; _ballRun = _run;
            _ball.localPosition = new Vector3(_ballPos, PlankThickness / 2 + BallRadius, 0);

            _rampLabel.text = _run == 0 ? "vertical: slope undefined"
                : _rise == 0 ? "slope 0: flat, the ball rests"
                : $"slope {Fraction(_rise, _run)}";
            // Above the lower half, where neither the plank nor the ball gets.
            float side = angle == 0 ? 0 : angle > 0 ? -1 : 1;
            _rampLabel.anchor = side == 0 ? TextAnchor.MiddleCenter : side < 0 ? TextAnchor.MiddleRight : TextAnchor.MiddleLeft;
            _rampLabel.transform.localPosition = new Vector3(0.1f * side, 0.25f, 0);
        }

        /// <summary>rise/run in lowest terms: "2", "-1/2", "0".</summary>
        private static string Fraction(int rise, int run)
        {
            if (rise == 0) return "0";
            int g = Gcd(Mathf.Abs(rise), Mathf.Abs(run));
            int n = rise / g, d = run / g;
            return d == 1 ? $"{n}" : $"{n}/{d}";
        }

        private static int Gcd(int a, int b) { while (b != 0) { int t = a % b; a = b; b = t; } return a; }
    }
}
