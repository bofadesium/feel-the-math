using System;
using System.Collections.Generic;
using System.Linq;
using FeelTheMath.Learning;
using FeelTheMath.Learning.Story;
using NUnit.Framework;

namespace FeelTheMath.Tests.EditMode
{
    /// <summary>The rules of story mode: difficulties, grades, passes, credits, the study clock, and how exams are drawn.</summary>
    public class StoryTests
    {
        private static StoryLevel Level(string id) => StoryBook.Levels.First(l => l.Id == id);
        private static StoryTopic Topic(string course, int number) => StoryBook.Courses.First(c => c.Id == course).Topics[number - 1];
        private static readonly StoryExam[] Exams = { StoryExam.Choice, StoryExam.Short, StoryExam.Oral };

        private static StoryResult PassAll(StoryProgress p, StoryTopic t)
        {
            StoryResult last = null;
            foreach (var e in Exams) last = p.Record(t, e, 10, 10);
            return last;
        }

        // ---------------------------------------------------------------- the story

        [Test]
        public void TheDifficultiesAreTheOnesThatWereAskedFor()
        {
            Assert.AreEqual(new[] { "Easy 70 5", "Medium 80 4", "Hard 90 3" }, StoryBook.Levels.Select(l => $"{l.Name} {l.Grade} {l.Passes}").ToArray());
            Assert.AreEqual(new[] { "Pre-calculus", "Statistics", "Calculus 1" }, Level("easy").Courses.Select(c => c.Title).ToArray());
            Assert.AreEqual(new[] { "Calculus 2", "Calculus 3", "Linear Algebra 1" }, Level("medium").Courses.Select(c => c.Title).ToArray());
            Assert.AreEqual(new[] { "Linear Algebra 2", "Differential Equations", "Applied Electromagnetism" }, Level("hard").Courses.Select(c => c.Title).ToArray());
            Assert.AreEqual(50, StoryRules.StudyMinutes);
            Assert.AreEqual(10, StoryRules.DoodleMinutes);
        }

        [Test]
        public void EveryCourseKnowsItsTopics()
        {
            foreach (var c in StoryBook.Courses) Assert.AreEqual(c.TopicCount, c.Topics.Count, c.Title);
            Assert.AreEqual(54, StoryBook.Courses.Sum(c => c.TopicCount));
            Assert.AreEqual(54, StoryBook.Courses.SelectMany(c => c.Topics).Select(t => t.Key).Distinct().Count());
            Assert.IsNull(Topic("precalc", 6).Next);
            Assert.AreEqual("precalc.u2", Topic("precalc", 1).Next.Key);
        }

        // ---------------------------------------------------------------- credits

        [Test]
        public void RightAnswersPayForHints()
        {
            var p = new StoryProgress(new MemoryProgressStore());
            Assert.AreEqual(0, p.Credits);
            Assert.IsFalse(p.BuyHint());
            Assert.AreEqual(10, p.Earn(1));
            Assert.AreEqual(0, p.Earn(0));
            p.Earn(1);
            Assert.IsFalse(p.CanBuyHint, "20 credits are too few");
            Assert.IsFalse(p.BuyHint());
            Assert.AreEqual(20, p.Credits, "a hint that wasn't bought costs nothing");
            p.Earn(2);
            Assert.IsTrue(p.BuyHint());
            Assert.AreEqual(10, p.Credits);
            Assert.AreEqual(1, p.HintsBought);
        }

        [Test]
        public void AnExamPaysForEveryRightAnswerOnce()
        {
            var p = new StoryProgress(new MemoryProgressStore());
            Assert.AreEqual(40, p.Record(Topic("stats", 1), StoryExam.Choice, 4, 10).Credits, "a failed exam pays, too");
            Assert.AreEqual(30, p.Record(Topic("stats", 1), StoryExam.Oral, 8, 11, paid: 5).Credits);
            Assert.AreEqual(70, p.Credits);
        }

        // ---------------------------------------------------------------- grades and passes

