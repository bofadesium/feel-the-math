using System;
using System.Collections.Generic;
using FeelTheMath.Learning.Phone;
using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.EnhancedTouch;
using Touch = UnityEngine.InputSystem.EnhancedTouch.Touch;
#endif
using Finger = FeelTheMath.Learning.Phone.Finger;

namespace FeelTheMath.Core
{
    /// <summary>
    /// The phone's screen. On the left is a column with the lesson's text (or the calculator), on the right the room, with a
    /// camera that frames the lesson by itself. Pinch and two-finger drags move that camera; one finger is the pointer. A few
    /// flat buttons and a round stick lie on top. <see cref="PlayerInput"/> reads the fingers from here, so the lessons
    /// see a pointer with a trigger, as in the headset.
    /// </summary>
    [DefaultExecutionOrder(100)]
    public sealed class PhoneView : MonoBehaviour
    {
        private const float MinAuto = 20f, MaxAuto = 76f, MinFov = 8f, MaxFov = 90f, RideFov = 66f;
        private const float EyeHeight = 1.6f;
        // Millimetres on the screen.
        private const float Gap = 1.5f, TabWidth = 21f, TabHeight = 7.5f, StickRadius = 8.5f, StickMargin = 3f;
        private enum Show { Nothing, Lesson, Tool }
        private enum Act { Lesson, Tool, Fit, Keys, Back }

        private LessonContext _ctx;
        private Func<LessonStep> _step;
        private Camera _main, _side;
        private readonly TouchGestures _touch = new TouchGestures();
        private readonly List<Finger> _fingers = new List<Finger>();

        // The left column.
        private Transform _tool;
        private Vector2 _toolSize;
        private string _toolName = "";
        private Show _show = Show.Lesson;
        private float _column;   // its width, pixels
        private Rect _panelArea; // where its content goes, pixels

        // The camera.
        private PhoneLook _look = new PhoneLook(0, 0, 55);
        private PhoneFrame _free = PhoneFrame.Whole;
        private bool _manual, _close, _snap = true, _wasRiding;
        private PhoneCloseUp _keyboard;
        private bool _keysInColumn;   // it is the calculator's: the column shows it, not the camera in the room
        private float _walkFov;
        private LessonStep _framed;
        private Vector3 _framedFrom;
        private float _nextLook;
        private Rect _extent;          // what is in view, one metre ahead of the eyes
        private bool _hasExtent;
        private readonly List<Vector3> _points = new List<Vector3>();
        private readonly List<Renderer> _renderers = new List<Renderer>();

        // The flat buttons.
        private readonly List<(Act act, string label, Rect rect, bool lit)> _hud = new List<(Act, string, Rect, bool)>();
        private GUIStyle _style;
        private float _mm = 16;        // pixels in a millimetre
        private bool _backPressed;

        public static PhoneView Build(LessonContext ctx, Camera main, Transform parent, Func<LessonStep> step)
        {
            var view = new GameObject("PhoneView").AddComponent<PhoneView>();
            view.transform.SetParent(parent, false);
            view._ctx = ctx;
            view._main = main;
            view._step = step;
            main.allowHDR = false;

            var side = new GameObject("Side camera").AddComponent<Camera>();
            side.orthographic = true;
            side.nearClipPlane = 0.01f;
            side.farClipPlane = 0.4f;
            side.clearFlags = CameraClearFlags.SolidColor;
            side.backgroundColor = Palette.Background;
            side.allowHDR = false;
            side.depth = main.depth + 1;
            side.enabled = false;
            view._side = side;
            return view;
        }

        private void OnEnable()
        {
#if ENABLE_INPUT_SYSTEM
            EnhancedTouchSupport.Enable();
            InputSystem.onDeviceChange += WatchBack;
            foreach (var device in InputSystem.devices) WatchBack(device, InputDeviceChange.Added);
#if UNITY_EDITOR
            TouchSimulation.Enable();   // the mouse is a finger
#endif
#endif
            Screen.sleepTimeout = SleepTimeout.NeverSleep;   // reading a page takes longer than the screen stays on
        }

