using System;
using System.Collections.Generic;
using System.Linq;
using FeelTheMath.Learning;
using FeelTheMath.Learning.Story;
using NUnit.Framework;

namespace FeelTheMath.Tests.EditMode
{
    /// <summary>The tutor of story mode: where it starts, when levels go up and down, and how it gets to an answer.</summary>
    public class TutorTests
    {
        private static IEnumerable<StoryTopic> AllTopics => StoryBook.Courses.SelectMany(c => c.Topics);
        private static StoryTopic Topic(string key) => AllTopics.First(t => t.Key == key);

        private MemoryProgressStore _store;
        private StoryProgress _progress;

        [SetUp]
        public void NewLearner()
        {
            _store = new MemoryProgressStore();
            _progress = new StoryProgress(_store);
        }

        private TutorSession Session(string key = "stats.u1", int seed = 1) => new TutorSession(Topic(key), _progress, new StoryExams(new Random(seed)), new Random(seed));

        private static TutorTurn Answer(TutorSession s, bool right)
        {
            var turn = s.Question.IsTyped ? s.Typed(right) : s.Pick(right ? 0 : 1);
            return turn == TutorTurn.Doubt ? s.Decide(stay: true) : turn;
        }

        private static void Place(TutorSession s, params bool[] right)
        {
            s.StartPlacement();
            for (int i = 0; s.Ask == TutorAsk.Placement && !s.Record.Placed; i++) if (right[i % right.Length]) Answer(s, true); else s.DontKnow();
        }

        private static int[] Levels(TutorSession s) => s.Skills.Select(k => k.Level).ToArray();

        /// <summary>Asks on until a skill reaches a level, always right and without help.</summary>
        private static int Until(TutorSession s, Func<bool> done)
        {
            int n = 0;
            for (; !done() && n < 200; n++) { s.Next(); Assert.AreEqual(TutorTurn.Right, Answer(s, true)); }
            Assert.IsTrue(done(), "it never got there");
            return n;
        }

        // ---------------------------------------------------------------- where to start

        [Test]
        public void ThePlacementAsksThreeToFiveQuestionsFromTheFirstSkillToTheLast()
        {
            foreach (int n in AllTopics.Select(t => t.Unit.Sections.Count).Distinct())
            {
                var probes = TutorSession.Probes(n);
                Assert.That(probes.Length, Is.InRange(3, 5));
                Assert.AreEqual(0, probes[0]);
                Assert.AreEqual(n - 1, probes.Last());
                CollectionAssert.IsOrdered(probes);
                CollectionAssert.AllItemsAreUnique(probes);
            }
        }

        [Test]
        public void ThePlacementSetsTheLevelsAndProposesWhereToStart()
        {
            var s = Session();
            s.StartPlacement();
            Assert.AreEqual(1, s.Number);
            Assert.AreEqual(5, s.Total);
            Assert.IsFalse(s.Question.IsTyped, "the easy ones come first");
            Assert.AreEqual(TutorTurn.NextQuestion, s.Pick(0));
            Assert.AreEqual(TutorTurn.NextQuestion, s.Pick(2));
            Assert.IsTrue(s.Question.IsTyped);
            Assert.AreEqual(TutorTurn.NextQuestion, s.Typed(true));
            Assert.AreEqual(TutorTurn.NextQuestion, s.Typed(false));
            Assert.AreEqual(TutorTurn.Placed, s.DontKnow());
            Assert.AreEqual(new[] { 2, 1, 3, 1, 0 }, Levels(s), "a pick can be a guess, and nobody begins above 3");
            Assert.AreEqual(0, s.Record.Focus);
            Assert.AreEqual(20, _progress.Credits, "right answers earn credits here, too");
        }

        [Test]
        public void ASkillThatWasNotAskedAboutCountsAsLessThanItsNeighbours()
        {
            var s = Session("calc1.u1");
            Place(s, true);
            Assert.AreEqual(new[] { 2, 1, 2, 1, 3, 3, 1, 2 }, Levels(s));
        }

        // ---------------------------------------------------------------- levels are earned

