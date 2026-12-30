using System;
using System.Collections.Generic;
using System.Linq;
using FeelTheMath.Core;
using FeelTheMath.Learning;
using FeelTheMath.Learning.Story;
using FeelTheMath.Lessons.Story;
using FeelTheMath.Lessons.Teaching;
using NUnit.Framework;
using UnityEngine;

namespace FeelTheMath.Tests
{
    /// <summary>
    /// Story mode on the screen: every page keeps its text in place, and the whole way from the map to the next topic is
    /// played through its buttons. <see cref="BuildRoom"/> gives it a story of its own, so nothing on this PC is touched.
    /// </summary>
    public partial class ScreenTests
    {
        private static readonly StoryExam[] ThreeExams = { StoryExam.Choice, StoryExam.Short, StoryExam.Oral };
        private static StoryProgress Story => StoryMode.Progress;
        private static StoryCourse Of(string course) => StoryBook.Courses.Single(c => c.Id == course);
        private static IEnumerable<StoryTopic> AllTopics => StoryBook.Courses.SelectMany(c => c.Topics);

        private static void NewStory()
        {
            StoryMode.Progress = new StoryProgress(new MemoryProgressStore());
            StoryMode.Exams = new StoryExams(new System.Random(3));
        }

        private static void Pass(StoryTopic topic) { foreach (var e in ThreeExams) Story.Record(topic, e, 10, 10); }

        /// <summary>The page the app is showing.</summary>
        private LessonStep Page => Get<IReadOnlyList<LessonStep>>(_app, "_steps")[Get<int>(_app, "_index")];

        /// <summary>Goes to a page the way a button does, and lets it run for a moment.</summary>
        private void Go(Action way)
        {
            Wipe();
            way();
            Page.Tick(_ctx, 0.02f);
            Call(_app, "Update");
        }

        /// <summary>Presses a button that leads to another page.</summary>
        private void Press(string label)
        {
            var press = _ctx.Stage.GetComponentsInChildren<WorldButton>().Single(b => b.Label == label && b.Interactable).OnPress;
            Go(() => press());
        }
        private void Next() => Go(() => Call(_app, "TryNext"));
        private void Back() => Go(() => Call(_app, "TryBack"));

        private void See(string name, Action way)
        {
            Go(way);
            Check(name);
        }

        private bool Reads(string text) => Lines(_ctx.Board.Content).Any(l => l.Contains(text));

        // ------------------------------------------------------------------ text

        [Test, Timeout(600000)]
        public void TextStaysInPlaceOnEveryStoryPage()
        {
            BuildRoom();
            foreach (string when in new[] { "new", "begun", "nearly out of passes", "done" })
            {
                NewStory();
                foreach (var topic in AllTopics)
                {
                    if (when == "done" || when != "new" && topic.Number == 1) Pass(topic);
                    if (when == "new" || when == "done" || topic.Number != 2) continue;
                    Story.Record(topic, StoryExam.Choice, 10, 10);
                    for (int i = 0; i < (when == "begun" ? 1 : topic.Level.Passes); i++) Story.Record(topic, StoryExam.Short, 5, 10);
                    for (int s = 0; s <= topic.Unit.Sections.Count; s++) Story.MarkStudied(topic, s);
                }
                Story.Latest = when == "new" ? null : Of("em");
                See($"The map, {when}", StoryMode.ShowMap);
                PressIfThere("Start the story over");
                Check($"The map, {when}, before starting over");
                foreach (var course in StoryBook.Courses)
                {
                    See($"{course.Title}, {when}", () => StoryMode.Show(course));
                    foreach (var topic in course.Topics) See($"The desk of {topic.Key}, {when}", () => StoryMode.Show(topic));
                }
            }
            for (int i = 0; i < 3000; i++) Story.Clock.Study(1);
            foreach (var topic in AllTopics)
            {
                See($"The desk of {topic.Key}, time for a break", () => StoryMode.Show(topic));
                foreach (var exam in ThreeExams) See($"The rules of {topic.Key}, {exam}", () => StoryMode.Take(topic, exam));
            }
            NoProblems();
        }

        private void PressIfThere(string label)
        {
            if (_ctx.Stage.GetComponentsInChildren<WorldButton>().Any(b => b.Label == label && b.Interactable)) PressButton(label);
        }

        [Test, Timeout(600000)]
        public void TextStaysInPlaceInEveryStoryLesson()
        {
            BuildRoom();
            foreach (var topic in AllTopics)
            {
                Go(() => StoryMode.Study(topic));
                var pages = Get<IReadOnlyList<LessonStep>>(_app, "_steps");
                for (int i = 0; i < pages.Count; i++)
                {
                    if (i > 0) See($"{topic.Key}, page {i + 1}", () => Call(_app, "GoTo", i));
                    else Check($"{topic.Key}, page 1");
                }
            }
            NoProblems();
        }