        private void OnDisable()
        {
#if ENABLE_INPUT_SYSTEM
#if UNITY_EDITOR
            TouchSimulation.Disable();
#endif
            InputSystem.onDeviceChange -= WatchBack;
            EnhancedTouchSupport.Disable();
#endif
        }

#if ENABLE_INPUT_SYSTEM
        /// <summary>
        /// Android's Back is a key of a keyboard that only appears when Back is used for the first time. The Input System
        /// counts short presses of a key after it was asked about it once, so it is asked at once: else the first Back is lost.
        /// </summary>
        private static void WatchBack(InputDevice device, InputDeviceChange change)
        {
            if (change == InputDeviceChange.Added && device is Keyboard keys) _ = keys.escapeKey.wasPressedThisFrame;
        }
#endif

        private void OnApplicationFocus(bool focus) { if (!focus) _touch.Reset(); }

        // ---------------------------------------------------------------- for the lessons and the app

        /// <summary>Straight ahead. The room turns to face the learner; the learner always starts out looking this way.</summary>
        public Vector3 Ahead => Vector3.forward;

        /// <summary>A flat tool that fills the left column in place of the lesson's text, or null to take it away.</summary>
        /// <param name="open">Show it right away; otherwise the learner opens it with its button.</param>
        public void SetTool(Transform root, Vector2 size, string label, bool open)
        {
            // The side camera hangs on the page it shows, and this one is about to be destroyed: take the camera back first.
            if (root != _tool && _side.transform.parent != transform) _side.transform.SetParent(transform, false);
            _tool = root;
            _toolSize = size;
            _toolName = label;
            if (root != null && open) _show = Show.Tool;
            else if (root == null && _show == Show.Tool) _show = Show.Lesson;
        }

        /// <summary>The learner turned to the class, or back to the board: the camera is there at once, behind the dark moment.</summary>
        public void Turned(bool toTheClass)
        {
            _show = toTheClass ? Show.Nothing : Show.Lesson;   // the lectern has all the words; the board needs its lesson beside it
            Reframe(true);
        }

        /// <summary>A new page: look at it from the start, whatever the learner did to the picture before.</summary>
        public void Reframe(bool atOnce)
        {
            _manual = _close = _hasExtent = false;
            _walkFov = 0;
            _nextLook = 0;
            _snap |= atOnce;
        }

        /// <summary>The step took the learner somewhere (<see cref="PlayerInput.CarryTo"/>): look the way they face, and this far down.</summary>
        public void Carried(float lookDown)
        {
            _look = new PhoneLook(_ctx.Head.eulerAngles.y, lookDown, RideFov);
            _touch.Reset();
            Apply();
        }

        /// <summary>The trigger, as <see cref="PlayerInput"/> reads it.</summary>
        public bool Held => _touch.Held;
        public bool InSide => _touch.InSide;
        public bool Released => _touch.Released;
        public bool Tapped => _touch.Tapped;
        public Vector2 Stick => new Vector2(_touch.StickX, _touch.StickY);
        public Thumbstick StickUse { get; private set; }

        /// <summary>The Back button on the screen was pressed (only there while a step carries the learner).</summary>
        public bool TakeBack()
        {
            bool pressed = _backPressed;
            _backPressed = false;
            return pressed;
        }

        /// <summary>From the eyes through the finger; in the side column, straight into it.</summary>
        public Ray Ray(float moveX = 0, float moveY = 0)
        {
            var at = new Vector3((_touch.X + moveX) * _mm, (_touch.Y + moveY) * _mm, 0);
            return (InSide ? _side : _main).ScreenPointToRay(at);
        }

        /// <summary>The button a finger was meant for, when it landed just beside one: within 2.5 mm.</summary>
        public WorldButton NearButton()
        {
            for (float r = 1.25f; r < 2.6f; r += 1.25f)
                for (int i = 0; i < 8; i++)
                {
                    float a = i * Mathf.PI / 4;
                    var b = WorldButton.At(Ray(Mathf.Cos(a) * r, Mathf.Sin(a) * r));
                    if (b != null && b.Interactable) return b;
                }
            return null;
        }

