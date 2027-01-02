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
        private ComfortView _comfort;

        public override string Title => "Ride the slope";

        public override string Instructions =>
            "Now feel slope with your whole body. Pick a slope on the board and ride it in a little car, with the ball rolling just ahead of you.\n\n" +
            "First, predict: which slope will carry you faster?\n\n" +
            "Point and pull the trigger to press a button. During a ride, look down to see the track, and press B to stop. If moving makes you uneasy, switch to Watch and see it from the side.";

        public override string Readout => _stage != Stage.None ? $"riding slope {Slopes[_ride].name}" :
            $"rides done: {Count(_ridden)} of {Slopes.Length}";

        public override bool LocksNavigation => _stage != Stage.None;
        public override bool IsTest => false;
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
            Button(_watch ? "Mode: watch from the side" : "Mode: ride in the car", 0, y - 0.13f * board.Size.y, () => { _watch = !_watch; ShowBoard(); }, 0.54f);
        }

        private WorldButton Button(string label, float x, float y, System.Action onPress, float width = 0.4f) =>
            WorldButton.Create(_buttons, label, new Vector3(x, y, -0.02f), new Vector2(width, 0.1f), _ctx.Palette, onPress, 0.028f);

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
                        : $"Slope {Slopes[i].name}: {_times[i]:0.0} s for {SlopeRide.Drop(Value(i)):0.0} m down and {SlopeRide.Run(Value(i)):0.0} m across.\n";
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
                    _dash.text = Draw.Words($"slope {Slopes[_ride].name}\n\n{(_watch ? "watch the car and the ball" : _slope == 0 ? "flat track" : "look down to see the track")}\nstarting in {left}\nB stops the ride");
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
            _dash.text = $"slope {Slopes[_ride].name}\n\ndown {drop:0.0} m   across {run:0.0} m\ndown / across = {Mathf.Abs((float)_slope):0.##}\nspeed {speed:0.0} m/s";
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
            GoHome();
            _comfort?.Destroy();
            _comfort = null;
            _stage = Stage.None;
        }

        // ------------------------------------------------------------------ the ride world

        /// <summary>
        /// Builds the track in place of the lecture hall: a ground grid and tall posts give the eyes steady things to
        /// judge motion against; the big rise / run triangle hangs beside the track. You always go down it, so a track
        /// with a positive slope is a mirror image: seen from the side, x grows to the right and the line rises.
        /// </summary>
        private void BuildWorld()
        {
            _ctx.ShowRoom(false);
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
            foreach (float x in new[] { -0.72f, 0.72f })
            {
                var rail = Draw.Shape(PrimitiveType.Cube, _world, mid + tilt * new Vector3(x, 0.12f, 0), new Vector3(0.05f, 0.05f, length + 1.5f), p.Lit(Palette.Axis));
                rail.transform.localRotation = tilt;
            }
            float side = Side;
            // Posts down to the ground every metre of run, so you can see how far you have dropped.
            for (int k = 0; k <= Mathf.FloorToInt(run); k++)
            {
                float y = _trackStart.y - k * Mathf.Abs((float)_slope);
                if (y <= 0.05f) continue;
                Draw.Shape(PrimitiveType.Cylinder, _world, new Vector3(1.0f * side, y / 2, k), new Vector3(0.06f, y / 2, 0.06f), p.Lit(Palette.Muted));
            }

            // The rise / run triangle, beside the track, in the lesson's colours.
            if (_slope != 0)
            {
                Vector3 top = _trackStart + new Vector3(-1.6f * side, 0, 0), corner = top + new Vector3(0, 0, run), end = corner - new Vector3(0, drop, 0);
                Draw.Line(_world, Palette.Muted, 0.05f, top, corner).alignment = LineAlignment.View;
                Draw.Line(_world, Palette.Slope, 0.06f, corner, end).alignment = LineAlignment.View;
                Draw.Line(_world, Palette.Curve, 0.04f, top, end).alignment = LineAlignment.View;
                // Watching, each label is beside its line. Riding, both are at the far end, turned to you as you come down.
                Label($"run {(_slope > 0 ? "-" : "")}{run:0.0} m", _watch ? top + new Vector3(-0.3f * side, 0.35f, run / 2) : corner + new Vector3(0, 0.25f, 0), Palette.Muted);
                Label($"rise -{drop:0.0} m", corner + (_watch ? new Vector3(-0.3f * side, -drop / 2, 0.9f) : new Vector3(-0.65f * side, -drop / 2, 0)), Palette.Slope);
            }

            // The car: a level floor (so you stay upright), a front rail and a dashboard. The floor ends just past
            // your toes (FrontEdge), so looking down over the front rail you see the track and the ball below;
            // a longer nose would hide them on steep slopes. The rail is lower if you sit.
            const float FrontEdge = 0.3f;
            float eyes = _ctx.Head.position.y - _ctx.Input.Rig.position.y, bar = Mathf.Clamp(eyes - 0.65f, 0.4f, 0.95f);
            _car = new GameObject("Car").transform;
            _car.SetParent(_world, false);
            Draw.Shape(PrimitiveType.Cube, _car, new Vector3(0, -0.05f, FrontEdge - 0.65f), new Vector3(1.2f, 0.1f, 1.3f), p.Lit(Palette.Button));
            Draw.Shape(PrimitiveType.Cube, _car, new Vector3(0, bar, FrontEdge), new Vector3(1.2f, 0.05f, 0.05f), p.Lit(Palette.Axis));
            foreach (float x in new[] { -0.6f, 0.6f })
            {
                Draw.Shape(PrimitiveType.Cube, _car, new Vector3(x, bar / 2, FrontEdge), new Vector3(0.05f, bar, 0.05f), p.Lit(Palette.Axis));
                Draw.Shape(PrimitiveType.Cube, _car, new Vector3(x, bar * 0.63f, FrontEdge - 0.65f), new Vector3(0.05f, 0.05f, 1.3f), p.Lit(Palette.Axis));
            }
            // The dashboard floats where you can read it, turned to your eyes. Riding, it is ahead and to one side, so the
            // track and the ball stay in view; the triangle is on the other side. All of it is in the emulator's window,
            // which shows 40 degrees to each side. Watching, it is in front of you, low enough to see the track over it.
            Vector3 you = _watch ? new Vector3(WatchFrom * side, eyes, run / 2) : new Vector3(0, eyes, 0);
            Vector3 fromYou = _watch ? new Vector3(-1.9f * side, -0.65f, 0) : new Vector3(0.42f * side, -0.36f, 1f);
            var dash = new GameObject("Dashboard").transform;
            dash.SetParent(_watch ? _world : _car, false);
            float large = _watch ? 1 : 0.8f;
            if (PhoneMode.On)   // small print on a small screen: larger, and as much further from the track; lower where you look down steeply
            {
                fromYou += _watch ? new Vector3(0, -0.1f, 0) : new Vector3(0.09f * side, -0.06f * Mathf.Abs((float)_slope), 0);
                large *= 1.42f;
            }
            dash.localPosition = you + fromYou;
            dash.localRotation = Quaternion.LookRotation(fromYou);
            dash.localScale = Vector3.one * large;
            Draw.Shape(PrimitiveType.Cube, dash, new Vector3(0, 0, 0.02f), new Vector3(0.62f, 0.32f, 0.02f), p.Unlit(Palette.BoardColor));
            _dash = Draw.Text(dash, "", Vector3.zero, 0.026f, Palette.Text);

            _ball = Draw.Shape(PrimitiveType.Sphere, _world, Vector3.zero, Vector3.one * BallRadius * 2, p.Lit(Palette.Highlight)).transform;
            SetCar(0);
        }

        /// <summary>-1 for a mirror image, see <see cref="BuildWorld"/>.</summary>
        private float Side => _slope > 0 ? -1 : 1;

        /// <summary>How far from the track you stand when you watch: far enough to see the car all the way down, also in the emulator's window.</summary>
        private float WatchFrom => Mathf.Max(5.6f, 1.3f * (float)SlopeRide.Drop(_slope));

        private void Label(string text, Vector3 at, Color color)
        {
            var t = Draw.Text(_world, text, at, 0.18f, color);
            if (_watch) t.transform.localRotation = Quaternion.Euler(0, -90 * Side, 0);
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
            // Riding: stand in the car facing down the track. Watching: stand on the ground beside the track's
            // middle, facing it, so the whole slope and the triangle are in view.
            if (_watch) _ctx.Input.CarryTo(_world.TransformPoint(new Vector3(WatchFrom * Side, 0, (float)SlopeRide.Run(_slope) / 2)), -_world.right * Side, lookDown: -4);
            else _ctx.Input.CarryTo(_car.position, _world.forward, lookDown: 8 + 0.55f * (float)SlopeRide.Angle(_slope) * Mathf.Rad2Deg);   // a steep track runs down past your toes
            _lastCarWorld = _car.position;
        }

        private void GoHome()
        {
            _ctx.Input.BringBack();
            _ctx.ShowRoom(true);
            if (_world != null) Draw.Discard(_world.gameObject);
            _world = null;
        }

        private static int Count(bool[] a) { int n = 0; foreach (bool b in a) if (b) n++; return n; }
    }
}