        /// <summary>Every question that story mode can ask: in the lesson and in an exam, with its hint, a wrong answer, the right one, and in the review.</summary>
        [Test, Timeout(900000)]
        public void TextStaysInPlaceWithEveryStoryQuestion() => ForgetfulTutor(() =>
        {
            BuildRoom();
            foreach (var topic in AllTopics)
            {
                Story.Earn(1000);
                var words = topic.Talk.Terms.SelectMany((t, i) => new[] { true, false }.Select(find =>
                    StoryExams.AboutTerm(topic, t, find, topic.Talk.Terms.Where(o => o != t).OrderByDescending(o => (find ? o.Word : o.Meaning).Length).Take(3).ToArray()))).ToList();
                foreach (var q in topic.Unit.Sections.SelectMany(s => s.Practice).Concat(words))
                {
                    LessonStep Practise() => Open(new StoryPracticeStep(topic, 0, q, true));
                    var step = Practise();
                    Call(step, "BuyHint");
                    Check($"{q.Id}, practice with a hint");
                    if (q.IsTyped) Call(step, "Typed", "123456789"); else Call(step, "Picked", 1);
                    Check($"{q.Id}, practice after a wrong answer");
                    for (int i = 0; i < 2; i++) if (q.IsTyped) Call(step, "Typed", "123456789"); else Call(step, "Picked", 1);
                    Check($"{q.Id}, practice after three wrong answers");
                    step = Practise();
                    if (q.IsTyped) Call(step, "Typed", q.CorrectText); else Call(step, "Picked", 0);
                    Check($"{q.Id}, practice after the right answer");
                    Assert.IsTrue(step.Completed, q.Id);
                }
                var all = topic.Unit.Sections.SelectMany(s => s.Pool).Concat(topic.Unit.ExamPool).Concat(topic.Talk.Extra).Concat(words).ToList();
                foreach (var exam in new[] { StoryExam.Choice, StoryExam.Short })
                {
                    var questions = all.Where(q => q.IsTyped == (exam == StoryExam.Short)).ToList();
                    for (int from = 0; from < questions.Count; from += StoryRules.ExamQuestions)
                    {
                        var some = questions.Skip(from).Take(StoryRules.ExamQuestions).ToList();
                        var step = Open(new WrittenExamStep(topic, exam, some));
                        Call(step, "Begin");
                        for (int i = 0; i < some.Count; i++)
                        {
                            Call(step, "Go", i);
                            Call(step, "BuyHint");
                            if (!some[i].IsTyped) Call(step, "BuyHint");
                            step.Tick(_ctx, 0.02f);
                            Check($"{some[i].Id}, exam with hints");
                            if (some[i].IsTyped) Get<QuestionView>(step, "_view").Pad.SetText("123456789");
                            else Set(Get<System.Collections.IList>(step, "_items")[i], "Picked", 1);
                        }
                        Call(step, "Go", 0);
                        Call(step, "Grade");
                        Check($"{topic.Key}, {exam}, review of questions {from + 1} and on");
                        while (_ctx.Board.Content.GetComponentsInChildren<WorldButton>().Any(b => b.Label == "More >"))
                        {
                            Go2(() => PressButton("More >"));
                            Check($"{topic.Key}, {exam}, review of questions {from + 1} and on, next page");
                        }
                    }
                }
            }
            NoProblems();

            void Go2(Action press) { press(); }
        });

        /// <summary>Everything the class can ask in a verbal exam, with every hint, and the results of a silent learner and of one who knows it all.</summary>
        [Test, Timeout(900000)]
        public void TextStaysInPlaceInEveryVerbalExam()
        {
            BuildRoom();
            foreach (var topic in AllTopics)
            {
                Story.Earn(1000);
                var prompts = topic.Talk.Prompts.Concat(topic.Talk.Terms.Select(t => new OralPrompt(OralKind.Term, t.AsQuestion, t.Ideas.ToArray()))).ToList();
                if (Explainer.Model != null)
                    prompts.AddRange(Explainer.Model.Concepts.Where(c => c.SkillKey.StartsWith(topic.Key + ".", StringComparison.Ordinal)).Select(c => new TrainedPrompt(Explainer.Model, c)));
                foreach (bool silent in new[] { true, false })
                {
                    var step = Open(new VerbalExamStep(topic, prompts));
                    Call(step, "Begin");
                    var exam = Get<OralExam>(step, "_exam");
                    while (!exam.Finished)
                    {
                        string at = $"{topic.Key}, \"{exam.Question}\"";
                        step.Tick(_ctx, 0.02f);
                        if (silent)
                        {
                            Check(at);
                            Assert.LessOrEqual(Get<TextMesh>(Get<SpeechBubble>(step, "_bubble"), "_text").text.Count(c => c == '\n'), 2, "too long for the bubble: " + at);
                            Call(step, "BuyHint");
                            Check(at + ", with a hint");
                        }
                        Say(step, silent ? "" : string.Join(". ", exam.Prompt.Ideas.Select(i => i.Idea)));
                        if (!silent) Check(at + ", answered");
                        Call(step, "Answered");
                    }
                    Check($"{topic.Key}, thanks");
                    Call(step, "ShowResults");
                    Check($"{topic.Key}, results, silent: {silent}");
                    Assert.AreEqual(!silent, step.Completed, topic.Key);
                    while (_ctx.Board.Content.GetComponentsInChildren<WorldButton>().Any(b => b.Label == "More >"))
                    {
                        PressButton("More >");
                        Check($"{topic.Key}, more results, silent: {silent}");
                    }
                }
            }
            NoProblems();
        }

