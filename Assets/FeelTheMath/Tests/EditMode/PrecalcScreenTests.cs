using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using FeelTheMath.Core;
using FeelTheMath.Learning.Graphing;
using FeelTheMath.Learning.Precalc;
using FeelTheMath.Lessons.Graphing;
using FeelTheMath.Lessons.Precalc;
using NUnit.Framework;
using UnityEngine;

namespace FeelTheMath.Tests
{
    /// <summary>The Pre-calculus steps, and the two trips out of the lecture hall: the slope ride and Graph world.</summary>
    public partial class ScreenTests
    {
        private const float Frame = 1 / 60f;

        [Test]
        public void TheMenuOpensAtTheCourseYouAreIn()
        {
            BuildRoom();
            var courses = Courses().ToList<ICourse>();
            foreach (var c in courses) c.Progress.UnlockAll = false;
            int Opens() => (int)typeof(FeelTheMathApp).GetMethod("CourseInUse", Hidden).Invoke(null, new object[] { courses });
            Assert.AreEqual("precalc", courses[Opens()].Id, "a first visit");
            courses.Single(c => c.Id == "calc1").Progress.MarkStarted(1);
            Assert.AreEqual("calc1", courses[Opens()].Id);
            courses.Single(c => c.Id == "precalc").Progress.RecordUnitTest(1, 10, 10);
            Assert.AreEqual("calc1", courses[Opens()].Id, "the furthest one");
        }

        // ------------------------------------------------------------------ trips

        /// <summary>The room, with the learner's head on a rig as in the app: off the middle, looking a little aside.</summary>
        private Transform BuildRoomWithRig()
        {
            BuildRoom();
            var rig = new GameObject("Rig").transform;
            _ctx.Head.SetParent(rig, true);
            var material = _ctx.Palette.Unlit(Color.white);
            _ctx.Input.Init(_ctx.Head, material, material, material);
            rig.SetPositionAndRotation(new Vector3(0.7f, 0, -0.4f), Quaternion.Euler(0, 20, 0));
            return rig;
        }

        private bool RoomShows => _ctx.Stage.GetComponentInChildren<RoomLights>() != null;

        private string[] WhatShows() => _ctx.Stage.GetComponentsInChildren<Transform>(true).Where(t => t.gameObject.activeSelf).Select(t => t.name).ToArray();

        /// <summary>A sign out there: you see all of it when you look straight ahead, and it is turned to your eyes.</summary>
        private void InViewAndFacingYou(Transform sign, string at)
        {
            InTheWindow(sign, at);
            Assert.Less(Vector3.Angle(sign.position - _ctx.Head.position, sign.forward), 20, "turned away: " + at);
        }

        /// <summary>The emulator shows 40 degrees to each side of straight ahead, seen from one eye. What you have to read or press there must all be inside.</summary>
        private void InTheWindow(Transform thing, string at)
        {
            float edge = Mathf.Tan(40 * Mathf.Deg2Rad);
            foreach (var corner in Boxes(thing))
            foreach (var eye in Eyes)
            {
                Vector3 p = _ctx.Head.InverseTransformPoint(corner) - eye;
                Assert.Greater(p.z, 0.1f, "behind you: " + at);
                Assert.Less(Mathf.Abs(p.x / p.z), edge, "cut off at the side: " + at);
                Assert.Less(Mathf.Abs(p.y / p.z), edge, "cut off at the top or bottom: " + at);
            }
        }

        private static readonly Vector3[] Eyes = { new Vector3(-0.032f, 0, 0), new Vector3(0.032f, 0, 0) };

        /// <summary>The corners of everything solid or written that belongs to a thing.</summary>
        private static List<Vector3> Boxes(Transform thing) =>
            (from r in thing.GetComponentsInChildren<MeshRenderer>()
             let box = r.localBounds
             from x in new[] { box.min.x, box.max.x }
             from y in new[] { box.min.y, box.max.y }
             from z in new[] { box.min.z, box.max.z }
             select r.transform.TransformPoint(new Vector3(x, y, z))).ToList();

