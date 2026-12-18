using System;
using System.Collections.Generic;
using FeelTheMath.Learning;
using NUnit.Framework;

namespace FeelTheMath.Tests
{
    public class MathExpressionTests
    {
        private static double Eval(string s, double x = 0) => MathExpression.Parse(s).Evaluate(x);

        [TestCase("2+3*4", 0, 14)]
        [TestCase("2x", 3, 6)]
        [TestCase("3(x+1)", 2, 9)]
        [TestCase("-x^2", 3, -9)]
        [TestCase("2^3^2", 0, 512)]
        [TestCase("x/2x", 4, 8)]                 // left to right, like a calculator: (x/2)*x
        [TestCase("(x+1)(x-1)", 3, 8)]
        [TestCase("1/2", 0, 0.5)]
        [TestCase(".5x", 4, 2)]
        [TestCase("2*-3", 0, -6)]
        [TestCase("x - -1", 1, 2)]
        [TestCase("(-8)^(1/3)", 0, -2)]
        public void Arithmetic(string text, double x, double expected) => Assert.AreEqual(expected, Eval(text, x), 1e-12);

        [Test]
        public void FunctionsWithAndWithoutBrackets()
        {
            double x = 0.7;
            Assert.AreEqual(Math.Sin(2 * x), Eval("sin 2x", x), 1e-12, "sin 2x means sin(2x)");
            Assert.AreEqual(Math.Sin(x) * Math.Cos(x), Eval("sin x cos x", x), 1e-12, "a function argument stops at the next function");
            Assert.AreEqual(Math.Sin(x * x), Eval("sin x^2", x), 1e-12);
            Assert.AreEqual(Math.Pow(Math.Sin(x), 2), Eval("sin^2 x", x), 1e-12);
            Assert.AreEqual(Math.Pow(Math.Sin(x), 2), Eval("sin(x)^2", x), 1e-12);
            Assert.AreEqual(Math.Sqrt(x) + 1, Eval("sqrt x + 1", x), 1e-12);
            Assert.AreEqual(2 * x * Math.Cos(x * x), Eval("2x cos(x^2)", x), 1e-12);
            Assert.AreEqual(x * Math.Sin(x), Eval("xsinx", x), 1e-12, "letters split into x, sin, x");
            Assert.AreEqual(Math.Atan(2 * x), Eval("arctan(2x)", x), 1e-12);
            Assert.AreEqual(Math.Log(x), Eval("ln x", x), 1e-12);
        }

        [Test]
        public void ExponentsReadTheWayTheyAreTyped()
        {
            double x = 0.4;
            Assert.AreEqual(Math.Exp(2 * x), Eval("e^2x", x), 1e-12, "e^2x reads as e^(2x)");
            Assert.AreEqual(Math.Exp(-x), Eval("e^-x", x), 1e-12);
            Assert.AreEqual(Math.Exp(-2 * x), Eval("e^(-2x)", x), 1e-12);
            Assert.AreEqual(x * x * Math.Exp(x), Eval("x^2e^x", x), 1e-12, "x^2e^x is x^2 * e^x");
            Assert.AreEqual(3 * Math.Exp(3 * x), Eval("3e^(3x)", x), 1e-12);
        }

        [Test]
        public void ConstantsAndUnicode()
        {
            Assert.AreEqual(Math.PI, Eval("pi"), 1e-12);
            Assert.AreEqual(8 * Math.PI, Eval("8pi"), 1e-12);
            Assert.AreEqual(Math.PI / 4, Eval("\u03c0/4"), 1e-12);
            Assert.AreEqual(Math.E - 1, Eval("e - 1"), 1e-12);
            Assert.AreEqual(9, Eval("x\u00b2", 3), 1e-12);
            Assert.AreEqual(-1, Eval("2 \u2212 3"), 1e-12);
            Assert.AreEqual(2, Eval("\u221a4"), 1e-12);
        }

        [Test]
        public void VariablesAreCollected()
        {
            var e = MathExpression.Parse("-y/x + C");
            CollectionAssert.AreEquivalent(new[] { "x", "y", "C" }, e.Variables);
            Assert.AreEqual(-2, e.Evaluate(new Dictionary<string, double> { ["x"] = 1, ["y"] = 2, ["C"] = 0 }), 1e-12);
            CollectionAssert.AreEquivalent(new[] { "C" }, MathExpression.Parse("c").Variables, "c and C are the same constant");
        }