        /// <summary>Puts words into the learner's mouth.</summary>
        private static void Say(LessonStep exam, string text)
        {
            var words = Get<object>(exam, "_words");
            words.GetType().GetProperty("Text").SetValue(words, text);
            Call(words, "Refresh");
        }

        // ------------------------------------------------------------------ the way through the story

        [Test]
        public void BackAndNextLeadWhereTheyShould()
        {
            BuildRoom();
            _app.ShowMenu();
            Press("Story mode");
            Assert.IsInstanceOf<MapStep>(Page);
            Next();
            Assert.AreEqual("Pre-calculus", Page.Title, "a new story begins with the first course");
            Back();
            Press("Statistics");
            Assert.IsInstanceOf<CourseStep>(Page);
            Next();
            var topic = Of("stats").Topics[0];
            Assert.IsInstanceOf<TopicDeskStep>(Page);
            StringAssert.Contains(topic.Title, Page.Title);
            Next();
            Assert.AreEqual(topic.Unit.Sections[0].Title, Page.Title, "the first idea");
            Next();
            StringAssert.StartsWith("Practice", Page.Title);
            Back();
            Assert.AreEqual(topic.Unit.Sections[0].Title, Page.Title);
            Back();
            Assert.IsInstanceOf<TopicDeskStep>(Page);
            Back();
            Assert.IsInstanceOf<CourseStep>(Page);
            Back();
            Assert.IsInstanceOf<MapStep>(Page);
            Assert.AreEqual("Statistics", _ctx.Board.Content.GetComponentsInChildren<WorldButton>().Single(b => b.Ready).Label, "the course to go on with");
            Wipe();
            Call(_app, "TryBack");
            Assert.IsNull(Get<ILessonModule>(_app, "_module"), "the menu");
        }

        [Test]
        public void StudyingATopicFromTheFirstPageToTheExams() => ForgetfulTutor(() =>
        {
            BuildRoom();
            var topic = Of("precalc").Topics[1];
            Pass(Of("precalc").Topics[0]);
            Go(() => StoryMode.Show(topic));
            int before = Story.Credits, questions = 0;
            Next();
            for (int i = 0; i < 200 && !(Page is TopicDeskStep); i++)
            {
                var inner = Get<LessonStep>(Page, "_page");
                if (inner is StoryPracticeStep)
                {
                    var q = Get<Question>(inner, "_q");
                    if (q.IsTyped) Call(inner, "Typed", q.CorrectText); else Call(inner, "Picked", 0);
                    questions++;
                }
                Next();
            }
            Assert.IsInstanceOf<TopicDeskStep>(Page, "after the last page");
            Assert.AreEqual(topic.Unit.Sections.Sum(s => s.Practice.Count) + 4, questions);
            Assert.AreEqual(before + questions * StoryRules.CreditsPerAnswer, Story.Credits);
            for (int s = 0; s <= topic.Unit.Sections.Count; s++) Assert.IsTrue(Story.HasStudied(topic, s), $"section {s + 1}");
            Next();
            Assert.IsInstanceOf<WrittenExamStep>(Page, "with everything studied, Next opens the first exam");
        });

