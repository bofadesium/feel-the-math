using System;
using System.Collections.Generic;
using System.Linq;
using FeelTheMath.Learning;
using FeelTheMath.Learning.Calc1;
using FeelTheMath.Learning.Calc2;
using FeelTheMath.Learning.Calc3;
using FeelTheMath.Learning.Electromagnetism;
using FeelTheMath.Learning.LinearAlgebra;
using FeelTheMath.Learning.Odes;
using FeelTheMath.Learning.Precalc;
using FeelTheMath.Learning.Statistics;
using NUnit.Framework;

namespace FeelTheMath.Tests
{
    /// <summary>
    /// Checks every question in each course: well-formed, answerable, and (where possible) independently computed.
    /// Runs once for each of the nine courses.
    /// </summary>
    [TestFixture(PrecalcCourse.Id)]
    [TestFixture(StatisticsCourse.Id)]
    [TestFixture(Calc1Course.Id)]
    [TestFixture(Calc2Course.Id)]
    [TestFixture(Calc3Course.Id)]
    [TestFixture(LinearAlgebra1Course.Id)]
    [TestFixture(LinearAlgebra2Course.Id)]
    [TestFixture(OdeCourse.Id)]
    [TestFixture(ElectromagnetismCourse.Id)]
    public class CourseContentTests
    {
        private readonly Course Course;
        private readonly string[] _unitTitles;
        /// <summary>How many answers must be checked by an independent computation.</summary>
        private readonly int _minVerified;

        public CourseContentTests(string courseId)
        {
            switch (courseId)
            {
                case PrecalcCourse.Id:
                    Course = PrecalcCourse.Build();
                    _unitTitles = new[] { "Lines and rate of change", "Functions and graphs", "Algebra for calculus", "Polynomials and rational functions",
                                          "Exponentials and logs", "Trig and the unit circle" };
                    _minVerified = 110;
                    break;
                case Calc1Course.Id:
                    Course = Calc1Course.Build();
                    _unitTitles = new[] { "Limits and continuity", "Derivatives: definition and basic rules", "Derivatives: chain rule and other advanced topics",
                                          "Applications of derivatives", "Analyzing functions", "Integrals", "Differential equations", "Applications of integrals" };
                    _minVerified = 80;
                    break;
                case Calc2Course.Id:
                    Course = Calc2Course.Build();
                    _unitTitles = new[] { "Integrals review", "Integration techniques", "Differential equations", "Applications of integrals",
                                          "Parametric equations, polar coordinates, and vector-valued functions", "Series" };
                    _minVerified = 80;
                    break;
                case StatisticsCourse.Id:
                    Course = StatisticsCourse.Build();
                    _unitTitles = new[] { "Describing data", "Two variables", "Probability", "Random variables and distributions",
                                          "Sampling and confidence intervals", "Hypothesis tests" };
                    _minVerified = 120;
                    break;
                case Calc3Course.Id:
                    Course = Calc3Course.Build();
                    _unitTitles = new[] { "Vectors and space", "Curves and motion in space", "Partial derivatives and the gradient", "Highs, lows and constraints",
                                          "Multiple integrals", "Vector fields and the big theorems" };
                    _minVerified = 120;
                    break;
                case LinearAlgebra1Course.Id:
                    Course = LinearAlgebra1Course.Build();
                    _unitTitles = new[] { "Systems of linear equations", "Vectors, span and independence", "Matrices as transformations", "Determinants",
                                          "Subspaces, basis and rank" };
                    _minVerified = 100;
                    break;
                case LinearAlgebra2Course.Id:
                    Course = LinearAlgebra2Course.Build();
                    _unitTitles = new[] { "Eigenvalues and eigenvectors", "Diagonalization and powers", "Orthogonality", "Least squares", "Symmetric matrices and the SVD" };
                    _minVerified = 100;
                    break;
                case OdeCourse.Id:
                    Course = OdeCourse.Build();
                    _unitTitles = new[] { "First-order equations", "Modelling with equations", "Second-order linear equations", "Oscillation and resonance",
                                          "The Laplace transform", "Systems of equations" };
                    _minVerified = 120;
                    break;
                case ElectromagnetismCourse.Id:
                    Course = ElectromagnetismCourse.Build();
                    _unitTitles = new[] { "Charge, force and field", "Gauss, potential and capacitors", "Circuits", "Magnetism", "Induction", "Maxwell's equations and waves" };
                    _minVerified = 120;
                    break;
                default: throw new ArgumentException(courseId);
            }
        }

        private IEnumerable<Question> AllQuestions => Course.AllQuestions;

        private static string Where(Question q) => $"Unit {q.Unit}, \"{q.Skill}\": {q.Prompt}";

        [Test]
        public void UnitsInOrder()
        {
            Assert.AreEqual(_unitTitles.Length, Course.Units.Count);
            for (int i = 0; i < Course.Units.Count; i++) Assert.AreEqual(i + 1, Course.Units[i].Number);
            CollectionAssert.AreEqual(_unitTitles, Course.Units.Select(u => u.Title).ToArray());
        }

