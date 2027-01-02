using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using FeelTheMath.Learning;
using FeelTheMath.Learning.Story;
using NUnit.Framework;

namespace FeelTheMath.Tests
{
    /// <summary>
    /// The student models of the story courses other than Calculus 1 (Resources/StudentModel/&lt;id&gt;-student-model.json,
    /// trained by Tools~/StudentModel with FTM_COURSE): each knows every question of its course, matches the Python
    /// reference, and Professor Quill reads it.
    /// </summary>
    public class CourseModelTests
    {
        public static IEnumerable<string> Courses => StoryBook.Courses.Select(c => c.Id).Where(id => id != Unit.Calc1Key);

        private static readonly Dictionary<string, (string json, StudentModel model)> Cache = new Dictionary<string, (string, StudentModel)>();

        private static string PathOf(string id)
        {
            string name = $"{id}-student-model.json";
            string dir = AppContext.BaseDirectory;
            for (int i = 0; i < 8 && dir != null; i++)
            {
                string p = Path.Combine(dir, "Assets", "FeelTheMath", "Resources", "StudentModel", name);
                if (File.Exists(p)) return p;
                dir = Path.GetDirectoryName(dir);
            }
            return Path.Combine(Directory.GetCurrentDirectory(), "Assets", "FeelTheMath", "Resources", "StudentModel", name);
        }

        private static (string json, StudentModel model) Load(string id)
        {
            if (Cache.TryGetValue(id, out var m)) return m;
            string path = PathOf(id);
            Assert.IsTrue(File.Exists(path), $"{id}: no model at {path}");
            string json = File.ReadAllText(path);
            return Cache[id] = (json, new StudentModel(json));
        }

        private static StoryCourse Course(string id) => StoryBook.Courses.First(c => c.Id == id);

        [TestCaseSource(nameof(Courses))]
        public void TheModelKnowsTheWholeCourse(string id)
        {
            var model = Load(id).model;
            foreach (var t in Course(id).Topics)
            {
                var u = t.Unit;
                for (int i = 0; i < u.Sections.Count; i++) Assert.IsTrue(model.KnowsSkill(u.SectionKey(i)), $"{u.SectionKey(i)}: retrain after changing the course");
                Assert.IsTrue(model.KnowsSkill(Unit.ExamSkillKey(u.Number, u.CourseKey)));
                foreach (var q in u.Sections.SelectMany(s => s.AllQuestions).Concat(u.ExamPool))
                    Assert.IsTrue(model.KnowsQuestion(q.Id), $"{q.Id}: retrain after adding a question");
            }
            Assert.IsFalse(model.KnowsSkill("calc1.u1.s0"), "one course per model");
            Assert.IsTrue(model.KnowsKind(AnswerSource.TutorFinal));
        }

        [TestCaseSource(nameof(Courses))]
        public void TheModelMatchesThePythonReference(string id)
        {
            var (json, model) = Load(id);
            var root = (Dictionary<string, object>)MiniJson.Parse(json);
            var golden = (Dictionary<string, object>)root["golden"];
            var kinds = MiniJson.Strings(root["kinds"]);
            var h = model.NewState();
            foreach (Dictionary<string, object> a in (List<object>)golden["answers"])
            {
                string skill = (string)a["skill"], question = (string)a["question"];
                bool correct = (bool)a["correct"], choice = (bool)a["choice"];
                double gap = (double)a["gapDays"];
                var kind = (AnswerSource)Array.IndexOf(kinds, (string)a["kind"]);
                Assert.AreEqual((double)a["pBefore"], model.PredictCorrect(h, skill, question, choice, gap, kind), 1e-4, question);
                model.Observe(h, skill, correct, choice, gap, kind);
            }
            var after = MiniJson.Numbers(golden["masteryAfter"]);
            for (int s = 0; s < after.Length; s++) Assert.AreEqual(after[s], model.Mastery(h, model.Skills[s]), 1e-4, model.Skills[s]);
        }

