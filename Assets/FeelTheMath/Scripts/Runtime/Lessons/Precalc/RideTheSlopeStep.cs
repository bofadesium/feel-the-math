using FeelTheMath.Core;
using FeelTheMath.Learning.Precalc;
using UnityEngine;

namespace FeelTheMath.Lessons.Precalc
{
    /// <summary>
    /// Ride the slope. After building slopes on the board, the learner predicts which is faster, then rides a
    /// big version of each slope in a little car, with the ball rolling just ahead: you fall with the ball.
    /// Steeper carries you faster; slope 0 doesn't move at all; the sign only says which way is downhill.
    ///
    /// Comfort: the car's floor stays level (like a funicular), your view is never tilted or turned, speed
    /// changes are gentle and short (<see cref="SlopeRide"/>), the edges of the view darken while moving, jumps
    /// to and from the track happen behind a fade, and B stops the ride at once.
    /// </summary>
    public sealed class RideTheSlopeStep : LessonStep
    {
        private static readonly (int rise, int run, string name)[] Slopes = { (-1, 2, "-1/2"), (2, 1, "2"), (0, 1, "0") };
        private const float FadeTime = 0.35f, CountdownTime = 3f, ArrivedTime = 4.5f, BallAhead = 2.4f, BallRadius = 0.16f;

        private enum Stage { None, FadeOut, Countdown, Moving, Arrived, FadeHome, FadeIn }

        private LessonContext _ctx;
        private TextMesh _boardText;
        private Transform _buttons;
        private int _prediction = -1;            // index into Slopes, or 2 = "same speed"
        private bool _watch;                      // comfort option: watch from beside the track instead of riding
        private readonly float[] _times = new float[3];
        private readonly bool[] _ridden = new bool[3];

        // The ride in progress.
        private Stage _stage;
        private float _clock;
        private int _ride = -1;
        private double _slope;
        private Transform _world, _car, _ball;
        private TextMesh _dash;
        private Vector3 _trackStart, _trackDir;   // in the ride world's local space
        private Vector3 _lastCarWorld;
        private Vector3 _savedRigPos;
        private Quaternion _savedRigRot;
        private ComfortView _comfort;

        public override string Title => "Ride the slope";

        public override string Instructions =>
            "Now feel slope with your whole body. Pick a slope on the board and ride it in a little car, with the ball rolling just ahead of you.\n\n" +
            "First, predict: which slope will carry you faster?\n\n" +
            "Point and pull the trigger to press a button. During a ride, press B to stop. If moving makes you uneasy, switch to Watch and see it from the side.";

        public override string Readout => _stage != Stage.None ? $"riding slope {Slopes[_ride].name}" :
            $"rides done: {Count(_ridden)} of {Slopes.Length}";

        public override bool LocksNavigation => _stage != Stage.None;
        public override string Hint => _stage != Stage.None ? "Riding. Press B to stop." : null;

        public override void Enter(LessonContext ctx)
        {
            _ctx = ctx;
            Completed = false;
            _prediction = -1;
            for (int i = 0; i < Slopes.Length; i++) { _ridden[i] = false; _times[i] = 0; }
            _stage = Stage.None;

            var board = ctx.Board;
            _boardText = Draw.Text(board.Content, "", new Vector3(-board.Size.x * 0.44f, board.Size.y * 0.4f, -0.01f), 0.032f, Palette.Text, TextAnchor.UpperLeft);
            _buttons = new GameObject("RideButtons").transform;
            _buttons.SetParent(board.Content, false);
            ShowBoard();
        }

        // ------------------------------------------------------------------ the board in the classroom

        private void ShowBoard()
        {
            Draw.Clear(_buttons);
            var board = _ctx.Board;
            float y = -board.Size.y * 0.3f, w = board.Size.x;
            if (_prediction < 0)
            {
                _boardText.text = Draw.Wrap("Predict before you ride.\n\nTwo tracks: slope -1/2 and slope 2. Which one will carry you faster?", 52);
                Button("Slope -1/2", -0.3f * w, y, () => Predict(0));
                Button("Slope 2", 0, y, () => Predict(1));
                Button("Same speed", 0.3f * w, y, () => Predict(2));
                return;
            }
            _boardText.text = Draw.Wrap(Summary(), 56);
            for (int i = 0; i < Slopes.Length; i++)
            {
                int k = i;
                var b = Button($"Ride slope {Slopes[i].name}", (i - 1) * 0.3f * w, y, () => StartRide(k));
                b.Ready = !_ridden[i];
            }
            Button(_watch ? "Mode: watch from the side" : "Mode: ride in the car", 0, y - 0.13f * board.Size.y, () => { _watch = !_watch; ShowBoard(); });
        }