        [Test]
        public void ThreeExamsLeadToTheNextTopic() => ForgetfulTutor(() =>
        {
            BuildRoom();
            var topic = Of("calc1").Topics[0];
            Go(() => StoryMode.Show(Of("calc1")));
            Assert.IsFalse(_ctx.Board.Content.GetComponentsInChildren<WorldButton>().Single(b => b.Label.StartsWith("2. ")).Interactable, "topic 2 is closed");
            Go(() => StoryMode.Show(topic));

            Press("Multiple choice");
            Press("Begin");
            Answer(right: 7);
            PressButton("Hand in");
            Assert.IsTrue(Reads("70%") && Reads("Passed!"), "70 is enough on easy");
            Assert.IsTrue(Page.Completed);
            Press("Back to the topic >");
            Assert.IsTrue(Reads("passed with 70%"));

            Press("Short answers");
            Press("Begin");
            Answer(right: 6);
            PressButton("Hand in");
            Assert.IsTrue(Reads("60%") && Reads("Not yet.") && Reads("used up a pass"));
            Assert.IsFalse(Page.Completed);
            Assert.AreEqual(4, Story.PassesLeft(topic));
            var first = Asked();
            Press("Try again");
            Press("Begin");
            int pool = topic.Unit.Sections.SelectMany(s => s.Pool).Count(q => q.IsTyped) + topic.Unit.ExamPool.Count;
            Assert.AreEqual(Math.Max(0, 2 * StoryRules.ExamQuestions - pool), Asked().Intersect(first).Count(), $"other questions this time, as far as the {pool} go");
            Answer(right: 10);
            PressButton("Hand in");
            Assert.IsTrue(Reads("100%") && Reads("Every question right!"), string.Join("\n", Lines(_ctx.Board.Content).Where(l => l.Contains("Right:"))));
            Assert.IsFalse(Story.IsOpen(topic.Next));

            Go(() => StoryMode.Show(topic));
            Press("Verbal exam");
            Press("Begin");
            var exam = Get<OralExam>(Page, "_exam");
            while (!exam.Finished) { Say(Page, string.Join(". ", exam.Prompt.Ideas.Select(i => i.Idea))); Call(Page, "Answered"); }
            PressButton("See how you did >");
            Assert.IsTrue(Reads("100%") && Reads("topic 1 is done"));
            Assert.IsTrue(Story.IsPassed(topic) && Story.IsOpen(topic.Next));
            Assert.AreEqual(10 * (7 + 6 + 10 + exam.Total), Story.Credits, "ten credits for each right answer");
            Next();
            Assert.AreEqual($"Topic 2: {topic.Next.Title}", Page.Title);

            List<string> Asked() => Get<System.Collections.IList>(Page, "_items").Cast<object>().Select(i => Get<Question>(i, "Question").Id).ToList();
        });

        /// <summary>Answers a written exam through its board, some questions right and the others wrong.</summary>
        private void Answer(int right)
        {
            var items = Get<System.Collections.IList>(Page, "_items");
            for (int i = 0; i < items.Count; i++)
            {
                Call(Page, "Go", i);
                var q = Get<Question>(items[i], "Question");
                var view = Get<QuestionView>(Page, "_view");
                if (q.IsTyped) view.Pad.SetText(i < right ? System.Text.RegularExpressions.Regex.Replace(q.CorrectText, @"^.* \((-?inf|DNE)\)$", "$1") : "123456789");   // "infinity (inf)" is typed as inf
                else Press(_ctx.Board.Content, q.Choices[i < right ? 0 : 1]);
                Page.Tick(_ctx, 0.02f);
                Call(Page, "Save");
            }
        }

        /// <summary>Presses the button beside a text, for choices whose text is wrapped over lines.</summary>
        private static void Press(Transform root, string text)
        {
            string Plain(string s) => s.Replace("\n", " ").Replace(" ", "");
            root.GetComponentsInChildren<WorldButton>().First(b => Plain(b.Label).EndsWith(Plain(text), StringComparison.Ordinal)).OnPress();
        }

        [Test]
        public void WithoutPassesTheTopicStartsOver() => ForgetfulTutor(() =>
        {
            BuildRoom();
            var topic = Of("ode").Topics[0];
            Story.Record(topic, StoryExam.Choice, 10, 10);
            for (int i = 3; i >= 0; i--)
            {
                Go(() => StoryMode.Show(topic));
                Assert.AreEqual(i, Story.PassesLeft(topic));
                Assert.AreEqual(i == 0, Reads("The next failed exam starts the topic over."));
                Press("Short answers");
                Press("Begin");
                Answer(right: 8);
                PressButton("Hand in");
                Assert.IsTrue(Reads("80%") && Reads("Not yet."), "hard needs 90");
                Assert.AreEqual(i == 0, Reads("the topic starts over"));
            }
            Assert.IsFalse(Story.IsPassed(topic, StoryExam.Choice), "that exam is open again");
            Assert.AreEqual(3, Story.PassesLeft(topic));
            Assert.AreEqual(100 + 4 * 80, Story.Credits, "the credits stay");
        });

        [Test]
        public void LeavingAnExamEarlyLeavesNoTrace()
        {
            BuildRoom();
            var topic = Of("precalc").Topics[0];
            foreach (var exam in ThreeExams)
            {
                Go(() => StoryMode.Take(topic, exam));
                Press("Begin");
                Assert.IsTrue(Page.LocksNavigation);
                Call(_app, "TryBack");
                Assert.IsTrue(Page.LocksNavigation, "Back does nothing now");
                PressButton(exam == StoryExam.Oral ? "Leave" : "Leave the exam");
                Press(exam == StoryExam.Oral ? "Sure? Again" : "Sure? Press again");
                Assert.IsInstanceOf<TopicDeskStep>(Page);
                Assert.That(Mathf.DeltaAngle(_ctx.Stage.eulerAngles.y, 0), Is.EqualTo(0).Within(0.1f), "the learner faces the board");
                Assert.AreEqual(-1, Story.Best(topic, exam));
                Assert.AreEqual(5, Story.PassesLeft(topic));
            }
        }

