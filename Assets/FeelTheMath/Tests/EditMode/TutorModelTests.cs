using System;
using System.Collections.Generic;
using System.Linq;
using FeelTheMath.Learning;
using FeelTheMath.Learning.Story;
using NUnit.Framework;

namespace FeelTheMath.Tests.EditMode
{
    /// <summary>
    /// Professor Quill with the student model: every answer reaches the model with its kind, the model has learned what
    /// each kind is worth, and the tutor reads the model back where it covers the course.
    /// </summary>
    public class TutorModelTests
    {
        private static StoryTopic Topic(string key) => StoryBook.Courses.SelectMany(c => c.Topics).First(t => t.Key == key);
        private static StudentModel Model => StudentModelTests.Model;

        private StoryProgress _progress;
        private Learner _learner;
        private long _time;
        private readonly List<AnswerSource> _kinds = new List<AnswerSource>();

        [SetUp]
        public void NewLearner()
        {
            _progress = new StoryProgress(new MemoryProgressStore());
            _learner = new Learner(Model);
            _time = 1_800_000_000;
            _kinds.Clear();
        }

        [TearDown]
        public void RulesPickReviews() => TutorSession.ModelPicksReviews = false;

        /// <summary>A lesson with Quill, whose answers go to the learner's model as in the app (Tutor.RecordAnswer).</summary>
        private TutorSession Session(string key = "calc1.u1", int seed = 1, bool model = true)
        {
            var s = new TutorSession(Topic(key), _progress, new StoryExams(new Random(seed)), new Random(seed), model ? _learner : null);
            s.Answered += (q, right, kind) =>
            {
                _kinds.Add(kind);
                if (Model.KnowsSkill(q.SkillKey)) _learner.Record(q, right, _time += 60, kind);
            };
            return s;
        }

        private static TutorTurn Answer(TutorSession s, bool right)
        {
            var turn = s.Question.IsTyped ? s.Typed(right) : s.Pick(right ? 0 : 1);
            return turn == TutorTurn.Doubt ? s.Decide(stay: true) : turn;
        }

        private static void Place(TutorSession s, bool right)
        {
            s.StartPlacement();
            while (s.Ask == TutorAsk.Placement && !s.Record.Placed) if (right) Answer(s, true); else s.DontKnow();
        }

        private static int[] Levels(TutorSession s) => s.Skills.Select(k => k.Level).ToArray();

        /// <summary>Earlier answers outside the tutor, a day before: quiz answers to every question of these sections.</summary>
        private void Before(string topic, Func<int, bool> right, params int[] sections)
        {
            var unit = Topic(topic).Unit;
            foreach (int i in sections.Length > 0 ? sections : Enumerable.Range(0, unit.Sections.Count).ToArray())
                foreach (var q in unit.Sections[i].AllQuestions) _learner.Record(q, right(i), _time += 90, AnswerSource.Quiz);
            _time += 86400;
        }

        // ---------------------------------------------------------------- what the model is told

