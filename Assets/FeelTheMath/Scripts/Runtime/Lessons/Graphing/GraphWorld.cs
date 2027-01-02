using System;
using System.Collections.Generic;
using FeelTheMath.Core;
using FeelTheMath.Learning.Graphing;
using UnityEngine;

namespace FeelTheMath.Lessons.Graphing
{
    /// <summary>
    /// Graph world: the grapher's cube grown to room size (1 unit = 1.2 m on every axis, so slopes are true) and
    /// you standing on its first surface. Walk on it with the stick; the ground keeps you on the surface. Under your
    /// feet a tile lies flat on the surface (its tangent plane) and an arrow points straight uphill; a small panel
    /// shows your height and the steepest slope. Point at the surface and pull the trigger to drop a ball: it rolls
    /// downhill and leaves a trail. B fades you back to the board. Built like the slope ride: the lecture hall is
    /// hidden, fades cover the jumps, the comfort tunnel is on while you move, and B puts you back where you stood.
    /// </summary>
    public sealed class GraphWorld
    {
        /// <summary>Half the room-size box, metres: the 10-unit box becomes 12 m, so 1 unit = 1.2 m.</summary>
        public const float WorldHalf = 6f;
        /// <summary>Walking speed along the ground itself, metres a second: climbing never makes you rise faster.</summary>
        public const float WalkSpeed = 1.0f;
        private const float FadeTime = 0.35f, HintTime = 9f, BallRadius = 0.14f, PanelWidth = 0.46f;
        private static float PanelScale => PhoneMode.On ? 1.05f : 0.7f;   // small print on a small screen
        private const int MaxBalls = 3;

        private enum Stage { None, FadeOut, Inside, FadeHome, FadeIn }

        private sealed class Ball
        {
            public GraphEntry Surface;
            public RollingBall Motion;
            public Transform Body;
            public LineRenderer Trail;
            public readonly List<Vector3> Points = new List<Vector3>();
            public float NextPoint;
            public double StartHeight;
        }

        private readonly LessonContext _ctx;
        private Stage _stage;
        private float _clock, _insideTime, _tunnel;
        private GraphEntry[] _entries;
        private Color[] _colors;
        private GraphEntry _ground;
        private double _range, _x, _y, _faceX, _faceY;
        private GraphSpace _space;
        private ComfortView _comfort;
        private Transform _fx, _panel, _tile;
        private LineRenderer _arrow;
        private TextMesh _readout, _hint;
        private readonly List<Ball> _balls = new List<Ball>();

        public GraphWorld(LessonContext ctx) { _ctx = ctx; }

        /// <summary>True from pressing Step inside until you are fully back at the board.</summary>
        public bool Active => _stage != Stage.None;

        /// <summary>Raised once you are back at the board.</summary>
        public event Action Left;

        /// <summary>The first slot holding a surface, the ground you walk on; -1 if there is none.</summary>
        public static int GroundSlot(GraphEntry[] entries)
        {
            for (int i = 0; i < entries.Length; i++) if (entries[i] != null && entries[i].Kind == GraphKind.Surface) return i;
            return -1;
        }

        private double H(double x, double y) => _ground.Height(x, y);

        /// <summary>
        /// Starts the trip: fades out, builds the world and stands you at (startX, startY) facing the math direction
        /// (faceX, faceY), or uphill if that is (0, 0). Returns false if there is no surface or nowhere to stand.
        /// </summary>
        public bool Enter(GraphEntry[] entries, Color[] colors, double range, double startX, double startY, double faceX = 0, double faceY = 0)
        {
            if (Active) return false;
            int slot = GroundSlot(entries);
            if (slot < 0) return false;
            _entries = entries; _colors = colors; _range = range; _ground = entries[slot];
            if (!FindStart(startX, startY, out _x, out _y)) return false;
            _faceX = faceX; _faceY = faceY;
            _comfort = new ComfortView(_ctx.Head);
            Next(Stage.FadeOut);
            return true;
        }

        /// <summary>The start point if you can stand there, else the nearest point on a grid where you can.</summary>
        private bool FindStart(double x, double y, out double sx, out double sy)
        {
            sx = x; sy = y;
            if (SurfaceMotion.Walkable(H, x, y, _range * 0.95)) return true;
            double best = double.MaxValue, step = _range / 20;
            for (double gx = -_range * 0.9; gx <= _range * 0.9; gx += step)
            for (double gy = -_range * 0.9; gy <= _range * 0.9; gy += step)
            {
                double d = (gx - x) * (gx - x) + (gy - y) * (gy - y);
                if (d < best && SurfaceMotion.Walkable(H, gx, gy, _range * 0.95)) { best = d; sx = gx; sy = gy; }
            }
            return best < double.MaxValue;
        }