        [TestCase("precalc", 7, 10, true)]
        [TestCase("precalc", 6, 10, false)]
        [TestCase("calc2", 8, 10, true)]
        [TestCase("calc2", 7, 10, false)]
        [TestCase("ode", 9, 10, true)]
        [TestCase("ode", 8, 10, false)]
        // The verbal exam has 11 ideas.
        [TestCase("precalc", 8, 11, true)]
        [TestCase("precalc", 7, 11, false)]
        [TestCase("calc2", 9, 11, true)]
        [TestCase("calc2", 8, 11, false)]
        [TestCase("ode", 10, 11, true)]
        [TestCase("ode", 9, 11, false)]
        public void EachDifficultyHasItsGrade(string course, int right, int total, bool passed)
        {
            var p = new StoryProgress(new MemoryProgressStore());
            var r = p.Record(Topic(course, 1), StoryExam.Choice, right, total);
            Assert.AreEqual(passed, r.Passed);
            Assert.AreEqual(!passed, r.UsedPass);
            Assert.AreEqual(passed, p.IsPassed(Topic(course, 1), StoryExam.Choice));
        }

        [Test]
        public void ThreeExamsOpenTheNextTopic()
        {
            var p = new StoryProgress(new MemoryProgressStore());
            StoryTopic first = Topic("precalc", 1), second = Topic("precalc", 2);
            Assert.IsTrue(p.IsOpen(first));
            Assert.IsFalse(p.IsOpen(second));
            Assert.AreSame(first, p.UpNext(first.Course));
            Assert.IsFalse(p.Record(first, StoryExam.Oral, 9, 11).TopicDone);
            Assert.IsFalse(p.Record(first, StoryExam.Choice, 10, 10).TopicDone);
            Assert.IsFalse(p.IsOpen(second), "one exam is missing");
            var last = p.Record(first, StoryExam.Short, 7, 10);
            Assert.IsTrue(last.TopicDone);
            Assert.IsFalse(last.CourseDone);
            Assert.IsTrue(p.IsOpen(second));
            Assert.AreSame(second, p.UpNext(first.Course));
            Assert.IsFalse(p.Record(first, StoryExam.Short, 10, 10).TopicDone, "a topic is only finished once");
        }

        [Test]
        public void EveryDifficultyIsOpenFromTheStart()
        {
            var p = new StoryProgress(new MemoryProgressStore());
            Assert.IsFalse(StoryRules.LevelsInOrder);
            foreach (var c in StoryBook.Courses) Assert.IsTrue(p.IsOpen(c.Topics[0]), c.Title);
        }

        [TestCase("stats", 5)]
        [TestCase("calc3", 4)]
        [TestCase("em", 3)]
        public void WhenThePassesAreGoneTheTopicStartsOver(string course, int passes)
        {
            var p = new StoryProgress(new MemoryProgressStore());
            StoryTopic first = Topic(course, 1), second = Topic(course, 2);
            PassAll(p, first);
            p.Record(second, StoryExam.Choice, 10, 10);
            p.MarkStudied(second, 3);
            int credits = p.Credits;
            for (int left = passes - 1; left >= 0; left--)
            {
                var r = p.Record(second, left % 2 == 0 ? StoryExam.Short : StoryExam.Oral, 0, 10);
                Assert.IsTrue(r.UsedPass);
                Assert.IsFalse(r.StartedOver);
                Assert.AreEqual(left, r.PassesLeft);
                Assert.IsTrue(p.IsPassed(second, StoryExam.Choice), "an exam that was passed stays passed while there are passes");
            }
            var over = p.Record(second, StoryExam.Short, 5, 10);
            Assert.IsTrue(over.StartedOver);
            Assert.IsFalse(over.UsedPass);
            Assert.AreEqual(passes, over.PassesLeft, "the passes are back");
            Assert.IsFalse(p.IsPassed(second, StoryExam.Choice));
            Assert.AreEqual(-1, p.Best(second, StoryExam.Choice));
            Assert.IsFalse(p.HasStudied(second, 3));
            Assert.IsTrue(p.IsPassed(first), "earlier topics stay");
            Assert.IsTrue(p.IsOpen(second));
            Assert.AreEqual(credits + 50, p.Credits, "credits stay");
        }

        [Test]
        public void TakingAPassedExamAgainCostsNothing()
        {
            var p = new StoryProgress(new MemoryProgressStore());
            var t = Topic("ode", 1);
            p.Record(t, StoryExam.Choice, 9, 10);
            var r = p.Record(t, StoryExam.Choice, 1, 10);
            Assert.IsFalse(r.UsedPass || r.StartedOver);
            Assert.AreEqual(3, r.PassesLeft);
            Assert.IsTrue(p.IsPassed(t, StoryExam.Choice));
            Assert.AreEqual(90, p.Best(t, StoryExam.Choice), "the best grade counts");
        }