        [Test]
        public void EveryAnswerReachesTheModelWithItsKind()
        {
            var s = Session();
            Assert.IsTrue(s.UsesModel);
            Place(s, true);
            CollectionAssert.AreEqual(Enumerable.Repeat(AnswerSource.TutorPlacement, 5), _kinds, "five placement questions");

            s.SetPace(TutorPace.Harder);
            s.Next();
            while (s.Ask != TutorAsk.Focus || !s.Question.IsTyped || !Topic("calc1.u1").Unit.Sections[s.Section].AllQuestions.Any(q => !q.IsTyped))
            {
                Answer(s, true);
                s.Next();
            }
            _kinds.Clear();
            Assert.AreEqual(TutorTurn.StepBack, s.Typed(false));
            Assert.AreEqual(TutorTurn.BackToIt, s.Pick(1));
            s.BackToIt();
            Assert.AreEqual(TutorTurn.Hint, s.Typed(false));
            Assert.AreEqual(TutorTurn.Told, s.Typed(false));
            s.Next();
            Assert.AreEqual(TutorAsk.Retest, s.Ask);
            Answer(s, true);
            CollectionAssert.AreEqual(new[] { AnswerSource.TutorQuestion, AnswerSource.TutorStepBack, AnswerSource.TutorHelped, AnswerSource.TutorHelped, AnswerSource.TutorRetest },
                _kinds.Take(5), "first try, the simpler question, the try after it, the try with a hint, the retest");
            Assert.That(_kinds.Skip(5), Is.All.EqualTo(AnswerSource.TutorDoubt), "and a doubt, if the retest had choices");

            _kinds.Clear();
            for (int i = 0; i < 12 && !_kinds.Contains(AnswerSource.TutorReview); i++) { s.Next(); Answer(s, true); }
            CollectionAssert.Contains(_kinds, AnswerSource.TutorReview, "skills from before come back");

            for (int i = 0; !s.Record.Ready; i++) { Assert.Less(i, 300); s.Next(); Answer(s, true); }
            _kinds.Clear();
            s.StartFinal();
            while (Answer(s, true) == TutorTurn.NextQuestion) { }
            CollectionAssert.AreEqual(Enumerable.Repeat(AnswerSource.TutorFinal, s.Total), _kinds);
            Assert.IsTrue(_learner.Answers.All(a => Model.KnowsKind(a.Kind)), "the model was trained with every kind");
        }

        [Test]
        public void TutorAnswersAreSavedWithTheirKinds()
        {
            var s = Session();
            Place(s, true);
            for (int i = 0; i < 20; i++) { s.Next(); Answer(s, i % 3 != 0); }
            var again = new Learner(Model);
            again.Load(_learner.Save());
            CollectionAssert.AreEqual(_learner.Answers.Select(a => a.Kind), again.Answers.Select(a => a.Kind));
            Assert.AreEqual(_learner.Mastery("calc1.u1.s0"), again.Mastery("calc1.u1.s0"), 1e-12);
        }

        // ---------------------------------------------------------------- what the model makes of it

        /// <summary>Two learners with the same wrong answers to a question, then the same right answer: after an explanation, or on its own.</summary>
        [Test]
        public void ARightAnswerRightAfterAnExplanationCountsForLess()
        {
            int less = 0, all = 0;
            foreach (var topic in new[] { "calc1.u1", "calc1.u2", "calc1.u3", "calc1.u4" })
            {
                var unit = Topic(topic).Unit;
                for (int i = 0; i < unit.Sections.Count; i++)
                {
                    var typed = unit.Sections[i].AllQuestions.Where(q => q.IsTyped).ToList();
                    if (typed.Count < 2) continue;
                    double After(AnswerSource kind)
                    {
                        var l = new Learner(Model);
                        long t = 1_800_000_000;
                        l.Record(typed[0], false, t += 60, AnswerSource.TutorQuestion);
                        l.Record(typed[0], false, t += 60, AnswerSource.TutorHelped);
                        l.Record(typed[0], false, t += 60, AnswerSource.TutorHelped);
                        l.Record(typed[1], true, t += 60, kind);
                        return l.Mastery(unit.SectionKey(i));
                    }
                    all++;
                    if (After(AnswerSource.TutorRetest) < After(AnswerSource.TutorQuestion)) less++;
                }
            }
            Assert.Greater(all, 10);
            Assert.GreaterOrEqual(less, all * 9 / 10, $"{less} of {all} sections");
        }

        [Test]
        public void TheModelExpectsHelpToMakeAnAnswerEasier()
        {
            var unit = Topic("calc1.u2").Unit;
            var h = Model.NewState();
            foreach (var q in unit.Sections[1].AllQuestions) Model.Observe(h, q.SkillKey, false, !q.IsTyped, 0.01, AnswerSource.TutorQuestion);
            var typed = unit.Sections[1].AllQuestions.First(q => q.IsTyped);
            double P(AnswerSource kind) => Model.PredictCorrect(h, typed.SkillKey, typed.Id, false, 0.001, kind);
            Assert.Greater(P(AnswerSource.TutorHelped), P(AnswerSource.TutorQuestion), "a hint or the simpler question before");
            Assert.Greater(P(AnswerSource.TutorRetest), P(AnswerSource.TutorReview), "right after an explanation, rather than without warning");
            Assert.AreEqual(P(AnswerSource.Quiz), P(AnswerSource.Practice), 1e-12, "the kinds from before keep their meaning");
        }