        [Test]
        public void HintsAreBoughtWithCredits() => ForgetfulTutor(() =>
        {
            BuildRoom();
            var topic = Of("precalc").Topics[0];
            WorldButton Hint() => _ctx.Stage.GetComponentsInChildren<WorldButton>().Single(b => b.Label == "Hint: 30 credits");
            WorldButton[] Open() => _ctx.Board.Content.GetComponentsInChildren<WorldButton>().Where(b => b.Interactable).ToArray();
            void Look() => Page.Tick(_ctx, 0.02f);

            Go(() => StoryMode.Take(topic, StoryExam.Choice));
            Press("Begin");
            Assert.IsFalse(Hint().Interactable, "no credits yet");
            Story.Earn(10);
            Look();
            var item = Get<System.Collections.IList>(Page, "_items")[0];
            int choices = Get<Question>(item, "Question").Choices.Count, before = Open().Length;
            Assert.AreEqual(4, choices);
            Hint().OnPress(); Look();
            Assert.AreEqual(70, Story.Credits);
            Assert.AreEqual(before - 1, Open().Length, "one wrong answer is crossed out");
            Hint().OnPress(); Look();
            Assert.AreEqual(40, Story.Credits);
            Assert.IsFalse(Hint().Interactable, "two answers have to stay");
            Assert.IsFalse(Get<List<int>>(item, "CrossedOut").Contains(0), "never the right one");
            PressButton("Next >");
            Look();
            PressButton("< Prev");
            Look();
            Assert.AreEqual(before - 3, Open().Length, "they are still crossed out");   // two answers and the hint button

            Go(() => StoryMode.Take(topic, StoryExam.Short));
            Press("Begin");
            Get<QuestionView>(Page, "_view").Pad.SetText("12");
            Hint().OnPress(); Look();
            Assert.AreEqual(10, Story.Credits);
            Assert.IsTrue(Reads("Hint: "));
            Assert.AreEqual("12", Get<QuestionView>(Page, "_view").Pad.Text, "what was typed stays");
            Assert.IsFalse(Hint().Interactable);

            Story.Earn(5);
            Go(() => StoryMode.Take(topic, StoryExam.Oral));
            Press("Begin");
            Hint().OnPress();
            Assert.AreEqual(30, Story.Credits);
            Assert.IsTrue(Lines("Console").Any(l => l.Contains("____")), "an idea with gaps");
            NoProblems();
        });

        [Test]
        public void PracticePaysForRightAnswersOnly() => ForgetfulTutor(() =>
        {
            BuildRoom();
            var topic = Of("stats").Topics[0];
            var typed = topic.Unit.Sections.SelectMany(s => s.Practice).First(q => q.IsTyped);
            var step = Open(new StoryPracticeStep(topic, 0, typed, true));
            Call(step, "Typed", "3 + (");
            Call(step, "Typed", "123456789");
            Call(step, "Typed", "123456789");
            Assert.IsFalse(Reads("The answer is"), "a typo is no try");
            Call(step, "Typed", typed.CorrectText);
            Assert.AreEqual(10, Story.Credits, "right on the third try");
            Assert.IsTrue(Story.HasStudied(topic, 0));
            Call(step, "Typed", typed.CorrectText);
            Assert.AreEqual(10, Story.Credits, "only once");

            step = Open(new StoryPracticeStep(topic, 1, typed, true));
            for (int i = 0; i < 3; i++) Call(step, "Typed", "123456789");
            Assert.IsTrue(Reads("The answer is"));
            Call(step, "Typed", typed.CorrectText);
            Assert.AreEqual(10, Story.Credits, "nothing for copying it");
            Assert.IsFalse(step.Completed || Story.HasStudied(topic, 1));
        });

        // ------------------------------------------------------------------ the verbal exam