        [Test]
        public void EveryUnitIsComplete()
        {
            foreach (var u in Course.Units)
            {
                Assert.GreaterOrEqual(u.Sections.Count, 5, $"Unit {u.Number} sections");
                Assert.LessOrEqual(u.ShortTitle.Length, 24, $"Unit {u.Number} short title must fit a menu button");
                Assert.IsNotEmpty(u.Summary);
                Assert.GreaterOrEqual(u.QuizAfter.Count, 2, $"Unit {u.Number} quizzes");
                for (int k = 0; k < u.QuizAfter.Count; k++)
                {
                    Assert.Less(u.QuizAfter[k], u.Sections.Count, $"Unit {u.Number} quiz {k + 1} is after a real section");
                    if (k > 0) Assert.Greater(u.QuizAfter[k], u.QuizAfter[k - 1], $"Unit {u.Number} quizzes in order");
                }
                foreach (var s in u.Sections)
                {
                    string at = $"Unit {u.Number} \"{s.Title}\"";
                    Assert.IsNotEmpty(s.Idea, at);
                    Assert.IsNotEmpty(s.Example, at);
                    Assert.GreaterOrEqual(s.Skills.Count, 1, at);
                    Assert.GreaterOrEqual(s.Practice.Count, 1, at + " practice");
                    Assert.GreaterOrEqual(s.Pool.Count, 2, at + " pool");
                    foreach (var q in s.Practice) Assert.IsNotNull(q.Hint, $"{at}: practice questions need a hint: {q.Prompt}");
                }
                Assert.GreaterOrEqual(u.ExamPool.Count, Course.ExamQuestionsPerUnit + 2, $"Unit {u.Number} exam pool");
                Assert.IsTrue(u.ExamPool.All(q => q.IsTyped), $"Unit {u.Number}: the exam is typed or spoken, so its questions must be typed");
            }
        }

        [Test]
        public void QuestionsAreWellFormed()
        {
            var prompts = new HashSet<string>();
            foreach (var q in AllQuestions)
            {
                Assert.IsNotEmpty(q.Prompt, Where(q));
                Assert.IsNotEmpty(q.Explanation, Where(q));
                Assert.IsTrue(prompts.Add(q.Prompt), "Duplicate question: " + Where(q));
                if (q.IsTyped) continue;
                Assert.GreaterOrEqual(q.Choices.Count, 3, Where(q));
                Assert.LessOrEqual(q.Choices.Count, 4, Where(q) + " (the board has room for 4 choices)");
                Assert.AreEqual(q.Choices.Count, q.Choices.Distinct().Count(), "Duplicate choice: " + Where(q));
            }
        }

        [Test]
        public void TypedAnswerKeysAcceptTheirOwnAnswer()
        {
            foreach (var q in AllQuestions.Where(q => q.IsTyped))
            {
                var key = q.Answer;
                string answer = key.Kind == AnswerKind.Keyword
                    ? (key.Word == AnswerWord.DoesNotExist ? "DNE" : key.Word == AnswerWord.Infinity ? "inf" : "-inf")
                    : key.Display;
                var r = q.Check(answer);
                Assert.IsTrue(r.Understood, $"{Where(q)} -> cannot read its own answer \"{answer}\": {r.Note}");
                Assert.IsTrue(r.Correct, $"{Where(q)} -> rejects its own answer \"{answer}\"");
                Assert.IsFalse(q.Check("12345.678").Correct, $"{Where(q)} -> accepts nonsense");
            }
        }

        [Test]
        public void IndependentlyComputedAnswersAgree()
        {
            int checkedValues = 0, checkedFunctions = 0;
            foreach (var q in AllQuestions)
            {
                if (q.VerifyValue != null)
                {
                    Assert.AreEqual(AnswerKind.Number, q.Answer.Kind, Where(q));
                    double v = q.VerifyValue();
                    Assert.AreEqual(q.Answer.Value, v, 1e-3 * Math.Max(1, Math.Abs(v)), Where(q));
                    checkedValues++;
                }
                if (q.VerifyFunction != null)
                {
                    Assert.AreEqual(AnswerKind.Expression, q.Answer.Kind, Where(q));
                    var e = q.Answer.Expected;
                    int compared = 0;
                    for (double x = 0.11; x < 2.6; x += 0.13)
                    {
                        double expected = q.VerifyFunction(x), got = e.Evaluate(new Dictionary<string, double> { [e.Variables.Contains("t") ? "t" : "x"] = x });
                        if (double.IsNaN(expected) || double.IsNaN(got) || Math.Abs(expected) > 1e6) continue;
                        Assert.AreEqual(expected, got, 2e-3 * Math.Max(1, Math.Abs(expected)), $"{Where(q)} at x = {x}");
                        compared++;
                    }
                    Assert.GreaterOrEqual(compared, 6, Where(q));
                    checkedFunctions++;
                }
                if (q.VerifySurface != null)
                {
                    Assert.AreEqual(AnswerKind.Expression, q.Answer.Kind, Where(q));
                    for (double x = 0.3; x < 2.5; x += 0.45)
                        for (double y = 0.2; y < 2.5; y += 0.55)
                        {
                            double expected = q.VerifySurface(x, y), got = q.Answer.Expected.Evaluate(new Dictionary<string, double> { ["x"] = x, ["y"] = y });
                            Assert.AreEqual(expected, got, 2e-3 * Math.Max(1, Math.Abs(expected)), $"{Where(q)} at x = {x}, y = {y}");
                        }
                    checkedFunctions++;
                }
            }
            Assert.GreaterOrEqual(checkedValues + checkedFunctions, _minVerified, "Most computable answers should be checked independently");
        }