        // ---------------------------------------------------------------- what Quill does with the model

        [Test]
        public void UnaskedSkillsStartWhereTheModelPutsThem()
        {
            var rules = Session(model: false);
            Place(rules, true);
            var byRules = Levels(rules);

            NewLearner();
            Before("calc1.u1", i => true);
            var s = Session();
            Place(s, true);
            Assert.IsTrue(s.PlacedByModel);
            var asked = TutorSession.Probes(s.Skills.Count);
            for (int i = 0; i < s.Skills.Count; i++)
            {
                if (asked.Contains(i)) { Assert.AreEqual(byRules[i], s.Skills[i].Level, "asked skills go by their answers"); continue; }
                Assert.AreEqual(TutorSession.LevelFor(s.Estimate(i)), s.Skills[i].Level);
                Assert.GreaterOrEqual(s.Skills[i].Level, byRules[i], $"skill {i + 1}: everything right before, so no less than the rules' guess");
            }
            Assert.LessOrEqual(Levels(s).Max(), 3, "a placement never starts above 3");

            NewLearner();
            Before("calc1.u1", i => false);
            var weak = Session();
            Place(weak, false);
            Assert.That(Levels(weak), Is.All.EqualTo(0), "everything wrong before, and nothing known now");
        }

        [Test]
        public void AFourWaitsUntilTheModelAgrees()
        {
            Before("calc1.u1", i => false);   // everything wrong before
            var s = Session();
            Place(s, true);
            s.FocusOn(4);
            Assert.AreEqual(3, s.Skills[4].Level, "the placement asked a typed question about it");
            int held = 0;
            for (int i = 0; s.Skills[4].Level < 4; i++)
            {
                Assert.Less(i, 40);
                s.Next();
                Answer(s, true);
                if (s.Held && s.Section == 4) { held++; Assert.Less(s.Estimate(4), TutorSession.FourAt); }
            }
            Assert.That(held, Is.InRange(1, TutorSession.HoldAtMost), "the model wanted more, but only so much");

            NewLearner();
            Before("calc1.u1", i => false);
            var rules = Session(model: false);
            Place(rules, true);
            rules.FocusOn(4);
            for (int i = 0; rules.Skills[4].Level < 4; i++) { Assert.Less(i, 40); rules.Next(); Answer(rules, true); Assert.IsFalse(rules.Held); }
        }

        [Test]
        public void AReviewTakesTheSkillFromBeforeThatTheModelRatesLowest()
        {
            TutorSession.ModelPicksReviews = true;
            Before("calc1.u1", i => i != 5);   // skill 6 went wrong every time before
            var s = Session();
            Place(s, true);
            Assert.AreEqual(3, s.Skills[4].Level);
            Assert.AreEqual(3, s.Skills[5].Level);
            int review = -1;
            for (int i = 0; i < 4; i++)
            {
                s.Next();
                if (s.Ask == TutorAsk.Review) { review = s.Section; break; }
                Answer(s, true);
            }
            Assert.AreEqual(5, review, "the weak one, though skill 5 waited as long");
            Assert.IsTrue(s.ReviewByModel);
            Assert.Less(s.Estimate(5), s.Estimate(4));

            NewLearner();
            Before("calc1.u1", i => i != 5);
            var rules = Session(model: false);
            Place(rules, true);
            for (int i = 0; i < 4; i++)
            {
                rules.Next();
                if (rules.Ask == TutorAsk.Review) { review = rules.Section; break; }
                Answer(rules, true);
            }
            Assert.AreEqual(4, review, "the rules take the first of those that waited longest");
            Assert.IsFalse(rules.ReviewByModel);
        }