        [Test]
        public void AVerbalExamCanBeSpokenOrTyped() => ForgetfulTutor(() =>
        {
            BuildRoom();
            var topic = Of("precalc").Topics[0];
            Go(() => StoryMode.Take(topic, StoryExam.Oral));
            Press("Begin");
            var step = Page;
            var exam = Get<OralExam>(step, "_exam");
            Assert.That(Mathf.DeltaAngle(_ctx.Stage.eulerAngles.y, 180), Is.EqualTo(0).Within(0.1f), "the learner faces the class");
            StringAssert.Contains(exam.Prompt.Question.Split(' ')[0], Bubble);
            Assert.IsTrue(_ctx.Stage.GetComponentsInChildren<WorldButton>().All(b => b.Label != "Ready sentences"), "an exam has no ready sentences");

            // Spoken: the recognizer hands in the last words after the button was pressed.
            var ear = new LongSpeechTests.Scripted();
            Set(Get<object>(step, "_words"), "_speech", new LongSpeech(ear));
            Set(step, "_deafUntil", 0f);
            string idea = exam.Prompt.Ideas[0].Idea;
            PressButton("Speak");
            ear.Partial(idea.Split(' ')[0]);
            Wait(step, 0.1f);
            PressButton("Answer");
            Assert.IsNull(exam.Asked, "not yet");
            ear.Hears(idea);
            WaitFor(step, () => exam.Asked != null || exam.Index > 0, "the class goes on");
            Assert.AreEqual(OralMark.OnTheirOwn, exam.Answers[0].Marks[0]);

            // Typed, with the lectern's keys.
            Set(step, "_deafUntil", 0f);
            var asked = exam.Asked;
            Assert.IsNotNull(asked, "one idea is not the whole answer");
            StringAssert.Contains(asked.Ask.Replace("\n", " "), Bubble);
            Type("i like cats");
            StringAssert.Contains("i like cats", string.Join(" ", Lines("Console")));
            Assert.AreEqual(1, ear.Starts, "nobody opened the microphone again");
            PressButton("Answer");
            Assert.AreNotSame(asked, exam.Asked, "the class asks once about each idea");
            Assert.AreEqual(1, exam.Right);

            // Nothing to say is an answer, too.
            while (!exam.Finished)
            {
                Set(step, "_deafUntil", 0f);
                PressButton("I don't know");
            }
            StringAssert.Contains("Thank you", Bubble);
            PressButton("See how you did >");
            Assert.That(Mathf.DeltaAngle(_ctx.Stage.eulerAngles.y, 0), Is.EqualTo(0).Within(0.1f), "the results are on the board");
            Assert.IsTrue(Reads("What came across") && Reads("Not yet."));
            Assert.AreEqual("", Bubble);
            NoProblems();
        });

        // ------------------------------------------------------------------ study and break

        [Test]
        public void AfterFiftyMinutesNextLeadsToTheDoodleBoard()
        {
            BuildRoom();
            var topic = Of("calc2").Topics[0];
            Go(() => StoryMode.Study(topic, 1));
            string page = Page.Title;
            for (int i = 0; i < 2999; i++) Page.Tick(_ctx, 1);
            Assert.IsFalse(Story.Clock.BreakDue);
            for (int i = 0; i < 2; i++) Page.Tick(_ctx, 1);
            Assert.IsTrue(Story.Clock.BreakDue);
            Assert.AreEqual(page, Page.Title, "nobody is sent away from a page");
            Next();
            Assert.IsInstanceOf<DoodleStep>(Page);
            for (int i = 0; i < 601; i++) Page.Tick(_ctx, 1);
            Assert.IsTrue(Page.Completed);
            StringAssert.Contains("The break is over", Page.Readout);
            Next();
            Assert.AreEqual(2, Get<int>(_app, "_index"), "the page after the one before the break");
            Assert.AreEqual(1, Story.Clock.Rounds);
            Assert.Greater(Story.Clock.StudyLeft, 2990);

            // On the last page of the lesson the break leads back to the desk.
            Go(() => StoryMode.Study(topic, 1000));
            for (int i = 0; i < 3001; i++) Page.Tick(_ctx, 1);
            Next();
            Assert.IsInstanceOf<DoodleStep>(Page);
            Next();
            Assert.IsInstanceOf<TopicDeskStep>(Page);
        }

        [Test]
        public void TheClockStandsStillDuringAnExam()
        {
            BuildRoom();
            Go(() => StoryMode.Take(Of("precalc").Topics[0], StoryExam.Choice));
            Press("Begin");
            for (int i = 0; i < 100; i++) Page.Tick(_ctx, 1);
            Assert.AreEqual(3000, Story.Clock.StudyLeft, 1);
        }

        // ------------------------------------------------------------------ doodles

        private static readonly Rect Paper = Rect.MinMaxRect(-1, -0.5f, 1, 0.5f);

        private static void DrawLine(Doodle d, Vector2 from, Vector2 to)
        {
            d.Begin(from);
            for (int i = 1; i <= 100; i++) d.MoveTo(Vector2.Lerp(from, to, i / 100f));
            d.End();
        }

        [Test]
        public void TheEraserTakesOnlyWhatItTouches()
        {
            var d = new Doodle(Paper, 6);
            DrawLine(d, new Vector2(-0.8f, 0), new Vector2(0.8f, 0));
            Assert.AreEqual(1, d.Strokes.Count);
            Assert.AreEqual(2, d.Strokes[0].Points.Length, "a straight line needs only its ends");
            d.BeginErasing();
            d.Erase(new Vector2(0, 0.3f), new Vector2(0, -0.3f), 0.05f);
            Assert.AreEqual(2, d.Strokes.Count, "cut in two");
            Assert.AreEqual(-0.05f, d.Strokes[0].Points.Last().x, 0.002f);
            Assert.AreEqual(0.05f, d.Strokes[1].Points[0].x, 0.002f);
            Assert.AreEqual(0.8f, d.Strokes[1].Points.Last().x, 0.005f, "the rest is untouched");
            d.Erase(new Vector2(0.5f, 0.3f), new Vector2(0.5f, 0.2f), 0.05f);
            Assert.AreEqual(2, d.Strokes.Count, "beside the line");
            d.Erase(new Vector2(0.8f, 0), new Vector2(0.8f, 0), 0.05f);
            Assert.AreEqual(0.75f, d.Strokes[1].Points.Last().x, 0.002f, "shorter at the end");
            d.Undo();
            Assert.AreEqual(1, d.Strokes.Count, "one sweep of the eraser is one step");
            d.Undo();
            Assert.AreEqual(0, d.Strokes.Count);
            Assert.IsFalse(d.CanUndo);
        }