        private static void Near(Vector3 expected, Vector3 got, string what) => Assert.Less((got - expected).magnitude, 0.002f, $"{what}: {got}, not {expected}");

        [Test]
        public void HidingTheRoomLeavesOnlyTheLight()
        {
            var light = new GameObject("Directional Light").AddComponent<Light>();
            light.type = LightType.Directional;
            BuildRoom();
            Open(new GrapherStep());   // it hides the board itself, which must stay hidden afterwards
            Slide(1);
            var before = WhatShows();
            Assert.Greater(_ctx.Stage.GetComponentsInChildren<Renderer>().Length, 20);
            _ctx.ShowRoom(false);
            Assert.IsEmpty(_ctx.Stage.GetComponentsInChildren<Renderer>().Select(r => r.name));
            Assert.IsTrue(light.isActiveAndEnabled);
            _ctx.ShowRoom(true);
            CollectionAssert.AreEqual(before, WhatShows());
        }

        /// <summary>Each slope, ridden and watched, after each guess: the car carries you down, and you end where you began.</summary>
        [Test]
        public void TheRideCarriesYouDownAndBringsYouBack()
        {
            var rig = BuildRoomWithRig();
            var slopes = new[] { -0.5, 2, 0 };
            for (int guess = 0; guess < 3; guess++)
            foreach (bool watch in new[] { false, true })
            {
                var ride = Open(new RideTheSlopeStep());
                CheckReadout(ride);
                Call(ride, "Predict", guess);
                Set(ride, "_watch", watch);
                for (int s = 0; s < slopes.Length; s++)
                {
                    string at = $"slope {slopes[s]}, watching: {watch}, guess {guess}";
                    Vector3 place = _ctx.Head.position, look = _ctx.Head.forward;
                    var before = WhatShows();
                    Call(ride, "StartRide", s);
                    float high = float.MinValue, low = float.MaxValue;
                    var across = new List<float>();   // where the car is, from left to right, as you see it
                    for (int i = 0; i < 60 * 20 && ride.LocksNavigation; i++)
                    {
                        ride.Tick(_ctx, Frame);
                        Assert.AreNotEqual(_ctx.Input.Riding, RoomShows, at);
                        if (!_ctx.Input.Riding) continue;
                        high = Mathf.Max(high, rig.position.y); low = Mathf.Min(low, rig.position.y);
                        if (i % 20 != 0) continue;
                        var world = _ctx.StepRoot.Find("RideWorld");
                        var dash = world.GetComponentsInChildren<Transform>().Single(t => t.name == "Dashboard");
                        CheckSurface(at, "dashboard", dash, false);
                        InViewAndFacingYou(dash, at);
                        if (watch)
                        {
                            InTheWindow(world.Find("Car"), "the car: " + at);
                            foreach (var label in world.GetComponentsInChildren<TextMesh>()) InTheWindow(label.transform, $"\"{label.text}\", {at}");
                        }
                        across.Add(_ctx.Head.InverseTransformPoint(world.Find("Car").position).x);
                        if (slopes[s] == 0) continue;
                        double Number(string word) => double.Parse(world.GetComponentsInChildren<TextMesh>().Single(t => t.text.StartsWith(word + " ")).text.Split(' ')[1], CultureInfo.InvariantCulture);
                        Assert.AreEqual(slopes[s], Number("rise") / Number("run"), 0.05, "the triangle beside the track: " + at);
                    }
                    if (watch) Assert.AreEqual(-System.Math.Sign(slopes[s]), System.Math.Sign(System.Math.Round(across.Last() - across.First(), 2)), "a line with a positive slope rises to the right: " + at);
                    Assert.IsFalse(ride.LocksNavigation, "it ends by itself: " + at);
                    Assert.AreEqual(watch ? 0 : SlopeRide.Drop(slopes[s]), high - low, 0.01, at);
                    Near(place, _ctx.Head.position, at);
                    Near(look, _ctx.Head.forward, at);
                    Assert.AreEqual(before.Length, WhatShows().Length, "nothing of the ride is left: " + at);
                    CheckReadout(ride);
                }
                Assert.IsTrue(ride.Completed);
            }
            NoProblems();
        }