        [Test]
        public void LevelsTakeTwoRightAnswers()
        {
            var s = Session();
            Place(s, false);
            Assert.AreEqual(0, s.Skills[0].Level);
            Assert.IsNotNull(s.Introduction(), "something new begins with its idea");
            Assert.IsNull(s.Introduction(), "once");
            s.Next();
            Answer(s, true);
            Assert.AreEqual(0, s.Skills[0].Level, "one right answer is not enough");
            s.Next();
            Answer(s, true);
            Assert.AreEqual(3, s.Skills[0].Level, "two without help");
            Assert.AreEqual(0, s.LevelBefore);
        }

        [Test]
        public void RightAfterAnExplanationIsNotFromMemory()
        {
            var s = Session();
            Place(s, false);
            s.Next();
            Assert.AreEqual(TutorTurn.Told, s.JustTellMe());
            s.Next();
            Assert.AreEqual(TutorAsk.Retest, s.Ask);
            Assert.AreEqual(0, s.Section);
            Answer(s, true);
            Assert.AreEqual(TutorTurn.Told, Tell(s));
            s.Next();
            Answer(s, true);
            Assert.AreEqual(0, s.Skills[0].Level, "two right answers, and both right after an explanation");
            s.Next();
            Answer(s, true);
            Assert.Greater(s.Skills[0].Level, 0);

            TutorTurn Tell(TutorSession x) { x.Next(); return x.JustTellMe(); }
        }

        [Test]
        public void TheFourTakesATypedAnswerAndNoHelp()
        {
            foreach (var topic in AllTopics)
            {
                NewLearner();
                var s = Session(topic.Key);
                Place(s, true);
                int focus = s.Record.Focus;
                bool typed = false;
                for (int i = 0; s.Skills[focus].Level < 4; i++)
                {
                    Assert.Less(i, 60, topic.Key);
                    s.Next();
                    typed |= s.Section == focus && s.Question.IsTyped;
                    Answer(s, true);
                }
                Assert.IsTrue(typed || topic.Unit.Sections[focus].AllQuestions.All(q => !q.IsTyped), topic.Key);
                Assert.IsTrue(_progress.HasStudied(topic, focus), "the desk of the topic shows it as done");
            }
        }

        [Test]
        public void JustTellMeChangesNoLevel()
        {
            var s = Session();
            Place(s, true);
            var before = Levels(s);
            s.Next();
            s.JustTellMe();
            Assert.AreEqual(before, Levels(s));
            Assert.AreEqual(0, s.Skills.Sum(k => k.Missed));
        }

        // ---------------------------------------------------------------- the way to an answer

        [Test]
        public void AWrongTypedAnswerLeadsToNarrowerQuestionsFirst()
        {
            var s = Session();
            Place(s, true);
            s.SetPace(TutorPace.Harder);
            s.Next();
            var question = s.Question;
            Assert.IsTrue(question.IsTyped);
            Assert.AreEqual(TutorTurn.StepBack, s.Typed(false));
            Assert.IsFalse(s.Question.IsTyped);
            Assert.AreEqual(question.SectionIndex, s.Question.SectionIndex);
            Assert.AreEqual(TutorTurn.BackToIt, s.Pick(0));
            s.BackToIt();
            Assert.AreSame(question, s.Question);
            Assert.IsNull(s.Hint);
            Assert.AreEqual(TutorTurn.Hint, s.Typed(false));
            Assert.AreEqual(StoryHints.For(question), s.Hint);
            Assert.AreEqual(TutorTurn.Told, s.Typed(false), "only the third time");
            s.Next();
            Assert.AreEqual(TutorAsk.Retest, s.Ask);
            Assert.AreNotSame(question, s.Question);
            Assert.AreEqual(question.SectionIndex, s.Section, "the same idea again");
        }

        [Test]
        public void AnswersWithHelpDoNotMakeAFour()
        {
            var s = Session();
            Place(s, true);
            s.SetPace(TutorPace.Harder);
            s.FocusOn(2);
            Assert.AreEqual(3, s.Skills[2].Level);
            for (int i = 0; i < 12; i++)
            {
                s.Next();
                if (s.Section != 2 || !s.Question.IsTyped) { if (s.Section != 2) Answer(s, true); else s.JustTellMe(); continue; }
                s.Typed(false);
                if (s.Ask == TutorAsk.StepBack) { s.Pick(0); s.BackToIt(); }
                Assert.AreEqual(TutorTurn.Right, s.Typed(true));
            }
            Assert.AreEqual(3, s.Skills[2].Level);
        }