        [TestCase("")]
        [TestCase("2+")]
        [TestCase("(x+1")]
        [TestCase("x)")]
        [TestCase("3 # 4")]
        [TestCase("sin")]
        [TestCase("()")]
        public void BadInputGivesAReadableError(string text)
        {
            Assert.IsFalse(MathExpression.TryParse(text, out _, out var error));
            Assert.IsNotEmpty(error);
        }

        [Test]
        public void PrintingIsUnambiguous()
        {
            Assert.AreEqual("2*x + 3", MathExpression.Parse("2x+3").ToString());
            Assert.AreEqual("e^(2*x)", MathExpression.Parse("e^2x").ToString());
            Assert.AreEqual("1/(x + 1)^2", MathExpression.Parse("1/(x+1)^2").ToString());
            Assert.AreEqual("-x^2", MathExpression.Parse("-x^2").ToString());
        }
    }

    public class SpokenMathTests
    {
        [TestCase("two x squared plus three", "2x^2 + 3")]
        [TestCase("negative three fourths", "-3/4")]
        [TestCase("one half", "1/2")]
        [TestCase("a half", "1/2")]
        [TestCase("three halves", "3/2")]
        [TestCase("e to the two x", "e^2x")]
        [TestCase("x to the third", "x^3")]
        [TestCase("x to the power of five", "x^5")]
        [TestCase("square root of x", "sqrt x")]
        [TestCase("sine of x", "sin x")]
        [TestCase("one over x", "1/x")]
        [TestCase("does not exist", "DNE")]
        [TestCase("Infinity.", "inf")]
        [TestCase("negative infinity", "-inf")]
        [TestCase("twenty five", "25")]
        [TestCase("three point one four", "3.14")]
        [TestCase("eight pi", "8pi")]
        [TestCase("x cubed over three plus c", "x^3/3 + c")]
        [TestCase("negative one and one", "-1, 1")]
        [TestCase("y equals two x minus one", "y = 2x - 1")]
        [TestCase("natural log of x", "ln x")]
        public void SpeechBecomesTypedSyntax(string spoken, string typed) => Assert.AreEqual(typed, SpokenMath.Normalize(spoken));

        [TestCase("2x+3")]
        [TestCase("sin(x)^2")]
        [TestCase("-3/4")]
        [TestCase("x = 1, 3")]
        public void TypedAnswersPassThrough(string typed) => Assert.AreEqual(typed, SpokenMath.Normalize(typed));

        [Test]
        public void SpokenAnswersAreGradedLikeTypedOnes()
        {
            Assert.IsTrue(AnswerKey.Expression("2x^2 + 3").Check("two x squared plus three").Correct);
            Assert.IsTrue(AnswerKey.Number("-3/4").Check("negative three fourths").Correct);
            Assert.IsTrue(AnswerKey.Expression("3e^(3x)").Check("three e to the three x").Correct);
            Assert.IsTrue(AnswerKey.Keyword(AnswerWord.DoesNotExist).Check("It does not exist").Correct == false,
                "Extra words around a keyword are not guessed at");
            Assert.IsTrue(AnswerKey.Keyword(AnswerWord.DoesNotExist).Check("does not exist").Correct);
        }
    }

    public class AnswerKeyTests
    {
        [Test]
        public void NumbersAcceptEquivalentFormsAndRounding()
        {
            var key = AnswerKey.Number("1/4");
            foreach (var s in new[] { "1/4", "0.25", ".25", "2/8", "x = 1/4", " 1 / 4 " }) Assert.IsTrue(key.Check(s).Correct, s);
            foreach (var s in new[] { "0.3", "1/3", "4", "-1/4" }) Assert.IsFalse(key.Check(s).Correct, s);

            var sixth = AnswerKey.Number("1/6");
            Assert.IsTrue(sixth.Check("0.17").Correct, "rounded to 2 decimals");
            Assert.IsTrue(sixth.Check("0.167").Correct);
            Assert.IsFalse(sixth.Check("0.2").Correct);

            Assert.IsTrue(AnswerKey.Number("8pi").Check("25.13").Correct);
            Assert.IsTrue(AnswerKey.Number("8pi").Check("8*pi").Correct);
            Assert.IsTrue(AnswerKey.Number("500e^(0.3)").Check("675").Correct, "big numbers allow 0.1%");
        }