        [TestCaseSource(nameof(Courses))]
        public void QuillReadsTheModelAndItFollowsTheAnswers(string id)
        {
            var topic = Course(id).Topics[0];
            var learner = new Learner(Load(id).model);
            long time = 1_800_000_000;
            var s = new TutorSession(topic, new StoryProgress(new MemoryProgressStore()), new StoryExams(new Random(1)), new Random(1), learner);
            s.Answered += (q, right, kind) => learner.Record(q, right, time += 60, kind);
            Assert.IsTrue(s.UsesModel);
            s.StartPlacement();
            while (s.Ask == TutorAsk.Placement && !s.Record.Placed) s.DontKnow();
            double low = s.Estimate(0);
            Assert.That(s.Skills.Select(k => k.Level), Is.All.EqualTo(0), "nothing known, so everything starts at 0");
            for (int i = 0; i < 8; i++)
            {
                s.Next();
                var turn = s.Question.IsTyped ? s.Typed(true) : s.Pick(0);
                if (turn == TutorTurn.Doubt) s.Decide(stay: true);
            }
            Assert.Greater(s.Skills.Max(k => k.Level), 0, "right answers raise a level");
            Assert.Greater(Enumerable.Range(0, s.Skills.Count).Max(s.Estimate), low, "and the model's estimates go up");
        }

        /// <summary>A right answer about one skill often leaves the chance to pass as it was. Then, and only then, the map says why.</summary>
        [Test]
        public void WhenOneSkillIsNotEnoughForTheFinalTheSessionSaysSo()
        {
            int notEnough = 0, other = 0;
            foreach (var topic in Course("linalg2").Topics)
            {
                var learner = new Learner(Load("linalg2").model);
                long time = 1_800_000_000;
                foreach (var q in topic.Unit.Sections.SelectMany(x => x.AllQuestions)) learner.Record(q, false, time += 90, AnswerSource.Quiz);
                var s = new TutorSession(topic, new StoryProgress(new MemoryProgressStore()), new StoryExams(new Random(1)), new Random(1), learner);
                s.Answered += (q, right, kind) => learner.Record(q, right, time += 60, kind);
                void Answer(bool right)
                {
                    var turn = s.Question.IsTyped ? s.Typed(right) : s.Pick(right ? 0 : 1);
                    if (turn == TutorTurn.Doubt) s.Decide(stay: true);
                }
                s.StartPlacement();
                while (s.Ask == TutorAsk.Placement && !s.Record.Placed) Answer(true);
                for (int i = 0; !s.Record.Ready; i++) { Assert.Less(i, 300); s.Next(); Answer(true); }
                Assert.IsFalse(s.OneSkillWasNotEnough, "nothing came once more yet");
                for (int i = 0; i < 6 && s.BeforeTheFinal >= 0 && s.Record.Ready; i++)
                {
                    int skill = s.BeforeTheFinal;
                    double own = Math.Round(100 * s.Estimate(skill)), chance = Math.Round(100 * s.FinalChance);
                    s.ReviewFirst(skill);
                    s.Next();
                    Assert.AreEqual(skill, s.OnceMore);
                    Answer(i != 5);
                    bool helped = Math.Round(100 * s.Estimate(skill)) > own, rose = Math.Round(100 * s.FinalChance) > chance;
                    Assert.AreEqual(helped && !rose, s.OneSkillWasNotEnough);
                    if (helped && !rose) notEnough++; else other++;
                }
                s.Next();
                Assert.AreEqual(-1, s.OnceMore, "over with the question after it");
                Assert.IsFalse(s.OneSkillWasNotEnough);
            }
            TestContext.WriteLine($"not enough {notEnough}, other {other}");
            Assert.Greater(notEnough, 0, "it does happen");
            Assert.Greater(other, 0, "but not always");
        }
    }
}
