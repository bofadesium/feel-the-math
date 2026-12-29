using System;
using System.Collections.Generic;
using System.Linq;
using FeelTheMath.Core;
using FeelTheMath.Learning;
using FeelTheMath.Lessons.Teaching;
using NUnit.Framework;
using UnityEngine;

namespace FeelTheMath.Tests
{
    /// <summary>The lesson where the learner explains a concept to a class: driven through its buttons, with the real models.</summary>
    public partial class ScreenTests
    {
        private static ExplainConcept Concept(string id) => Explainer.Model.Concept(id);

        /// <summary>Opens a concept in the app, with the student model in memory only: nothing is read from or saved to this PC.</summary>
        private TeachStep Teach(string id)
        {
            var steps = OpenModule();
            int i = steps.FindIndex(s => s is TeachStep t && t.Title == Concept(id).Title);
            Wipe();
            Call(_app, "GoTo", i);
            return (TeachStep)steps[i];
        }

        private List<LessonStep> OpenModule()
        {
            Wipe();
            _app.StartModule(ModuleCatalog.Modules.Single(m => m is TeachModule));
            return Get<IReadOnlyList<LessonStep>>(_app, "_steps").ToList();
        }

        /// <summary>A student model that forgets everything after the test.</summary>
        private static void ForgetfulTutor(Action test)
        {
            var saved = PlayerPrefs.GetString("FeelTheMath.calc1.answers", "");
            var loaded = typeof(Tutor).GetField("_loaded", Hidden);
            var learner = typeof(Tutor).GetField("_learner", Hidden);
            try
            {
                loaded.SetValue(null, true);
                learner.SetValue(null, new Learner(new StudentModel(Resources.Load<TextAsset>(Tutor.ModelResource).text)));
                test();
            }
            finally
            {
                loaded.SetValue(null, false);
                learner.SetValue(null, null);
                PlayerPrefs.SetString("FeelTheMath.calc1.answers", saved);
                PlayerPrefs.Save();
            }
        }

        private void PressButton(string label) =>
            _ctx.Stage.GetComponentsInChildren<WorldButton>().Single(b => b.Label == label && b.Interactable).OnPress();

        /// <summary>Types with the lectern's own keys.</summary>
        private void Type(string text)
        {
            PressButton("Keyboard");
            foreach (char ch in text)
            {
                string key = ch == ' ' ? "Space" : ch.ToString();
                // "a" is also a suggested word; the letter keys come first.
                _ctx.Stage.GetComponentsInChildren<WorldButton>().First(b => b.Label == key && b.Interactable).OnPress();
            }
        }

        /// <summary>Runs the lesson for a while; the model listens on another thread.</summary>
        private void Wait(LessonStep step, float seconds)
        {
            for (float t = 0; t < seconds; t += 0.05f)
            {
                _ctx.Time += 0.05f;
                step.Tick(_ctx, 0.05f);
                System.Threading.Thread.Sleep(2);
            }
        }

        /// <summary>The same until something has happened. How long the model takes to read depends on the PC.</summary>
        private void WaitFor(LessonStep step, Func<bool> done, string what)
        {
            for (int i = 0; i < 500 && !done(); i++) Wait(step, 0.05f);
            Assert.IsTrue(done(), what);
        }

        private string Bubble => string.Join(" ", _ctx.StepRoot.GetComponentsInChildren<Transform>().Where(t => t.name == "Speech bubble").SelectMany(t => t.GetComponentsInChildren<TextMesh>()).Select(t => t.text.Replace("\n", " ")));

        private List<string> Lines(string under) => Lines(_ctx.StepRoot.Find(under));
        private static List<string> Lines(Transform under) => under.GetComponentsInChildren<TextMesh>().Select(t => t.text.Replace("\n", " ")).ToList();

        private static string[] Recorded => Tutor.Learner.Answers.Select(a => $"{a.QuestionId.Split('.').Last()} {(a.Correct ? 1 : 0)} {a.Kind}{(a.IsChoice ? " picked" : "")}").ToArray();