        [Test]
        public void NumberAnswersExplainAnExpression()
        {
            var r = AnswerKey.Number("4").Check("2x");
            Assert.IsFalse(r.Correct);
            Assert.IsTrue(r.Understood);
            StringAssert.Contains("x", r.Note);
        }

        [Test]
        public void UnreadableAnswersAreFlagged()
        {
            var r = AnswerKey.Number("4").Check("(2+");
            Assert.IsFalse(r.Understood);
            Assert.IsNotEmpty(r.Note);
            Assert.IsFalse(AnswerKey.Number("4").Check("   ").Understood);
        }

        [Test]
        public void ExpressionsMatchWhenEquivalent()
        {
            var key = AnswerKey.Expression("2x + 5");
            foreach (var s in new[] { "2x+5", "5 + 2x", "2(x + 2.5)", "x + x + 5", "y = 2x + 5", "f'(x) = 2x+5" }) Assert.IsTrue(key.Check(s).Correct, s);
            foreach (var s in new[] { "2x", "2x + 6", "x^2 + 5x", "2t + 5" }) Assert.IsFalse(key.Check(s).Correct, s);

            Assert.IsTrue(AnswerKey.Expression("1/(x + 1)^2").Check("(x+1)^-2").Correct);
            Assert.IsTrue(AnswerKey.Expression("sec(x)^2").Check("1/cos(x)^2").Correct);
            Assert.IsTrue(AnswerKey.Expression("sec(x)^2").Check("1 + tan(x)^2").Correct);
            Assert.IsTrue(AnswerKey.Expression("2/sqrt(x)").Check("2x^(-1/2)").Correct, "domain-limited answers still compare where defined");
            Assert.IsTrue(AnswerKey.Expression("-y/x").Check("-y/x").Correct);
            Assert.IsFalse(AnswerKey.Expression("-y/x").Check("-x/y").Correct, "two variables are sampled independently");
        }

        [Test]
        public void AntiderivativesMatchUpToAConstant()
        {
            var key = AnswerKey.Expression("x^3 + 2x^2", upToConstant: true);
            Assert.IsTrue(key.Check("x^3 + 2x^2 + C").Correct);
            Assert.IsTrue(key.Check("x^3+2x^2+c").Correct);
            Assert.IsTrue(key.Check("x^3 + 2x^2 + 7").Correct);
            var noC = key.Check("x^3 + 2x^2");
            Assert.IsTrue(noC.Correct);
            StringAssert.Contains("+ C", noC.Note);
            Assert.IsFalse(key.Check("3x^2 + 4x + C").Correct);
            Assert.IsFalse(key.Check("Cx^3 + 2x^2").Correct);
            Assert.AreEqual("x^3 + 2x^2 + C", key.Display);
        }

        [Test]
        public void ConstantOfIntegrationIsNotAllowedWhereItDoesNotBelong()
        {
            Assert.IsFalse(AnswerKey.Expression("2x").Check("2x + C").Correct);
        }

        [Test]
        public void NumberListsIgnoreOrder()
        {
            var key = AnswerKey.NumberList("-2", "2");
            foreach (var s in new[] { "-2, 2", "2,-2", "x = -2, x = 2", "2; -2" }) Assert.IsTrue(key.Check(s).Correct, s);
            Assert.IsFalse(key.Check("2").Correct);
            StringAssert.Contains("2 values", key.Check("2").Note);
            Assert.IsFalse(key.Check("-2, 2, 0").Correct);
        }

        [Test]
        public void Keywords()
        {
            var dne = AnswerKey.Keyword(AnswerWord.DoesNotExist);
            foreach (var s in new[] { "DNE", "dne", "does not exist", "Undefined" }) Assert.IsTrue(dne.Check(s).Correct, s);
            Assert.IsFalse(dne.Check("inf").Correct);
            Assert.IsFalse(dne.Check("0").Correct);

            var inf = AnswerKey.Keyword(AnswerWord.Infinity);
            foreach (var s in new[] { "inf", "infinity", "+inf", "\u221e", "positive infinity" }) Assert.IsTrue(inf.Check(s).Correct, s);
            Assert.IsFalse(inf.Check("-inf").Correct);

            var neg = AnswerKey.Keyword(AnswerWord.NegativeInfinity);
            foreach (var s in new[] { "-inf", "negative infinity", "-\u221e", "minus infinity" }) Assert.IsTrue(neg.Check(s).Correct, s);

            Assert.IsFalse(AnswerKey.Number("5").Check("DNE").Correct);
        }
    }

