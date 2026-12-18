using System.Collections.Generic;
using UnityEngine;

namespace FeelTheMath.Core
{
    /// <summary>
    /// Entry point. Builds the room (floor, board, instruction panel), shows the module menu, and runs the chosen
    /// lesson step by step. Put one of these in a scene that has an XR Origin with a Main Camera.
    /// </summary>
    public sealed class FeelTheMathApp : MonoBehaviour
    {
        [Tooltip("Start this module right away instead of showing the menu (empty = menu).")]
        public string autoStartModuleId = "";

        public static FeelTheMathApp Instance { get; private set; }

        private LessonContext _ctx;
        private ILessonModule _module;
        private IReadOnlyList<LessonStep> _steps;
        private int _index = -1;
        private Transform _menuRoot;

        private void Awake()
        {
            Instance = this;
            Application.targetFrameRate = 72;
            var cam = Camera.main;
            if (cam == null)
            {
                cam = new GameObject("Main Camera") { tag = "MainCamera" }.AddComponent<Camera>();
                cam.transform.position = new Vector3(0, 1.6f, 0);
            }
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Palette.Background;
            cam.nearClipPlane = 0.03f;

            var palette = new Palette();
            Draw.Palette = palette;

            var stage = new GameObject("Stage").transform;
            stage.SetParent(transform, false);
            BuildRoom(stage, palette);

            var input = new GameObject("PlayerInput").AddComponent<PlayerInput>();
            input.transform.SetParent(transform, false);
            input.Init(cam.transform, palette.Unlit(Palette.Highlight), palette.Lit(Palette.Muted));
            // Walk between 3 m behind the start and 1.3 m in front of the board (board front is at z = 2.3), so it stays readable.
            input.PlayAreaSpace = stage;
            input.PlayArea = new Rect(-2.5f, -3f, 5f, 4f);

            var stepRoot = new GameObject("StepRoot").transform;
            stepRoot.SetParent(stage, false);

            _ctx = new LessonContext
            {
                Input = input,
                Palette = palette,
                Stage = stage,
                StepRoot = stepRoot,
                Head = cam.transform,
                Board = new Board(stage, new Vector3(0.15f, 1.55f, 2.3f), new Vector2(2.3f, 1.35f), palette),
                Panel = new InstructionPanel(stage, new Vector3(-1.4f, 1.45f, 1.75f), new Vector3(0, 1.6f, 0), palette, Next, Back),
            };
        }

        private System.Collections.IEnumerator Start()
        {
            var auto = string.IsNullOrEmpty(autoStartModuleId) ? null : FindModule(autoStartModuleId);
            if (auto != null) StartModule(auto); else ShowMenu();
            // Head tracking settles during the first frames; then put the room in front of wherever the learner faces.
            yield return new WaitForSeconds(0.75f);
            Recenter();
        }

        /// <summary>Moves the room so the board is straight ahead of the learner's current head pose.</summary>
        public void Recenter()
        {
            var head = _ctx.Head;
            var rig = _ctx.Input.Rig;
            float floorY = rig != null ? rig.position.y : 0f;
            var fwd = Vector3.ProjectOnPlane(head.forward, Vector3.up);
            if (fwd.sqrMagnitude < 1e-4f) fwd = Vector3.forward;
            _ctx.Stage.SetPositionAndRotation(new Vector3(head.position.x, floorY, head.position.z), Quaternion.LookRotation(fwd.normalized, Vector3.up));
            Debug.Log($"[FeelTheMath] Recentered room to head at {head.position}, yaw {_ctx.Stage.eulerAngles.y:F0}");
        }

        private static ILessonModule FindModule(string id)
        {
            foreach (var m in ModuleCatalog.Modules) if (m.Id == id) return m;
            return null;
        }

        private static void BuildRoom(Transform stage, Palette palette)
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

