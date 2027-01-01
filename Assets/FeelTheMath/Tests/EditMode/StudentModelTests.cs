using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using FeelTheMath.Learning;
using FeelTheMath.Learning.Calc1;
using NUnit.Framework;

namespace FeelTheMath.Tests
{
    /// <summary>The trained student model: it loads, matches the Python reference exactly, and behaves sensibly.</summary>
    public class StudentModelTests
    {
        private static readonly Course Course = Calc1Course.Build();

        private static string ModelPath()
        {
            // Works from the Unity project (Assets/...) and from Tools~/MathsTests/bin/... in the plain .NET run.
            string dir = AppContext.BaseDirectory;
            for (int i = 0; i < 8 && dir != null; i++)
            {
                string p = Path.Combine(dir, "Assets", "FeelTheMath", "Resources", "StudentModel", "calc1-student-model.json");
                if (File.Exists(p)) return p;
                dir = Path.GetDirectoryName(dir);
            }
            string cwd = Path.Combine(Directory.GetCurrentDirectory(), "Assets", "FeelTheMath", "Resources", "StudentModel", "calc1-student-model.json");
            return cwd;
        }

        private static string _json;
        private static string Json => _json ??= File.ReadAllText(ModelPath());
        private static StudentModel _model;
        internal static StudentModel Model => _model ??= new StudentModel(Json);

        [Test]
        public void ModelCoversEveryQuestionAndSection()
        {
            foreach (var u in Course.Units)
            {
                for (int i = 0; i < u.Sections.Count; i++)
                    Assert.IsTrue(Model.KnowsSkill(Unit.SectionSkillKey(u.Number, i)), $"Unit {u.Number} section {i}: retrain the model after changing the course");
                Assert.IsTrue(Model.KnowsSkill(Unit.ExamSkillKey(u.Number)));
            }
            foreach (var q in Course.AllQuestions)
            {
                Assert.IsNotNull(q.Id, q.Prompt);
                Assert.IsTrue(Model.KnowsSkill(q.SkillKey), q.Id);
                Assert.IsTrue(Model.KnowsQuestion(q.Id), $"{q.Id}: retrain the model after adding a question");
            }
            Assert.AreEqual(Course.AllQuestions.Count(), Course.AllQuestions.Select(q => q.Id).Distinct().Count(), "question ids are unique");
        }

        [Test]
        public void MatchesThePythonReference()
        {
            // train_tutor.py stores a short answer sequence with the outputs of model.py's NumpyModel.
            var root = (Dictionary<string, object>)MiniJson.Parse(Json);
            var golden = (Dictionary<string, object>)root["golden"];
            var answers = (List<object>)golden["answers"];
            Assert.Greater(answers.Count, 5);
            var kinds = root.TryGetValue("kinds", out var kn) ? MiniJson.Strings(kn) : new string[0];
            var h = Model.NewState();
            foreach (Dictionary<string, object> a in answers)
            {
                string skill = (string)a["skill"], question = (string)a["question"];
                bool correct = (bool)a["correct"], choice = (bool)a["choice"];
                double gap = (double)a["gapDays"];
                var kind = a.TryGetValue("kind", out var kv) ? (AnswerSource)Array.IndexOf(kinds, (string)kv) : AnswerSource.Quiz;
                double p = Model.PredictCorrect(h, skill, question, choice, gap, kind);
                Assert.AreEqual((double)a["pBefore"], p, 1e-4, $"prediction before {question}");
                Model.Observe(h, skill, correct, choice, gap, kind);
            }
            var after = MiniJson.Numbers(golden["masteryAfter"]);
            for (int s = 0; s < after.Length; s++)
                Assert.AreEqual(after[s], Model.Mastery(h, Model.Skills[s]), 1e-4, $"mastery of {Model.Skills[s]}");
        }