    public class CourseProgressTests
    {
        private static CourseProgress NewProgress(IProgressStore store = null) => new CourseProgress(store ?? new MemoryProgressStore(), "test", 8);

        [Test]
        public void OnlyUnitOneStartsUnlocked()
        {
            var p = NewProgress();
            Assert.IsTrue(p.IsUnlocked(1));
            for (int u = 2; u <= 8; u++) Assert.IsFalse(p.IsUnlocked(u), $"unit {u}");
            Assert.AreEqual(UnitStatus.NotStarted, p.Status(1));
            Assert.AreEqual(UnitStatus.Locked, p.Status(2));
            Assert.IsFalse(p.IsExamUnlocked);
            Assert.AreEqual(1, p.UpNext);
        }

        [Test]
        public void MasteringAUnitUnlocksTheNextOne()
        {
            var p = NewProgress();
            var fail = p.RecordUnitTest(1, 6, 8);   // 75%
            Assert.IsFalse(fail.Passed);
            Assert.IsFalse(p.IsUnlocked(2));
            Assert.AreEqual(UnitStatus.InProgress, p.Status(1));
            Assert.AreEqual(75, p.BestTestPercent(1));

            var pass = p.RecordUnitTest(1, 7, 8);   // 87%
            Assert.IsTrue(pass.Passed);
            Assert.IsTrue(pass.UnlockedNext);
            Assert.IsTrue(p.IsUnlocked(2));
            Assert.IsFalse(p.IsUnlocked(3));
            Assert.AreEqual(UnitStatus.Mastered, p.Status(1));
            Assert.AreEqual(2, p.UpNext);
        }

        [Test]
        public void EightyPercentIsTheMasteryLine()
        {
            Assert.IsTrue(CourseProgress.MeetsMastery(8, 10));
            Assert.IsFalse(CourseProgress.MeetsMastery(7, 9));   // 77.8%
            Assert.IsTrue(CourseProgress.MeetsMastery(4, 5));
            Assert.IsFalse(CourseProgress.MeetsMastery(0, 0));
        }

        [Test]
        public void MasteryIsKeptAfterALowerRetake()
        {
            var p = NewProgress();
            p.RecordUnitTest(1, 8, 8);
            var retake = p.RecordUnitTest(1, 2, 8);
            Assert.IsFalse(retake.Passed);
            Assert.IsFalse(retake.NewBest);
            Assert.IsTrue(p.IsMastered(1));
            Assert.IsTrue(p.IsUnlocked(2));
            Assert.AreEqual(100, p.BestTestPercent(1));
        }

        [Test]
        public void LockedUnitsCannotBeMasteredOutOfOrder()
        {
            var p = NewProgress();
            var r = p.RecordUnitTest(3, 8, 8);
            Assert.IsFalse(r.Passed);
            Assert.IsFalse(p.IsMastered(3));
            Assert.AreEqual(-1, p.BestTestPercent(3));
        }

        [Test]
        public void TheExamUnlocksAfterAllEightUnits()
        {
            var p = NewProgress();
            Assert.IsFalse(p.RecordExam(24, 24).Passed, "a locked exam records nothing");
            Assert.AreEqual(-1, p.BestExamPercent);
            for (int u = 1; u <= 8; u++)
            {
                Assert.IsFalse(p.IsExamUnlocked);
                p.RecordUnitTest(u, 8, 8);
            }
            Assert.IsTrue(p.IsExamUnlocked);
            Assert.AreEqual(0, p.UpNext);
            var exam = p.RecordExam(18, 24);
            Assert.AreEqual(75, exam.Percent);
            Assert.IsTrue(exam.Passed);
            Assert.AreEqual(75, p.BestExamPercent);
        }

        [Test]
        public void ProgressIsSavedInTheStore()
        {
            var store = new MemoryProgressStore();
            NewProgress(store).RecordUnitTest(1, 8, 8);
            var reloaded = NewProgress(store);
            Assert.IsTrue(reloaded.IsMastered(1));
            Assert.IsTrue(reloaded.IsUnlocked(2));
            reloaded.Reset();
            Assert.IsFalse(NewProgress(store).IsUnlocked(2));
        }

        [Test]
        public void UnlockAllOpensEverything()
        {
            var p = NewProgress();
            p.UnlockAll = true;
            Assert.IsTrue(p.IsUnlocked(8));
            Assert.IsTrue(p.IsExamUnlocked);
        }
    }
}