        private WorldButton Button(string label, float x, float y, System.Action onPress) =>
            WorldButton.Create(_buttons, label, new Vector3(x, y, -0.02f), new Vector2(0.4f, 0.1f), _ctx.Palette, onPress, 0.028f);

        private void Predict(int choice)
        {
            _prediction = choice;
            ShowBoard();
        }

        private string Summary()
        {
            string guess = _prediction == 2 ? "the same speed" : $"slope {Slopes[_prediction].name}";
            string text = $"You predicted: {guess}.\n\n";
            for (int i = 0; i < Slopes.Length; i++)
                if (_ridden[i])
                    text += i == 2 ? "Slope 0: you didn't move at all. Flat means no rise, so nothing pulls you downhill.\n"
                        : $"Slope {Slopes[i].name}: {_times[i]:0.0} s, dropping {SlopeRide.Drop(Value(i)):0.0} m over {SlopeRide.Run(Value(i)):0.0} m of run.\n";
            if (_ridden[0] && _ridden[1])
            {
                bool right = _prediction == 1;
                text += right
                    ? "\nYou were right: slope 2 is steeper, so it carried you faster.\n"
                    : "\nSlope 2 carried you faster: it's steeper. Steepness is the size of the slope (2 is bigger than 1/2).\n";
                text += "The sign only says which way is downhill: -1/2 falls to the right, 2 rises to the right, so you rode it to the left.\n";
            }
            if (!Completed) text += "\nRide all three slopes to finish.";
            else text += "\nAll three ridden. Press Next.";
            return text;
        }

        // ------------------------------------------------------------------ riding

        private static double Value(int i) => (double)Slopes[i].rise / Slopes[i].run;

        private void StartRide(int i)
        {
            if (_stage != Stage.None || _ctx.Input.Rig == null) return;
            _ride = i;
            _slope = Value(i);
            _clock = 0;
            _stage = Stage.FadeOut;
            _comfort = new ComfortView(_ctx.Head);
        }

        public override void Tick(LessonContext ctx, float dt)
        {
            if (_stage == Stage.None) return;
            _clock += dt;
            switch (_stage)
            {
                case Stage.FadeOut:
                    _comfort.SetFade(_clock / FadeTime);
                    if (_clock >= FadeTime) { BuildWorld(); PlaceRider(); Next(Stage.Countdown); }
                    break;
                case Stage.Countdown:
                    _comfort.SetFade(1 - _clock / FadeTime);
                    int left = Mathf.CeilToInt(CountdownTime - _clock);
                    _dash.text = _slope == 0
                        ? $"slope 0\n\nflat track\nstarting in {left}"
                        : $"slope {Slopes[_ride].name}\n\nlook down the track\nstarting in {left}";
                    if (_clock >= CountdownTime) Next(Stage.Moving);
                    break;
                case Stage.Moving:
                    MoveCar(_clock);
                    if (_clock >= SlopeRide.Duration(_slope)) Arrive();
                    break;
                case Stage.Arrived:
                    if (_clock >= ArrivedTime) Next(Stage.FadeHome);
                    break;
                case Stage.FadeHome:
                    _comfort.SetTunnel(0);
                    _comfort.SetFade(_clock / FadeTime);
                    if (_clock >= FadeTime) { GoHome(); Next(Stage.FadeIn); }
                    break;
                case Stage.FadeIn:
                    _comfort.SetFade(1 - _clock / FadeTime);
                    if (_clock >= FadeTime) EndRide();
                    break;
            }
        }

        private void Next(Stage s) { _stage = s; _clock = 0; }

        /// <summary>B during a ride: stop now and fade home.</summary>
        public override bool OnBackPressed()
        {
            if (_stage == Stage.None) return false;
            if (_stage == Stage.Countdown || _stage == Stage.Moving || _stage == Stage.Arrived) Next(Stage.FadeHome);
            return true;
        }