        [Test]
        public void TheWholeStoryCanBeFinished()
        {
            var p = new StoryProgress(new MemoryProgressStore());
            int courses = 0, levels = 0, stories = 0;
            foreach (var c in StoryBook.Courses)
            foreach (var t in c.Topics)
            {
                Assert.IsTrue(p.IsOpen(t), t.Key);
                var r = PassAll(p, t);
                Assert.IsTrue(r.TopicDone, t.Key);
                Assert.AreEqual(t.Next == null, r.CourseDone, t.Key);
                if (r.CourseDone) courses++;
                if (r.LevelDone) levels++;
                if (r.StoryDone) stories++;
            }
            Assert.AreEqual((9, 3, 1), (courses, levels, stories));
            Assert.IsTrue(p.IsStoryDone);
            Assert.IsNull(p.UpNext(StoryBook.Courses.First()));
            p.Reset();
            Assert.AreEqual(0, p.Credits);
            Assert.AreEqual(0, StoryBook.Levels.Sum(p.PassedTopics));
            Assert.IsNull(p.Latest);
        }

        [Test]
        public void ProgressIsKeptInTheStore()
        {
            var store = new MemoryProgressStore();
            var p = new StoryProgress(store);
            StoryTopic t = Topic("calc1", 1);
            PassAll(p, t);
            p.Record(t.Next, StoryExam.Oral, 0, 11);
            p.MarkStudied(t.Next, 2);
            p.Latest = t.Course;
            p.Clock.Study(1);
            p.Clock.Save();
            var again = new StoryProgress(store);
            Assert.AreEqual(300, again.Credits);
            Assert.IsTrue(again.IsPassed(t));
            Assert.IsTrue(again.IsOpen(t.Next));
            Assert.AreEqual(4, again.PassesLeft(t.Next));
            Assert.IsTrue(again.HasStudied(t.Next, 2));
            Assert.IsFalse(again.HasStudied(t.Next, 1));
            Assert.AreSame(t.Course, again.Latest);
            Assert.AreEqual(StudyClock.StudySeconds - 1, again.Clock.StudyLeft, 1e-6);
        }

        /// <summary>The free course and story mode keep their own books: story progress must not touch the free course's keys.</summary>
        [Test]
        public void TheStoryKeepsItsOwnKeys()
        {
            var store = new KeyStore();
            var p = new StoryProgress(store);
            PassAll(p, Topic("precalc", 1));
            p.Clock.Save();
            Assert.IsNotEmpty(store.Keys);
            Assert.IsTrue(store.Keys.All(k => k.StartsWith("story.", StringComparison.Ordinal)), string.Join(", ", store.Keys));
        }

        private sealed class KeyStore : IProgressStore
        {
            public readonly HashSet<string> Keys = new HashSet<string>();
            public int GetInt(string key, int fallback) => fallback;
            public void SetInt(string key, int value) => Keys.Add(key);
            public void Save() { }
        }

        // ---------------------------------------------------------------- the study clock

        [Test]
        public void FiftyMinutesOfStudyThenTenOfDoodling()
        {
            var clock = new StudyClock(new MemoryProgressStore(), "c.");
            for (int i = 0; i < 50 * 60 * 2 - 1; i++) clock.Study(0.5);
            Assert.IsFalse(clock.BreakDue);
            clock.Study(0.5);
            Assert.IsTrue(clock.BreakDue);
            Assert.IsFalse(clock.OnBreak, "the clock never sends anyone anywhere");
            clock.Doodle(1);
            clock.StartBreak();
            Assert.AreEqual(600, clock.DoodleLeft, 1e-9, "doodling only counts in the break");
            for (int i = 0; i < 599; i++) clock.Doodle(1);
            clock.Study(1);
            Assert.IsFalse(clock.BreakOver);
            clock.Doodle(1);
            Assert.IsTrue(clock.BreakOver);
            clock.EndBreak();
            Assert.AreEqual(1, clock.Rounds);
            Assert.AreEqual(3000, clock.StudyLeft, 1e-9);
            Assert.IsFalse(clock.BreakDue || clock.OnBreak);
        }

