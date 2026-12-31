using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using FeelTheMath.Core;
using FeelTheMath.Learning;
using FeelTheMath.Learning.Graphing;
using FeelTheMath.Lessons.Calc1;
using FeelTheMath.Lessons.Graphing;
using FeelTheMath.Lessons.RealWorld;
using FeelTheMath.Lessons.Story;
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
    public partial class ScreenTests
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
            NewStory();
            _problems.Clear();
        }

        [TearDown]
        public void ClearRoom()
        {
            PlayerInput.TextEntryActive = false;
            PhoneMode.On = false;
            StoryMode.Progress = null;   // the learner's own again
            if (_app == null) return;   // a test without a room
            Object.DestroyImmediate(_app.gameObject);
            Object.DestroyImmediate(_ctx.Head.root.gameObject);
        }

        // ------------------------------------------------------------------ text

        [Test]
        public void TextStaysInPlaceOnTheMenuAndEveryStep()
        {
            BuildRoom();
            for (int i = 0; i < ModuleCatalog.Courses.Count; i++)
            foreach (bool open in new[] { true, false })
            {
                Wipe();
                ModuleCatalog.Courses[i].Progress.UnlockAll = open;
                Set(_app, "_courseIndex", i);
                _app.ShowMenu();
                Check($"Menu, {ModuleCatalog.Courses[i].Title}, all units open: {open}");
            }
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
                    var quiz = Open(new ScoredQuizStep("Unit test", "", (_, _) => new List<Question> { q }));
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

        // ------------------------------------------------------------------ B, and opening every unit

        /// <summary>The space bar is B in the PICO Emulator: it must not throw away a test or an answer.</summary>
        [Test]
        public void BKeepsATestAndATypedAnswer()
        {
            BuildRoom();
            var question = Courses().SelectMany(c => c.Content.AllQuestions).First(q => q.IsTyped);
            var quiz = Open(new ScoredQuizStep("Unit test", "", (_, _) => new List<Question> { question }));
            Assert.IsNull(quiz.Hint);
            Assert.IsTrue(quiz.OnBackPressed(), "a running test stays");
            StringAssert.Contains("Point at Back", quiz.Hint);
            _ctx.Panel.Hint = quiz.Hint;
            CheckSurface("Unit test after B", "side panel", _ctx.Panel.Root, overlaps: true);
            Set(quiz, "_finished", true);
            Assert.IsFalse(quiz.OnBackPressed(), "with the score on the board, B is Back");
            Assert.IsNull(quiz.Hint);

            var practice = Open(PracticeStep.For(question));
            Assert.IsFalse(practice.OnBackPressed(), "nothing typed yet");
            Get<QuestionView>(practice, "_view").Pad.SetText("2");
            Assert.IsTrue(practice.OnBackPressed());

            // Story mode wraps its pages, so go there the way a learner does.
            var topic = AllTopics.First(t => t.Unit.Sections[0].Practice[0].IsTyped);
            Go(() => StoryMode.Study(topic, 1));
            var page = Page;
            var inner = Get<LessonStep>(page, "_page");
            Assert.IsInstanceOf<StoryPracticeStep>(inner);
            Assert.IsFalse(page.OnBackPressed(), "nothing typed yet in story mode");
            Get<QuestionView>(inner, "_view").Pad.SetText("2");
            Assert.IsTrue(page.OnBackPressed(), "story mode keeps a typed answer");
            StringAssert.Contains("Point at Back", page.Hint);
            NoProblems();
        }

        [Test]
        public void TheMenuOpensEveryUnit()
        {
            BuildRoom();
            const string key = "FeelTheMath.everythingOpen";
            int saved = PlayerPrefs.GetInt(key, 0);
            WorldButton Button(string label) => _ctx.Board.Content.GetComponentsInChildren<WorldButton>().SingleOrDefault(b => b.Label == label);
            try
            {
                foreach (var course in ModuleCatalog.Courses) course.Progress.UnlockAll = false;
                Wipe();
                _app.ShowMenu();
                var press = Button("Open every unit").OnPress;
                Wipe();   // the menu draws itself again
                press();
                Assert.IsTrue(ModuleCatalog.Courses.All(c => c.Progress.IsUnlocked(c.UnitCount) && c.Progress.IsExamUnlocked));
                Assert.IsTrue(AllTopics.All(StoryMode.Progress.IsOpen), "story mode, too");
                press = Button("Lock units again").OnPress;
                Wipe();
                press();
                Assert.IsTrue(ModuleCatalog.Courses.All(c => !c.Progress.UnlockAll) && !StoryMode.Progress.UnlockAll);
                Assert.IsNotNull(Button("Open every unit"));
            }
            finally
            {
                PlayerPrefs.SetInt(key, saved);
                foreach (var course in ModuleCatalog.Courses) course.Progress.UnlockAll = false;
            }
        }

        // ------------------------------------------------------------------ real-world scenarios

        /// <summary>Every number at both ends and in between, so no message runs off the board or into another.</summary>
        [Test]
        public void TextStaysInPlaceWithEveryScenarioNumber()
        {
            BuildRoom();
            var car = Open(new StopTheCarStep());
            foreach (double speed in new[] { 10.0, 60, 90, 120 })
            foreach (double brakes in new[] { 3.0, 7, 9 })
            foreach (double reaction in new[] { 0.0, 1, 2 })
            {
                Turn(car, "_speed", speed); Turn(car, "_brakes", brakes); Turn(car, "_reaction", reaction);
                CheckReadout(car);
                Call(car, "Drive");
                car.Tick(_ctx, 60);
                CheckReadout(car);
            }
            var box = Open(new FoldABoxStep());
            foreach (double length in new[] { 30.0, 40 })
            foreach (double width in new[] { 20.0, 30 })
            foreach (double cut in new[] { 0.1, 4, 5.7, 14.9 })
            {
                Turn(box, "_length", length); Turn(box, "_width", width); Turn(box, "_cut", cut);
                CheckReadout(box);
            }
            var doses = Open(new TimeTheDosesStep());
            foreach (double dose in new[] { 50.0, 200, 400 })
            foreach (double hours in new[] { 4.0, 12, 24 })
            foreach (double half in new[] { 2.0, 6, 12 })
            {
                Turn(doses, "_dose", dose); Turn(doses, "_interval", hours); Turn(doses, "_halfLife", half);
                CheckReadout(doses);
            }
            NoProblems();
        }

        private static void Turn(LessonStep step, string dial, double value) => Get<Dial>(step, dial).Set(value);

        private void CheckReadout(LessonStep step)
        {
            _ctx.Board.Readout = step.Readout;
            Check($"{step.Title}: {step.Readout}");
        }

        /// <summary>Walks to the goal line, stops, and comes back past the start, one frame at a time.</summary>
        [Test]
        public void WalkingReachesAllFourGoals()
        {
            BuildRoom();
            var walk = Open(new WalkStep());
            float start = _ctx.Head.position.z, z = 0, v = 0;
            void Go(float speed, float until)
            {
                for (int i = 0; i < 400 && (speed > 0 ? z < until : z > until); i++) Step(speed);
                float tip = Get<Transform>(Get<object>(walk, "_vRoom"), "_head").localPosition.z;
                if (speed != 0) Assert.Greater(tip * speed, 0.05, "the arrow in the room points the way they walk");
                for (int i = 0; i < 40; i++) Step(0);
            }
            void Step(float speed)
            {
                const float dt = 1 / 30f;
                v = Mathf.MoveTowards(v, speed, 1.5f * dt);   // people take a moment to start and stop
                z += v * dt;
                _ctx.Time += dt;
                _ctx.Head.position = new Vector3(0, 1.6f, start + z);
                walk.Tick(_ctx, dt);
            }
            Go(0, 0);
            Assert.IsFalse(walk.Completed);
            Go(0.7f, 0.65f);
            Assert.IsFalse(walk.Completed);
            Go(-0.7f, 0.15f);
            Assert.IsTrue(walk.Completed, string.Join(", ", Get<bool[]>(walk, "_done")));
            Assert.Greater(Get<double>(walk, "_distance"), 1.3, "there and back");
            Assert.Less(Math.Abs(Get<double>(walk, "_displacement")), 0.15, "back at the start");
            CheckReadout(walk);
            float Shown() => Get<Plot2D>(walk, "_x").Domain.yMax;
            Assert.AreEqual(1, Shown(), "metres on the graph for a short walk");
            Go(-0.7f, -1.5f);
            Assert.AreEqual(3, Shown(), "a longer walk needs more room");
            CheckReadout(walk);
            Go(0.7f, -0.3f);
            for (int i = 0; i < 13 * 30; i++) Step(0);
            Assert.AreEqual(1, Shown(), "close up again once the long walk is off the graph");
            CheckReadout(walk);
            NoProblems();
        }

        [Test]
        public void TheCarStopsWhereTheMathSays()
        {
            BuildRoom();
            var car = Open(new StopTheCarStep());
            Drive(car);
            Assert.IsFalse(car.Completed, "90 km/h needs more than 40 m");
            Turn(car, "_speed", 60);
            Drive(car);
            Assert.IsTrue(car.Completed, "60 km/h stops 3.5 m before the crossing");
            var model = Get<Transform>(car, "_car");
            Assert.AreEqual((16.667 + 19.841) / 80 * 1.3 - 0.6, model.localPosition.x, 0.001);
        }

        private void Drive(LessonStep car)
        {
            Call(car, "Drive");
            for (int i = 0; i < 1000; i++) car.Tick(_ctx, 1 / 60f);
        }

        /// <summary>The tank holds exactly the area under the flow, and draining takes away.</summary>
        [Test]
        public void TheTankHoldsTheAreaUnderTheFlow()
        {
            BuildRoom();
            var tank = Open(new FillATankStep());
            void Run(double tap, float seconds)
            {
                Turn(tank, "_tap", tap);
                for (int i = 0; i < Mathf.RoundToInt(seconds * 50); i++) tank.Tick(_ctx, 0.02f);
            }
            tank.Tick(_ctx, 5);
            Assert.AreEqual(0, Get<double>(tank, "_t"), "the clock waits for the tap");
            Run(3, 5);
            Assert.AreEqual(15, Get<double>(tank, "_litres"), 0.01);
            CheckReadout(tank);
            Run(-1, 3);
            Assert.AreEqual(12, Get<double>(tank, "_litres"), 0.01);
            Assert.AreEqual(12, Get<double[]>(tank, "_added").Sum(), 0.01);
            Assert.IsFalse(tank.Completed, "the tap is still open");
            Run(0, 1.5f);
            Assert.IsTrue(tank.Completed);
            CheckReadout(tank);
            Run(-3, 6);
            Assert.AreEqual(0, Get<double>(tank, "_litres"), 1e-9, "it can't hold less than nothing");
            Run(0, 30);
            Call(tank, "Restart");
            Run(0.5, 40);
            Assert.AreEqual(15, Get<double>(tank, "_litres"), 0.05, "the clock stops at 30 s");
            CheckReadout(tank);
            foreach (var hint in new[] { "a first visit", "coming back to it" })
            {
                Open(new FillATankStep());
                Open(tank);
                StringAssert.Contains("clock starts", Get<TextMesh>(tank, "_note").text.Replace("\n", " "), hint);
            }
            NoProblems();
        }

        [Test]
        public void TheListOpensTheScenarioItNames()
        {
            BuildRoom();
            var module = ModuleCatalog.Modules.Single(m => m is RealWorldModule);
            _app.StartModule(module);
            var steps = Get<IReadOnlyList<LessonStep>>(_app, "_steps");
            var names = _ctx.Board.Content.GetComponentsInChildren<WorldButton>().Select(b => b.Label).ToArray();
            Assert.AreEqual(steps.Count - 1, names.Length);
            for (int i = 0; i < names.Length; i++)
            {
                Wipe();
                Call(_app, "GoTo", 0);
                _ctx.Board.Content.GetComponentsInChildren<WorldButton>().Single(b => b.Label == names[i]).OnPress();
                var open = steps[Get<int>(_app, "_index")];
                StringAssert.StartsWith(names[i], open.Title);
            }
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

        private void PushStick(LessonStep step, Vector2 stick, float seconds)
        {
            typeof(PlayerInput).GetProperty("Stick").SetValue(_ctx.Input, stick);
            for (float t = 0; t < seconds; t += 1 / 72f) step.Tick(_ctx, 1 / 72f);
            typeof(PlayerInput).GetProperty("Stick").SetValue(_ctx.Input, Vector2.zero);
        }

        [Test]
        public void TheStickReachesTheLimitFromBothSides()
        {
            BuildRoom();
            var step = Open(new LimitApproachStep());
            PushStick(step, new Vector2(1, 0), 20);
            Assert.IsTrue(step.Completed, step.Readout);
            step = Open(new LimitApproachStep());
            Set(step, "_x", 1.5);
            PushStick(step, new Vector2(-1, 0), 20);
            Assert.IsTrue(step.Completed, step.Readout);
        }

        [Test]
        public void ATangentStepOpenedAgainStartsAgain()
        {
            BuildRoom();
            var step = Open(new TangentStep());
            PushStick(step, new Vector2(-1, 0), 1);
            PushStick(step, new Vector2(1, 0), 5);
            Assert.IsTrue(step.Completed);
            Open(step);
            PushStick(step, Vector2.zero, 0.1f);
            Assert.IsFalse(step.Completed);
        }

        [Test]
        public void HoldingTheStickKeepsTheListOfBlocks()
        {
            BuildRoom();
            var step = Open(new IntegralStep());
            PushStick(step, new Vector2(0, 1), 12);
            Assert.IsTrue(step.Completed);
            Assert.AreEqual(6, Get<List<string>>(step, "_history").Count, "2, 4, 8, 16, 32 and 64 blocks");
        }

        [Test]
        public void TheSecantStaysOnTheGraphAtItsEnd()
        {
            BuildRoom();
            var step = Open(new Lessons.Precalc.SecantStep(squeeze: false));
            Set(step, "_p", Lessons.Precalc.SecantStep.XMax);
            Set(step, "_q", Lessons.Precalc.SecantStep.XMax);
            step.Tick(_ctx, 1 / 72f);
            Assert.That(Get<double>(step, "_q"), Is.InRange(Lessons.Precalc.SecantStep.XMin, Lessons.Precalc.SecantStep.XMax - 0.04));
        }

        [Test]
        public void TheMenuHasNoFinishButton()
        {
            BuildRoom();
            _ctx.Panel.Next.Label = "Finish";
            _app.ShowMenu();
            Assert.AreEqual("Next >", _ctx.Panel.Next.Label);
        }

        [Test]
        public void MasteringUnitsOutOfOrder()
        {
            var course = Courses().First();   // every unit is open
            string Finish(int unit, int right) => (string)typeof(MasteryCourse).GetMethod("UnitTestMessage", Hidden).Invoke(course, new object[] { course.Content.Unit(unit), right, 10 });
            int last = course.UnitCount;
            StringAssert.DoesNotContain("every unit", Finish(last, 10));
            StringAssert.DoesNotContain("locked", Finish(1, 0));
            StringAssert.DoesNotContain("unlocked", Finish(1, 10));
            for (int u = 2; u < last - 1; u++) Finish(u, 10);
            StringAssert.Contains("every unit", Finish(last - 1, 10));

            course = Courses().First();
            course.Progress.UnlockAll = false;
            StringAssert.Contains("Unit 2 stays locked", Finish(1, 0));
            StringAssert.Contains("is now unlocked", Finish(1, 10));
            for (int u = 2; u < last; u++) Finish(u, 10);
            StringAssert.Contains("is now unlocked", Finish(last, 10));
        }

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
            Slide(1);
            Look(_ctx.StepRoot);
            var lamps = room.transform.Find("Lamps").GetComponent<Renderer>().bounds;
            Assert.Greater(Elevation(lamps.min.y - eyes, lamps.max.z), highest, "degrees above eye level");
        }

        private static float Elevation(float up, float ahead) => Mathf.Atan2(up, ahead) * Mathf.Rad2Deg;

        /// <summary>The rows and the boards beside the main one stay out of the learner's way.</summary>
        [Test]
        public void NothingStandsWhereTheLearnerWalks()
        {
            BuildRoom();
            var area = _ctx.Input.PlayArea;
            var hall = _ctx.Stage.GetComponentInChildren<RoomLights>().transform.Find("Hall").GetComponent<MeshFilter>().sharedMesh;
            foreach (var p in hall.vertices)
                if (p.y > 0.01f && p.y < 2.2f) Assert.Greater(Outside(area, p), 0.4f, $"the hall at {p}");
            foreach (var r in Pages.GetComponentsInChildren<MeshFilter>())
                foreach (var v in r.sharedMesh.vertices)
                    Assert.Greater(Outside(area, _ctx.Stage.InverseTransformPoint(r.transform.TransformPoint(v))), 0.05f, r.name);
        }

        /// <summary>How far a point is outside a rectangle on the floor, metres.</summary>
        private static float Outside(Rect area, Vector3 p) =>
            new Vector2(Mathf.Max(area.xMin - p.x, 0, p.x - area.xMax), Mathf.Max(area.yMin - p.z, 0, p.z - area.yMax)).magnitude;

        /// <summary>From the start position every direction ends at a wall, a row, the floor or the ceiling, except through the windows.</summary>
        [Test]
        public void TheHallIsClosedExceptForItsWindows()
        {
            BuildRoom();
            var walls = _ctx.Stage.GetComponentInChildren<RoomLights>().transform.Find("Hall").gameObject.AddComponent<MeshCollider>();   // stops rays only at the sides you can see
            Physics.SyncTransforms();
            var eye = _ctx.Head.position;
            bool Open(Vector3 to) => !walls.Raycast(new Ray(eye, to - eye), out _, 40f);
            int open = 0, all = 0;
            for (int yaw = 0; yaw < 360; yaw += 3)
            for (int pitch = -80; pitch <= 80; pitch += 4)
            {
                all++;
                var dir = Quaternion.Euler(pitch, yaw, 0) * Vector3.forward;
                if (!Open(eye + dir * 5)) continue;
                open++;
                Assert.That(-pitch, Is.InRange(-12, 32), $"a hole at yaw {yaw}, {-pitch} degrees up");   // where the windows are
                Assert.Greater(Mathf.Abs(Mathf.DeltaAngle(yaw, 180)), 36, $"a hole in the back wall, {-pitch} degrees up");
            }
            Assert.That((float)open / all, Is.InRange(0.03f, 0.2f), "the part of the view that is window");
            foreach (int side in new[] { -1, 1 })
            {
                Assert.IsTrue(Open(new Vector3(side * 4.2f, 3.2f, 5f)), "a window in the front wall");
                Assert.IsTrue(Open(new Vector3(side * 7.5f, 3.3f, 3.6f)), "a window in the side wall");
            }
            Assert.IsFalse(Open(new Vector3(0, 1.6f, 5f)), "the wall behind the 3D graph");
        }

        /// <summary>Boards and buttons look the same whichever way the learner faces when the app starts.</summary>
        [Test]
        public void TheLightTurnsWithTheRoom()
        {
            var direction = Quaternion.Euler(50, -30, 0);
            var light = new GameObject("Directional Light").AddComponent<Light>();
            light.type = LightType.Directional;
            light.transform.rotation = direction;
            BuildRoom();
            _ctx.Head.rotation = Quaternion.Euler(0, 94, 0);   // the learner starts the app facing the right-hand wall
            _app.Recenter();
            Assert.That(_ctx.Stage.eulerAngles.y, Is.EqualTo(94).Within(0.1f));
            Assert.That(Vector3.Angle(_ctx.Stage.InverseTransformDirection(light.transform.forward), direction * Vector3.forward), Is.LessThan(0.1f));
        }

        // ------------------------------------------------------------------ chalk

        /// <summary>Words and curves stay easy to tell from the green board, smears included.</summary>
        [Test]
        public void WritingStandsOutOnTheChalkboard()
        {
            BuildRoom();
            float board = Read(_ctx.Palette.Slate).Max(Brightness);
            double Contrast(Color c) => (Brightness(c) + 0.05) / (board + 0.05);
            Assert.Greater(Contrast(Palette.Text), 9);
            foreach (var (name, color) in new[] { ("muted text", Palette.Muted), ("curve", Palette.Curve), ("slope", Palette.Slope), ("area", Palette.Area), ("solid", Palette.Solid), ("highlight", Palette.Highlight), ("axis", Palette.Axis) })
                Assert.Greater(Contrast(color), 4.5, name);
        }

        private static float Brightness(Color c) { var l = c.linear; return 0.2126f * l.r + 0.7152f * l.g + 0.0722f * l.b; }

        [Test]
        public void TheChalkTouchesThePointAimedAt()
        {
            BuildRoom();
            var input = _ctx.Input;
            Physics.SyncTransforms();
            foreach (var target in new[] { new Vector3(0.3f, 1.9f, 2.31f), new Vector3(-0.8f, 1.1f, 2.31f) })
            foreach (bool held in new[] { false, true })
            {
                var hand = new Vector3(0.2f, 1.2f, 0.3f);
                Point(new Ray(hand, (target - hand).normalized), held);
                var chalk = Get<Transform>(input, "_chalk");
                Assert.Less((chalk.position - target).magnitude, 0.015f, "the tip");
                Assert.Less(chalk.forward.z, 0, "the stick is on the learner's side of the board");
                Assert.Less(chalk.forward.y, 0, "and hangs below the tip");
            }
        }

        /// <summary>The stick stays outside whatever it touches, also on a surface seen at a slant.</summary>
        [Test]
        public void TheChalkNeverSinksIn()
        {
            BuildRoom();
            _app.ShowMenu();
            _app.StartModule(ModuleCatalog.Modules[0]);
            Slide(1);
            Aim(_ctx.Board.Root, _ctx.Board.FaceSize);
            Aim(Board("_near"), _ctx.Board.FaceSize);
            Wipe();
            _app.StartModule(new GraphingCalculatorModule());
            Slide(1);
            Aim(_ctx.StepRoot.Find("Console"), new Vector2(3.32f, 0.86f));

            void Aim(Transform surface, Vector2 size)
            {
                Physics.SyncTransforms();
                int touched = 0;
                foreach (var at in new[] { Vector2.zero, new Vector2(1.5f, 1), new Vector2(1, 0.5f), new Vector2(2, 0), new Vector2(-2.5f, 1), new Vector2(-1.5f, -1), new Vector2(0, -2.6f) })
                foreach (float x in new[] { -0.45f, -0.2f, 0.2f, 0.45f })
                foreach (float y in new[] { -0.4f, 0.1f, 0.4f })
                foreach (bool held in new[] { false, true })
                {
                    var target = surface.TransformPoint(new Vector3(x * size.x, y * size.y, 0));
                    _ctx.Head.position = new Vector3(at.x, 1.6f, at.y);
                    var hand = _ctx.Head.position + new Vector3(0.2f, -0.4f, 0.3f);
                    var ray = new Ray(hand, (target - hand).normalized);
                    if (!Physics.Raycast(ray, out var hit, 10f) || (hit.point - target).magnitude > 0.05f) continue;   // something else is in the way
                    touched++;
                    Point(ray, held);
                    Assert.Greater(Vector3.Dot(Get<Transform>(_ctx.Input, "_chalk").forward, hit.normal), 0.2f, $"{surface.name} at ({x}, {y}) from {at}, trigger {held}");
                }
                Assert.Greater(touched, 40, surface.name);
            }
        }

        /// <summary>With no controller the pointer follows the head: a stick of chalk would always cover the middle of the view.</summary>
        [Test]
        public void PointingWithTheHeadShowsOnlyADot()
        {
            BuildRoom();
            Point(new Ray(_ctx.Head.position, Vector3.forward), false, PlayerInput.Source.Gaze);
            Assert.IsFalse(Get<Transform>(_ctx.Input, "_chalk").gameObject.activeSelf);
            Assert.IsTrue(Get<Transform>(_ctx.Input, "_dot").gameObject.activeSelf);
        }

        private void Point(Ray ray, bool held, PlayerInput.Source source = PlayerInput.Source.Controller)
        {
            foreach (var (name, value) in new (string, object)[] { ("PointerRay", ray), ("ButtonRay", ray), ("TriggerHeld", held), ("PointerSource", source) })
                typeof(PlayerInput).GetProperty(name).SetValue(_ctx.Input, value);
            Call(_ctx.Input, "UpdateVisuals", source == PlayerInput.Source.Controller);
        }

        // ------------------------------------------------------------------ sliding boards

        private Transform Board(string which) => Get<Transform>(Get<object>(Pages, which), "Root");

        /// <summary>Puts the kept boards at a moment of their slide: 0 = the page is turned, 1 = at rest.</summary>
        private void Slide(float time)
        {
            Set(Pages, "_time", time);
            Call(Pages, "Place");
            Call(_app, "Update");
        }

        private SlidingBoards Pages => _ctx.Stage.GetComponentInChildren<SlidingBoards>();

        [Test]
        public void ThePageYouLeaveIsKeptOnTheNextBoard()
        {
            BuildRoom();
            _app.ShowMenu();
            Assert.IsFalse(Pages.HasPage, "nothing to keep yet");
            _app.StartModule(ModuleCatalog.Modules[0]);
            Assert.AreEqual("Previous page", Kept("_near").caption);
            Assert.AreEqual("", Kept("_far").caption);
            Assert.Greater(Kept("_near").written, 0.01, "the menu");

            Wipe();
            _app.ShowMenu();   // the first step is only text, so its words come from the side panel
            Assert.AreEqual("Two pages back", Kept("_far").caption);
            Assert.Greater(Kept("_far").written, 0.01, "the menu, one board further");
            Assert.Greater(Kept("_near").written, 0.01, "the first step");
            var kept = (Get<object>(Pages, "_near"), Get<object>(Pages, "_far"));
            _app.ShowMenu();   // drawn again, for example after switching courses: not a new page
            Assert.AreEqual(kept, (Get<object>(Pages, "_near"), Get<object>(Pages, "_far")));
        }

        /// <summary>The 3D graph stands where the board was, but the page kept from the calculator shows only its words.</summary>
        [Test]
        public void TheGraphIsNotInTheKeptPicture()
        {
            BuildRoom();
            _app.StartModule(new GraphingCalculatorModule());
            var step = Get<IReadOnlyList<LessonStep>>(_app, "_steps")[0];
            Slide(1);
            try
            {
                Call(step, "TryExample", "z = 2cos(sqrt(x^2 + y^2))");
                _app.ShowMenu();
                Assert.Greater(Kept("_near").written, 0.01, "the words");
                Assert.AreEqual(0, Picture("_near").Count(c => c.b > c.r + 0.15f), "blue pixels, the colour of the first graph");
            }
            finally { Get<GraphEntry[]>(step, "Saved")[0] = null; }   // graphs are remembered while the app runs
        }

        /// <summary>A kept board's label, and the share of its picture that is chalk.</summary>
        private (string caption, double written) Kept(string which)
        {
            var page = Get<object>(Pages, which);
            var caption = Get<TextMesh>(page, "Caption");
            var picture = Picture(which);
            return (caption.gameObject.activeSelf ? caption.text : "", picture.Count(c => Brightness(c) > 0.25f) / (double)picture.Length);
        }

        private Color[] Picture(string which) => Read(Get<Material>(Get<object>(Pages, which), "Material").GetTexture("_BaseMap"));

        private static Color[] Read(Texture texture)
        {
            var copy = RenderTexture.GetTemporary(texture.width, texture.height, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            Graphics.Blit(texture, copy);
            var before = RenderTexture.active;
            RenderTexture.active = copy;
            var read = new Texture2D(texture.width, texture.height, TextureFormat.RGBA32, false);
            read.ReadPixels(new Rect(0, 0, texture.width, texture.height), 0, 0);
            RenderTexture.active = before;
            RenderTexture.ReleaseTemporary(copy);
            var pixels = read.GetPixels();
            Object.DestroyImmediate(read);
            return pixels;
        }

        /// <summary>An idea or a worked answer must not be on show while answers count.</summary>
        [Test]
        public void KeptPagesAreCleanDuringATest()
        {
            BuildRoom();
            _app.ShowMenu();
            var course = Courses().First(c => c.HasStudentModel);
            _app.StartModule(course.CreateUnitTest(1));
            var steps = Get<IReadOnlyList<LessonStep>>(_app, "_steps");
            int test = steps.ToList().FindIndex(s => s is ScoredQuizStep);
            Assert.GreaterOrEqual(test, 0);
            if (test > 0) { Wipe(); Call(_app, "GoTo", test); }
            Clean(true, "the unit test");
            Wipe();
            _app.ShowMenu();
            Clean(false, "after the test");

            Wipe();
            _app.StartModule(course.CreateChallenge());
            Clean(false, "the exam's rules");
            Call(Get<IReadOnlyList<LessonStep>>(_app, "_steps")[0], "Begin");
            Call(_app, "Update");
            Clean(true, "the exam");
            Wipe();
            _app.StartModule(course.CreateSmartPractice());
            Assert.IsTrue(Get<IReadOnlyList<LessonStep>>(_app, "_steps").Any(s => s is SmartPracticeStep && s.IsTest), "smart practice");

            void Clean(bool clean, string when)
            {
                foreach (var (board, caption) in new[] { ("_near", "Previous page"), ("_far", "Two pages back") })
                {
                    Assert.AreEqual(clean ? "" : caption, Kept(board).caption, when);
                    if (clean) Assert.Less(Kept(board).written, 0.0001, when);
                }
            }
        }

        /// <summary>The picture shows buttons. Pulling the trigger on them must not do something in the lesson instead.</summary>
        [Test]
        public void AKeptPageTakesTheTrigger()
        {
            BuildRoom();
            _app.ShowMenu();
            _app.StartModule(ModuleCatalog.Modules[0]);
            Slide(1);
            Physics.SyncTransforms();
            foreach (var (target, taken) in new[] { (Board("_near").position, true), (Board("_far").position, true), (_ctx.Board.Root.position, false) })
            {
                var eye = new Vector3(0, 1.6f, 0);
                typeof(PlayerInput).GetProperty("TriggerDown").SetValue(_ctx.Input, true);
                _ctx.Input.TriggerConsumed = false;
                Point(new Ray(eye, (target - eye).normalized), true);
                WorldButton.Process(_ctx.Input);
                Assert.AreEqual(taken, _ctx.Input.TriggerConsumed, $"aiming at {target}");
            }
        }

        /// <summary>On its whole way, a board stays in front of the main one and clear of the board that makes room for it.</summary>
        [Test]
        public void SlidingBoardsDoNotCollide()
        {
            BuildRoom();
            _app.ShowMenu();
            _app.StartModule(ModuleCatalog.Modules[0]);
            Wipe();
            _app.ShowMenu();
            Transform near = Board("_near"), far = Board("_far");
            Vector2 size = _ctx.Board.FaceSize;
            float front = _ctx.Board.Root.localPosition.z, right = _ctx.Board.Root.localPosition.x + size.x / 2;
            for (int step = 0; step <= 50; step++)
            {
                float t = step / 50f;
                Slide(t);
                Assert.AreEqual(t >= 1, Get<Collider>(Get<object>(Pages, "_near"), "Collider").enabled, "the chalk lands on a board at rest, not on a passing one");
                foreach (float x in new[] { -0.5f, -0.25f, 0f, 0.25f, 0.5f })
                {
                    var p = _ctx.Stage.InverseTransformPoint(near.TransformPoint(new Vector3(x * size.x, 0, 0)));
                    if (p.x < right + 0.05f) Assert.Less(p.z, front - 0.05f, $"cuts into the main board at {t:F2}");
                    Assert.Greater(Outside(_ctx.Input.PlayArea, p), 0.4f, $"swings through the learner at {t:F2}");
                }
                if (far.localPosition.y - near.localPosition.y < size.y)
                {
                    float[] sides = Corners(far, size).Select(c => near.InverseTransformPoint(c).z).ToArray();
                    float[] across = Corners(far, size).Select(c => near.InverseTransformPoint(c).x).ToArray();
                    bool apart = sides.All(z => z > 0) || sides.All(z => z < 0) || across.Min() > size.x / 2 || across.Max() < -size.x / 2
                                 || Corners(near, size).Select(c => far.InverseTransformPoint(c).x).Max() < -size.x / 2
                                 || Corners(near, size).Select(c => far.InverseTransformPoint(c).z).All(z => z > 0)
                                 || Corners(near, size).Select(c => far.InverseTransformPoint(c).z).All(z => z < 0);
                    Assert.IsTrue(apart, $"the boards run into each other at {t:F2}");
                }
            }
        }

        /// <summary>The graph stands where the board was: it waits until the old page has slid past, and then all of it can be seen.</summary>
        [Test]
        public void TheGraphAndThePreviousPageStayApart()
        {
            BuildRoom();
            foreach (var at in new[] { Vector2.zero, new Vector2(0.6f, 0), new Vector2(2, 1), new Vector2(2, -2.6f), new Vector2(1.2f, 1), new Vector2(0, 1), new Vector2(-2.5f, 1), new Vector2(-2.5f, -2.6f) })
            {
                _ctx.Head.position = new Vector3(at.x, 1.6f, at.y);
                Wipe();
                _app.ShowMenu();
                _app.StartModule(new GraphingCalculatorModule());
                var space = Get<GraphSpace>(Get<IReadOnlyList<LessonStep>>(_app, "_steps")[0], "_space");
                var corners = Corners(space.Pivot, Vector2.one).SelectMany(c => new[] { c + space.Pivot.forward * 0.5f, c - space.Pivot.forward * 0.5f }).ToList();
                for (int step = 0; step <= 50; step++)
                {
                    Slide(step / 50f);
                    if (!space.Root.gameObject.activeSelf) continue;
                    float left = Corners(Board("_near"), _ctx.Board.FaceSize).Min(c => c.x);
                    Assert.Greater(left, corners.Max(c => c.x), $"the page cuts through the graph at {step / 50f:F2}, opened from {at}");
                }
                Assert.IsTrue(space.Root.gameObject.activeSelf, "the graph appears");
                Physics.SyncTransforms();
                foreach (var c in corners)
                    Assert.IsFalse(Physics.Linecast(_ctx.Head.position, c, out var hit) && hit.collider.transform.IsChildOf(Pages.transform), $"the previous page hides the graph from {at}");
            }
        }

        private static IEnumerable<Vector3> Corners(Transform board, Vector2 size) =>
            new[] { -0.5f, 0.5f }.SelectMany(x => new[] { -0.5f, 0.5f }.Select(y => board.TransformPoint(new Vector3(x * size.x, y * size.y, 0))));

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
            var at = eye.transform.position - line.transform.position;   // the mesh is turned like the line, but not moved to its place
            var v = mesh.vertices; var t = mesh.triangles;
            double facing = 0, all = 0;
            for (int i = 0; i < t.Length; i += 3)
            {
                var a = v[t[i]];
                float area = Vector3.Dot(Vector3.Cross(v[t[i + 1]] - a, v[t[i + 2]] - a), (at - a).normalized);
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
            foreach (var unit in Courses().SelectMany(c => c.Content.Units).Concat(AllTopics.Select(t => t.Unit)).Distinct())
                foreach (var q in unit.AllQuestions.Where(q => q.IsTyped))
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
            Assert.Greater(count, 1000);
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
            private readonly MasteryCourse _real;
            public CourseCopy(MasteryCourse real)
                : base(Get<Course>(real, "_course"), Get<IReadOnlyDictionary<(int, int), Func<LessonStep[]>>>(real, "_activities"), new MemoryProgressStore())
            {
                Content = Get<Course>(real, "_course");
                Progress.UnlockAll = true;
                _real = real;
            }
            public override string Tagline => "";
            public override string ChallengeName => _real.ChallengeName;
            public override int ExamQuestionsPerUnit => _real.ExamQuestionsPerUnit;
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

        private const BindingFlags Hidden = BindingFlags.Instance | BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public;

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