        [Test]
        public void InTheAppTheRulesPickTheReviewsEvenWithTheModel()
        {
            Assert.IsFalse(TutorSession.ModelPicksReviews);
            Before("calc1.u1", i => i != 5);   // skill 6 went wrong every time before
            var s = Session();
            Place(s, true);
            int review = -1;
            for (int i = 0; i < 4; i++)
            {
                s.Next();
                Assert.IsFalse(s.EarlyReview);
                if (s.Ask == TutorAsk.Review) { review = s.Section; break; }
                Answer(s, true);
            }
            Assert.AreEqual(4, review, "the first of those that waited longest, as by the rules alone");
            Assert.IsFalse(s.ReviewByModel);
        }

        [Test]
        public void ASkillThatSlipsComesBackEarly()
        {
            TutorSession.ModelPicksReviews = true;
            var s = Session();
            Place(s, true);
            s.Next();
            Answer(s, true);
            Assert.AreNotEqual(TutorAsk.Review, s.Ask);
            Before("calc1.u1", i => false, 5);   // then skill 6 goes wrong everywhere else
            Before("calc1.u1", i => false, 5);
            Assert.Less(s.Estimate(5), TutorSession.EarlyReviewBelow);
            s.Next();
            Assert.AreEqual(TutorAsk.Review, s.Ask, "the second question, not the fourth");
            Assert.AreEqual(5, s.Section);
            Assert.IsTrue(s.EarlyReview);

            NewLearner();
            var rules = Session(model: false);
            Place(rules, true);
            rules.Next(); Answer(rules, true);
            Before("calc1.u1", i => false, 5);
            rules.Next();
            Assert.AreNotEqual(TutorAsk.Review, rules.Ask, "the rules wait for every fourth question");
        }

        [Test]
        public void BeforeAnUnlikelyFinalTheWeakestSkillComesOnceMore()
        {
            Before("calc1.u1", i => false);   // everything wrong before: a few right answers to Quill don't make a final likely
            var s = Session();
            Place(s, true);
            for (int i = 0; !s.Record.Ready; i++) { Assert.Less(i, 300); s.Next(); Answer(s, true); }
            double chance = s.FinalChance;
            Assert.Less(chance, TutorSession.FinalBelow);
            int weakest = Enumerable.Range(0, s.Skills.Count).OrderBy(s.Estimate).First();
            Assert.AreEqual(weakest, s.BeforeTheFinal);
            s.ReviewFirst(s.BeforeTheFinal);
            s.Next();
            Assert.AreEqual(TutorAsk.Review, s.Ask);
            Assert.AreEqual(weakest, s.Section);
            Assert.AreEqual(AnswerSource.TutorReview, s.AnswerKind);
            Answer(s, true);
            Assert.Greater(s.FinalChance, chance, "a right answer about the weakest skill makes the final more likely");

            NewLearner();
            var strong = Session();
            Place(strong, true);
            for (int i = 0; !strong.Record.Ready; i++) { Assert.Less(i, 300); strong.Next(); Answer(strong, true); }
            Assert.Greater(strong.FinalChance, chance, "the same with nothing wrong before");
        }

        [Test]
        public void WhereTheModelDoesNotReachQuillGoesByTheRules()
        {
            var s = Session("stats.u1");
            Assert.IsFalse(s.UsesModel, "Calculus 1's model doesn't know Statistics");
            Assert.IsNaN(s.Estimate(0));
            Assert.IsNaN(s.FinalChance);
            Assert.AreEqual(-1, s.BeforeTheFinal);
            Place(s, true);
            Assert.IsFalse(s.PlacedByModel);
            Assert.AreEqual(5, _kinds.Count, "its answers are still told, for a model that may know them one day");
            Assert.AreEqual(0, _learner.Answers.Count);
        }
    }
}