        [Test]
        public void ALearnerSpeaksToTheClass() => ForgetfulTutor(() =>
        {
            BuildRoom();
            var step = Teach("derivative");
            var ear = new LongSpeechTests.Scripted();
            Set(step, "_speech", new LongSpeech(ear));
            var talk = Get<Explanation>(step, "_talk");
            PressButton("Speak");
            Wait(step, 0.2f);
            Assert.IsTrue(Lines("Console").Any(t => t.StartsWith("Listening")));
            ear.Partial("um");
            Wait(step, 0.1f);
            PressButton("I'm done");
            ear.Hears("um");
            WaitFor(step, () => ear.Starts == 2, "too short: the microphone stays open");
            Assert.IsTrue(Lines("Console").Contains("Say a little more first."));

            // The recognizer hands in the last words after the button was pressed.
            ear.Partial("it is what your speedometer reads");
            Wait(step, 0.1f);
            PressButton("I'm done");
            Assert.IsNull(talk.Asked, "not yet");
            ear.Hears("it is what your speedometer reads at one exact instant and it is how steep the curve is at that point");
            WaitFor(step, () => talk.Asked != null, "the class asks");
            Assert.AreEqual("shrink", talk.Asked.Info.Id);
            CollectionAssert.AreEqual(new[] { "instant 1 Explain", "slope 1 Explain" }, Recorded);

            // Stopping in the middle of an answer still counts what was said.
            PressButton("Speak");
            ear.Partial("you measure over a smaller and smaller bit of time");
            Wait(step, 0.1f);
            PressButton("End here");
            ear.Hears("you measure the distance over a smaller and smaller bit of time");
            WaitFor(step, () => Lines(_ctx.Board.Content).Contains("What came across"), "the results");
            CollectionAssert.AreEqual(new[] { "instant 1 Explain", "slope 1 Explain", "shrink 1 Explain" }, Recorded);
            Assert.AreEqual("", Bubble);
            Assert.IsFalse(step.Completed, "one idea is missing");
            NoProblems();
        });

        [Test]
        public void TheMicrophoneOpensOnlyOnTheSpeakingPage() => ForgetfulTutor(() =>
        {
            BuildRoom();
            foreach (string page in new[] { "Ready sentences", "Keyboard" })
            {
                var step = Teach("derivative");
                var ear = new LongSpeechTests.Scripted();
                Set(step, "_speech", new LongSpeech(ear));
                PressButton("Speak");
                ear.Partial("um");
                Wait(step, 0.1f);
                PressButton(page);
                PressButton("I'm done");
                ear.Hears("um");
                WaitFor(step, () => Lines("Console").Contains("Say a little more first."), "that was too short");
                Wait(step, 1);
                Assert.AreEqual(1, ear.Starts, $"nobody pressed Speak again ({page})");
            }
            NoProblems();
        });

        /// <summary>"It isn't the average, it's..." names a mix-up without having it, however the lesson ends.</summary>
        [Test]
        public void AMixUpNamedToRejectItIsNone() => ForgetfulTutor(() =>
        {
            BuildRoom();
            foreach (bool finishFirst in new[] { false, true })
            {
                var step = Teach("limit");
                var talk = Get<Explanation>(step, "_talk");
                Set(step, "_text", "it is not true that a limit is simply the value you get when you plug the number in. " + string.Join(" ", talk.Ideas.Select(p => p.Info.Card)));
                PressButton("Keyboard");
                Wait(step, 0.1f);
                if (finishFirst) PressButton("I'm done");
                PressButton("End here");
                Assert.IsTrue(step.Completed, "four ideas and no mix-up");
                Assert.IsFalse(Lines(_ctx.Board.Content).Any(t => t.StartsWith("Mix-up")));
            }
            NoProblems();
        });

        /// <summary>The space bar is B in the PICO Emulator, and people press it while they type.</summary>
        [Test]
        public void BKeepsTheExplanation() => ForgetfulTutor(() =>
        {
            BuildRoom();
            var step = Teach("derivative");
            Assert.IsFalse(step.OnBackPressed(), "nothing said yet: B is Back");
            Type("it is how steep the curve is");
            Assert.IsTrue(step.OnBackPressed());
            Assert.IsTrue(Lines("Console").Contains("To leave, press End here."));
            Wait(step, 1);
            Assert.IsTrue(Lines("Console").Contains("To leave, press End here."), "it stays long enough to read");
            Assert.AreEqual("it is how steep the curve is", Get<string>(step, "_text").TrimEnd());
            PressButton("I'm done");
            Assert.IsTrue(step.OnBackPressed(), "a student is waiting for an answer");
            PressButton("Back to the source");
            Assert.IsTrue(step.OnBackPressed(), "from the source, B leads back to the class");
            Assert.AreEqual("Question", Get<object>(step, "_part").ToString());
            PressButton("End here");
            Assert.IsFalse(step.OnBackPressed(), "with the results on the board, B is Back");
            NoProblems();
        });