        [Test]
        public void ABreakCanStartAndEndEarly()
        {
            var clock = new StudyClock(new MemoryProgressStore(), "c.");
            clock.Study(1);
            clock.StartBreak();
            clock.Doodle(1);
            clock.EndBreak();
            Assert.AreEqual(2999, clock.StudyLeft, 1e-9, "a short look at the doodle board is no break");
            clock.StartBreak();
            for (int i = 0; i < 60; i++) clock.Doodle(1);
            clock.EndBreak();
            Assert.AreEqual(3000, clock.StudyLeft, 1e-9, "a minute is one");
            Assert.AreEqual(0, clock.Rounds, "only a full break counts as a round");
        }

        [Test]
        public void TheClockIgnoresLongGapsAndRemembers()
        {
            var store = new MemoryProgressStore();
            var clock = new StudyClock(store, "c.");
            clock.Study(4000);
            Assert.AreEqual(2999, clock.StudyLeft, 1e-9, "a headset that was put down for an hour counts one second");
            clock.Study(-5);
            Assert.AreEqual(2999, clock.StudyLeft, 1e-9);
            for (int i = 0; i < 30; i++) clock.Study(1);
            Assert.LessOrEqual(new StudyClock(store, "c.").StudyLeft, 2980, "it saves on the way");
            clock.StartBreak();
            var again = new StudyClock(store, "c.");
            Assert.IsTrue(again.OnBreak);
        }

        [TestCase(0, "0:00")]
        [TestCase(0.2, "0:01")]
        [TestCase(59.5, "1:00")]
        [TestCase(2527, "42:07")]
        [TestCase(3000, "50:00")]
        [TestCase(-3, "0:00")]
        public void TheClockReadsLikeAClock(double seconds, string text) => Assert.AreEqual(text, StudyClock.Text(seconds));

        // ---------------------------------------------------------------- drawing exams

        private static IEnumerable<StoryTopic> AllTopics => StoryBook.Courses.SelectMany(c => c.Topics);

        [Test]
        public void AMultipleChoiceExamHasTenDifferentQuestions()
        {
            foreach (var t in AllTopics)
            {
                var exams = new StoryExams(new Random(7));
                var seen = new HashSet<string>();
                for (int round = 0; round < 3; round++)
                {
                    var drawn = exams.DrawChoice(t);
                    Assert.AreEqual(StoryRules.ExamQuestions, drawn.Count, t.Key);
                    Assert.AreEqual(drawn.Count, drawn.Select(q => q.Prompt).Distinct().Count(), t.Key);
                    foreach (var q in drawn)
                    {
                        Assert.IsFalse(q.IsTyped, q.Prompt);
                        Assert.GreaterOrEqual(q.Choices.Count, 3, q.Prompt);
                        Assert.AreEqual(q.Choices.Count, q.Choices.Distinct().Count(), q.Prompt);
                        Assert.IsNotEmpty(q.Id, q.Prompt);
                        seen.Add(q.Id);
                    }
                    if (round == 0) Assert.GreaterOrEqual(drawn.Count(q => q.Id.Contains(".term.")), StoryExams.TermsInChoice, t.Key);
                }
                Assert.GreaterOrEqual(seen.Count, 14, t.Key + ": a new try should bring new questions");
            }
        }

        [Test]
        public void AShortAnswerExamCoversTheWholeTopic()
        {
            foreach (var t in AllTopics)
            {
                var exams = new StoryExams(new Random(7));
                var first = exams.DrawShort(t);
                Assert.AreEqual(StoryRules.ExamQuestions, first.Count, t.Key);
                Assert.IsTrue(first.All(q => q.IsTyped), t.Key);
                Assert.AreEqual(first.Count, first.Select(q => q.Id).Distinct().Count(), t.Key);
                var sections = first.Select(q => q.SectionIndex).Where(s => s >= 0).Distinct().Count();
                Assert.GreaterOrEqual(sections, Math.Min(5, t.Unit.Sections.Count(s => s.Pool.Any(q => q.IsTyped))), t.Key);
                var known = new HashSet<string>(first.Select(q => q.Id));
                int pool = t.Unit.Sections.Sum(s => s.Pool.Count(q => q.IsTyped)) + t.Unit.ExamPool.Count;
                int fresh = exams.DrawShort(t).Count(q => !known.Contains(q.Id));
                Assert.AreEqual(Math.Min(StoryRules.ExamQuestions, pool - StoryRules.ExamQuestions), fresh, t.Key + ": a new try should bring new questions");
            }
        }

