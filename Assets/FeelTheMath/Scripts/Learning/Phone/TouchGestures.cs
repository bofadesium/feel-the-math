using System;
using System.Collections.Generic;

namespace FeelTheMath.Learning.Phone
{
    /// <summary>What a finger landed on.</summary>
    public enum TouchZone
    {
        /// <summary>The room: pointing, grabbing, looking around.</summary>
        View,
        /// <summary>The column with the lesson's text or the calculator: only buttons.</summary>
        Side,
        /// <summary>The round stick.</summary>
        Stick,
        /// <summary>A button of the phone version itself.</summary>
        Hud,
    }

    /// <summary>A finger on the screen, in millimetres from the bottom left.</summary>
    public readonly struct Finger
    {
        public readonly int Id;
        public readonly float X, Y;
        /// <summary>It was lifted in this frame.</summary>
        public readonly bool Lifted;
        public Finger(int id, float x, float y, bool lifted = false) { Id = id; X = x; Y = y; Lifted = lifted; }
    }

    /// <summary>
    /// Turns fingers into what the lessons know: a pointer with a trigger. One finger points, presses and drags; two fingers
    /// move the picture and zoom. A finger that lands in the room presses only a moment later, because a second one may
    /// follow, and the first finger of a pinch should not press the button it happens to land on.
    /// </summary>
    public sealed class TouchGestures
    {
        /// <summary>Seconds and millimetres after which one finger is a press.</summary>
        public const float PressAfter = 0.07f, PressMoved = 1.2f;
        /// <summary>A finger that moves less than this (mm) and is up again sooner than this (s) has tapped.</summary>
        public const float TapMoved = 3f, TapSeconds = 0.4f;

        private enum State { Idle, Pending, Press, Tap, Look, Two, Wait }

        private sealed class Known
        {
            public TouchZone Zone;
            public float StartX, StartY, Moved, Seconds;
            public int Seen;
            /// <summary>Another finger took over; this one no longer counts.</summary>
            public bool Done;
        }

        private readonly Dictionary<int, Known> _known = new Dictionary<int, Known>();
        private readonly List<int> _gone = new List<int>();
        private State _state;
        private int _first = -1, _second = -1, _stick = -1, _frame;
        private float _lastX, _lastY, _lastSpread, _twoSeconds;
        private bool _wasPressing;   // before the second finger came

        /// <summary>True while a step carries the learner around: one finger looks around, and only a tap is a press.</summary>
        public bool DragLooks;
        /// <summary>The round stick's middle and how far it goes, millimetres.</summary>
        public float StickMiddleX, StickMiddleY, StickReach = 8f;

        /// <summary>The trigger, and where the finger is. After the finger is lifted X and Y stay where they were.</summary>
        public bool Held { get; private set; }
        public float X { get; private set; }
        public float Y { get; private set; }
        /// <summary>The press is in the side column.</summary>
        public bool InSide { get; private set; }
        /// <summary>The finger was lifted in this frame, and did not become the first of two.</summary>
        public bool Released { get; private set; }
        /// <summary>As <see cref="Released"/>, after a short touch that stayed in one place.</summary>
        public bool Tapped { get; private set; }

        /// <summary>The picture is moved in this frame, from one place to another, and stretched by <see cref="Spread"/>.</summary>
        public bool Moving { get; private set; }
        public float FromX { get; private set; }
        public float FromY { get; private set; }
        public float ToX { get; private set; }
        public float ToY { get; private set; }
        public float Spread { get; private set; } = 1;

        /// <summary>The round stick, each axis from -1 to 1.</summary>
        public float StickX { get; private set; }
        public float StickY { get; private set; }

        /// <summary>The button of the phone version that was pressed in this frame, or -1.</summary>
        public int HudPressed { get; private set; } = -1;