        /// <summary>At the source the lectern stands behind the learner. Whoever turns round to it and stops there sees the results in front of them.</summary>
        [Test]
        public void TheResultsAreWhereTheLearnerLooks() => ForgetfulTutor(() =>
        {
            BuildRoom();
            var step = Teach("derivative");
            var head = _ctx.Head.rotation;
            try
            {
                PressButton("Ready sentences");
                PressButton(Concept("derivative").Point("slope").Card);
                PressButton("I'm done");
                PressButton("Back to the source");
                _ctx.Head.rotation = Quaternion.Euler(0, 180, 0) * head;
                PressButton("End here");
                Vector3 board = Vector3.ProjectOnPlane(_ctx.Board.Content.position - _ctx.Head.position, Vector3.up), ahead = Vector3.ProjectOnPlane(_ctx.Head.forward, Vector3.up);
                Assert.That(Vector3.Angle(board, ahead), Is.LessThan(20));
            }
            finally { _ctx.Head.rotation = head; }
            NoProblems();
        });

        [Test]
        public void TheLastSpokenWordsAreKept() => ForgetfulTutor(() =>
        {
            BuildRoom();
            var step = Teach("derivative");
            var ear = new LongSpeechTests.Scripted();
            Set(step, "_speech", new LongSpeech(ear));
            string Text() => Get<string>(step, "_text");

            // The recognizer is a little behind when the button is pressed.
            PressButton("Speak");
            ear.Partial("it is how steep");
            Wait(step, 0.1f);
            PressButton("Stop");
            ear.Hears("it is how steep the curve is");
            Wait(step, 0.1f);
            Assert.AreEqual("it is how steep the curve is", Text());

            // The same on the way to the keyboard, where a new word starts after the spoken ones.
            PressButton("Speak");
            ear.Partial("at");
            Wait(step, 0.1f);
            PressButton("Keyboard");
            ear.Hears("at one");
            Wait(step, 0.1f);
            Type("point");
            Assert.AreEqual("it is how steep the curve is at one point", Text().TrimEnd());
            Assert.AreEqual(2, ear.Starts, "nobody opened the microphone again");

            // "I'm done" waits for them, and says so on the keyboard page, too, but no longer than it has to.
            var talk = Get<Explanation>(step, "_talk");
            PressButton("Clear");
            PressButton("Speak");
            ear.Partial("so");
            Wait(step, 0.1f);
            PressButton("Keyboard");
            PressButton("I'm done");
            Assert.IsTrue(Lines("Console").Contains("One moment..."));
            Type("a");
            Assert.IsFalse(Lines("Console").Contains("One moment..."), "they went on typing");
            Set(step, "_text", "it is how steep the curve is at one point");
            PressButton("Speak");
            ear.Partial("where");
            Wait(step, 0.1f);
            PressButton("Keyboard");
            PressButton("I'm done");
            Assert.IsTrue(Lines("Console").Contains("One moment..."));
            Assert.IsFalse(talk.Started);
            ear.Hears("where you are");
            WaitFor(step, () => talk.Started, "then the class reacts");
            Assert.AreEqual("instant", talk.Asked.Info.Id, "the first idea that is missing");
            NoProblems();
        });

        [Test]
        public void StoppingBeforeExplainingAnythingIsNoGap() => ForgetfulTutor(() =>
        {
            BuildRoom();
            var step = Teach("derivative");
            Set(step, "_text", ". .");
            PressButton("End here");
            CollectionAssert.IsEmpty(Recorded, "a full stop is no explanation");
            Assert.IsFalse(step.Completed);
            var board = Lines(_ctx.Board.Content);
            CollectionAssert.Contains(board, "Explain it first.");
            CollectionAssert.DoesNotContain(board, "still missing");
            Check("results without an explanation");
            PressButton("Teach it now");
            StringAssert.Contains("What is a derivative?", Bubble);
            NoProblems();
        });