        [Test]
        public void QuestionsAboutWordsHaveOneRightAnswer()
        {
            foreach (var t in AllTopics)
            foreach (var term in t.Talk.Terms)
            foreach (bool find in new[] { true, false })
            {
                var q = StoryExams.AboutTerm(t, term, find, t.Talk.Terms.Where(o => o != term).Take(3).ToArray());
                Assert.AreEqual(find ? term.Word : term.Meaning, q.CorrectText);
                Assert.AreEqual(4, q.Choices.Distinct().Count(), q.Prompt);
                StringAssert.Contains(find ? term.Meaning : term.Word, q.Prompt);
                StringAssert.StartsWith(term.Word, q.Explanation);
            }
        }

        [Test]
        public void AVerbalExamAsksForConceptsTermsAndApplications()
        {
            foreach (var t in AllTopics)
            {
                var exams = new StoryExams(new Random(3));
                OralExam a = exams.DrawOral(t), b = exams.DrawOral(t);
                Assert.AreEqual(new[] { OralKind.Concept, OralKind.Term, OralKind.Term, OralKind.Application }, a.Answers.Select(x => x.Prompt.Kind).ToArray(), t.Key);
                Assert.AreEqual(11, a.Total, t.Key);
                Assert.IsEmpty(a.Answers.Select(x => x.Prompt.Id).Intersect(b.Answers.Select(x => x.Prompt.Id)), t.Key + ": a new try should bring new questions");
            }
        }

        // ---------------------------------------------------------------- the verbal exam

        private static OralExam Exam(string course, int topic) => new StoryExams(new Random(5)).DrawOral(Topic(course, topic));

        [Test]
        public void WhoSaysEverythingIsNotAskedAgain()
        {
            foreach (var t in AllTopics)
            {
                var exam = new StoryExams(new Random(5)).DrawOral(t);
                int questions = 0;
                while (!exam.Finished)
                {
                    exam.Reply(string.Join(" ", exam.Prompt.Ideas.Select(i => i.Idea)));
                    questions++;
                }
                Assert.AreEqual(4, questions, t.Key);
                Assert.AreEqual(exam.Total, exam.Right, t.Key);
                Assert.IsTrue(exam.Answers.All(a => a.Marks.All(m => m == OralMark.OnTheirOwn)), t.Key);
            }
        }

        [Test]
        public void TheClassAsksOnceAboutEveryMissingIdea()
        {
            var exam = Exam("calc3", 3);
            var asked = new List<string>();
            while (!exam.Finished) { asked.Add(exam.Question); Assert.AreEqual(0, exam.Reply("I don't know")); }
            var expected = exam.Answers.SelectMany(a => new[] { a.Prompt.Question }.Concat(a.Prompt.Ideas.Select(i => i.Ask))).ToArray();
            Assert.AreEqual(4 + 11, expected.Length, "four questions, and one more for each of the 11 ideas");
            Assert.AreEqual(expected, asked.ToArray());
            Assert.AreEqual(0, exam.Right);
            Assert.AreEqual("", exam.Question);
            Assert.AreEqual(0, exam.Reply("more"), "nothing happens after the end");
        }

        [Test]
        public void AnIdeaCountsWhenTheClassHadToAskForIt()
        {
            var exam = Exam("stats", 1);
            exam.Reply("");
            var idea = exam.Asked;
            Assert.IsNotNull(idea);
            Assert.AreEqual(idea.Ask, exam.Question);
            Assert.AreEqual(1, exam.Reply(idea.Idea));
            Assert.AreEqual(OralMark.WhenAsked, exam.Answers[0].Marks[0]);
            Assert.IsNotEmpty(exam.Answers[0].Words[0]);
            Assert.AreEqual(1, exam.Right);
            Assert.AreNotSame(idea, exam.Asked);
        }

        [Test]
        public void AHintIsTheMissingIdeaWithGaps()
        {
            var exam = Exam("precalc", 2);
            var ideas = exam.Prompt.Ideas;
            StringAssert.Contains("____", ideas[0].WithGaps);
            Assert.AreEqual(ideas[1].WithGaps, exam.Hint(ideas[0].Idea), "the first idea has been said already");
            Assert.AreEqual(ideas[0].WithGaps, exam.Hint(""));
            Assert.AreEqual(ideas[2].WithGaps, exam.Hint(""), "another idea every time");
            Assert.IsNull(exam.Hint(string.Join(" ", ideas.Select(i => i.Idea))), "nothing is missing");
            exam.Reply(string.Join(" ", ideas.Take(3).Select(i => i.Idea)));
            Assert.AreEqual(ideas[3].WithGaps, exam.Hint(null), "the idea the class asks about");
            Assert.IsNull(exam.Hint(null), "that was the last one");
        }