        // ---------------------------------------------------------------- fingers

        /// <summary>Called once a frame, before the lessons run.</summary>
        public void ReadTouches(float dt)
        {
            _fingers.Clear();
#if ENABLE_INPUT_SYSTEM
            if (EnhancedTouchSupport.enabled)
                foreach (var t in Touch.activeTouches)
                {
                    var at = t.screenPosition;
                    bool lifted = t.phase == UnityEngine.InputSystem.TouchPhase.Ended || t.phase == UnityEngine.InputSystem.TouchPhase.Canceled;
                    _fingers.Add(new Finger(t.touchId, at.x / _mm, at.y / _mm, lifted));
                }
#endif
            Read(_fingers, dt);
        }

        internal void Read(IReadOnlyList<Finger> fingers, float dt)
        {
            _touch.DragLooks = _ctx.Input.Riding;
            var middle = StickMiddle;
            _touch.StickMiddleX = middle.x / _mm; _touch.StickMiddleY = middle.y / _mm; _touch.StickReach = StickRadius;
            _touch.Update(fingers, dt, ZoneAt, HudAt);
            if (_touch.HudPressed >= 0 && _touch.HudPressed < _hud.Count) Press(_hud[_touch.HudPressed].act);
            if (_touch.Moving) MovePicture();
        }

        private TouchZone ZoneAt(float x, float y)
        {
            if (HudAt(x, y) >= 0) return TouchZone.Hud;
            var at = new Vector2(x, y) * _mm;
            if (StickUse != Thumbstick.None && Vector2.Distance(at, StickMiddle) < (StickRadius + StickMargin) * _mm) return TouchZone.Stick;
            return at.x < _column ? TouchZone.Side : TouchZone.View;
        }

        private int HudAt(float x, float y)
        {
            var at = new Vector2(x, y) * _mm;
            float near = 0.8f * _mm;
            for (int i = 0; i < _hud.Count; i++)
            {
                var r = _hud[i].rect;
                if (at.x > r.xMin - near && at.x < r.xMax + near && at.y > r.yMin - near && at.y < r.yMax + near) return i;
            }
            return -1;
        }

        private void Press(Act act)
        {
            switch (act)
            {
                case Act.Lesson: _show = _show == Show.Lesson ? Show.Nothing : Show.Lesson; break;
                case Act.Tool: _show = _show == Show.Tool ? Show.Nothing : Show.Tool; break;
                case Act.Fit: _manual = _close = false; break;
                case Act.Keys: _close = !_close; _manual = false; break;
                case Act.Back: _backPressed = true; break;
            }
        }

        private void MovePicture()
        {
            float left = _column / _mm, width = Mathf.Max(1, Screen.width / _mm - left), height = Mathf.Max(1, Screen.height / _mm);
            _look = PhoneFraming.Drag(_look, (_touch.FromX - left) / width, _touch.FromY / height, (_touch.ToX - left) / width, _touch.ToY / height,
                                      _touch.Spread, width / height, MinFov, MaxFov);
            _manual = true;
            Apply();
        }

        // ---------------------------------------------------------------- the picture

        private void LateUpdate()
        {
            if (_ctx == null) return;
            // A millimetre in pixels. Some phones say nothing, or nonsense, about their screen: it is taken to be 11 to 33 cm wide.
            _mm = Mathf.Clamp(Screen.dpi > 0 ? Screen.dpi / 25.4f : 16f, Screen.width / 330f, Screen.width / 110f);
            var step = _step();
            bool riding = _ctx.Input.Riding;
            StickUse = step != null ? step.Thumbstick : Thumbstick.None;
            if (riding != _wasRiding) { _wasRiding = riding; _manual = _close = false; if (!riding) Reframe(true); }
            if (step != _framed) { _framed = step; Reframe(false); }

            LayOut(riding);
            Frame(step, riding, Time.deltaTime);
            Apply();
        }

        /// <summary>What the left column shows now: nothing while a step has taken the learner out of the room.</summary>
        private Show Showing
        {
            get
            {
                if (_show == Show.Tool && _tool != null && _tool.gameObject.activeInHierarchy) return Show.Tool;
                return _show != Show.Nothing && _ctx.Panel.Root.gameObject.activeInHierarchy ? Show.Lesson : Show.Nothing;
            }
        }