        [Test]
        public void WordsAndReadySentencesCountTogether() => ForgetfulTutor(() =>
        {
            BuildRoom();
            var step = Teach("derivative");
            var talk = Get<Explanation>(step, "_talk");
            Type("it is what your speedometer reads at one exact instant");
            PressButton("Ready sentences");
            PressButton(Concept("derivative").Point("slope").Card);
            PressButton("I'm done");
            CollectionAssert.AreEqual(new[] { "instant 1 Explain", "slope 1 Explain picked" }, Recorded);

            // The class gives up on a question after three answers it can't follow, and says so.
            for (int i = 0; i < Explanation.MaxTries; i++)
            {
                Assert.AreEqual("shrink", talk.Asked.Info.Id);
                Type("my cat likes to sleep on the sofa");
                PressButton("Answer");
            }
            Assert.AreEqual("settle", talk.Asked.Info.Id);
            StringAssert.StartsWith("Let me ask something else.", Bubble);
            Check("the class moves on");

            // At the source, touching the lectern is as good as pressing the button on the board.
            PressButton("Back to the source");
            Assert.That(Mathf.DeltaAngle(_ctx.Stage.eulerAngles.y, 0), Is.EqualTo(0).Within(0.1f));
            Type("those speeds get closer and closer to one number");
            Assert.That(Mathf.DeltaAngle(_ctx.Stage.eulerAngles.y, 180), Is.EqualTo(0).Within(0.1f), "facing the class again");
            PressButton("Answer");
            Assert.IsNull(talk.Asked);
            Assert.IsFalse(talk.Complete);
            Check("thanks, with a gap left");
            PressButton("See how you did >");
            Assert.IsFalse(step.Completed);
            Check("results with a gap");
            NoProblems();
        });

        [Test]
        public void ALearnerTeachesTheDerivative() => ForgetfulTutor(() =>
        {
            BuildRoom();
            var step = Teach("derivative");
            Check("the class waits");
            StringAssert.Contains("What is a derivative?", Bubble);
            Assert.That(Mathf.DeltaAngle(_ctx.Stage.eulerAngles.y, 180), Is.EqualTo(0).Within(0.1f), "the learner faces the class");

            Type("it is what your speedometer reads at one exact instant");
            Wait(step, 1.5f);
            Check("typing");
            var words = Lines("Console");
            Assert.IsTrue(words.Any(w => w.Contains("The class got 1 of 4 ideas")), string.Join(" | ", words));
            PressButton("I'm done");
            Assert.IsFalse(step.Completed);
            var talk = Get<Explanation>(step, "_talk");
            Assert.AreEqual("slope", talk.Asked.Info.Id, "the first idea that is missing");
            StringAssert.Contains(talk.Asked.Info.Ask, Bubble);
            Check("a student asks");

            // Go back to the source for the first gap, then explain it.
            PressButton("Back to the source");
            Assert.That(Mathf.DeltaAngle(_ctx.Stage.eulerAngles.y, 0), Is.EqualTo(0).Within(0.1f), "the learner faces the board");
            Wait(step, 1);
            Check("back at the source");
            PressButton("Explain it again >");
            Type("it is how steep the curve is at that point");
            Wait(step, 1);
            PressButton("Answer");
            Assert.AreEqual(IdeaState.AfterReview, talk.Ideas.Single(p => p.Info.Id == "slope").State);

            // Two more questions, one answered badly first.
            Assert.AreEqual("shrink", talk.Asked.Info.Id);
            int before = Recorded.Length;
            Type("okay");
            PressButton("Answer");
            Assert.IsTrue(Lines("Console").Contains("Say why, too."), "that gives no reason");
            Assert.AreEqual(before, Recorded.Length, "so it doesn't count yet");
            PressButton("Clear");
            Type("i have no idea sorry");
            PressButton("Answer");
            Assert.AreEqual("shrink", talk.Asked.Info.Id, "that was no answer");
            StringAssert.StartsWith("Hmm", Bubble);
            Check("not an answer");
            Type("you measure the distance over a smaller and smaller bit of time");
            PressButton("Answer");
            Assert.AreEqual("settle", talk.Asked.Info.Id);
            Type("those speeds get closer and closer to one number");
            PressButton("Answer");
            Assert.IsNull(talk.Asked);
            Assert.IsTrue(talk.Complete);
            Check("no more questions");
            PressButton("See how you did >");
            Assert.IsTrue(step.Completed);
            Assert.That(Mathf.DeltaAngle(_ctx.Stage.eulerAngles.y, 0), Is.EqualTo(0).Within(0.1f), "the results are on the board");
            Check("the results");
            Assert.AreEqual(new[] { "instant 1 Explain", "slope 0 Explain", "slope 1 ExplainAgain", "shrink 0 Explain", "shrink 1 ExplainAgain", "settle 1 Explain" },
                Tutor.Learner.Answers.Select(a => $"{a.QuestionId.Split('.').Last()} {(a.Correct ? 1 : 0)} {a.Kind}").ToArray());
            NoProblems();
        });