        [Test]
        public void BStopsTheRideAndLeavingItTidiesUp()
        {
            BuildRoomWithRig();
            var place = _ctx.Head.position;
            var ride = Open(new RideTheSlopeStep());
            Call(ride, "Predict", 1);
            Assert.IsFalse(ride.OnBackPressed(), "without a ride, B is Back");
            Call(ride, "StartRide", 1);
            for (int i = 0; i < 60 * 4; i++) ride.Tick(_ctx, Frame);
            Assert.IsTrue(_ctx.Input.Riding);
            Assert.IsTrue(ride.OnBackPressed());
            for (int i = 0; i < 60; i++) ride.Tick(_ctx, Frame);
            Assert.IsFalse(ride.LocksNavigation);
            Near(place, _ctx.Head.position, "after B");

            Call(ride, "StartRide", 1);
            for (int i = 0; i < 60 * 4; i++) ride.Tick(_ctx, Frame);
            ride.Exit(_ctx);
            Near(place, _ctx.Head.position, "after leaving the step");
            Assert.IsTrue(RoomShows);
            Assert.IsNull(_ctx.Head.Find("ComfortView"), "nothing stays in front of the eyes");
        }

        [TestCase("z = 4 - 0.4(x - 3)^2 - 0.3y^2")]
        [TestCase("z = 2cos(sqrt(x^2 + y^2))")]
        [TestCase("z = (x^2 - y^2)/5")]
        public void InsideAGraphYourFeetStayOnIt(string line)
        {
            var rig = BuildRoomWithRig();
            var step = Open(new GrapherStep("A graph", "", line));
            Slide(1);
            void Run(float seconds) { for (int i = 0; i < seconds * 60; i++) step.Tick(_ctx, Frame); }
            Run(0.1f);   // the graph appears once the old page is out of the way
            Vector3 place = _ctx.Head.position, look = _ctx.Head.forward;
            var before = WhatShows();

            Call(step, "StepInside");
            Run(1);
            var world = Get<GraphWorld>(step, "_world");
            Assert.IsFalse(RoomShows);
            Assert.IsTrue(step.OnNextPressed(), "A does not leave the lesson from in here");
            Assert.IsTrue(Get<AnswerPad>(step, "_pad").Locked, "keys walk instead of typing");
            Near(_ctx.Head.position - Vector3.up * 1.6f, rig.position + Vector3.ProjectOnPlane(_ctx.Head.position - rig.position, Vector3.up), "upright");
            OnTheGround("where you start");
            NothingCoversThePanel("where you start");

            // The emulator's W A S D keys move the head, not the rig. Two metres that way, the ground has another height.
            var from = world.Standing;
            for (int i = 0; i < 120; i++) { _ctx.Head.localPosition += new Vector3(0.012f, 0, 0.012f); step.Tick(_ctx, Frame); }
            Run(1);
            Assert.Greater(System.Math.Abs(world.Standing.x - from.x) + System.Math.Abs(world.Standing.y - from.y), 1);
            OnTheGround("after a walk");
            NothingCoversThePanel("after a walk");
            var arrow = Get<LineRenderer>(world, "_arrow");
            Assert.IsTrue(arrow.enabled, "it isn't flat here");
            Assert.AreEqual(5, arrow.positionCount, "the arrow has a head, so it shows which way is up");

            CheckSurface("inside the graph", "panel", _ctx.StepRoot.Find("GraphWorldPanel"), true);
            Physics.SyncTransforms();
            var eye = _ctx.Head.position;
            Point(new Ray(eye, (_ctx.Head.forward + Vector3.down * 2).normalized), true);   // near your feet: further on, the ground may fall away under the ray
            typeof(PlayerInput).GetProperty("TriggerDown").SetValue(_ctx.Input, true);
            step.Tick(_ctx, Frame);
            typeof(PlayerInput).GetProperty("TriggerDown").SetValue(_ctx.Input, false);
            Assert.IsTrue(world.NewestBall.HasValue, "the trigger drops a ball");
            Run(3);
            Assert.Less(world.NewestBall.Value.now, world.NewestBall.Value.start, "it rolls down");

            _ctx.StepRoot.Find("GraphWorldPanel").GetComponentsInChildren<WorldButton>().Single().OnPress();
            Run(1);
            Assert.IsFalse(world.Active);
            Assert.IsFalse(step.OnNextPressed());
            Assert.IsFalse(Get<AnswerPad>(step, "_pad").Locked);
            Near(place, _ctx.Head.position, "back at the board, not where the walk ended");
            Near(look, _ctx.Head.forward, "facing it");
            CollectionAssert.AreEqual(before, WhatShows());
            NoProblems();

            void OnTheGround(string when) => Assert.AreEqual(world.Standing.groundY, world.Standing.rigY, 0.03f, when);

            // On a steep hill the ground in front of you is as high as your chest.
            void NothingCoversThePanel(string when)
            {
                var panel = _ctx.StepRoot.Find("GraphWorldPanel");
                InViewAndFacingYou(panel, when);
                // The emulator shows what the right eye sees, but a click aims from the left one. It must hit, even a little to the left of the middle.
                var button = panel.GetComponentInChildren<WorldButton>().transform;
                Physics.SyncTransforms();
                foreach (float left in new[] { 0, 0.03f })
                    Assert.IsTrue(Physics.Raycast(_ctx.Head.TransformPoint(Eyes[0]), button.TransformPoint(Vector3.left * left / button.lossyScale.x) - _ctx.Head.TransformPoint(Eyes[1]), out var hit)
                                  && hit.transform == button, $"a click {left * 100:F0} cm left of the button's middle misses it: {when}");
                foreach (var spot in Corners(panel.GetComponentInChildren<WorldButton>().transform, Vector2.one).Append(panel.position))
                {
                    var (x, y, z) = Get<GraphSpace>(world, "_space").ToMath(spot);
                    Assert.Greater(z, Get<GraphEntry>(world, "_ground").Height(x, y), when);
                }
            }
        }