        [Test]
        public void MirrorsRepeatEveryLine()
        {
            var d = new Doodle(Paper, 6) { Mirror = Doodle.Mirrors.On };
            DrawLine(d, new Vector2(0.2f, 0), new Vector2(0.4f, 0.1f));
            Assert.AreEqual(2, d.Strokes.Count);
            Assert.AreEqual(-0.2f, d.Strokes[1].Points[0].x, 1e-4f);
            d.Undo();
            Assert.AreEqual(0, d.Strokes.Count, "a line and its mirror image are one step");
            d.Mirror = Doodle.Mirrors.Snowflake;
            DrawLine(d, new Vector2(0.2f, 0.05f), new Vector2(0.4f, 0.1f));
            Assert.AreEqual(12, d.Strokes.Count, "six turns and their mirror images");
            foreach (var s in d.Strokes) Assert.AreEqual(d.Strokes[0].Points[0].magnitude, s.Points[0].magnitude, 1e-4f);
            d.Wipe();
            DrawLine(d, new Vector2(0.8f, 0), new Vector2(0.9f, 0));
            Assert.AreEqual(4, d.Strokes.Count, "what falls off the board is left out");   // along x, both ways, and their mirror images
            foreach (var s in d.Strokes) foreach (var p in s.Points) Assert.IsTrue(Paper.Contains(p));
        }

        [Test]
        public void ALineEndsAtTheEdgeAndGoesOnWhereItComesBack()
        {
            var d = new Doodle(Paper, 6);
            d.Begin(new Vector2(0.9f, 0));
            foreach (float x in new[] { 0.95f, 0.99f, 1.2f, 1.1f, 0.98f, 0.7f }) d.MoveTo(new Vector2(x, (1.2f - x) / 10));
            d.End();
            Assert.AreEqual(2, d.Strokes.Count);
            d.Undo();
            Assert.AreEqual(0, d.Strokes.Count);
            d.Begin(new Vector2(0, 0));
            d.End();
            Assert.AreEqual(1, d.Strokes.Count, "a dot");
        }

        /// <summary>Drawn with the pointer, as a learner does it, and still there after a visit to the map.</summary>
        [Test]
        public void TheChalkDrawsWhereThePointerIs()
        {
            BuildRoom();
            Set2(typeof(DoodleStep), "_drawing", null);
            Go(() => StoryMode.Doodle(StoryMode.ShowMap));
            var step = Page;
            var d = Get<Doodle>(step, "_drawing");
            void Aim(float x, float y, bool held, bool down = false)
            {
                Vector3 eye = _ctx.Head.position, at = _ctx.Board.Content.TransformPoint(new Vector3(x, y, 0));
                typeof(PlayerInput).GetProperty("TriggerDown").SetValue(_ctx.Input, down);
                Point(new Ray(eye, (at - eye).normalized), held);
                step.Tick(_ctx, 1 / 72f);
            }
            Aim(-0.5f, 0, true, true);
            for (int i = 0; i <= 72; i++) Aim(-0.5f + i / 72f * 0.6f, 0.2f, true);
            for (int i = 0; i < 20; i++) Aim(0.1f, 0.2f, true);
            Aim(0.1f, 0.2f, false);
            Assert.AreEqual(1, d.Strokes.Count);
            Assert.AreEqual(0.1f, d.Strokes[0].Points.Last().x, 0.005f);
            Aim(0.3f, 0.2f, false);
            Assert.AreEqual(1, d.Strokes.Count, "nothing without the trigger");
            Aim(1f, 0.5f, true, true);
            Aim(0.3f, 0.2f, true);
            Aim(0.3f, 0.2f, false);
            Assert.AreEqual(1, d.Strokes.Count, "a press on a tool draws nothing");

            var mesh = _ctx.Board.Content.Find("Doodle/Drawing").GetComponent<MeshFilter>().sharedMesh;
            var corners = mesh.vertices;
            Assert.Greater(mesh.triangles.Length, 20);
            for (int i = 0; i < mesh.triangles.Length; i += 3)
            {
                Vector3 a = corners[mesh.triangles[i]], b = corners[mesh.triangles[i + 1]], c = corners[mesh.triangles[i + 2]];
                Assert.LessOrEqual(Vector3.Cross(b - a, c - a).z, 1e-9f, "every triangle faces the learner");
            }
            Next();
            Assert.IsInstanceOf<MapStep>(Page);
            Go(() => StoryMode.Doodle(StoryMode.ShowMap));
            Assert.AreEqual(1, Get<Doodle>(Page, "_drawing").Strokes.Count, "the drawing is still there");
            Set2(typeof(DoodleStep), "_drawing", null);
        }