        [Test]
        public void TheListSuggestsWhereToStart() => ForgetfulTutor(() =>
        {
            BuildRoom();
            var steps = OpenModule();
            var concepts = Explainer.Model.Concepts;
            string Suggested() => _ctx.Stage.GetComponentsInChildren<WorldButton>().Single(b => b.Ready && concepts.Any(c => c.Title == b.Label)).Label;
            CheckReadout(steps[0]);
            Assert.AreEqual(concepts[0].Title, Suggested(), "nothing tried yet");
            Assert.AreEqual(concepts.Count, Lines(_ctx.Board.Content).Count(t => t == "not tried yet"));

            // After one that went badly and one that went well, the bad one comes first.
            ExplainConcept weak = Concept("chain"), strong = Concept("limit");
            for (int i = 0; i < 10; i++)
                foreach (var c in new[] { weak, strong })
                    Tutor.Learner.Record(new AnswerRecord(c.SkillKey, $"{c.SkillKey}.q{i}", c == strong, false, 1_790_000_000 + 60 * i, AnswerSource.Practice));
            Wipe();
            Call(_app, "GoTo", 0);
            CheckReadout(steps[0]);
            Assert.AreEqual(weak.Title, Suggested());

            // Next opens it, and Back leads to the list again, wherever the concept stands in it.
            Wipe();
            Call(_app, "TryNext");
            Assert.AreEqual(weak.Title, steps[Get<int>(_app, "_index")].Title);
            Wipe();
            Call(_app, "TryBack");
            Assert.AreEqual(weak.Title, Suggested());
            Assert.That(Mathf.DeltaAngle(_ctx.Stage.eulerAngles.y, 0), Is.EqualTo(0).Within(0.1f), "the learner faces the board");
            NoProblems();
        });

        /// <summary>The fullest screens of every concept: each question over every student, all sentences picked, a long text, the source of every point, and the results.</summary>
        [Test, Timeout(600000)]
        public void TextStaysInPlaceInEveryClass() => ForgetfulTutor(() =>
        {
            BuildRoom();
            foreach (var concept in Explainer.Model.Concepts)
            {
                var step = Teach(concept.Id);
                var talk = Get<Explanation>(step, "_talk");
                var lectern = Get<Lectern>(step, "_lectern");
                foreach (var way in new[] { Lectern.Way.Keys, Lectern.Way.Speak })
                {
                    Call(step, "ChooseWay", way, false);
                    Set(step, "_text", string.Join(" ", concept.Points.Select(p => p.Card)) + " so the derivative is a limit of the function and the integral is an antiderivative");
                    Wait(step, 1);
                    foreach (var status in new[] { "Listening. Pauses are fine. Press Stop to fix something, or I'm done.", "Speech recognition isn't available on this device. Use the keyboard or the cards instead.", "Say a little more first." })
                    {
                        lectern.Status = status;
                        Check($"{concept.Id}, a long text ({way}), {status}");
                    }
                }
                PressButton("Ready sentences");
                foreach (var b in _ctx.StepRoot.Find("Console/Sentences").GetComponentsInChildren<WorldButton>()) b.OnPress();
                Check($"{concept.Id}, every sentence picked");
                PressButton("I'm done");
                Assert.AreEqual(2, talk.Mistakes.Count(), "both mistakes were said");
                foreach (var p in concept.Points)
                {
                    typeof(Explanation).GetProperty("Asked").SetValue(talk, talk.Points.Single(q => q.Info == p));
                    Call(step, "GoToSource");
                    for (int i = 0; i < 7; i++) { Wait(step, 2); Check($"{concept.Id}, the source for {p.Id} after {2 * i + 2} s"); }
                    Call(step, "BackToTheClass");
                    Check($"{concept.Id}, {p.Id} again");
                }
                Set(step, "_part", Enum.Parse(step.GetType().GetNestedType("Part", Hidden), "Question"));
                PressButton("End here");
                Check($"{concept.Id}, stopped early");
                Assert.IsFalse(step.Completed, "two mix-ups are left");
            }
            NoProblems();
        });
    }
}