        [Test]
        public void EveryExampleSurfaceCanBeEntered()
        {
            BuildRoomWithRig();
            var examples = Get<(string label, string text)[]>(new GrapherStep(), "Examples").Where(e => e.text.StartsWith("z")).Append((label: "The hill", text: LessonGraphs.SecantHill3D[0])).ToList();
            Assert.Greater(examples.Count, 2);
            foreach (var (label, text) in examples)
            {
                var step = Open(new GrapherStep(label, "", text));
                Call(step, "StepInside");
                for (int i = 0; i < 60; i++) step.Tick(_ctx, Frame);
                Assert.IsFalse(RoomShows, label);
                step.Exit(_ctx);
                Assert.IsTrue(RoomShows, label);
            }
        }

        /// <summary>The ramp turns below the board: all of it in view, never in front of what is written there, and clear of the page that slides away.</summary>
        [Test]
        public void TheRampIsInViewBelowTheWriting()
        {
            BuildRoom();
            var board = _ctx.Board.Root;
            var slopes = new[] { (2, 1), (-1, 2), (0, 1), (-2, 1), (1, 1), (8, 1), (-8, 1), (3, 0) };
            foreach (var stand in new[] { Vector2.zero, new Vector2(0.3f, 0), new Vector2(-0.3f, 0), new Vector2(2, 1), new Vector2(0, 1), new Vector2(-2.5f, 1), new Vector2(2, -2.6f) })
            {
                _ctx.Head.position = new Vector3(stand.x, 1.65f, stand.y);   // as tall as in the emulator
                Pages.Turn("");
                var step = Open(new SlopeRampStep());
                var ramp = _ctx.StepRoot.Find("Ramp");
                Object.DestroyImmediate(ramp.Find("Post").gameObject);   // it goes down to the floor
                foreach (var (rise, run) in slopes)
                {
                    string at = $"slope {rise}/{run}, seen from {stand}";
                    Set(step, "_a", new Vector2Int(1, 0)); Set(step, "_b", new Vector2Int(1 + run, rise));
                    Call(step, "Refresh", _ctx);
                    _ctx.Board.Readout = step.Readout;
                    Call(step, "MoveBall", Frame);
                    var ends = Boxes(ramp);
                    if (stand.y == 0)
                    {
                        InTheWindow(ramp, at);
                        float writing = BoxOf(board, Get<TextMesh>(_ctx.Board, "_readout").GetComponent<MeshRenderer>()).yMin;
                        foreach (var eye in Eyes)
                        {
                            Vector3 from = board.InverseTransformPoint(_ctx.Head.TransformPoint(eye));
                            foreach (var end in ends.Select(board.InverseTransformPoint))
                                Assert.Less(Mathf.LerpUnclamped(from.y, end.y, from.z / (from.z - end.z)), writing, "in front of the readout: " + at);
                        }
                    }
                    for (int i = 0; i <= 50; i++)
                    {
                        Slide(i / 50f);
                        foreach (var p in ends.Select(Board("_near").InverseTransformPoint))
                            Assert.IsTrue(p.z < -0.05f || Mathf.Abs(p.x) > _ctx.Board.FaceSize.x / 2 + 0.05f, $"the old page passes through it at {i / 50f:F2}: {at}");
                    }
                }
            }
        }