        [Test]
        public void ADoubtDoesNotGiveTheAnswerAway()
        {
            int doubted = 0, asked = 0;
            for (int seed = 0; seed < 60; seed++)
            {
                NewLearner();
                var s = Session(seed: seed);
                Place(s, false);
                s.Next();
                Assert.IsFalse(s.Question.IsTyped);
                asked++;
                if (seed % 2 == 0)
                {
                    Assert.AreEqual(TutorTurn.Doubt, s.Pick(1));
                    Assert.AreEqual((1, 0), (s.Mine, s.Other));
                    Assert.AreEqual(seed % 4 == 0 ? TutorTurn.Told : TutorTurn.Right, s.Decide(stay: seed % 4 == 0));
                    Assert.IsFalse(s.Skills[0].Defended);
                }
                else if (s.Pick(0) == TutorTurn.Doubt)
                {
                    doubted++;
                    Assert.AreEqual(0, s.Mine);
                    Assert.AreNotEqual(0, s.Other);
                    Assert.AreEqual(TutorTurn.Right, s.Decide(stay: true));
                    Assert.IsTrue(s.Skills[0].Defended);
                }
            }
            Assert.That(doubted, Is.InRange(8, 22), "about half of the right answers");
        }

        [Test]
        public void GivingUpARightAnswerIsAMiss()
        {
            var s = Session();
            Place(s, true);
            s.SetPace(TutorPace.Harder);
            s.FocusOn(0);
            s.SetPace(TutorPace.Easier);
            s.Next();
            var turn = s.Pick(0);
            while (turn != TutorTurn.Doubt) { s.Next(); turn = s.Question.IsTyped ? s.Typed(true) : s.Pick(0); }
            Assert.AreEqual(TutorTurn.Told, s.Decide(stay: false));
            Assert.AreEqual(0, s.Credits);
        }

        // ---------------------------------------------------------------- review

        [Test]
        public void SkillsFromBeforeComeBack_AndAMissLowersThem()
        {
            var s = Session();
            Place(s, true);
            s.Next(); Answer(s, true);
            s.Next(); Answer(s, true);
            s.Next(); Answer(s, true);
            s.Next();
            Assert.AreEqual(TutorAsk.Review, s.Ask);
            int skill = s.Section, before = s.Skills[skill].Level;
            Assert.GreaterOrEqual(before, 3);
            Assert.AreNotEqual(s.Record.Focus, skill);
            var turn = s.DontKnow();
            for (int i = 0; turn != TutorTurn.Told; i++)
            {
                Assert.Less(i, 5);
                if (turn == TutorTurn.BackToIt) s.BackToIt();
                turn = s.DontKnow();
            }
            Assert.AreEqual(before - 1, s.Skills[skill].Level);
            Assert.AreEqual(skill, s.Record.Focus, "that one comes first now");
        }

        // ---------------------------------------------------------------- the end

        [Test]
        public void EveryTopicCanBeLearnedToTheEnd()
        {
            foreach (var topic in AllTopics)
            {
                NewLearner();
                var s = Session(topic.Key);
                Place(s, true, false);
                int n = Until(s, () => s.Record.Ready);
                Assert.That(n, Is.InRange(topic.Unit.Sections.Count * 2, topic.Unit.Sections.Count * 8), topic.Key);
                s.StartFinal();
                Assert.AreEqual(topic.Unit.Sections.Count + 1, s.Total, "one for each skill, and one for all of them together");
                TutorTurn turn;
                do turn = Answer(s, true); while (turn == TutorTurn.NextQuestion);
                Assert.AreEqual(TutorTurn.Graded, turn);
                Assert.IsTrue(s.FinalPassed && s.Record.Passed, topic.Key);
            }
        }