        private void LayOut(bool riding)
        {
            float w = Screen.width, h = Screen.height, gap = Gap * _mm;
            Rect safe = Screen.safeArea;
            if (safe.width < 1 || safe.height < 1) safe = new Rect(0, 0, w, h);
            var showing = Showing;

            // The newest keyboard. The calculator has one of its own, in the column.
            _keyboard = showing == Show.Tool ? PhoneCloseUp.In(_tool) : null;
            _keysInColumn = _keyboard != null;
            if (_keyboard == null) _keyboard = PhoneCloseUp.Current(_tool, _ctx.Head.position);
            if (riding || _keyboard == null) _close = false;
            else if (_keyboard.TakeWish()) { _close = true; _manual = false; }

            // The column is as tall as the screen and as wide as its page needs, at most 42% of the screen, or 60% to type.
            _side.enabled = showing != Show.Nothing;
            _column = 0;
            if (showing != Show.Nothing)
            {
                var root = showing == Show.Tool ? _tool : _ctx.Panel.Root;
                var size = showing == Show.Tool ? _toolSize : InstructionPanel.Outside;
                var middle = Vector2.zero;
                bool typing = _close && _keysInColumn;
                if (typing)
                {
                    middle = root.InverseTransformPoint(_keyboard.transform.TransformPoint(_keyboard.Area.center));
                    size = _keyboard.Area.size;
                }
                _column = Mathf.Round(Mathf.Min((typing ? 0.6f : 0.42f) * w, safe.xMin + safe.height * size.x / size.y));
                _panelArea = new Rect(safe.xMin, safe.yMin, Mathf.Max(1, _column - safe.xMin), safe.height);
                float metre = Mathf.Min(_panelArea.width / size.x, _panelArea.height / size.y);   // pixels
                if (_side.transform.parent != root) _side.transform.SetParent(root, false);
                _side.transform.localRotation = Quaternion.identity;
                _side.transform.localPosition = new Vector3(middle.x + (_column / 2 - _panelArea.center.x) / metre, middle.y + (h / 2 - _panelArea.center.y) / metre, -0.2f);
                _side.orthographicSize = h / 2 / metre;
                _side.rect = new Rect(0, 0, _column / w, 1);
            }
            else if (_side.transform.parent != transform) _side.transform.SetParent(transform, false);   // the page may be destroyed
            _main.rect = new Rect(_column / w, 0, 1 - _column / w, 1);

            // The flat buttons: a row above the board beside the column, or a stack at the left edge without one.
            _hud.Clear();
            bool lesson = _ctx.Panel.Root.gameObject.activeInHierarchy;
            bool row = _column > 0;
            float bw = TabWidth * _mm, bh = TabHeight * _mm;
            float x = Mathf.Max(row ? _column : safe.xMin, 0) + gap, y = Mathf.Min(safe.yMax, h) - gap - bh;
            void Add(Act act, string label, bool lit)
            {
                _hud.Add((act, label, new Rect(x, y, bw, bh), lit));
                if (row) x += bw + gap; else y -= bh + gap;
            }
            if (riding) Add(Act.Back, "Back", false);
            else if (_close && _keysInColumn) Add(Act.Keys, "Whole view", false);   // there is no room for more beside the wide column
            else
            {
                if (lesson) Add(Act.Lesson, "Lesson", showing != Show.Lesson && _ctx.Panel.Next.Ready && _ctx.Panel.Next.Interactable);
                if (_tool != null && _tool.gameObject.activeInHierarchy) Add(Act.Tool, _toolName, false);
                if (_keyboard != null && !(_keysInColumn && _manual)) Add(Act.Keys, _close ? "Whole view" : "Zoom to keys", false);   // beside the calculator there is room for three
                if (_manual) Add(Act.Fit, "Fit", false);
            }

            float mainW = w - _column;
            float left = row ? gap : safe.xMin + bw + 2 * gap, right = w - safe.xMax + (StickUse != Thumbstick.None && !riding ? (2 * StickRadius + StickMargin) * _mm + gap : gap);
            float top = h - safe.yMax + (row ? bh + 1.6f * gap : gap), bottom = safe.yMin + gap;
            _free = riding ? PhoneFrame.Whole : new PhoneFrame(left / mainW, bottom / h, 1 - right / mainW, 1 - top / h);
        }