        public void ShowMenu()
        {
            EndStep();
            _module = null; _steps = null; _index = -1;
            _ctx.Board.ClearContent();
            _ctx.Board.Title = "Feel the Math";
            _ctx.Panel.Show("Choose a lesson",
                "Learn the idea with your body first, formulas second.\n\nPoint with your controller and pull the trigger to press a button. " +
                "No controller? Look at a button and press T. Space = Next, B = Back, WASD walks.",
                "Menu");
            _ctx.Panel.Next.Interactable = false; _ctx.Panel.Back.Interactable = false;
            _ctx.Panel.Next.Ready = false;
            _ctx.Panel.Hint = "";

            _menuRoot = new GameObject("Menu").transform;
            _menuRoot.SetParent(_ctx.Board.Content, false);
            float y = 0.5f;
            Draw.Text(_menuRoot, "Play now", new Vector3(-1.05f, y, -0.01f), 0.032f, Palette.Muted, TextAnchor.MiddleLeft);
            y -= 0.12f;
            foreach (var m in ModuleCatalog.Modules)
            {
                var module = m;
                WorldButton.Create(_menuRoot, $"{m.Subject}:  {m.Title}", new Vector3(-0.25f, y, -0.02f), new Vector2(1.6f, 0.12f), _ctx.Palette, () => StartModule(module)).Ready = true;
                Draw.Text(_menuRoot, Draw.Wrap(m.Summary, 60), new Vector3(-1.05f, y - 0.11f, -0.01f), 0.022f, Palette.Muted, TextAnchor.MiddleLeft);
                y -= 0.26f;
            }
            Draw.Text(_menuRoot, "Coming next", new Vector3(-1.05f, y, -0.01f), 0.032f, Palette.Muted, TextAnchor.MiddleLeft);
            y -= 0.09f;
            foreach (var r in ModuleCatalog.Roadmap)
            {
                Draw.Text(_menuRoot, $"{r.Subject}: {r.Title}", new Vector3(-1.05f, y, -0.01f), 0.025f, Palette.Text, TextAnchor.MiddleLeft);
                Draw.Text(_menuRoot, r.Hook, new Vector3(-0.05f, y, -0.01f), 0.019f, Palette.Muted, TextAnchor.MiddleLeft);
                y -= 0.065f;
            }
        }

        // ---------------------------------------------------------------- lesson flow

        public void StartModule(ILessonModule module)
        {
            Debug.Log($"[FeelTheMath] Starting module {module.Id}");
            _ctx.Board.ClearContent();
            _module = module;
            _steps = module.CreateSteps();
            _index = -1;
            GoTo(0);
        }

        private void Next()
        {
            if (_steps == null) return;
            if (_index >= _steps.Count - 1) { ShowMenu(); return; }
            GoTo(_index + 1);
        }

        private void Back()
        {
            if (_steps == null) return;
            if (_index <= 0) { ShowMenu(); return; }
            GoTo(_index - 1);
        }

        private void GoTo(int i)
        {
            EndStep();
            _index = i;
            var step = _steps[i];
            _ctx.Board.ClearContent();
            _ctx.Board.Title = $"{_module.Title}  ·  {step.Title}";
            _ctx.Panel.Show(step.Title, step.Instructions, $"{_module.Subject}  ·  step {i + 1} of {_steps.Count}");
            _ctx.Panel.Back.Interactable = true;
            _ctx.Panel.Next.Interactable = true;
            _ctx.Panel.Next.Label = i == _steps.Count - 1 ? "Finish" : "Next >";
            Debug.Log($"[FeelTheMath] Step {i + 1}/{_steps.Count}: {step.Title}");
            step.Enter(_ctx);
        }

        private void EndStep()
        {
            if (_steps != null && _index >= 0 && _index < _steps.Count) _steps[_index].Exit(_ctx);
            if (_ctx != null) Draw.Clear(_ctx.StepRoot);
        }

        private void Update()
        {
            _ctx.Time = Time.time;
            var input = _ctx.Input;
            WorldButton.Process(input);

            if (_steps == null || _index < 0) return;
            if (input.NextDown) { Next(); return; }
            if (input.BackDown) { Back(); return; }

            var step = _steps[_index];
            step.Tick(_ctx, Time.deltaTime);
            _ctx.Board.Readout = step.Readout;
            _ctx.Panel.Next.Ready = step.Completed;
            _ctx.Panel.Hint = step.Completed ? "Nice! Press Next when you're ready." : "";
        }
    }
}