        /// <param name="zone">What is at a place on the screen.</param>
        /// <param name="hudButton">Which of the phone version's buttons is at a place in the Hud zone.</param>
        public void Update(IReadOnlyList<Finger> fingers, float dt, Func<float, float, TouchZone> zone, Func<float, float, int> hudButton)
        {
            _frame++;
            HudPressed = -1;
            Released = Tapped = Moving = false;
            Spread = 1;
            StickX = StickY = 0;

            // A quick tap was a press for one whole frame; now it is over.
            if (_state == State.Tap) { Held = false; Released = Tapped = true; _first = _second; _second = -1; _state = State.Idle; }

            Finger? first = null, second = null, next = null;
            int others = 0;
            foreach (var f in fingers)
            {
                bool isNew = !_known.TryGetValue(f.Id, out var k);
                if (isNew)
                {
                    k = new Known { Zone = zone(f.X, f.Y), StartX = f.X, StartY = f.Y };
                    if (k.Zone == TouchZone.Stick && _stick >= 0) k.Zone = TouchZone.View;
                    if (k.Zone == TouchZone.Stick) _stick = f.Id;
                    if (k.Zone == TouchZone.Hud) HudPressed = hudButton(f.X, f.Y);
                    _known[f.Id] = k;
                }
                else k.Seconds += dt;
                k.Seen = _frame;
                k.Moved = Math.Max(k.Moved, Distance(f.X, f.Y, k.StartX, k.StartY));

                if (f.Id == _stick)
                {
                    if (f.Lifted) continue;
                    float x = (f.X - StickMiddleX) / StickReach, y = (f.Y - StickMiddleY) / StickReach, far = (float)Math.Sqrt(x * x + y * y);
                    if (far > 1) { x /= far; y /= far; }
                    StickX = x; StickY = y;
                    continue;
                }
                if (k.Zone == TouchZone.Hud || k.Done) continue;
                if (f.Id == _first) first = f;
                else if (f.Id == _second) second = f;
                else if (_first < 0 && first == null && _state == State.Idle) { _first = f.Id; first = f; }
                else if (_second < 0 && second == null && k.Zone == TouchZone.View && (_state == State.Idle || _state == State.Pending || _state == State.Press || _state == State.Look)) { _second = f.Id; second = f; }
                else if (isNew && k.Zone == TouchZone.Side && _state == State.Press && InSide) next = f;
                else others++;
            }
            if (next != null)
            {
                // Typing with two thumbs: the next key goes down before the last one is up.
                if (_known.TryGetValue(_first, out var last)) last.Done = true;
                Held = false; Released = true;
                _first = next.Value.Id;
                _state = State.Idle;
            }
            else Step(first, second, others, dt);

            _gone.Clear();
            foreach (var pair in _known) if (pair.Value.Seen != _frame) _gone.Add(pair.Key);
            foreach (var f in fingers) if (f.Lifted) _gone.Add(f.Id);
            foreach (int id in _gone)
            {
                _known.Remove(id);
                if (id == _stick) _stick = -1;
                if (id == _second) _second = -1;
                if (id == _first && _state != State.Tap) _first = -1;
            }
        }