        private Vector2 StickMiddle
        {
            get
            {
                Rect safe = Screen.safeArea;
                float r = (StickRadius + StickMargin) * _mm;
                return new Vector2(safe.xMax - r, safe.yMin + r);
            }
        }

        /// <summary>Points the camera at the lesson, unless the learner has moved it.</summary>
        private void Frame(LessonStep step, bool riding, float dt)
        {
            if (riding || _manual) { _snap = false; return; }
            float aspect = Mathf.Max(0.2f, (Screen.width - _column) / Mathf.Max(1, Screen.height));
            PhoneLook goal;
            if (_close && _keyboard != null && !_keysInColumn)
            {
                _points.Clear();
                AddRect(_keyboard.transform, _keyboard.Area);
                if (!Extent(out var keys)) return;
                goal = PhoneFraming.Fit(keys.xMin, keys.yMin, keys.xMax, keys.yMax, aspect, _free, MinFov, MaxAuto);
            }
            else
            {
                Look(step);
                if (!_hasExtent) return;
                goal = PhoneFraming.Fit(_extent.xMin, _extent.yMin, _extent.xMax, _extent.yMax, aspect, _free, MinAuto, MaxAuto);
                if (StickUse == Thumbstick.Walk)
                {
                    // Walking has to be seen: the board gets larger as you come closer. Only what would leave the picture makes it wider.
                    if (_walkFov <= 0) _walkFov = (float)goal.Fov;
                    if (goal.Fov < _walkFov) goal = new PhoneLook(goal.Yaw, goal.Pitch, _walkFov);
                }
            }
            float k = _snap ? 1 : 1 - Mathf.Exp(-7 * Mathf.Min(dt, 0.1f));
            _snap = false;
            _look = new PhoneLook(_look.Yaw + Mathf.DeltaAngle((float)_look.Yaw, (float)goal.Yaw) * k, _look.Pitch + (goal.Pitch - _look.Pitch) * k, _look.Fov + (goal.Fov - _look.Fov) * k);
        }

        /// <summary>
        /// Finds what the lesson has put in the room, a few times a second. While the learner stays where they are, the picture
        /// only gets wider: something that moves must not make it breathe.
        /// </summary>
        private void Look(LessonStep step)
        {
            var eyes = _ctx.Head.position;
            bool moved = (eyes - _framedFrom).sqrMagnitude > 0.0004f;
            if (!moved && Time.unscaledTime < _nextLook && _hasExtent) return;
            _nextLook = Time.unscaledTime + 0.25f;
            _framedFrom = eyes;

            _points.Clear();
            bool all = step == null || !step.PhonePoints(_ctx, _points);
            var board = _ctx.Board;
            if (!FeelTheMathApp.FacingClass && board.Root.gameObject.activeInHierarchy)
            {
                var size = board.FaceSize + Vector2.one * 0.1f;
                AddRect(board.Root, new Rect(-size / 2, size));
            }
            if (all) AddThings();
            if (!Extent(out var now)) return;
            if (_hasExtent && !moved)
                now = Rect.MinMaxRect(Mathf.Min(now.xMin, _extent.xMin), Mathf.Min(now.yMin, _extent.yMin), Mathf.Max(now.xMax, _extent.xMax), Mathf.Max(now.yMax, _extent.yMax));
            _extent = now;
            _hasExtent = true;
        }

        private void AddRect(Transform t, Rect r)
        {
            for (int i = 0; i < 4; i++) _points.Add(t.TransformPoint(new Vector3(i % 2 == 0 ? r.xMin : r.xMax, i < 2 ? r.yMin : r.yMax, 0)));
        }