        [Test]
        public void UnitTestsCoverEverySection()
        {
            var rng = new Random(7);
            foreach (var u in Course.Units)
            {
                for (int trial = 0; trial < 20; trial++)
                {
                    var test = u.DrawUnitTest(rng);
                    Assert.GreaterOrEqual(test.Count, Unit.MinUnitTestLength, $"Unit {u.Number}");
                    Assert.AreEqual(test.Count, test.Distinct().Count(), $"Unit {u.Number} test repeats a question");
                    foreach (var s in u.Sections)
                        Assert.IsTrue(test.Any(q => s.Pool.Contains(q)), $"Unit {u.Number} test misses \"{s.Title}\"");
                    Assert.IsFalse(test.Any(q => u.Sections.Any(s => s.Practice.Contains(q))), "Practice questions stay out of tests");
                }
            }
        }

        [Test]
        public void QuizzesDrawFromTheirOwnSections()
        {
            var rng = new Random(3);
            foreach (var u in Course.Units)
            {
                for (int k = 0; k < u.QuizAfter.Count; k++)
                {
                    var (first, last) = u.QuizRange(k);
                    var allowed = Enumerable.Range(first, last - first + 1).SelectMany(i => u.Sections[i].Pool).ToList();
                    var quiz = u.DrawQuiz(k, rng);
                    Assert.GreaterOrEqual(quiz.Count, Unit.MinQuizLength, $"Unit {u.Number} quiz {k + 1}");
                    Assert.IsTrue(quiz.All(allowed.Contains), $"Unit {u.Number} quiz {k + 1} uses a later section");
                }
            }
        }

        [Test]
        public void TheExamCoversEveryUnit()
        {
            var exam = Course.DrawExam(new Random(1));
            int units = Course.Units.Count;
            Assert.AreEqual(units * Course.ExamQuestionsPerUnit, exam.Count);
            for (int u = 1; u <= units; u++) Assert.AreEqual(Course.ExamQuestionsPerUnit, exam.Count(q => q.Unit == u), $"Unit {u}");
            Assert.IsTrue(exam.All(q => q.IsTyped));
            Assert.AreEqual(exam.Count, exam.Distinct().Count());
            Assert.AreNotEqual(string.Join("|", exam.Select(q => q.Prompt)), string.Join("|", Course.DrawExam(new Random(2)).Select(q => q.Prompt)),
                "Retakes draw different questions");
        }

        /// <summary>A question from the attempt before comes back only when there is no other one left.</summary>
        [Test]
        public void ARetakeAsksOtherQuestions()
        {
            var rng = new Random(7);
            for (int round = 0; round < 20; round++)
            {
                foreach (var u in Course.Units)
                {
                    IEnumerable<Question> Section(Question q) => u.Sections[q.SectionIndex].Pool;
                    Compare(before => u.DrawUnitTest(rng, before), Section);
                    for (int k = 0; k < u.QuizAfter.Count; k++) { int quiz = k; Compare(before => u.DrawQuiz(quiz, rng, before), Section); }
                }
                Compare(before => Course.DrawExam(rng, before: before), q => Course.Unit(q.Unit).ExamPool);
            }

            void Compare(Func<List<Question>, List<Question>> draw, Func<Question, IEnumerable<Question>> pool)
            {
                var first = draw(null);
                var again = draw(first);
                Assert.AreEqual(first.Count, again.Count);
                Assert.AreEqual(again.Count, again.Distinct().Count());
                foreach (var q in again.Where(first.Contains))
                    Assert.IsEmpty(pool(q).Except(first).Except(again), "asked again, although there were others: " + q.Prompt);
            }
        }

        [Test]
        public void SkillKeysAndIdsBelongToThisCourse()
        {
            // The student model looks answers up by skill key: two courses' Unit 1 must never share one.
            var all = Course.Units.SelectMany(u => u.AllQuestions).ToList();
            foreach (var q in all)
            {
                StringAssert.StartsWith(Course.Id + ".u", q.SkillKey, q.Prompt);
                StringAssert.StartsWith(q.SkillKey + ".", q.Id, q.Prompt);
            }
            Assert.AreEqual(all.Count, all.Select(q => q.Id).Distinct().Count(), "question ids must be unique");
        }
    }
}