        [TestCase("How far?", "15", "5 * 3 = 15.", "5 * 3 = ____.")]
        [TestCase("How far?", "4", "y^2 = 3t^2 + 4 = 16.", "y^2 = 3t^2 + 4 = 16.", TestName = "A given number that is the same stays")]
        [TestCase("How far?", "32", "An 8 by 8 square has perimeter 32.", "An 8 by 8 square has perimeter ____.")]
        [TestCase("How far?", "40pi", "2 pi * 5 * 4 = 40 pi, about 125.66 m.", "2 pi * 5 * 4 = ____, about ____ m.")]
        [TestCase("How far?", "6", "4 times as far, a quarter.", "4 times as far, a quarter.")]
        public void ABoughtHintShowsHowItIsDone(string prompt, string answer, string explanation, string hint) =>
            Assert.AreEqual(hint, StoryHints.For(Q.Num(prompt, answer, explanation)));

        [Test]
        public void NoBoughtHintGivesTheAnswer()
        {
            var weak = new List<string>();
            foreach (var topic in StoryBook.Courses.SelectMany(c => c.Topics))
            foreach (var q in topic.Unit.AllQuestions.Where(q => q.IsTyped && q.Hint == null))   // the written hints are fine as they are
            {
                string hint = StoryHints.For(q);
                foreach (var clause in System.Text.RegularExpressions.Regex.Split(hint, @"[,;:.](?:\s|$)"))
                {
                    int at = clause.LastIndexOf('=');
                    if (at >= 0) Assert.IsFalse(q.Check(clause.Substring(at + 1)).Correct, $"{q.Id}: {hint}");
                }
                if (hint.EndsWith("rule: " + StoryHints.Gap + ".")) weak.Add(q.Id);
            }
            CollectionAssert.IsEmpty(weak, "a hint that only names the rule isn't worth its price");
        }

        // ---------------------------------------------------------------- the listener

        [TestCase("rise run", "how far it rises for each step of the run", true)]
        [TestCase("rise run", "it rises", false)]
        [TestCase("rise/up run/right | steep*", "the steepness", true)]
        [TestCase("steep*", "it is not steep", false)]
        [TestCase("steep*", "it's not about the height, but how steep it is", true)]
        [TestCase("zero", "the determinant isn't 0", false)]
        [TestCase("zero", "it is not equal to zero", false)]
        [TestCase("nonzero", "the determinant isn't 0", true)]
        [TestCase("zero", "it's 0", true)]
        [TestCase("not change", "it doesn't change", true)]
        [TestCase("not change", "it changes", false)]
        [TestCase("=mean", "it means something", false)]
        [TestCase("=mean", "the mean", true)]
        [TestCase("root", "the square route of it", true)]
        [TestCase("rubber", "nothing can get away. rubber is one", true)]
        [TestCase("rubber", "it's not rubber", false)]
        [TestCase("no/not", "I don't know", false)]
        [TestCase("no/not", "no idea, sorry", false)]
        [TestCase("not explain", "what the model can't explain", true)]
        [TestCase("not", "I can't explain it", false)]
        public void TheListenerGoesByWords(string ways, string said, bool heard) => Assert.AreEqual(heard, new WordListener(ways).Hears(said));

        [Test]
        public void ANoIsAnAnswerToAShortQuestion()
        {
            var listener = new WordListener("no/not");
            Assert.IsFalse(listener.Hears("no, let me start again"));
            Assert.IsTrue(listener.Hears("no", out _, out _, reply: true));
            Assert.IsFalse(listener.Hears("no idea", out _, out _, reply: true));
        }

        [Test]
        public void WordsOfOneWayMustBeCloseTogether()
        {
            string filler = string.Join(" ", Enumerable.Repeat("so", WordListener.Near - 2));
            Assert.IsTrue(new WordListener("rise run").Hears($"rise {filler} run"));
            Assert.IsFalse(new WordListener("rise run").Hears($"rise {filler} so run"));
            Assert.IsTrue(new WordListener("rise run").Hears("run rise"), "in any order");
        }
    }
}