        /// <summary>B: head back to the board. True while the world is in use, so B does nothing else.</summary>
        public bool OnBack()
        {
            if (!Active) return false;
            if (_stage == Stage.Inside) Next(Stage.FadeHome);
            return true;
        }

        private void Next(Stage s) { _stage = s; _clock = 0; }

        public void Tick(float dt)
        {
            if (!Active) return;
            _clock += dt;
            switch (_stage)
            {
                case Stage.FadeOut:
                    _comfort.SetFade(_clock / FadeTime);
                    if (_clock >= FadeTime) { Build(); PlaceRider(); _insideTime = 0; Next(Stage.Inside); }
                    break;
                case Stage.Inside:
                    _insideTime += dt;
                    _comfort.SetFade(1 - _clock / FadeTime);
                    WalkAndStand(dt);
                    DropAndRoll(dt);
                    ShowFeet();
                    _space.FaceLabels(_ctx.Head.position);
                    break;
                case Stage.FadeHome:
                    _comfort.SetTunnel(0);
                    _comfort.SetFade(_clock / FadeTime);
                    if (_clock >= FadeTime) { GoHome(); Next(Stage.FadeIn); }
                    break;
                case Stage.FadeIn:
                    _comfort.SetFade(1 - _clock / FadeTime);
                    if (_clock >= FadeTime) { Finish(); Left?.Invoke(); }
                    break;
            }
        }

        // ------------------------------------------------------------------ building

        private void Build()
        {
            var p = _ctx.Palette;
            var stage = _ctx.Stage;
            _ctx.ShowRoom(false);
            // The box's floor (math z = -range) sits on the ground.
            Vector3 centre = stage.TransformPoint(new Vector3(0, WorldHalf, -70));
            _space = new GraphSpace(_ctx.StepRoot, centre, stage.rotation, p, _entries.Length, WorldHalf);
            _space.SetView(0, 0);
            _space.SetRange(_range);
            for (int i = 0; i < _entries.Length; i++) _space.Render(i, _entries[i], _colors[i]);

            // Solid ground under the box and tall posts around it: steady things for your eyes while you move.
            Draw.Shape(PrimitiveType.Plane, _space.Root, new Vector3(0, -WorldHalf - 0.02f, 0), new Vector3(8, 1, 8), p.Lit(Palette.Floor));
            for (int i = 0; i < 12; i++)
            {
                float a = i * Mathf.PI * 2 / 12;
                Draw.Shape(PrimitiveType.Cube, _space.Root, new Vector3(Mathf.Cos(a) * 15, -WorldHalf + 6, Mathf.Sin(a) * 15), new Vector3(0.6f, 12, 0.6f), p.Lit(Palette.Button));
            }

            // Effects in world coordinates: the feet tile, the uphill arrow, balls and trails.
            _fx = new GameObject("GraphWorldFx").transform;
            _fx.SetParent(_ctx.StepRoot, true);
            _fx.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            _tile = Draw.Shape(PrimitiveType.Cube, _fx, Vector3.zero, new Vector3(0.9f, 0.015f, 0.9f), p.Lit(Palette.Axis)).transform;
            _arrow = Draw.Line(_fx, Palette.Slope, 0.05f);
            _arrow.alignment = LineAlignment.View;

            // A small panel low in front of you: two numbers, the way back, and for the first seconds how to move.
            _panel = new GameObject("GraphWorldPanel").transform;
            _panel.SetParent(_ctx.StepRoot, true);
            _panel.localScale = Vector3.one * PanelScale;
            var back = Draw.Shape(PrimitiveType.Quad, _panel, new Vector3(0, -0.025f, 0.02f), new Vector3(PanelWidth, 0.31f, 1), p.Unlit(Palette.BoardColor));
            back.name = "PanelBack";
            _readout = Draw.Text(_panel, "", new Vector3(0, 0.055f, 0), 0.034f, Palette.Text);
            // Wide, because a mouse click in the emulator aims from the other eye than the one you see with, and lands 6 cm to the left.
            WorldButton.Create(_panel, "Back (B)", new Vector3(0, -0.045f, 0), new Vector2(0.36f, 0.06f), p, () => OnBack(), 0.022f);
            _hint = Draw.Text(_panel, "Walk: left stick or W A S D\nDrop a ball: point, pull the trigger",
                new Vector3(0, -0.13f, 0), 0.017f, Palette.Muted);
        }