        /// <summary>A learner who has worked through unit 1, getting about three in four right.</summary>
        private static Learner AfterUnitOne(out long time)
        {
            var learner = new Learner(Model);
            var rng = new Random(11);
            time = 1_700_000_000;
            foreach (var s in Course.Unit(1).Sections)
                foreach (var q in s.Practice.Concat(s.Pool)) learner.Record(q, rng.NextDouble() < 0.75, time += 90);
            return learner;
        }

        [Test]
        public void RightAnswersRaiseMasteryAndWrongOnesLowerIt()
        {
            var unit = Course.Unit(2);
            var q = unit.Sections[3].Pool.First(x => x.IsTyped);
            var good = AfterUnitOne(out long t);
            var bad = AfterUnitOne(out _);
            // Both get the first one right, then one keeps getting it right and the other keeps getting it wrong.
            good.Record(q, true, t + 60);
            bad.Record(q, true, t + 60);
            double start = good.Mastery(q.SkillKey);
            for (int i = 0; i < 4; i++) { good.Record(q, true, t + 120 + i * 60); bad.Record(q, false, t + 120 + i * 60); }
            Assert.Greater(good.Mastery(q.SkillKey), start, "more right answers raise the estimate");
            Assert.Less(bad.Mastery(q.SkillKey), start, "wrong answers lower it");
            Assert.Greater(good.Mastery(q.SkillKey), bad.Mastery(q.SkillKey) + 0.2);
            Assert.Greater(good.UnitTestPassChance(unit), bad.UnitTestPassChance(unit));
        }

        [Test]
        public void MultipleChoiceIsEasierThanTyped()
        {
            var learner = new Learner(Model);
            var q = Course.Unit(1).Sections[0].Pool.First();
            double typed = Model.PredictCorrect(learner.Model.NewState(), q.SkillKey, null, false, 0);
            double choice = Model.PredictCorrect(learner.Model.NewState(), q.SkillKey, null, true, 0);
            Assert.Greater(choice, typed, "multiple choice can be guessed");
        }

        [Test]
        public void SavedHistoryRebuildsTheSameEstimates()
        {
            var a = new Learner(Model);
            var rng = new Random(3);
            var qs = Course.Unit(1).AllQuestions.Concat(Course.Unit(2).AllQuestions).ToList();
            long t = 1_700_000_000;
            for (int i = 0; i < 40; i++) { t += rng.Next(30, 200000); a.Record(qs[rng.Next(qs.Count)], rng.NextDouble() < 0.6, t); }
            var b = new Learner(Model);
            b.Load(a.Save());
            Assert.AreEqual(40, b.Answers.Count);
            foreach (var s in Model.Skills) Assert.AreEqual(a.Mastery(s), b.Mastery(s), 1e-12, s);
            b.Load("garbage\n1 2\n");
            Assert.AreEqual(0, b.Answers.Count, "unreadable lines are skipped");
        }

        [Test]
        public void LongHistoriesKeepTheMostRecentAnswers()
        {
            var a = new Learner(Model);
            var rng = new Random(5);
            var qs = Course.AllQuestions.ToList();
            long t = 1_700_000_000;
            for (int i = 0; i < 600; i++) a.Record(qs[rng.Next(qs.Count)], rng.NextDouble() < 0.7, t += 120);
            Assert.LessOrEqual(a.Answers.Count, Learner.MaxAnswers, "stays within the length the model was trained on");
            Assert.GreaterOrEqual(a.Answers.Count, Learner.KeepAnswers);
            Assert.AreEqual(t, a.LastTime, "the newest answer is kept");
            var b = new Learner(Model);
            b.Load(a.Save());
            foreach (var s in Model.Skills) Assert.AreEqual(a.Mastery(s), b.Mastery(s), 1e-12, s);
        }