        // ------------------------------------------------------------------ the steps on the board

        private static void Finish(LessonStep step) => typeof(LessonStep).GetProperty("Completed").SetValue(step, true);

        /// <summary>Handles and sliders at both ends and in between, before and after the step is done. Labels that ride along a line may cross the axis numbers.</summary>
        [Test]
        public void TextStaysOnTheBoardWhileTheLinesMove()
        {
            BuildRoom();
            foreach (bool done in new[] { false, true })
            {
                var ramp = Open(new SlopeRampStep());
                if (done) Finish(ramp);
                var ends = from x in new[] { -1, 3, 7 } from y in new[] { -1, 3, 7 } select new Vector2Int(x, y);
                foreach (var a in ends)
                foreach (var b in ends.Where(b => b != a))
                {
                    Set(ramp, "_a", a); Set(ramp, "_b", b);
                    Call(ramp, "Refresh", _ctx);
                    Check($"ramp from {a} to {b}, done: {done}", overlaps: false);
                }

                var line = Open(new LineMatchStep());
                if (done) Finish(line);
                for (int round = 0; round < 3; round++)
                foreach (float m in new[] { -3, -0.5f, 0, 1.5f, 2, 3 })
                foreach (float b in new[] { -4f, 0, 1, 3, 4 })
                {
                    Set(line, "_round", round); Set(line, "_m", m); Set(line, "_b", b); Set(line, "_matchedAt", -1f);
                    Call(line, "Refresh", _ctx);
                    CheckReadout(line);
                }

                var secant = Open(new SecantStep(squeeze: false));
                if (done) Finish(secant);
                foreach (double p in new[] { 0.0, 1, 3, 6 })
                foreach (double q in new[] { 0.05, 2.5, 3.05, 5.95 })
                {
                    Set(secant, "_p", p); Set(secant, "_q", q);
                    Call(secant, "Refresh", _ctx);
                    _ctx.Board.Readout = secant.Readout;
                    Check($"secant from {p} to {q}, done: {done}", overlaps: false);
                }
            }
            NoProblems();
        }