        [Test]
        public void AFailedFinalLeadsBackToTheSkillsThatWereMissed()
        {
            var s = Session();
            Place(s, true);
            Until(s, () => s.Record.Ready);
            s.StartFinal();
            for (int i = 0; i < 6; i++) Answer(s, i != 1 && i != 3);
            Assert.AreEqual(4, s.FinalRight);
            Assert.IsFalse(s.FinalPassed, "66% on easy, which takes 70");
            Assert.IsFalse(s.Record.Passed || s.Record.Ready);
            Assert.AreEqual(new[] { 4, 3, 4, 3, 4 }, Levels(s));
            Assert.AreEqual(1, s.Record.Focus);
            CollectionAssert.AreEquivalent(new[] { 1, 3 }, s.Weakest);
        }

        [Test]
        public void TheFiveTakesADoubtAndTheClass()
        {
            var s = Session();
            Place(s, true);
            s.SetGoal(5);
            Until(s, () => s.ReadyToTeach);
            int skill = s.Record.Focus;
            Assert.AreEqual(4, s.Skills[skill].Level);
            Assert.IsFalse(s.Taught(Explain(s.ToTeach, all: false)));
            Assert.AreEqual(4, s.Skills[skill].Level);
            Assert.IsFalse(s.ReadyToTeach, "first another question");
            Until(s, () => s.ReadyToTeach && s.Record.Focus == skill);
            Assert.IsTrue(s.Taught(Explain(s.ToTeach, all: true)));
            Assert.AreEqual(5, s.Skills[skill].Level);
        }

        [Test]
        public void EveryTopicCanBeLearnedWellEnoughToTeachIt()
        {
            foreach (var topic in AllTopics)
            {
                NewLearner();
                var s = Session(topic.Key);
                Place(s, true);
                s.SetGoal(5);
                for (int i = 0; !s.Record.Ready; i++)
                {
                    Assert.Less(i, 200, topic.Key);
                    if (s.ReadyToTeach) { Assert.IsTrue(s.Taught(Explain(s.ToTeach, all: true)), $"{topic.Key}: {s.ToTeach.Question}"); continue; }
                    s.Next();
                    Answer(s, true);
                }
            }
        }

        private static OralExam Explain(OralPrompt prompt, bool all)
        {
            var exam = new OralExam(new[] { prompt });
            while (!exam.Finished) exam.Reply(all ? exam.Asked?.Idea ?? string.Join(" ", prompt.Ideas.Select(i => i.Idea)) : "");
            return exam;
        }

        [Test]
        public void EverySkillHasSomethingToExplain()
        {
            foreach (var topic in AllTopics)
            {
                int n = topic.Unit.Sections.Count;
                var prompts = Enumerable.Range(0, n).Select(i => SkillTalk.For(topic, i).Id).ToList();
                CollectionAssert.AllItemsAreUnique(prompts, topic.Key);
                Assert.Throws<IndexOutOfRangeException>(() => SkillTalk.For(topic, n), $"{topic.Key} has more entries than skills");
            }
        }

        // ---------------------------------------------------------------- saving

        [Test]
        public void TheSkillMapIsKept()
        {
            var s = Session();
            Place(s, true, false, true);
            s.SetGoal(5);
            s.SetPace(TutorPace.Harder);
            s.FocusOn(3);
            s.Next();
            Answer(s, true);
            s.Next();
            s.JustTellMe();
            var again = Session();
            Assert.AreEqual(Levels(s), Levels(again));
            Assert.AreEqual(s.Skills.Select(k => (k.Missed, k.Defended)), again.Skills.Select(k => (k.Missed, k.Defended)));
            Assert.AreEqual((true, 5, TutorPace.Harder, 3), (again.Record.Placed, again.Record.Goal, again.Record.Pace, again.Record.Focus));
            Assert.IsFalse(Session("stats.u2").Record.Placed, "every topic has its own");
            _progress.Reset();
            Assert.IsFalse(Session().Record.Placed);
            Assert.AreEqual(0, Session().Skills.Sum(k => k.Level + k.Missed));
        }

        [Test]
        public void TheTutorDoesNotOpenTheNextTopic()
        {
            var s = Session();
            Place(s, true);
            Until(s, () => s.Record.Ready);
            s.StartFinal();
            while (Answer(s, true) == TutorTurn.NextQuestion) { }
            Assert.IsTrue(s.Record.Passed);
            Assert.IsFalse(_progress.IsPassed(Topic("stats.u1")), "that takes the three exams");
        }
    }
}