        [Test]
        public void PassChanceFollowsTheMasteryRule()
        {
            Assert.AreEqual(1.0, StudentModel.PassChance(new[] { 1.0, 1.0, 1.0, 1.0, 1.0 }), 1e-12);
            Assert.AreEqual(0.0, StudentModel.PassChance(new[] { 0.0, 0.0, 0.0, 0.0, 0.0, 0.0, 0.0, 0.0 }), 1e-12);
            // 8 questions at 50% each: need 7 or 8 right -> (8 + 1) / 256.
            Assert.AreEqual(9.0 / 256, StudentModel.PassChance(Enumerable.Repeat(0.5, 8).ToList()), 1e-12);
            Assert.Greater(StudentModel.PassChance(Enumerable.Repeat(0.9, 8).ToList()), StudentModel.PassChance(Enumerable.Repeat(0.8, 8).ToList()));
        }

        [Test]
        public void SmartPracticeStaysInOpenUnitsAndAvoidsRepeats()
        {
            var store = new MemoryProgressStore();
            var progress = new CourseProgress(store, Course.Id, Course.Units.Count);
            progress.MarkStarted(1);
            var learner = new Learner(Model);
            var candidates = SmartPractice.Candidates(Course, progress);
            Assert.IsTrue(candidates.All(c => c.unit.Number == 1), "only unit 1 is started");
            var rng = new Random(1);
            var skills = new List<string>();
            var recent = new List<string>();
            long t = 1_700_000_000;
            for (int i = 0; i < 12; i++)
            {
                var pick = SmartPractice.Next(learner, candidates, skills, recent, rng);
                Assert.AreEqual(1, pick.Question.Unit);
                Assert.IsNotEmpty(pick.Reason);
                if (recent.Count > 0) Assert.AreNotEqual(recent[recent.Count - 1], pick.Question.Id, "no question twice in a row");
                skills.Add(pick.Question.SkillKey);
                recent.Add(pick.Question.Id);
                if (recent.Count > 4) recent.RemoveAt(0);
                learner.Record(pick.Question, rng.NextDouble() < 0.5, t += 60);
            }
            Assert.Greater(skills.Distinct().Count(), 2, "practice spreads over several sections");
            for (int i = 2; i < skills.Count; i++)
                Assert.IsFalse(skills[i] == skills[i - 1] && skills[i] == skills[i - 2], "no section three times running");
        }

        [Test]
        public void SmartPracticeGoesForWeakerSections()
        {
            var store = new MemoryProgressStore();
            var progress = new CourseProgress(store, Course.Id, Course.Units.Count);
            progress.MarkStarted(1);
            var learner = new Learner(Model);
            var unit = Course.Unit(1);
            long t = 1_700_000_000;
            // Strong everywhere except section 3 (finding limits with algebra).
            for (int round = 0; round < 3; round++)
                for (int i = 0; i < unit.Sections.Count; i++)
                    foreach (var q in unit.Sections[i].Pool) learner.Record(q, i != 3, t += 60);
            var m = learner.UnitMastery(unit);
            for (int i = 0; i < m.Length; i++)
                if (i != 3) Assert.Greater(m[i], m[3], $"section {i} should be rated above the one always missed");
            var pick = SmartPractice.Next(learner, SmartPractice.Candidates(Course, progress), new List<string>(), new List<string>(), new Random(2));
            Assert.AreEqual(3, pick.Question.SectionIndex, $"picked {pick.Question.Skill}: {pick.Reason}");
            Assert.AreEqual(pick.Mastery < SmartPractice.ReviewBelow, pick.ShowIdea);
        }

        [Test]
        public void JsonReaderHandlesTheBasics()
        {
            var o = (Dictionary<string, object>)MiniJson.Parse("{\"a\": [1, -2.5e1, true, null], \"b\": \"x\\\"y\\u0041\", \"c\": {}}");
            CollectionAssert.AreEqual(new object[] { 1.0, -25.0, true, null }, (List<object>)o["a"]);
            Assert.AreEqual("x\"yA", o["b"]);
            Assert.Throws<FormatException>(() => MiniJson.Parse("{\"a\": }"));
        }
    }
}