        private static void Set2(Type type, string name, object value) => type.GetField(name, Hidden).SetValue(null, value);

        // ------------------------------------------------------------------ the model

        /// <summary>The model stands below the board: the learner sees all of it, and all of the board over it.</summary>
        [Test]
        public void TheObservatoryStandsBelowTheBoard()
        {
            BuildRoom();
            _ctx.Head.position = new Vector3(0, 1.65f, 0);
            foreach (var topic in AllTopics) Pass(topic);
            Go(StoryMode.ShowMap);
            for (int i = 0; i < 100; i++) Page.Tick(_ctx, 0.05f);
            foreach (var (course, i) in StoryBook.Courses.Select((c, i) => (c, i)))
            foreach (var part in Skin(i))
            {
                InTheWindow(part.transform, course.Part);
                foreach (var corner in Boxes(part.transform))
                {
                    // Where the line from the eye over this corner meets the board.
                    Vector3 eye = _ctx.Head.position, to = corner - eye;
                    float y = eye.y + to.y * ((_ctx.Board.Root.position.z - eye.z) / to.z);
                    Assert.Less(y, _ctx.Board.Root.position.y - _ctx.Board.FaceSize.y / 2, $"{course.Part} hides a bit of the board");
                }
            }
        }

        /// <summary>What a course repairs, on the model that the page shows.</summary>
        private List<Renderer> Skin(int course)
        {
            var part = Get<Array>(Get<object>(Page, "_model"), "_parts").GetValue(course);
            var skin = Get<List<(Renderer renderer, Color color)>>(part, "Skin").Select(s => s.renderer).ToList();
            Assert.IsNotEmpty(skin);
            return skin;
        }

        [Test]
        public void TheLastTopicFirst()
        {
            BuildRoom();
            Story.UnlockAll = true;
            var course = Of("precalc");
            var topic = course.Topics.Last();
            Story.Record(topic, StoryExam.Choice, 10, 10);
            Story.Record(topic, StoryExam.Short, 10, 10);
            var result = Story.Record(topic, StoryExam.Oral, 10, 10);
            Wipe();
            ExamPages.Outcome(_ctx, topic, StoryExam.Oral, result, () => { });
            Assert.IsTrue(Reads(course.Topics[0].Title), "what is next is the first topic");
            Press("Next topic >");
            StringAssert.Contains(course.Topics[0].Title, Page.Title);

            result = Story.Record(topic, StoryExam.Oral, 10, 10);
            Wipe();
            ExamPages.Outcome(_ctx, topic, StoryExam.Oral, result, () => { });
            Assert.IsFalse(Reads("Pass the other exams"), "the topic is done");
        }

        [Test]
        public void AHintBoughtWhileSpeakingIsShown()
        {
            BuildRoom();
            Story.Earn(100);
            var topic = Of("calc1").Topics[0];
            var step = Open(new WrittenExamStep(topic, StoryExam.Short));
            Call(step, "Begin");
            var pad = Get<QuestionView>(step, "_view").Pad;
            Set(pad, "_listening", true);
            int before = Story.Credits;
            Call(step, "BuyHint");
            Assert.AreEqual(before - StoryRules.HintPrice, Story.Credits);
            Assert.IsTrue(Reads("Hint: "), "it is paid for");
            Assert.IsTrue(Reads($"You have {Story.Credits}."));
            Assert.IsTrue(pad.Listening, "and the learner can go on speaking");
            Set(pad, "_listening", false);
        }

        [Test]
        public void EveryCourseRepairsItsPart()
        {
            BuildRoom();
            var courses = StoryBook.Courses.ToList();
            float Light(int i) => Skin(i).Average(r => r.sharedMaterial.color.maxColorComponent);
            for (int i = 0; i < courses.Count; i++)
            {
                NewStory();
                Go(StoryMode.ShowMap);
                var dark = courses.Select((_, k) => Light(k)).ToArray();
                Pass(courses[i].Topics[0]);
                Go(StoryMode.ShowMap);
                float begun = Light(i);
                foreach (var t in courses[i].Topics.Skip(1)) Pass(t);
                Go(StoryMode.ShowMap);
                Assert.Greater(begun, dark[i] * 1.02f, $"{courses[i].Part} gets brighter with its first topic");
                Assert.Greater(Light(i), begun * 1.3f, $"{courses[i].Part} shines when the course is done");
                for (int k = 0; k < courses.Count; k++) if (k != i) Assert.AreEqual(dark[k], Light(k), 1e-4f, $"{courses[k].Part} has nothing to do with {courses[i].Title}");
            }
        }
    }
}
