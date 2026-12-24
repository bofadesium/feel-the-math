using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using FeelTheMath.Core;
using FeelTheMath.Learning;
using FeelTheMath.Learning.Graphing;
using FeelTheMath.Lessons.Calc1;
using FeelTheMath.Lessons.Graphing;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace FeelTheMath.Tests
{
    /// <summary>
    /// What the learner sees, checked without a headset: text stays on its panel and off other text, lines face the
    /// viewer, and the calculator's own keys can type every kind of graph. New lessons and courses are covered as soon
    /// as the catalog finds them. These tests need Unity (Window > General > Test Runner > EditMode).
    /// </summary>
    public class ScreenTests
    {
        private FeelTheMathApp _app;
        private LessonContext _ctx;
        private readonly List<string> _problems = new List<string>();

        /// <summary>The app's own room, board and side panel. Every test starts with this.</summary>
        private void BuildRoom()
        {
            LogAssert.ignoreFailingMessages = true;   // outside Play mode Unity logs an error for every Destroy; Wipe does that job here
            var head = new GameObject("Main Camera") { tag = "MainCamera" }.AddComponent<Camera>().transform;
            head.position = new Vector3(0, 1.6f, 0);
            _app = new GameObject("App").AddComponent<FeelTheMathApp>();
            Call(_app, "Awake");
            _ctx = Get<LessonContext>(_app, "_ctx");
            _problems.Clear();
        }

        [TearDown]
        public void ClearRoom()
        {
            PlayerInput.TextEntryActive = false;
            Object.DestroyImmediate(_app.gameObject);
            Object.DestroyImmediate(_ctx.Head.gameObject);
        }

        // ------------------------------------------------------------------ text

        [Test]
        public void TextStaysInPlaceOnTheMenuAndEveryStep()
        {
            BuildRoom();
            _app.ShowMenu();
            Check("Menu");
            var modules = new List<ILessonModule>(ModuleCatalog.Modules);
            foreach (var course in Courses())
            {
                for (int u = 1; u <= course.UnitCount; u++) { modules.Add(course.CreateUnit(u)); modules.Add(course.CreateUnitTest(u)); }
                modules.Add(course.CreateChallenge());
                if (course.HasStudentModel) modules.Add(course.CreateSmartPractice());
            }
            foreach (var module in modules)
            {
                Wipe();
                _app.StartModule(module);
                var steps = Get<IReadOnlyList<LessonStep>>(_app, "_steps");
                for (int i = 0; i < steps.Count; i++)
                {
                    if (i > 0) { Wipe(); Call(_app, "GoTo", i); }
                    Call(_app, "Update");
                    Check($"{module.Id} step {i + 1}, {steps[i].Title}");
                }
            }
            NoProblems();
        }

        [Test]
        public void TextStaysInPlaceWithEveryQuestionsFeedback()
        {
            BuildRoom();
            // These press the real answer code, so the student model must not save the answers.
            var tutor = typeof(Tutor);
            const BindingFlags hidden = BindingFlags.Static | BindingFlags.NonPublic;
            tutor.GetField("_loaded", hidden).SetValue(null, true);
            tutor.GetField("_learner", hidden).SetValue(null, null);
            try
            {
                foreach (var course in Courses())
                foreach (var q in course.Content.AllQuestions)
                {
                    int wrong = q.IsTyped ? -1 : 1;
                    var quiz = Open(new ScoredQuizStep("Unit test", "", _ => new List<Question> { q }));
                    Call(quiz, "Grade", false, q.CorrectText, null, wrong);
                    Check($"{q.Id} after a wrong answer");

                    var practice = Open(PracticeStep.For(q));
                    for (int tries = 0; tries < 3; tries++)
                        if (q.IsTyped) Call(practice, "OnSubmit", "123456789"); else Call(practice, "OnPick", 1);
                    Check($"{q.Id} practice after three tries");
                }
            }
            finally { tutor.GetField("_loaded", hidden).SetValue(null, false); }
            NoProblems();
        }

        [Test]
        public void TextStaysInPlaceWithEveryQuizAnswer()
        {
            BuildRoom();
            foreach (var module in ModuleCatalog.Modules)
            foreach (var step in module.CreateSteps().OfType<ChoiceQuizStep>())
            for (int answer = 0; answer < 4; answer++)
            {
                Open(step);
                Call(step, "Answer", answer);
                Check($"{step.Title}, answer {answer + 1}");
            }
            NoProblems();
        }

        /// <summary>The rise and run label rides along the curve with the point.</summary>
        [Test]
        public void TangentLabelStaysOnTheBoard()
        {
            BuildRoom();
            var step = Open(new TangentStep());
            for (double x = TangentStep_A; x <= TangentStep_B; x += 0.05)
            {
                Set(step, "_x", x);
                Call(step, "Refresh");
                Check($"tangent at x = {x:F2}", overlaps: false);   // it may cross the small axis numbers
            }
            NoProblems();
        }
        private const double TangentStep_A = 0, TangentStep_B = 6.2;

        [Test]
        public void LongPanelTextShrinksToStayAboveTheButtons()
        {
            BuildRoom();
            _ctx.Panel.Show("Concavity, inflection points and the second derivative test, once more",
                string.Join("\n\n", Enumerable.Repeat("Hold the trigger on the graph and slide toward x = 1. Watch what f(x) heads toward as you creep in from each side.", 5)), "step 1 of 2");
            Check("a long step");
            NoProblems();
        }

        // ------------------------------------------------------------------ the room

        /// <summary>The ceiling lamps are bright, so from the start position they must not run behind the board or the graph.</summary>
        [Test]
        public void LampsHangClearOfTheBoardAndTheGraph()
        {
            BuildRoom();
            var room = _ctx.Stage.GetComponentInChildren<RoomLights>();
            Assert.IsNotNull(room, "the room's shaders are missing");
            float eyes = _ctx.Head.position.y, highest = float.MinValue;
            void Look(Transform root)
            {
                foreach (var mesh in root.GetComponentsInChildren<MeshFilter>())
                    foreach (var v in mesh.sharedMesh.vertices) At(mesh.transform.TransformPoint(v));
                foreach (var line in root.GetComponentsInChildren<LineRenderer>())
                    for (int i = 0; i < line.positionCount; i++) At(line.transform.TransformPoint(line.GetPosition(i)));
            }
            void At(Vector3 p) => highest = Mathf.Max(highest, Elevation(p.y - eyes, p.z));
            Look(_ctx.Board.Root);
            _app.StartModule(new GraphingCalculatorModule());
            Look(_ctx.StepRoot);
            var lamps = room.transform.Find("Lamps").GetComponent<Renderer>().bounds;
            Assert.Greater(Elevation(lamps.min.y - eyes, lamps.max.z), highest, "degrees above eye level");
        }

        private static float Elevation(float up, float ahead) => Mathf.Atan2(up, ahead) * Mathf.Rad2Deg;

        // ------------------------------------------------------------------ lines

        /// <summary>
        /// Unity builds a line backwards, so nothing shows, while its points are under 3.2 mm apart. A curve drawn on
        /// the calculator's metre-wide cube has hundreds of points, closer than that.
        /// </summary>
        [TestCase("y = sin x")]
        [TestCase("y = x")]
        [TestCase("y = x/2 + 1")]
        [TestCase("y = 0")]
        [TestCase("(cos t, sin t, t/4)")]
        [TestCase("(3cos t, 3sin t, t/2)")]
        [TestCase("(t, 0, 0)")]
        public void CurvesFaceTheViewer(string text)
        {
            BuildRoom();
            var eye = _ctx.Head.GetComponent<Camera>();
            var space = new GraphSpace(_ctx.StepRoot, Vector3.zero, Quaternion.identity, _ctx.Palette, 1, 0.5f);
            space.SetRange(5);
            space.Render(0, GraphEntry.Parse(text), Palette.Curve);
            var lines = space.Pivot.Find("Graph 1").GetComponentsInChildren<LineRenderer>();
            Assert.IsNotEmpty(lines);
            for (int turn = 0; turn < 360; turn += 30)
            {
                eye.transform.position = Quaternion.Euler(0, turn, 0) * new Vector3(0, 0.3f, -2.2f);
                eye.transform.LookAt(Vector3.zero);
                foreach (var line in lines) Assert.Greater(ShareFacing(line, eye), 0.9, $"{text} seen from {turn} degrees");
            }
            space.Dispose();
        }

        /// <summary>The part of a line's area that faces the camera; the material draws only that side.</summary>
        private static double ShareFacing(LineRenderer line, Camera eye)
        {
            var mesh = new Mesh();
            line.BakeMesh(mesh, eye, useTransform: true);
            var v = mesh.vertices; var t = mesh.triangles;
            double facing = 0, all = 0;
            for (int i = 0; i < t.Length; i += 3)
            {
                var a = v[t[i]];
                float area = Vector3.Dot(Vector3.Cross(v[t[i + 1]] - a, v[t[i + 2]] - a), (eye.transform.position - a).normalized);
                all += Math.Abs(area);
                if (area > 0) facing += area;
            }
            Object.DestroyImmediate(mesh);
            return all > 0 ? facing / all : 0;
        }

        [Test]
        public void LinePointsKeepTheirDistanceAndBothEnds()
        {
            BuildRoom();
            foreach (int count in new[] { 2, 3, 7, 480, 3000 })
            {
                var points = Enumerable.Range(0, count).Select(i => new Vector3(i / (count - 1f), 0, 0)).ToArray();
                var line = Draw.Line(_ctx.StepRoot, Palette.Curve, 0.01f, points);
                var kept = new Vector3[line.positionCount];
                line.GetPositions(kept);
                Assert.AreEqual(points[0], kept[0]);
                Assert.AreEqual(points[count - 1], kept[kept.Length - 1]);
                for (int i = 1; i < kept.Length; i++) Assert.GreaterOrEqual(kept[i].x - kept[i - 1].x, Draw.MinPointGap * 0.999f, $"{count} points");
                Assert.GreaterOrEqual(kept.Length, Math.Min(count, 150), "too many points were dropped");
            }
        }

        // ------------------------------------------------------------------ the calculator's keypad

        [TestCase("z = x ^ 2 - y ^ 2", GraphKind.Surface, "")]
        [TestCase("y = sin x )", GraphKind.PlaneCurve, "")]
        [TestCase("( cos t ) , sin t ) , t / 4 )", GraphKind.SpaceCurve, "")]
        [TestCase("( 1 , 2 , 3 )", GraphKind.Point, "")]
        [TestCase("z = a sin x ) cos y )", GraphKind.Surface, "a")]   // not arcsine
        public void CalculatorKeysCanTypeIt(string keys, GraphKind kind, string sliders)
        {
            BuildRoom();
            var pad = new AnswerPad(_ctx.StepRoot, Vector3.zero, _ctx.Palette, "Graph", equations: true);
            Press(pad, keys);
            Assert.IsTrue(GraphEntry.TryParse(pad.Text, out var graph, out var error), $"\"{pad.Text}\": {error}");
            Assert.AreEqual(kind, graph.Kind, pad.Text);
            Assert.AreEqual(sliders, string.Concat(graph.Parameters), pad.Text);
            pad.Dispose();
        }

        /// <summary>In the emulator the keypad is the only way to answer, so its keys must be able to type every answer.</summary>
        [Test]
        public void KeypadCanTypeEveryAnswer()
        {
            BuildRoom();
            var pad = new AnswerPad(_ctx.StepRoot, Vector3.zero, _ctx.Palette);
            var labels = pad.Root.GetComponentsInChildren<WorldButton>().Select(b => b.Label)
                            .Where(l => l != "Delete" && l != "Clear" && l != "Speak" && l != "Submit").OrderByDescending(l => l.Length).ToList();
            var problems = new List<string>();
            int count = 0;
            foreach (var course in Courses())
                foreach (var q in course.Content.AllQuestions.Where(q => q.IsTyped))
                {
                    count++;
                    Press(pad, "Clear");
                    var left = q.Answer.Kind != AnswerKind.Keyword
                        // There is no key for abs or sec: ln(x) counts as ln(abs(x)), and sec is 1/cos.
                        ? q.Answer.Display.Replace(" ", "").Replace("abs(", "(").Replace("sec(x)^2", "/cos(x)^2").Replace("sec(x)tan(x)", "tan(x)/cos(x)")
                        : q.Answer.Word == AnswerWord.DoesNotExist ? "DNE" : q.Answer.Word == AnswerWord.Infinity ? "inf" : "-inf";
                    while (left.Length > 0)
                    {
                        var key = labels.FirstOrDefault(l => left.StartsWith(l, StringComparison.Ordinal));
                        if (key == null) break;
                        Press(pad, key);
                        left = left.Substring(key.Length);
                        if (pad.Text.EndsWith("(") && left.StartsWith("(")) left = left.Substring(1);
                    }
                    if (left.Length > 0) problems.Add($"{q.Id}: no key for \"{left}\" in {q.Answer.Display}");
                    else if (!q.Answer.Check(pad.Text).Correct) problems.Add($"{q.Id}: {q.Answer.Display} typed as {pad.Text} is marked wrong");
                }
            Assert.Greater(count, 200);
            Assert.IsEmpty(problems, string.Join("\n", problems));
            pad.Dispose();
        }

        [Test]
        public void ANameAfterEOrXNeedsNoSpace()
        {
            BuildRoom();
            var pad = new AnswerPad(_ctx.StepRoot, Vector3.zero, _ctx.Palette);
            Press(pad, "e x ln x )");
            Assert.IsTrue(AnswerKey.Expression("e*x*ln(x)").Check(pad.Text).Correct, pad.Text);
            pad.Dispose();
        }

        [Test]
        public void DeleteTakesBackOneKeyAtATime()
        {
            BuildRoom();
            var pad = new AnswerPad(_ctx.StepRoot, Vector3.zero, _ctx.Palette, "Graph", equations: true);
            Press(pad, "z = a sin x");
            foreach (var left in new[] { "z=a sin(", "z=a", "z=", "z", "", "" })
            {
                Press(pad, "Delete");
                Assert.AreEqual(left, pad.Text);
            }
            pad.Dispose();
        }

        private static void Press(AnswerPad pad, string keys)
        {
            foreach (var key in keys.Split(' ')) pad.Root.GetComponentsInChildren<WorldButton>().Single(b => b.Label == key).OnPress();
        }

        // ------------------------------------------------------------------ driving the app

        /// <summary>A real course, except that progress stays in memory and every unit is open.</summary>
        private sealed class CourseCopy : MasteryCourse
        {
            public readonly Course Content;
            public CourseCopy(MasteryCourse real)
                : base(Get<Course>(real, "_course"), Get<IReadOnlyDictionary<(int, int), Func<LessonStep[]>>>(real, "_activities"), new MemoryProgressStore())
            {
                Content = Get<Course>(real, "_course");
                Progress.UnlockAll = true;
            }
            public override string Tagline => "";
        }

        private static IEnumerable<CourseCopy> Courses() => ModuleCatalog.Courses.OfType<MasteryCourse>().Select(c => new CourseCopy(c));

        /// <summary>Puts one step on an empty board.</summary>
        private LessonStep Open(LessonStep step)
        {
            Wipe();
            _ctx.Panel.Show(step.Title, step.Instructions, "");
            step.Enter(_ctx);
            return step;
        }

        private void Wipe()
        {
            foreach (var root in new[] { _ctx.Board.Content, _ctx.StepRoot })
                for (int i = root.childCount - 1; i >= 0; i--) Object.DestroyImmediate(root.GetChild(i).gameObject);
        }

        private const BindingFlags Hidden = BindingFlags.Instance | BindingFlags.NonPublic;

        private static FieldInfo Field(object o, string name)
        {
            for (var type = o.GetType(); type != null; type = type.BaseType)
                if (type.GetField(name, Hidden) is FieldInfo f) return f;
            throw new MissingFieldException(o.GetType().Name, name);
        }
        private static T Get<T>(object o, string name) => (T)Field(o, name).GetValue(o);
        private static void Set(object o, string name, object value) => Field(o, name).SetValue(o, value);
        private static void Call(object o, string name, params object[] args) => o.GetType().GetMethod(name, Hidden).Invoke(o, args);

        // ------------------------------------------------------------------ measuring

        private struct Item
        {
            public string Text;
            public Rect Box;
            public WorldButton Button;   // the button itself, or the one this text is the label of
            public bool IsButton;
        }

        private void NoProblems() => Assert.IsEmpty(_problems, $"{_problems.Count} problems:\n" + string.Join("\n", _problems.Take(40)));

        private void Check(string screen, bool overlaps = true)
        {
            _ctx.Panel.Hint = "Nice! Press Next when you're ready.";   // every step can get here
            // A surface's first quad is its background.
            if (_ctx.Board.Root.gameObject.activeSelf) CheckSurface(screen, "board", _ctx.Board.Root, overlaps);
            CheckSurface(screen, "side panel", _ctx.Panel.Root, overlaps);
            var console = _ctx.StepRoot.Find("Console");
            if (console) CheckSurface(screen, "console", console, overlaps);
        }

        private void CheckSurface(string screen, string name, Transform root, bool overlaps)
        {
            const float slack = 0.002f;
            Rect surface = BoxOf(root, root.GetComponentInChildren<MeshRenderer>());
            var items = Items(root);
            foreach (var i in items)
            {
                Rect within = i.Button && !i.IsButton ? items.First(o => o.IsButton && o.Button == i.Button).Box : surface;
                float over = Mathf.Max(within.xMin - i.Box.xMin, i.Box.xMax - within.xMax, within.yMin - i.Box.yMin, i.Box.yMax - within.yMax);
                if (over > slack) _problems.Add($"{screen}: {over * 1000:F0} mm off the {(within == surface ? name : "button")}: {i.Text}");
            }
            if (!overlaps) return;
            var free = items.Where(i => i.IsButton || !i.Button).ToList();
            for (int a = 0; a < free.Count; a++)
            for (int b = a + 1; b < free.Count; b++)
            {
                Rect p = free[a].Box, q = free[b].Box;
                if (Mathf.Min(p.xMax, q.xMax) - Mathf.Max(p.xMin, q.xMin) > slack && Mathf.Min(p.yMax, q.yMax) - Mathf.Max(p.yMin, q.yMin) > slack)
                    _problems.Add($"{screen}: on the {name}, \"{free[a].Text}\" runs into \"{free[b].Text}\"");
            }
        }

        private static List<Item> Items(Transform root)
        {
            var items = new List<Item>();
            var labels = new Dictionary<TextMesh, WorldButton>();
            foreach (var b in root.GetComponentsInChildren<WorldButton>())
            {
                labels[Get<TextMesh>(b, "_label")] = b;
                items.Add(new Item { Text = b.Label, Button = b, IsButton = true, Box = BoxOf(root, b.GetComponent<MeshRenderer>()) });
            }
            foreach (var t in root.GetComponentsInChildren<TextMesh>())
            {
                if (string.IsNullOrWhiteSpace(t.text)) continue;
                labels.TryGetValue(t, out var button);
                var box = BoxOf(root, t.GetComponent<MeshRenderer>());
                // Unity's box has room for accents and tails; ignore the part ordinary letters don't use.
                float letter = t.characterSize * t.fontSize / 14f;
                items.Add(new Item { Text = t.text.Replace("\n", " "), Button = button, Box = Rect.MinMaxRect(box.xMin, box.yMin + 0.1f * letter, box.xMax, box.yMax - 0.25f * letter) });
            }
            return items;
        }

        private static Rect BoxOf(Transform root, MeshRenderer r)
        {
            Vector3 a = root.InverseTransformPoint(r.transform.TransformPoint(r.localBounds.min)), b = root.InverseTransformPoint(r.transform.TransformPoint(r.localBounds.max));
            return Rect.MinMaxRect(Mathf.Min(a.x, b.x), Mathf.Min(a.y, b.y), Mathf.Max(a.x, b.x), Mathf.Max(a.y, b.y));
        }
    }
}