        /// <summary>The 3D objects of the step that stand in front of the learner, down to knee height: not their feet on the floor.</summary>
        private void AddThings()
        {
            const float Near = 0.35f, Far = 3.2f, Large = 2.4f, Knee = 0.55f;
            var eyes = _ctx.Head.position;
            float floor = _ctx.Input.Rig.position.y + Knee;
            _ctx.StepRoot.GetComponentsInChildren(false, _renderers);
            foreach (var r in _renderers)
            {
                if (!r.enabled || (_tool != null && r.transform.IsChildOf(_tool))) continue;
                var b = r.localBounds;
                var m = r.transform.localToWorldMatrix;
                var middle = m.MultiplyPoint3x4(b.center) - eyes;
                if (middle.z < Near || middle.magnitude > Far) continue;
                if (m.MultiplyVector(b.size).magnitude > Large) continue;
                for (int i = 0; i < 8; i++)
                {
                    var p = m.MultiplyPoint3x4(b.center + Vector3.Scale(b.extents, new Vector3((i & 1) * 2 - 1, (i & 2) - 1, (i & 4) / 2 - 1)));
                    if (p.z - eyes.z < Near) continue;
                    _points.Add(new Vector3(p.x, Mathf.Max(p.y, floor), p.z));
                }
            }
            _renderers.Clear();
        }

        /// <summary>How the points look from the eyes, on a sheet of glass one metre ahead.</summary>
        private bool Extent(out Rect rect)
        {
            var eyes = _ctx.Head.position;
            float x0 = float.MaxValue, x1 = float.MinValue, y0 = float.MaxValue, y1 = float.MinValue;
            foreach (var p in _points)
            {
                var d = p - eyes;
                if (d.z < 0.1f) continue;
                float x = Mathf.Clamp(d.x / d.z, -3, 3), y = Mathf.Clamp(d.y / d.z, -3, 3);
                x0 = Mathf.Min(x0, x); x1 = Mathf.Max(x1, x); y0 = Mathf.Min(y0, y); y1 = Mathf.Max(y1, y);
            }
            rect = x1 > x0 ? Rect.MinMaxRect(x0, y0, x1, y1) : default;
            return x1 > x0;
        }

        private void Apply()
        {
            _ctx.Head.rotation = Quaternion.Euler((float)_look.Pitch, (float)_look.Yaw, 0);
            _main.fieldOfView = (float)_look.Fov;
        }

        // ---------------------------------------------------------------- flat buttons and the stick

        private void OnGUI()
        {
            if (Event.current.type != EventType.Repaint || _ctx == null) return;
            if (_style == null) _style = new GUIStyle { font = _ctx.Palette.Font, alignment = TextAnchor.MiddleCenter, clipping = TextClipping.Overflow };
            _style.normal.textColor = Palette.Text;
            _style.fontSize = Mathf.Max(8, Mathf.RoundToInt(2.9f * _mm));
            foreach (var (act, label, rect, lit) in _hud)
            {
                bool open = (act == Act.Lesson && Showing == Show.Lesson) || (act == Act.Tool && Showing == Show.Tool);
                Color c = lit ? Palette.ButtonReady : open ? Palette.ButtonHover : Palette.Button;
                Disc(rect, new Color(c.r, c.g, c.b, 0.92f), 1.6f * _mm);
                _style.Draw(FromTop(rect), label, false, false, false, false);
            }
            if (StickUse == Thumbstick.None) return;
            var middle = StickMiddle;
            float r = StickRadius * _mm, k = 0.45f * r;
            Disc(new Rect(middle.x - r, middle.y - r, 2 * r, 2 * r), new Color(1, 1, 1, 0.16f), r);
            var at = middle + Stick * (r - k);
            Disc(new Rect(at.x - k, at.y - k, 2 * k, 2 * k), new Color(1, 1, 1, 0.6f), k);
        }

        private static void Disc(Rect rect, Color color, float radius) =>
            GUI.DrawTexture(FromTop(rect), Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0, color, 0, radius);

        /// <summary>The screen counts from the bottom, OnGUI from the top.</summary>
        private static Rect FromTop(Rect r) => new Rect(r.x, Screen.height - r.yMax, r.width, r.height);
    }
}