        public override bool OnNextPressed() => _stage != Stage.None;   // no skipping ahead mid-ride

        private void MoveCar(float t)
        {
            float s = (float)SlopeRide.Distance(_slope, t);
            float speed = (float)SlopeRide.Speed(_slope, t);
            SetCar(s);
            if (!_watch) _comfort.SetTunnel(speed / (float)SlopeRide.MaxSpeed);

            float run = s * Mathf.Cos((float)SlopeRide.Angle(_slope)), drop = s * Mathf.Sin((float)SlopeRide.Angle(_slope));
            _dash.text = $"slope {Slopes[_ride].name}\n\nrun {run:0.0} m   drop {drop:0.0} m\ndrop / run = {Mathf.Abs((float)_slope):0.##}\nspeed {speed:0.0} m/s";
        }

        private void Arrive()
        {
            Next(Stage.Arrived);
            _comfort.SetTunnel(0);
            if (_slope != 0) SetCar((float)SlopeRide.TrackLength);
            _times[_ride] = (float)SlopeRide.Duration(_slope);
            _ridden[_ride] = true;
            Completed = _ridden[0] && _ridden[1] && _ridden[2];

            double run = SlopeRide.Run(_slope), drop = SlopeRide.Drop(_slope);
            if (_slope == 0)
                _dash.text = "slope 0\n\nno rise, so nothing\npulls you: you stay put";
            else if (_slope < 0)
                _dash.text = $"slope {Slopes[_ride].name}\n\nx went up {run:0.0}, y went down {drop:0.0}\nrise / run = -{drop:0.0} / {run:0.0} = {Slopes[_ride].name}\nride time {_times[_ride]:0.0} s";
            else
                _dash.text = $"slope {Slopes[_ride].name}\n\ndownhill is to the left here:\nx went down {run:0.0}, y went down {drop:0.0}\nrise / run = -{drop:0.0} / -{run:0.0} = {Slopes[_ride].name}\nride time {_times[_ride]:0.0} s";
        }

        private void EndRide()
        {
            _comfort?.Destroy();
            _comfort = null;
            _stage = Stage.None;
            ShowBoard();
        }

        public override void Exit(LessonContext ctx)
        {
            if (_stage == Stage.FadeOut || _stage == Stage.None) { _ctx.Input.Riding = false; }
            else GoHome();
            _comfort?.Destroy();
            _comfort = null;
            _stage = Stage.None;
        }

        // ------------------------------------------------------------------ the ride world