        /// <summary>Dragging past the answer doesn't count: the line and the ramp have to stay there for a moment.</summary>
        [Test]
        public void AnAnswerCountsWhenItStays()
        {
            BuildRoom();
            var line = Open(new LineMatchStep());
            var (p, q) = Get<(Vector2, Vector2)[]>(line, "Rounds")[0];
            float m = (q.y - p.y) / (q.x - p.x), b = p.y - m * p.x;
            Line(m, 0.5f); Line(m + 0.5f, 2);
            Assert.AreEqual(0, Get<int>(line, "_round"));
            Line(m, 2);
            Assert.AreEqual(1, Get<int>(line, "_round"));

            var ramp = Open(new SlopeRampStep());
            Ramp(2, 0.5f); Ramp(3, 2);
            Assert.AreEqual(0, Get<int>(ramp, "_target"));
            Ramp(2, 2);
            Assert.AreEqual(1, Get<int>(ramp, "_target"));

            void Line(float slope, float seconds)
            {
                Set(line, "_m", slope); Set(line, "_b", b);
                for (int i = 0; i < seconds * 60; i++) { Call(line, "Refresh", _ctx); _ctx.Time += Frame; }
            }
            void Ramp(int slope, float seconds)
            {
                Set(ramp, "_a", new Vector2Int(0, 0)); Set(ramp, "_b", new Vector2Int(1, slope));
                for (int i = 0; i < seconds * 60; i++) { Call(ramp, "Refresh", _ctx); Call(ramp, "CheckTarget", _ctx); _ctx.Time += Frame; }
            }
        }

        /// <summary>Its button says "Retake (new questions)".</summary>
        [Test]
        public void ARetakenExamHasNewQuestions()
        {
            BuildRoom();
            foreach (var course in Courses())
            {
                var rng = new System.Random(1);
                var first = course.Content.DrawExam(rng, course.ExamQuestionsPerUnit);
                var again = course.Content.DrawExam(rng, course.ExamQuestionsPerUnit, first);
                foreach (var unit in course.Content.Units)
                    Assert.GreaterOrEqual(again.Count(q => q.Unit == unit.Number && !first.Contains(q)), 2, $"{course.Title}, unit {unit.Number}");
            }
        }

        /// <summary>The emulator has no thumbstick, so the pointer alone must bring Q close enough.</summary>
        [Test]
        public void PointingAloneSqueezesTheGap()
        {
            BuildRoom();
            var step = Open(new SecantStep(squeeze: true));
            var plot = Get<Plot2D>(step, "_plot");
            for (double x = 3.5; x > 1.4; x -= 0.05) Hold(x);
            Assert.IsFalse(step.Completed, "a quick drag is not enough");
            for (int i = 0; i < 60 * 5; i++) Hold(1.5);
            Assert.IsTrue(step.Completed);
            Assert.Greater(Get<double>(step, "_q"), Get<double>(step, "_p"), "Q never arrives");
            Assert.AreEqual(5, Get<List<(double, double)>>(step, "_log").Count, "every gap is in the table");
            Assert.Less(Get<LineRenderer>(step, "_tangent").GetPosition(0).z, Get<LineRenderer>(step, "_secant").GetPosition(0).z, "the tangent shows, over the secant");
            _ctx.Board.Readout = step.Readout;
            Check("squeezed", overlaps: false);
            NoProblems();

            void Hold(double x)
            {
                var eye = _ctx.Head.position;
                Point(new Ray(eye, (plot.World(x, 3) - eye).normalized), true);
                step.Tick(_ctx, Frame);
            }
        }

        [TestCase(true)]
        [TestCase(false)]
        public void WalkingTheGraphIsMarked(bool follow)
        {
            BuildRoom();
            var step = Open(new WalkTheGraphStep());
            double start = Get<double>(step, "_startDistance");
            float board = _ctx.Board.Root.position.z;
            typeof(PlayerInput).GetProperty("TriggerDown").SetValue(_ctx.Input, true);
            for (int i = 0; i < 60 * 13; i++)
            {
                double time = i * Frame - 3;
                if (follow) _ctx.Head.position = new Vector3(0, 1.6f, board - (float)WalkTheGraphMath.Target(start, System.Math.Max(0, time)));
                step.Tick(_ctx, Frame);
                typeof(PlayerInput).GetProperty("TriggerDown").SetValue(_ctx.Input, false);
                _ctx.Time += Frame;
                if (i % 60 != 0) continue;
                CheckReadout(step);
                if (time > 0.5) Assert.Greater(ShareFacing(Get<LineRenderer>(step, "_trace"), _ctx.Head.GetComponent<Camera>()), 0.9, $"your line shows after {time:0} s");
            }
            Assert.AreEqual(follow, step.Completed);
            CheckReadout(step);
            NoProblems();
        }
    }
}
