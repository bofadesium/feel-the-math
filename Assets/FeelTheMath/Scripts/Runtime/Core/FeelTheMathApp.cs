using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace FeelTheMath.Core
{
    /// <summary>
    /// Entry point. Builds the lecture hall (lamps, rows of desks, chalkboards, instruction panel), shows the module menu, and runs the chosen
    /// lesson step by step. Put one of these in a scene that has an XR Origin with a Main Camera.
    /// </summary>
    public sealed class FeelTheMathApp : MonoBehaviour
    {
        [Tooltip("Start this module right away instead of showing the menu (empty = menu).")]
        public string autoStartModuleId = "";

        [Tooltip("Testing only: open every unit and the course challenge without mastering the units before them.")]
        public bool unlockAllUnits = false;

        public static FeelTheMathApp Instance { get; private set; }

        private LessonContext _ctx;
        private ILessonModule _module;
        private IReadOnlyList<LessonStep> _steps;
        private int _index = -1;
        private Transform _menuRoot;
        private RoomLights _lights;
        private bool _wasCompleted, _facingClass;
        private Camera _camera;
        private int _seen;
        private float _sinceTurn = 9;   // seconds since the room last turned round
        private PhoneView _phone;       // null in the headset

        /// <summary>True while the learner stands before the class, with the board behind them.</summary>
        public static bool FacingClass => Instance != null && Instance._facingClass;

        private void Awake()
        {
            Instance = this;
            Application.targetFrameRate = PhoneMode.On ? 60 : 72;
            var cam = Camera.main;
            if (cam == null)
            {
                cam = new GameObject("Main Camera") { tag = "MainCamera" }.AddComponent<Camera>();
                cam.transform.position = new Vector3(0, 1.6f, 0);
            }
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Palette.Background;
            cam.nearClipPlane = 0.03f;
            _camera = cam;
            _seen = cam.cullingMask;

            // The lessons write numbers with a point, whatever the headset's language: the answers are typed that way, too.
            CultureInfo.CurrentCulture = CultureInfo.DefaultThreadCurrentCulture = CultureInfo.InvariantCulture;

            var palette = new Palette();
            Draw.Palette = palette;

            var stage = new GameObject("Stage").transform;
            stage.SetParent(transform, false);
            // The light on boards, buttons and blocks belongs to the room. Without this it stays behind when the room turns
            // to face the learner, and whoever starts the app facing another way sees them dark.
            foreach (var light in FindObjectsByType<Light>(FindObjectsSortMode.None))
                if (light.type == LightType.Directional) light.transform.SetParent(stage, true);
            _lights = RoomLights.Build(stage);
            if (_lights == null) BuildPlainFloor(stage, palette);

            var input = new GameObject("PlayerInput").AddComponent<PlayerInput>();
            input.transform.SetParent(transform, false);
            input.Init(cam.transform, palette.Unlit(new Color(0.55f, 0.6f, 0.57f)), palette.Lit(Palette.Chalk), palette.Unlit(Palette.Highlight));
            // Walk between 2.6 m behind the start and 1.3 m in front of the board (board front is at z = 2.3), so it stays readable.
            input.PlayAreaSpace = stage;
            // The desks begin behind that, and the board with the previous page stands on the right.
            input.PlayArea = new Rect(-2.5f, -2.6f, 4.5f, 3.6f);

            var stepRoot = new GameObject("StepRoot").transform;
            stepRoot.SetParent(stage, false);

            _ctx = new LessonContext
            {
                Input = input,
                Palette = palette,
                Stage = stage,
                StepRoot = stepRoot,
                Head = cam.transform,
                Room = _lights,
                FaceClass = FaceClass,
                Board = new Board(stage, new Vector3(0.15f, 1.55f, 2.3f), new Vector2(2.3f, 1.35f), palette),
                Panel = new InstructionPanel(stage, new Vector3(-1.4f, 1.45f, 1.75f), new Vector3(0, 1.6f, 0), palette, TryNext, TryBack),
            };
            _ctx.Pages = SlidingBoards.Build(stage, _ctx.Board, palette, input.transform, stepRoot);
            if (PhoneMode.On) _ctx.Phone = input.Phone = _phone = PhoneView.Build(_ctx, cam, transform, () => Current);
            foreach (var course in ModuleCatalog.Courses) course.Progress.UnlockAll = EveryUnitOpen;
            Lessons.Story.StoryMode.Progress.UnlockAll = EveryUnitOpen;
        }

        private System.Collections.IEnumerator Start()
        {
            var auto = string.IsNullOrEmpty(autoStartModuleId) ? null : FindModule(autoStartModuleId);
            if (auto != null) StartModule(auto); else ShowMenu();
            // Head tracking settles during the first frames; then put the room in front of wherever the learner faces.
            yield return new WaitForSeconds(0.75f);
            Recenter();
        }

        /// <summary>
        /// Turns the room half round while the learner's eyes are, in effect, shut: the view goes dark for a moment, which
        /// is easier on the stomach than seeing it spin. The class is seen from a little in front of the rows.
        /// </summary>
        private void FaceClass(bool theClass)
        {
            if (theClass == _facingClass) return;
            _facingClass = theClass;
            Recenter();
            _sinceTurn = 0;
            _phone?.Turned(theClass);
        }

        private void LateUpdate()
        {
            if (_sinceTurn > 1) return;
            _sinceTurn += Time.deltaTime;
            _camera.cullingMask = _sinceTurn < 0.2f ? 0 : _seen;
        }

        /// <summary>Moves the room so the board (or the class) is straight ahead of the learner's current head pose.</summary>
        public void Recenter()
        {
            var head = _ctx.Head;
            var rig = _ctx.Input.Rig;
            float floorY = rig != null ? rig.position.y : 0f;
            var fwd = _phone != null ? _phone.Ahead : Vector3.ProjectOnPlane(head.forward, Vector3.up);
            if (fwd.sqrMagnitude < 1e-4f) fwd = Vector3.forward;
            var turn = Quaternion.LookRotation(_facingClass ? -fwd.normalized : fwd.normalized, Vector3.up);
            var spot = new Vector3(0, 0, _facingClass ? LectureHall.TeacherZ : 0);
            _ctx.Stage.SetPositionAndRotation(new Vector3(head.position.x, floorY, head.position.z) - turn * spot, turn);
            Debug.Log($"[FeelTheMath] Recentered room to head at {head.position}, yaw {_ctx.Stage.eulerAngles.y:F0}");
        }

        private static ILessonModule FindModule(string id)
        {
            foreach (var m in ModuleCatalog.Modules) if (m.Id == id) return m;
            return null;
        }

        /// <summary>Only used when the room's shaders are missing.</summary>
        private static void BuildPlainFloor(Transform stage, Palette palette)
        {
            Draw.Shape(PrimitiveType.Plane, stage, Vector3.zero, new Vector3(3, 1, 3), palette.Lit(Palette.Floor));
            var grid = new GameObject("FloorGrid").transform;
            grid.SetParent(stage, false);
            for (int i = -6; i <= 6; i++)
            {
                var a = Draw.Line(grid, Palette.Grid, 0.006f, new Vector3(i, 0.002f, -6), new Vector3(i, 0.002f, 6));
                var b = Draw.Line(grid, Palette.Grid, 0.006f, new Vector3(-6, 0.002f, i), new Vector3(6, 0.002f, i));
                a.alignment = b.alignment = LineAlignment.View;
            }
        }

        // ---------------------------------------------------------------- menu

        private bool _confirmReset;

        /// <summary>
        /// "Open every unit" on the menu, for whoever wants to look around without passing the unit tests first. It opens the
        /// topics of story mode, too. Scores and mastered units stay as they are, and the choice survives a restart.
        /// </summary>
        private const string OpenKey = "FeelTheMath.everythingOpen";
        private static bool EverythingOpen
        {
            get => PlayerPrefs.GetInt(OpenKey, 0) == 1;
            set
            {
                PlayerPrefs.SetInt(OpenKey, value ? 1 : 0);
                PlayerPrefs.Save();
                foreach (var course in ModuleCatalog.Courses) course.Progress.UnlockAll = value;
                Lessons.Story.StoryMode.Progress.UnlockAll = value;
                Debug.Log($"[FeelTheMath] Every unit open: {value}");
            }
        }

        /// <summary>No locks: from the menu, or from the scene in a testing build.</summary>
        public bool EveryUnitOpen => unlockAllUnits || EverythingOpen;

        /// <summary>The course on the course map (Pre-calculus, Calculus 1, ...). Kept while the app runs; -1 until the menu has picked one.</summary>
        private static int _courseIndex = -1;

        /// <summary>The furthest course the learner has begun, or the first one.</summary>
        private static int CourseInUse(IReadOnlyList<ICourse> courses)
        {
            for (int i = courses.Count - 1; i > 0; i--)
                if (courses[i].Progress.Status(1) >= Learning.UnitStatus.InProgress) return i;
            return 0;
        }

        public void ShowMenu()
        {
            if (Current != null) KeepPage();   // the menu also redraws itself, for example when you switch courses
            _ctx.Pages.Hidden = false;
            EndStep();
            _module = null; _steps = null; _index = -1;
            _phone?.Reframe(false);
            PlayerInput.TextEntryActive = false;
            _ctx.Board.ClearContent();
            _ctx.Board.Title = "Feel the Math";
            var courses = ModuleCatalog.Courses;
            if (_courseIndex < 0 || _courseIndex >= courses.Count) _courseIndex = CourseInUse(courses);
            var course = courses.Count > 0 ? courses[_courseIndex] : null;
            string about = "";
            if (course != null)
            {
                int up = course.Progress.UpNext;
                string next = up > 0 ? $"\n\n{course.Title}, up next: Unit {up}, {course.UnitLabel(up)}." : course.Progress.IsExamUnlocked ? $"\n\nEvery unit mastered. The {course.ChallengeName} is open!" : "";
                about = next + "\n\nKnow a unit already? Press Test to skip ahead." +
                        (course.HasStudentModel && Tutor.Learner != null && Tutor.Learner.Answers.Count > 0 ? "\n\n\"Pass\" is your estimated chance on each unit test." : "");
            }
            _ctx.Panel.Show("Choose a lesson",
                "Learn the idea with your body first, formulas second." + about +
                "\n\nPoint at a button and pull the trigger to press it. In the PICO Emulator, a mouse click is the trigger.",
                "Menu");
            _ctx.Panel.Next.Interactable = false; _ctx.Panel.Back.Interactable = false;
            _ctx.Panel.Next.Ready = false;
            _ctx.Panel.Next.Label = "Next >";   // not the "Finish" of the lesson before
            _ctx.Panel.Hint = "";
            _confirmReset = false;

            _menuRoot = new GameObject("Menu").transform;
            _menuRoot.SetParent(_ctx.Board.Content, false);
            var p = _ctx.Palette;

            // Left column: the lessons two by two, then the roadmap. The courses are on the right.
            float lx = -1.08f, y = 0.6f;
            Draw.Text(_menuRoot, "Start here", new Vector3(lx, y, -0.01f), 0.028f, Palette.Muted, TextAnchor.MiddleLeft);
            y -= 0.1f;
            const float tileWidth = 0.455f, tilePitch = 0.485f, tileHeight = 0.285f;
            bool isNew = true;   // the lessons glow until the learner has mastered a unit
            foreach (var c in courses) isNew &= c.Progress.MasteredCount == 0;
            var modules = ModuleCatalog.Modules;
            for (int i = 0; i < modules.Count; i++)
            {
                var module = modules[i];
                float x = lx + i % 2 * tilePitch, top = y - i / 2 * tileHeight;
                WorldButton.Create(_menuRoot, module.Title, new Vector3(x + tileWidth / 2, top, -0.02f), new Vector2(tileWidth, 0.1f), p, () => StartModule(module), 0.027f).Ready = isNew;
                var summary = Draw.Text(_menuRoot, "", new Vector3(x, top - 0.068f, -0.01f), 0.025f, Palette.Muted, TextAnchor.UpperLeft);
                Draw.Fit(summary, module.Summary, tileWidth, 0.025f, 0.022f, maxLines: 4);
            }
            y -= (modules.Count + 1) / 2 * tileHeight;
            Draw.Text(_menuRoot, "3D lessons coming next", new Vector3(lx, y, -0.01f), 0.028f, Palette.Muted, TextAnchor.MiddleLeft);
            var subjects = new List<string>();
            foreach (var r in ModuleCatalog.Roadmap) subjects.Add(r.Subject);
            Draw.Text(_menuRoot, Draw.Wrap(string.Join(", ", subjects), 52), new Vector3(lx, y - 0.035f, -0.01f), 0.026f, Palette.Text, TextAnchor.UpperLeft);

            if (course == null) return;
            DrawCourseMap(course, p);
            bool open = course.Progress.UnlockAll;
            WorldButton.Create(_menuRoot, open ? "Lock units again" : "Open every unit", new Vector3(lx + 0.23f, -0.62f, -0.02f), new Vector2(0.46f, 0.07f), p, () =>
            {
                EverythingOpen = !open;
                ShowMenu();
            }, 0.026f);
            Draw.Text(_menuRoot, open ? "Every unit and final exam is open." : "To look around: no tests needed.", new Vector3(lx + 0.49f, -0.62f, -0.01f), 0.022f, Palette.Muted, TextAnchor.MiddleLeft);
        }

        /// <summary>The course map: a tab for each course, then one row per unit (locked, new, in progress, mastered) and the final exam.</summary>
        private void DrawCourseMap(ICourse course, Palette p)
        {
            var prog = course.Progress;
            const float x0 = 0f, width = 1.115f;
            float y = 0.6f;
            var courses = ModuleCatalog.Courses;
            if (courses.Count > 1)
            {
                float pitch = (width + 0.03f) / courses.Count, tab = pitch - 0.03f;
                for (int i = 0; i < courses.Count; i++)
                {
                    int index = i;
                    float x = x0 + tab / 2 + i * pitch;
                    WorldButton.Create(_menuRoot, courses[i].Title, new Vector3(x, y, -0.02f), new Vector2(tab, 0.085f), p, () =>
                    {
                        _courseIndex = index;
                        Debug.Log($"[FeelTheMath] Course map: {courses[index].Title}");
                        ShowMenu();
                    }, 0.028f);
                    // Underlined: the course on the map.
                    if (i == _courseIndex) Draw.Shape(PrimitiveType.Quad, _menuRoot, new Vector3(x, y - 0.052f, -0.012f), new Vector3(tab, 0.008f, 1), p.Unlit(Palette.Highlight));
                }
                y -= 0.12f;
            }
            Draw.Text(_menuRoot, $"{course.Title}   ·   {prog.MasteredCount} of {course.UnitCount} units mastered", new Vector3(x0, y, -0.01f), 0.028f, Palette.Text, TextAnchor.MiddleLeft);
            Draw.Text(_menuRoot, course.Tagline, new Vector3(x0, y - 0.05f, -0.01f), 0.024f, Palette.Muted, TextAnchor.MiddleLeft);
            if (course.HasStudentModel)
            {
                var smart = WorldButton.Create(_menuRoot, "Smart practice", new Vector3(x0 + 0.98f, y, -0.02f), new Vector2(0.26f, 0.07f), p,
                    () => StartModule(course.CreateSmartPractice()), 0.024f);
                smart.Ready = Tutor.Learner.Answers.Count >= 10;
            }
            y -= 0.12f;
            float rowStep = courses.Count > 1 ? 0.1f : 0.107f;
            const float rowH = 0.085f;
            for (int u = 1; u <= course.UnitCount; u++)
            {
                int unit = u;
                var status = prog.Status(u);
                bool open = status != Learning.UnitStatus.Locked;
                var main = WorldButton.Create(_menuRoot, $"{u}. {course.UnitLabel(u)}", new Vector3(x0 + 0.36f, y, -0.02f), new Vector2(0.72f, rowH), p,
                    () => StartModule(course.CreateUnit(unit)), 0.028f);
                main.Interactable = open;
                main.Ready = open && prog.UpNext == u;
                string statusText; Color statusColor;
                int best = prog.BestTestPercent(u);
                switch (status)
                {
                    case Learning.UnitStatus.Locked: statusText = "Locked"; statusColor = Palette.Muted; break;
                    case Learning.UnitStatus.Mastered: statusText = $"Mastered\nbest {best}%"; statusColor = Palette.Area; break;
                    case Learning.UnitStatus.InProgress: statusText = best >= 0 ? $"Best {best}%\nneed {Learning.CourseProgress.MasteryPercent}%" : "Started"; statusColor = Palette.Highlight; break;
                    default: statusText = "Not started"; statusColor = Palette.Text; break;
                }
                // The student model's chance of passing the unit test today, once there are answers in the unit.
                double pass = status == Learning.UnitStatus.Locked || status == Learning.UnitStatus.Mastered ? -1 : course.UnitPassChance(u);
                if (pass >= 0) statusText = (best >= 0 ? $"Best {best}%" : status == Learning.UnitStatus.NotStarted ? "Not started" : "Started") + $"\npass {Learning.SmartPractice.Percent(pass)}";
                Draw.Text(_menuRoot, statusText, new Vector3(x0 + 0.74f, y, -0.01f), 0.024f, statusColor, TextAnchor.MiddleLeft);
                var test = WorldButton.Create(_menuRoot, "Test", new Vector3(x0 + 1.04f, y, -0.02f), new Vector2(0.15f, rowH), p,
                    () => StartModule(course.CreateUnitTest(unit)), 0.024f);
                test.Interactable = open;
                y -= rowStep;
            }
            // Units still to come, so the whole course is visible.
            if (course.PlannedUnits.Count > 0)
            {
                Draw.Text(_menuRoot, "Coming soon", new Vector3(x0, y, -0.01f), 0.024f, Palette.Muted, TextAnchor.MiddleLeft);
                for (int i = 0; i < course.PlannedUnits.Count; i++)
                {
                    y -= 0.06f;
                    var planned = Draw.Text(_menuRoot, "", new Vector3(x0 + 0.02f, y, -0.01f), 0.024f, Palette.Muted, TextAnchor.MiddleLeft);
                    Draw.Fit(planned, $"{course.UnitCount + i + 1}. {course.PlannedUnits[i]}", width - 0.02f, 0.024f, 0.022f, maxLines: 1);
                }
                y -= rowStep;
            }
            y -= 0.03f;
            bool examOpen = prog.IsExamUnlocked;
            var exam = WorldButton.Create(_menuRoot, $"{MasteryCourse.Capital(course.ChallengeName)}: final exam", new Vector3(x0 + 0.48f, y, -0.02f), new Vector2(0.96f, 0.1f), p,
                () => StartModule(course.CreateChallenge()), 0.03f);
            exam.Interactable = examOpen;
            exam.Ready = prog.MasteredCount == course.UnitCount;   // green when it is earned, not when every unit was opened
            string examText = !examOpen ? $"Master every unit to unlock. Typed or spoken answers, {Learning.Course.ExamMinutes} minutes."
                : prog.BestExamPercent >= 0 ? $"Best score {prog.BestExamPercent}%. Typed or spoken answers, {Learning.Course.ExamMinutes} minutes."
                : $"Covers every unit. Typed or spoken answers, {Learning.Course.ExamMinutes} minutes.";
            Draw.Text(_menuRoot, examText, new Vector3(x0, y - 0.08f, -0.01f), 0.024f, examOpen ? Palette.Text : Palette.Muted, TextAnchor.MiddleLeft);

            WorldButton reset = null;
            reset = WorldButton.Create(_menuRoot, $"Reset {course.Title}", new Vector3(x0 + 0.955f, -0.62f, -0.02f), new Vector2(0.31f, 0.07f), p, () =>
            {
                if (!_confirmReset) { _confirmReset = true; reset.Label = "Sure? Press again"; return; }
                prog.Reset();
                if (course.HasStudentModel) Tutor.Reset();   // the model's saved answers are Calculus 1 answers
                Debug.Log($"[FeelTheMath] Progress reset: {course.Title}");
                ShowMenu();
            }, 0.024f);
        }

        // ---------------------------------------------------------------- lesson flow

        /// <param name="step">Where to begin, for a lesson the learner comes back to.</param>
        public void StartModule(ILessonModule module, int step = 0)
        {
            Debug.Log($"[FeelTheMath] Starting module {module.Id}");
            KeepPage();
            EndStep();
            _ctx.Board.ClearContent();
            _module = module;
            _steps = module.CreateSteps();
            _index = -1;
            GoTo(Mathf.Clamp(step, 0, _steps.Count - 1));
        }

        /// <summary>Out of the lesson, to the page it was opened from.</summary>
        private void Leave()
        {
            if (_module is ILeadsBack page) page.Leave(); else ShowMenu();
        }

        private LessonStep Current => _steps != null && _index >= 0 && _index < _steps.Count ? _steps[_index] : null;

        private static bool CanGoForward(LessonStep s) => s != null && !s.LocksNavigation && (s.Completed || !s.RequiredToContinue);

        /// <summary>Goes straight to a step of the open lesson: a list of scenarios uses this.</summary>
        public void OpenStep(int index)
        {
            if (_steps != null && index >= 0 && index < _steps.Count) GoTo(index);
        }

        /// <summary>A, Enter or the Next button: the step may use it first (next question); gated steps hold until done.</summary>
        private void TryNext()
        {
            var step = Current;
            if (step == null) return;
            if (step.OnNextPressed()) return;
            if (!CanGoForward(step)) return;
            if (_index >= _steps.Count - 1) { Leave(); return; }
            GoTo(_index + 1);
        }

        private void TryBack()
        {
            var step = Current;
            if (step == null || step.LocksNavigation) return;
            if (_index <= 0) { Leave(); return; }
            GoTo(step.BackTo >= 0 ? step.BackTo : _index - 1);
        }

        /// <summary>Slides the page the learner is leaving onto the board beside the main one.</summary>
        private void KeepPage()
        {
            if (_ctx.Board.Content.childCount > 0 || Current != null) _ctx.Pages.Turn(Current?.Instructions);
        }

        private void GoTo(int i)
        {
            if (Current != null) KeepPage();
            EndStep();
            _index = i;
            var step = _steps[i];
            _ctx.Board.ClearContent();
            _ctx.Board.Title = $"{_module.Title}  ·  {step.Title}";
            _ctx.Panel.Show(step.Title, step.Instructions, $"{_module.Subject}  ·  step {i + 1} of {_steps.Count}");
            _ctx.Panel.Back.Interactable = !step.LocksNavigation;
            _ctx.Panel.Next.Interactable = CanGoForward(step);
            _ctx.Panel.Next.Label = i == _steps.Count - 1 ? "Finish" : "Next >";
            Debug.Log($"[FeelTheMath] Step {i + 1}/{_steps.Count}: {step.Title}");
            step.Enter(_ctx);
            _ctx.Pages.Hidden = step.IsTest;
            _wasCompleted = step.Completed;
        }

        private void EndStep()
        {
            if (_steps != null && _index >= 0 && _index < _steps.Count) _steps[_index].Exit(_ctx);
            PlayerInput.TextEntryActive = false;
            if (_ctx == null) return;
            Draw.Clear(_ctx.StepRoot);
            FaceClass(false);
            BackToTheMiddle();
        }

        /// <summary>
        /// Who walked in a step on a phone is still standing there, and has no legs to walk back with: the next page would be
        /// seen from the side. The room comes to them instead. In the headset people choose themselves where they stand.
        /// </summary>
        private void BackToTheMiddle()
        {
            if (_phone == null) return;
            var at = _ctx.Stage.InverseTransformPoint(_ctx.Head.position);
            if (new Vector2(at.x, at.z).magnitude < 0.01f) return;
            Recenter();
            _phone.Reframe(true);
        }

        private void Update()
        {
            _ctx.Time = Time.time;
            var input = _ctx.Input;
            bool canSee = _sinceTurn > 0.4f;   // a second press right after the room turned was meant for what stood there before
            if (canSee) WorldButton.Process(input);

            if (_steps == null || _index < 0)
            {
                if (_phone != null && input.BackDown) Application.Quit();   // Android's Back on the first page leaves an app
                return;
            }
            if (canSee && input.NextDown && !input.TriggerConsumed) { TryNext(); return; }
            if (canSee && input.BackDown && !input.TriggerConsumed) { if (Current == null || !Current.OnBackPressed()) TryBack(); return; }

            var step = _steps[_index];
            step.Tick(_ctx, Time.deltaTime);
            if (_steps == null || Current != step) return;   // the step may have left the lesson (for example, quitting an exam)
            if (step.Completed && !_wasCompleted && _lights != null) _lights.Pulse();
            _wasCompleted = step.Completed;
            _ctx.Pages.Hidden = step.IsTest;
            _ctx.Board.Readout = step.Readout;
            bool forward = CanGoForward(step);
            _ctx.Panel.Next.Interactable = forward;
            _ctx.Panel.Back.Interactable = !step.LocksNavigation;
            _ctx.Panel.Next.Ready = step.Completed && forward;
            _ctx.Panel.Hint = step.Hint ?? (step.LocksNavigation ? "Exam in progress: use the buttons on the board."
                : step.Completed ? "Nice! Press Next when you're ready."
                : step.RequiredToContinue ? "Get this right to continue." : "");
        }
    }
}