        private void Step(Finger? first, Finger? second, int others, float dt)
        {
            // Two fingers: whatever the first one was doing ends here.
            if (first != null && second != null && !first.Value.Lifted && !second.Value.Lifted && !InSidePress(first.Value))
            {
                if (_state != State.Two)
                {
                    _wasPressing = _state == State.Press;
                    _twoSeconds = 0;
                    Held = false;
                    _state = State.Two;
                    Keep(first.Value, second.Value);
                    return;
                }
                float x = (first.Value.X + second.Value.X) / 2, y = (first.Value.Y + second.Value.Y) / 2;
                float spread = Math.Max(2f, Distance(first.Value.X, first.Value.Y, second.Value.X, second.Value.Y));
                _twoSeconds += dt;
                Move(x, y, spread / _lastSpread);
                _lastSpread = spread;
                return;
            }

            switch (_state)
            {
                case State.Two:   // one of them was lifted
                    if (_wasPressing && second != null && _twoSeconds < TapSeconds && StayedPut(first) && StayedPut(second))
                    {
                        // No pinch: the second thumb typed a key before the first one was up.
                        var late = _known[second.Value.Id];
                        X = late.StartX; Y = late.StartY;
                        InSide = false;
                        Held = true;
                        if (first != null) _known[first.Value.Id].Done = true;
                        late.Done = true;
                        _first = _second = -1;
                        _state = State.Tap;
                        return;
                    }
                    _state = DragLooks && first != null && !first.Value.Lifted ? State.Look : State.Wait;
                    if (_state == State.Look) { _lastX = first.Value.X; _lastY = first.Value.Y; }
                    break;

                case State.Wait:
                    if (first == null && second == null && others == 0) _state = State.Idle;
                    break;

                case State.Idle:
                    if (first == null) break;
                    var land = _known[first.Value.Id];
                    X = first.Value.X; Y = first.Value.Y;
                    InSide = land.Zone == TouchZone.Side;
                    if (first.Value.Lifted) { Held = true; _state = State.Tap; }
                    else if (InSide) { Held = true; _state = State.Press; }
                    else _state = State.Pending;
                    break;

                case State.Pending:
                    if (first == null) { _state = State.Wait; break; }
                    var k = _known[first.Value.Id];
                    X = k.StartX; Y = k.StartY;   // the press lands where the finger did, so a drag grabs what is there
                    if (k.Moved > PressMoved)
                    {
                        if (DragLooks) { _state = State.Look; _lastX = k.StartX; _lastY = k.StartY; Look(first.Value); break; }
                        Held = true;
                        _state = first.Value.Lifted ? State.Tap : State.Press;
                    }
                    else if (first.Value.Lifted) { Held = true; _state = State.Tap; }
                    else if (!DragLooks && k.Seconds >= PressAfter) { Held = true; _state = State.Press; }
                    break;

                case State.Press:
                    if (first == null) { Held = false; Released = true; _state = State.Wait; break; }
                    X = first.Value.X; Y = first.Value.Y;
                    if (!first.Value.Lifted) break;
                    var p = _known[first.Value.Id];
                    Held = false; Released = true;
                    Tapped = p.Moved < TapMoved && p.Seconds < TapSeconds;
                    if (second != null && !second.Value.Lifted)   // the next finger landed just as this one was lifted
                    {
                        _first = _second; _second = -1;
                        _state = State.Idle;
                        return;
                    }
                    _state = State.Wait;
                    break;

                case State.Look:
                    if (first == null) { _state = State.Wait; break; }
                    Look(first.Value);
                    if (first.Value.Lifted) _state = State.Wait;
                    break;
            }
            if (_state == State.Wait && (first == null || first.Value.Lifted) && (second == null || second.Value.Lifted) && others == 0) _state = State.Idle;
        }

        private bool StayedPut(Finger? f) => f == null || _known[f.Value.Id].Moved < 2 * PressMoved;

        private bool InSidePress(Finger f) => _state == State.Press && InSide;

        private void Keep(Finger a, Finger b)
        {
            _lastX = (a.X + b.X) / 2; _lastY = (a.Y + b.Y) / 2;
            _lastSpread = Math.Max(2f, Distance(a.X, a.Y, b.X, b.Y));
        }

        private void Look(Finger f) => Move(f.X, f.Y, 1);

        private void Move(float x, float y, float spread)
        {
            Moving = true;
            FromX = _lastX; FromY = _lastY; ToX = x; ToY = y; Spread = spread;
            _lastX = x; _lastY = y;
        }

        /// <summary>Forgets every finger, for example when the app was away.</summary>
        public void Reset()
        {
            _known.Clear();
            _first = _second = _stick = -1;
            _state = State.Idle;
            Held = Released = Tapped = Moving = false;
            StickX = StickY = 0;
            HudPressed = -1;
        }

        private static float Distance(float x0, float y0, float x1, float y1) => (float)Math.Sqrt((x0 - x1) * (x0 - x1) + (y0 - y1) * (y0 - y1));
    }
}