        /// <summary>
        /// Builds the track far behind the classroom, facing away from it: a ground grid and tall posts give the
        /// eyes steady things to judge motion against; the big rise / run triangle hangs beside the track.
        /// </summary>
        private void BuildWorld()
        {
            var p = _ctx.Palette;
            _world = new GameObject("RideWorld").transform;
            _world.SetParent(_ctx.StepRoot, false);
            _world.position = _ctx.Stage.TransformPoint(new Vector3(0, 0, -70));
            _world.rotation = _ctx.Stage.rotation * Quaternion.Euler(0, 180, 0);

            float angle = (float)SlopeRide.Angle(_slope);
            float run = (float)SlopeRide.Run(_slope), drop = (float)SlopeRide.Drop(_slope), length = (float)SlopeRide.TrackLength;
            const float bottom = 0.6f;   // the track ends a little above the ground
            _trackStart = new Vector3(0, bottom + drop, 0);
            _trackDir = new Vector3(0, -Mathf.Sin(angle), Mathf.Cos(angle));

            // Ground and grid.
            Draw.Shape(PrimitiveType.Plane, _world, new Vector3(0, 0, run / 2), new Vector3(6, 1, 6), p.Lit(Palette.Floor));
            for (int i = -15; i <= 15; i++)
            {
                Draw.Line(_world, Palette.Grid, 0.02f, new Vector3(i * 2, 0.01f, -30 + run / 2), new Vector3(i * 2, 0.01f, 30 + run / 2)).alignment = LineAlignment.View;
                Draw.Line(_world, Palette.Grid, 0.02f, new Vector3(-30, 0.01f, i * 2 + run / 2), new Vector3(30, 0.01f, i * 2 + run / 2)).alignment = LineAlignment.View;
            }
            // Tall posts around the horizon: steady landmarks.
            for (int i = 0; i < 14; i++)
            {
                float a = i * Mathf.PI * 2 / 14;
                Draw.Shape(PrimitiveType.Cube, _world, new Vector3(Mathf.Cos(a) * 24, 4, run / 2 + Mathf.Sin(a) * 24), new Vector3(0.6f, 8, 0.6f), p.Lit(Palette.Button));
            }

            // The track: a plank along the slope, extended a little past each end, with side rails.
            Vector3 mid = _trackStart + _trackDir * (length / 2);
            var tilt = Quaternion.Euler(angle * Mathf.Rad2Deg, 0, 0);
            var plank = Draw.Shape(PrimitiveType.Cube, _world, mid - tilt * Vector3.up * 0.06f, new Vector3(1.4f, 0.12f, length + 1.5f), p.Lit(Palette.Curve));
            plank.transform.localRotation = tilt;
            foreach (float side in new[] { -0.72f, 0.72f })
            {
                var rail = Draw.Shape(PrimitiveType.Cube, _world, mid + tilt * new Vector3(side, 0.12f, 0), new Vector3(0.05f, 0.05f, length + 1.5f), p.Lit(Palette.Axis));
                rail.transform.localRotation = tilt;
            }
            // Posts down to the ground every metre of run, so you can see how far you have dropped.
            for (int k = 0; k <= Mathf.FloorToInt(run); k++)
            {
                float y = _trackStart.y - k * Mathf.Abs((float)_slope);
                if (y <= 0.05f) continue;
                Draw.Shape(PrimitiveType.Cylinder, _world, new Vector3(1.0f, y / 2, k), new Vector3(0.06f, y / 2, 0.06f), p.Lit(Palette.Muted));
            }

            // The rise / run triangle, beside the track, in the lesson's colours.
            if (_slope != 0)
            {
                Vector3 top = _trackStart + new Vector3(-1.6f, 0, 0), corner = top + new Vector3(0, 0, run), end = corner - new Vector3(0, drop, 0);
                Draw.Line(_world, Palette.Muted, 0.05f, top, corner).alignment = LineAlignment.View;
                Draw.Line(_world, Palette.Slope, 0.06f, corner, end).alignment = LineAlignment.View;
                Draw.Line(_world, Palette.Curve, 0.04f, top, end).alignment = LineAlignment.View;
                Label($"run {run:0.0} m", top + new Vector3(-0.3f, 0.35f, run / 2), Palette.Muted);
                Label($"rise -{drop:0.0} m", corner + new Vector3(-0.3f, -drop / 2, 0), Palette.Slope);
            }

            // The car: a level floor (so you stay upright), a front rail and a dashboard. The floor ends just past
            // your toes (FrontEdge), so looking down over the front rail you see the track and the ball below;
            // a longer nose would hide them on steep slopes.
            const float FrontEdge = 0.3f;
            _car = new GameObject("Car").transform;
            _car.SetParent(_world, false);
            Draw.Shape(PrimitiveType.Cube, _car, new Vector3(0, -0.05f, FrontEdge - 0.65f), new Vector3(1.2f, 0.1f, 1.3f), p.Lit(Palette.Button));
            Draw.Shape(PrimitiveType.Cube, _car, new Vector3(0, 0.95f, FrontEdge), new Vector3(1.2f, 0.05f, 0.05f), p.Lit(Palette.Axis));
            foreach (float side in new[] { -0.6f, 0.6f })
            {
                Draw.Shape(PrimitiveType.Cube, _car, new Vector3(side, 0.47f, FrontEdge), new Vector3(0.05f, 0.95f, 0.05f), p.Lit(Palette.Axis));
                Draw.Shape(PrimitiveType.Cube, _car, new Vector3(side, 0.6f, FrontEdge - 0.65f), new Vector3(0.05f, 0.05f, 1.3f), p.Lit(Palette.Axis));
            }
            // The dashboard: on the car's front rail when riding, on a stand in front of you when watching.
            var dashHolder = new GameObject("Dashboard").transform;
            dashHolder.SetParent(_watch ? _world : _car, false);
            dashHolder.localPosition = _watch ? new Vector3(3.9f, 0, run / 2) : Vector3.zero;
            dashHolder.localRotation = _watch ? Quaternion.Euler(0, -90, 0) : Quaternion.identity;
            // Riding, it sits low and to the right like a car's dashboard, so the track and the ball stay in view;
            // a glance down reads it. Watching, it stands at chest height in front of you.
            Vector3 dashAt = _watch ? new Vector3(0, 1.3f, 0.8f) : new Vector3(0.45f, 1.0f, 0.36f);
            float dashTilt = _watch ? -20 : -40;
            var back = Draw.Shape(PrimitiveType.Cube, dashHolder, dashAt + new Vector3(0, 0, 0.02f), new Vector3(0.56f, 0.3f, 0.02f), p.Unlit(Palette.BoardColor));
            back.transform.localRotation = Quaternion.Euler(dashTilt, 0, 0);
            _dash = Draw.Text(dashHolder, "", dashAt, 0.026f, Palette.Text);
            _dash.transform.localRotation = Quaternion.Euler(dashTilt, 0, 0);

            _ball = Draw.Shape(PrimitiveType.Sphere, _world, Vector3.zero, Vector3.one * BallRadius * 2, p.Lit(Palette.Highlight)).transform;
            SetCar(0);
        }