        private void PlaceRider()
        {
            var (gx, gy) = SurfaceMotion.Gradient(H, _x, _y);
            double fx = _faceX, fy = _faceY;
            if (fx * fx + fy * fy < 1e-9) { fx = gx; fy = gy; }
            if (fx * fx + fy * fy < 1e-9) { fx = 0; fy = 1; }
            _ctx.Input.CarryTo(_space.ToWorld(_x, _y, H(_x, _y)), _space.Pivot.TransformDirection(new Vector3((float)fx, 0, (float)fy)), lookDown: 14);
        }

        // ------------------------------------------------------------------ every frame

        /// <summary>Stick walking along the surface, and the rig's height kept on the ground under your head.</summary>
        private void WalkAndStand(float dt)
        {
            var rig = _ctx.Input.Rig;
            var head = _ctx.Head;
            var (hx, hy, _) = _space.ToMath(head.position);
            if (SurfaceMotion.Walkable(H, hx, hy, _range)) { _x = hx; _y = hy; }   // your own steps count too

            bool moving = false;
            Vector2 move = _ctx.Input.Move;
            if (move.sqrMagnitude > 0.04f)
            {
                Vector3 fwd = Vector3.ProjectOnPlane(head.forward, Vector3.up).normalized;
                Vector3 right = Vector3.Cross(Vector3.up, fwd);
                var (dx, dy, _) = _space.DirectionToMath(fwd * move.y + right * move.x);
                double x = _x, y = _y, unitsPerMetre = _range / WorldHalf;
                if (SurfaceMotion.Walk(H, ref x, ref y, dx, dy, WalkSpeed * unitsPerMetre, dt, _range))
                {
                    Vector3 shift = _space.ToWorld(x, y, 0) - _space.ToWorld(_x, _y, 0);
                    shift.y = 0;
                    rig.position += shift;
                    _x = x; _y = y;
                    moving = true;
                }
            }

            // Ease the height so small bumps don't jolt; walking speed already caps how fast it changes.
            float target = _space.ToWorld(_x, _y, H(_x, _y)).y;
            var pos = rig.position;
            pos.y = Mathf.Lerp(pos.y, target, 1 - Mathf.Exp(-dt * 8f));
            rig.position = pos;

            _tunnel = Mathf.MoveTowards(_tunnel, moving ? 0.8f : 0f, dt * 2.5f);
            _comfort.SetTunnel(_tunnel);
        }

        /// <summary>Upward unit normal of a surface at (x, y), in world space.</summary>
        private Vector3 Normal(GraphEntry surface, double x, double y)
        {
            var (gx, gy) = SurfaceMotion.Gradient(surface.Height, x, y);
            return _space.Pivot.TransformDirection(new Vector3((float)-gx, 1, (float)-gy).normalized);
        }

        /// <summary>The tangent-plane tile under your feet, the uphill arrow, and the two numbers.</summary>
        private void ShowFeet()
        {
            double z = H(_x, _y);
            var (gx, gy) = SurfaceMotion.Gradient(H, _x, _y);
            double steep = Math.Sqrt(gx * gx + gy * gy);
            Vector3 at = _space.ToWorld(_x, _y, z);
            Vector3 n = Normal(_ground, _x, _y);
            _tile.SetPositionAndRotation(at + n * 0.03f, Quaternion.FromToRotation(Vector3.up, n));

            bool flat = steep < 0.03;
            _arrow.enabled = !flat;
            if (!flat)
            {
                // Uphill along the surface: one unit across the floor in the gradient's direction rises by |gradient|.
                Vector3 up = _space.Pivot.TransformDirection(new Vector3((float)(gx / steep), (float)steep, (float)(gy / steep)).normalized);
                Vector3 side = Vector3.Cross(n, up).normalized;
                Vector3 tail = at + n * 0.06f + up * 0.55f, tip = tail + up * 1.1f;
                Draw.SetPoints(_arrow, new[] { tail, tip, tip - up * 0.3f + side * 0.2f, tip, tip - up * 0.3f - side * 0.2f });
            }

            _readout.text = $"height {Draw.F(z, 1)}\nslope {(flat ? "0 (flat)" : Draw.F(steep, 1))}";
            _hint.gameObject.SetActive(_insideTime < HintTime);

            var head = _ctx.Head;
            Vector3 fwd = Vector3.ProjectOnPlane(head.forward, Vector3.up);
            if (fwd.sqrMagnitude < 1e-4f) fwd = Vector3.ProjectOnPlane(head.up, Vector3.up);
            // Low and to the left, like a wrist display: straight ahead and down is where you look at the hill and drop balls.
            // All of it, with the way back, is in the emulator's window, which shows 40 degrees to each side.
            Vector3 left = Vector3.Cross(fwd.normalized, Vector3.up), away = fwd.normalized * 0.7f + left * 0.31f;
            _panel.position = AboveGround(head.position + away + Vector3.down * 0.34f, Vector3.Cross(Vector3.up, away).normalized * (PanelWidth * PanelScale / 2), head.position.y + 0.15f);
            _panel.rotation = Quaternion.LookRotation(_panel.position - head.position, Vector3.up);
        }