        private void Label(string text, Vector3 at, Color color)
        {
            var t = Draw.Text(_world, text, at, 0.18f, color);
            t.transform.localRotation = Quaternion.Euler(0, -90, 0);   // face the track
        }

        /// <summary>Puts the car (its floor on the track) and the ball at a distance along the track.</summary>
        private void SetCar(float s)
        {
            _car.localPosition = _trackStart + _trackDir * s;
            float b = Mathf.Min(s + BallAhead, (float)SlopeRide.TrackLength + 0.6f);
            Vector3 normal = Quaternion.Euler(SlopeRide.Angle(_slope) == 0 ? 0 : (float)SlopeRide.Angle(_slope) * Mathf.Rad2Deg, 0, 0) * Vector3.up;
            _ball.localPosition = _trackStart + _trackDir * b + normal * BallRadius;
            _ball.localRotation = Quaternion.Euler(b / BallRadius * Mathf.Rad2Deg, 0, 0);   // rolls without slipping

            // Carry the player with the car.
            Vector3 carWorld = _car.position;
            if (!_watch && (_stage == Stage.Moving || _stage == Stage.Arrived)) _ctx.Input.Rig.position += carWorld - _lastCarWorld;
            _lastCarWorld = carWorld;
        }

        /// <summary>Behind the fade: turn the player to face down the track and stand them on the car's floor.</summary>
        private void PlaceRider()
        {
            var rig = _ctx.Input.Rig;
            var head = _ctx.Head;
            _savedRigPos = rig.position;
            _savedRigRot = rig.rotation;
            _ctx.Input.Riding = true;

            // Riding: stand in the car facing down the track. Watching: stand on the ground beside the track's
            // middle, facing it, so the whole slope and the triangle are in view.
            float run = (float)SlopeRide.Run(_slope);
            Vector3 spot = _watch ? _world.TransformPoint(new Vector3(5f, 0, run / 2)) : _car.position;
            Vector3 face = _watch ? -_world.right : _world.forward;

            Vector3 look = Vector3.ProjectOnPlane(head.forward, Vector3.up);
            if (look.sqrMagnitude < 1e-4f) look = Vector3.ProjectOnPlane(head.up, Vector3.up);
            rig.RotateAround(head.position, Vector3.up, Vector3.SignedAngle(look, face, Vector3.up));

            Vector3 headOffset = head.position - rig.position;
            headOffset.y = 0;
            rig.position = spot - headOffset;   // feet on the floor, head over the spot
            _lastCarWorld = _car.position;
        }

        private void GoHome()
        {
            var rig = _ctx.Input.Rig;
            if (rig != null && _ctx.Input.Riding) rig.SetPositionAndRotation(_savedRigPos, _savedRigRot);
            _ctx.Input.Riding = false;
            if (_world != null) Object.Destroy(_world.gameObject);
            _world = null;
        }

        private static int Count(bool[] a) { int n = 0; foreach (bool b in a) if (b) n++; return n; }
    }
}