        /// <summary>
        /// On a steep hill the ground ahead would cover the panel and its Back button. This lifts it out of the ground,
        /// but never over <paramref name="highest"/>.
        /// </summary>
        private Vector3 AboveGround(Vector3 at, Vector3 halfWidth, float highest)
        {
            for (int i = -1; i <= 1; i++)
            {
                var (x, y, _) = _space.ToMath(at + halfWidth * i);
                if (SurfaceMotion.Walkable(H, x, y, _range)) at.y = Mathf.Max(at.y, _space.ToWorld(x, y, H(x, y)).y + 0.17f * PanelScale / 0.7f);
            }
            at.y = Mathf.Min(at.y, highest);
            return at;
        }

        /// <summary>Trigger on a surface drops a ball there; each ball rolls downhill, drawing its path.</summary>
        private void DropAndRoll(float dt)
        {
            var input = _ctx.Input;
            if (input.TriggerDown && !input.TriggerConsumed
                && _space.TryTrace(input.PointerRay, out int slot, out _, out double bx, out double by) && _entries[slot] != null)
                DropBall(_entries[slot], slot, bx, by);

            foreach (var b in _balls)
            {
                if (!b.Motion.Stopped) b.Motion.Step(b.Surface.Height, dt);
                double x = b.Motion.X, y = b.Motion.Y, z = b.Surface.Height(x, y);
                if (double.IsNaN(z)) continue;
                Vector3 n = Normal(b.Surface, x, y);
                Vector3 at = _space.ToWorld(x, y, z);
                b.Body.position = at + n * BallRadius;
                b.NextPoint -= dt;
                if (b.NextPoint <= 0 && !b.Motion.Stopped)
                {
                    b.NextPoint = 0.05f;
                    b.Points.Add(at + n * 0.04f);
                    Draw.SetPoints(b.Trail, b.Points);
                }
            }
        }

        private void DropBall(GraphEntry surface, int slot, double x, double y)
        {
            if (_balls.Count >= MaxBalls)
            {
                var old = _balls[0];
                Draw.Discard(old.Body.gameObject);
                Draw.Discard(old.Trail.gameObject);
                _balls.RemoveAt(0);
            }
            var p = _ctx.Palette;
            var b = new Ball
            {
                Surface = surface,
                Motion = new RollingBall(x, y, _range),
                Body = Draw.Shape(PrimitiveType.Sphere, _fx, Vector3.zero, Vector3.one * BallRadius * 2, p.Lit(Palette.Highlight)).transform,
                Trail = Draw.Line(_fx, Palette.Highlight, 0.035f),
                StartHeight = surface.Height(x, y),
            };
            b.Trail.alignment = LineAlignment.View;
            _balls.Add(b);
            Debug.Log($"[FeelTheMath] Graph world: ball dropped on graph {slot + 1} at ({x:0.00}, {y:0.00}), height {b.StartHeight:0.00}");
        }

        // ------------------------------------------------------------------ for the demo recorder and tests

        /// <summary>Where you stand: math (x, y), the surface's height there in world metres, and the rig's height.</summary>
        public (double x, double y, float groundY, float rigY) Standing =>
            _space == null ? (0, 0, 0, 0) : (_x, _y, _space.ToWorld(_x, _y, H(_x, _y)).y, _ctx.Input.Rig.position.y);

        /// <summary>The newest ball: its start height, its height now, whether it has stopped, and where it is.</summary>
        public (double start, double now, bool stopped, Vector3 world)? NewestBall
        {
            get
            {
                if (_balls.Count == 0) return null;
                var b = _balls[_balls.Count - 1];
                return (b.StartHeight, b.Surface.Height(b.Motion.X, b.Motion.Y), b.Motion.Stopped, b.Body.position);
            }
        }

        // ------------------------------------------------------------------ leaving

        private void GoHome()
        {
            _ctx.Input.BringBack();
            _ctx.ShowRoom(true);
            _balls.Clear();
            if (_space != null) { _space.Dispose(); Draw.Discard(_space.Root.gameObject); _space = null; }
            if (_fx) Draw.Discard(_fx.gameObject);
            if (_panel) Draw.Discard(_panel.gameObject);
        }

        private void Finish()
        {
            _comfort?.Destroy();
            _comfort = null;
            _stage = Stage.None;
        }

        /// <summary>Leaving the step mid-trip: put everything back at once.</summary>
        public void Abort()
        {
            if (!Active) return;
            GoHome();
            Finish();
        }
    }
}
