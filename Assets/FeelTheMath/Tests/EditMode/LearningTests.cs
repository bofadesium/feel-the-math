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
            Assert.AreEqual(Math.Pow(x, 2 * x), Eval("x^2x", x), 1e-12, "the same variable stays in the exponent");
        }

        [Test]
        public void AnotherVariableAfterAPowerIsANewFactor()
        {
            var at = new Dictionary<string, double> { ["x"] = 0.4, ["y"] = 1.7, ["t"] = 2.5 };
            double x = 0.4, y = 1.7, t = 2.5;
            Assert.AreEqual(x * x * y, MathExpression.Parse("x^2y").Evaluate(at), 1e-12);
            Assert.AreEqual(3 * x * x * y * y, MathExpression.Parse("3x^2y^2").Evaluate(at), 1e-12);
            Assert.AreEqual(3 * x * x * y * y, MathExpression.Parse("3x^2 y^2").Evaluate(at), 1e-12);
            Assert.AreEqual(y / x, MathExpression.Parse("x^-1y").Evaluate(at), 1e-12);
            Assert.AreEqual((x + y) * (x + y) * t, MathExpression.Parse("(x+y)^2t").Evaluate(at), 1e-12);
            Assert.AreEqual(Math.Pow(2, 3 * t), MathExpression.Parse("2^3t").Evaluate(at), 1e-12, "a number has no variable of its own");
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
        [TestCase("natural log of absolute value of x", "ln abs x")]
        public void SpeechBecomesTypedSyntax(string spoken, string typed) => Assert.AreEqual(typed, SpokenMath.Normalize(spoken, heard: true));

        // Taken from what the recognizer in the app made of the answers.
        [TestCase("to x plus three", "2x + 3")]
        [TestCase("six open parenthesis to x plus one close parenthesis squared", "6(2x + 1)^2")]
        [TestCase("e two the x", "e^x")]
        [TestCase("x to the fourth over for", "x^4/4")]
        [TestCase("y is equal to two x", "y = 2x")]
        [TestCase("x raised to four", "x^4")]
        [TestCase("sine of x minus x close sine of x plus c", "sin x - x cos x + c")]
        [TestCase("close parenthesis", ")")]
        [TestCase("eighth", "8")]
        [TestCase("one eighth", "1/8")]
        [TestCase("x to the eighth", "x^8")]
        [TestCase("twenty eighth", "28")]
        [TestCase("zero point nine eighth", "0.98")]
        [TestCase("a point one two", "8.12")]
        [TestCase("x cube e to the x", "x^3e^x")]
        [TestCase("cube root of x", "cbrt x")]
        [TestCase("a pi over five", "8pi/5")]
        [TestCase("it's eighth", "8")]
        [TestCase("three eighths", "3/8")]
        [TestCase("an eighth", "1/8")]
        [TestCase("two over by", "2/pi")]
        [TestCase("two divided by pi", "2/pi")]
        [TestCase("twenty x cubed minus x x plus seven", "20x^3 - 6x + 7")]
        [TestCase("sine of x plus c to the x plus c", "sin x + e^x + c")]
        [TestCase("three x squared e to the x plus x cubed the to the x", "3x^2e^x + x^3e^x")]
        [TestCase("one hundred the squared", "100e^2")]
        [TestCase("seventy to the negative two t", "7e^-2t")]
        [TestCase("eleven of five over two", "ln 5/2")]
        [TestCase("eleven over two", "11/2")]
        [TestCase("two the to the x", "2e^x")]
        [TestCase("e to x plus two", "e^x + 2")]
        [TestCase("five a half", "11/2")]
        [TestCase("five n a half", "11/2")]
        [TestCase("a over three", "8/3")]
        [TestCase("a two x plus one", "2x + 1")]
        [TestCase("sixty four pi divided by fifteenth", "64pi/15")]
        [TestCase("secant x ten x", "sec x tan x")]
        [TestCase("negative ten x", "-10x")]
        [TestCase("arc ten x plus c", "arctan x + c")]
        [TestCase("ten inverse of x", "arctan x")]
        [TestCase("natural log of i plus two", "ln 5 + 2")]
        [TestCase("i think it's two", "2")]
        [TestCase("square root to the quantity x squared plus nine", "sqrt(x^2 + 9)")]
        [TestCase("natural log of e absolute value of x", "ln abs x")]
        [TestCase("three l end absolute value of x", "3ln abs x")]
        public void WordsThatSoundLikeTheRightOnes(string heard, string meant) => Assert.AreEqual(meant, SpokenMath.Normalize(heard, heard: true));

        [TestCase("the answer is seven", "7")]
        [TestCase("i think it's two x plus one", "2x + 1")]
        [TestCase("um it's negative three", "-3")]
        [TestCase("okay so that's two x", "2x")]
        [TestCase("i got x squared", "x^2")]
        [TestCase("it is one fifth", "1/5")]
        [TestCase("it seven", "7")]
        [TestCase("x equals five", "x = 5")]
        [TestCase("one divided by twenty seventh", "1/27")]
        [TestCase("one two", "1, 2")]
        [TestCase("negative one zero and one", "-1, 0, 1")]
        [TestCase("twenty twenty", "20, 20")]
        [TestCase("twenty zero", "20, 0")]
        [TestCase("one thousand two hundred fifty six", "1256")]
        [TestCase("one hundred five", "105")]
        [TestCase("sixteen fifteenths", "16/15")]
        [TestCase("negative one n zero and one", "-1, 0, 1")]
        [TestCase("two thirds x to the three halves plus c", "2/3x^(3/2) + c")]
        [TestCase("x to the negative one half", "x^-(1/2)")]
        [TestCase("x to negative two", "x^-2")]
        [TestCase("e to the one half x", "e^(1/2x)")]
        [TestCase("natural log of three halves over two", "ln(3/2)/2")]
        [TestCase("negative sine of x e to the cosine of x", "-sin(x)e^cos x")]
        [TestCase("sine squared of x e to the x", "sin^2(x)e^x")]
        [TestCase("two x squared sine of x plus three cosine of x", "2x^2 sin x + 3cos x")]
        [TestCase("secant of x tangent of x", "sec x tan x")]
        [TestCase("two and a half", "5/2")]
        [TestCase("negative four and two thirds", "-14/3")]
        [TestCase("one and a half pi", "3/2pi")]
        [TestCase("x to the one and a half", "x^(3/2)")]
        [TestCase("one hundred and a quarter", "401/4")]
        [TestCase("one and two", "1, 2")]
        [TestCase("one twenty seventh", "1/27")]
        [TestCase("fifteen thirty seconds", "15/32")]
        [TestCase("eight pi thirds", "8pi/3")]
        [TestCase("a hundred", "100")]
        [TestCase("a hundred fifty", "150")]
        [TestCase("half", "1/2")]
        [TestCase("point nine eight", "0.98")]
        [TestCase("x to the half", "x^(1/2)")]
        [TestCase("two root three", "2sqrt 3")]
        [TestCase("root two over two", "sqrt 2/2")]
        [TestCase("sine of two x e to the x", "sin(2x)e^x")]
        [TestCase("two natural log of five five to the two x", "2ln(5)5^2x")]
        [TestCase("plus or minus two", "-2, 2")]
        [TestCase("one or three", "1, 3")]
        [TestCase("x is five", "x = 5")]
        [TestCase("the limit does not exist", "DNE")]
        [TestCase("the slope is negative two", "-2")]
        [TestCase("it goes to negative infinity", "-inf")]
        [TestCase("the derivative equals two x", "2x")]
        [TestCase("f prime of x equals two x", "f'(x) = 2x")]
        [TestCase("d y d x equals two x", "dy/dx = 2x")]
        [TestCase("like just e", "e")]
        [TestCase("three plus or minus root five", "3 - sqrt 5, 3 + sqrt 5")]
        [TestCase("x equals zero and two thirds", "x = 0, 2/3")]
        [TestCase("two thousand and twenty four", "2024")]
        [TestCase("x squared y", "x^2*y")]
        [TestCase("two x to the fourth y cubed", "2x^4*y^3")]
        [TestCase("sine to the fourth of x", "sin^4x")]
        [TestCase("fourth root of sixteen", "16^(1/4)")]
        [TestCase("the fifth root of x cubed", "(x^3)^(1/5)")]
        public void AnswersInOneBreath(string heard, string meant) => Assert.AreEqual(meant, SpokenMath.Normalize(heard, heard: true));

        // Where brackets go in what people say without them.
        [TestCase("the quantity x plus one squared", "(x + 1)^2")]
        [TestCase("two times the quantity x plus one", "2*(x + 1)")]
        [TestCase("two x over the quantity x squared plus one", "2x/(x^2 + 1)")]
        [TestCase("the quantity x squared plus one to the fourth over four plus c", "(x^2 + 1)^4/4 + c")]
        [TestCase("pi times the quantity e squared minus one end quantity over two", "pi *(e^2 - 1)/2")]
        [TestCase("arc tangent of the quantity x plus two and quantity plus c", "arctan(x + 2) + c")]
        [TestCase("the quantity x minus one minus the quantity x minus one squared over two", "(x - 1) - (x - 1)^2/2")]
        [TestCase("x plus one all squared", "(x + 1)^2")]
        [TestCase("x plus one quantity squared", "(x + 1)^2")]
        [TestCase("e squared minus one all over two", "(e^2 - 1)/2")]
        [TestCase("two over three t", "2/(3t)")]
        [TestCase("two thirds t", "2/3t")]
        [TestCase("one over two root x", "1/(2sqrt x)")]
        [TestCase("one over one plus x squared", "1/(1 + x^2)")]
        [TestCase("one over x plus one", "1/x + 1")]
        [TestCase("x over the square root of x squared plus nine", "x/sqrt(x^2 + 9)")]
        [TestCase("square root of one plus x cubed", "sqrt(1 + x^3)")]
        [TestCase("square root of x plus c", "sqrt x + c")]
        [TestCase("two natural log absolute value of x minus one plus c", "2ln abs(x - 1) + c")]
        [TestCase("natural log of x squared plus nine plus c", "ln(x^2 + 9) + c")]
        [TestCase("natural log of x plus c", "ln x + c")]
        [TestCase("arc sine of x over three plus c", "arcsin(x/3) + c")]
        [TestCase("tan inverse of x over three plus c", "arctan(x/3) + c")]
        [TestCase("cosine of x over three", "cos x/3")]
        [TestCase("x to the five halves over five halves plus c", "x^(5/2)/(5/2) + c")]
        [TestCase("one over negative one half", "1/(-1/2)")]
        [TestCase("one over two pi", "1/(2pi)")]
        [TestCase("one over two e to the two x", "1/2e^2x")]
        [TestCase("one over x natural log of two", "1/(x ln 2)")]
        [TestCase("x cubed over three natural log of x", "x^3/3ln x")]
        [TestCase("two x over two square root of x squared plus one", "2x/(2sqrt(x^2 + 1))")]
        [TestCase("square root of twenty five minus x squared", "sqrt(25 - x^2)")]
        [TestCase("square root of two x plus one", "sqrt(2x + 1)")]
        [TestCase("square root of two minus one", "sqrt 2 - 1")]
        [TestCase("x plus one all over x minus one", "(x + 1)/(x - 1)")]
        [TestCase("one all over one plus x squared", "1/(1 + x^2)")]
        [TestCase("absolute value of x squared minus four", "abs(x^2 - 4)")]
        [TestCase("natural log of absolute value of secant x plus tangent x plus c", "ln abs(sec x + tan x) + c")]
        [TestCase("natural log of absolute value of x plus tangent x plus c", "ln abs x + tan x + c")]
        [TestCase("negative one to the n over n", "(-1)^n/n")]
        [TestCase("x to the n plus one over n plus one plus c", "x^(n + 1)/(n + 1) + c")]
        [TestCase("natural log of x plus one end quantity", "ln(x + 1)")]
        public void BracketsThatNobodySays(string heard, string meant) => Assert.AreEqual(meant, SpokenMath.Normalize(heard, heard: true));

        [Test]
        public void EverythingTheRecognizerIsToldToExpectCanBeRead()
        {
            var known = new HashSet<string>("x y z t k n e c C f dy dx pi inf DNE sin cos tan sec csc cot ln log sqrt cbrt abs arcsin arctan".Split(' '));
            foreach (var phrase in SpokenMath.Expected.Split(','))
            {
                Assert.AreEqual(phrase.Trim().ToLowerInvariant(), phrase);
                foreach (var word in System.Text.RegularExpressions.Regex.Split(SpokenMath.Normalize(phrase, heard: true), "[^A-Za-z]+"))
                    Assert.IsTrue(word.Length == 0 || known.Contains(word) || known.Contains(word.TrimEnd('x')), $"\"{phrase}\" reads as \"{SpokenMath.Normalize(phrase, heard: true)}\"");
            }
        }

        [TestCase("2x+3")]
        [TestCase("sin(x)^2")]
        [TestCase("-3/4")]
        [TestCase("x = 1, 3")]
        [TestCase("xx")]
        public void TypedAnswersPassThrough(string typed) => Assert.AreEqual(typed, SpokenMath.Normalize(typed));

        [TestCase("2 1/2", "5/2")]
        [TestCase("-2 1/2", "-5/2")]
        [TestCase("y = 3 1/4", "y = 13/4")]
        [TestCase("x^2 1/2", "x^2 1/2")]
        [TestCase("5 5^x", "5 5^x")]
        [TestCase("1 or 3", "1, 3")]
        public void TypedNumbersThatStandNextToEachOther(string typed, string read) => Assert.AreEqual(read, SpokenMath.Normalize(typed));

        [Test]
        public void TypedTextIsNotCorrectedByEar()
        {
            Assert.IsTrue(AnswerKey.Expression("x^2").Check("x x").Correct, "Heard, it would be six x");
            Assert.AreEqual("c^x", SpokenMath.Normalize("c to the x"));
            Assert.AreEqual("e^x", SpokenMath.Normalize("c to the x", heard: true));
            Assert.AreEqual("1/2x", SpokenMath.Normalize("one over two x"));
            Assert.AreEqual("1/(2x)", SpokenMath.Normalize("one over two x", heard: true));
        }

        [Test]
        public void SpokenAnswersAreGradedLikeTypedOnes()
        {
            Assert.IsTrue(AnswerKey.Expression("2x^2 + 3").Check("two x squared plus three").Correct);
            Assert.IsTrue(AnswerKey.Number("-3/4").Check("negative three fourths").Correct);
            Assert.IsTrue(AnswerKey.Expression("3e^(3x)").Check("three e to the three x").Correct);
            Assert.IsTrue(AnswerKey.Keyword(AnswerWord.DoesNotExist).Check("It does not exist").Correct, "What people say before an answer is left out");
            Assert.IsFalse(AnswerKey.Keyword(AnswerWord.DoesNotExist).Check("The left one does not exist").Correct,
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

        [TestCase("1/17", "0.06", true)]
        [TestCase("1/17", "1/17", true)]
        [TestCase("1/17", "3/52", false)]    // the usual mistake, and only 0.001 off
        [TestCase("16200", "16201", false)]
        [TestCase("16200", "16200.0", true)]
        [TestCase("e^7", "1097", true)]      // rounded to a whole number
        [TestCase("pi", "22/7", false)]
        public void RoundingIsForDecimals(string key, string typed, bool right) => Assert.AreEqual(right, AnswerKey.Number(key).Check(typed).Correct);

        [Test]
        public void RoundingInAListIsForDecimals()
        {
            Assert.IsTrue(AnswerKey.NumberList("1/6", "2").Check("2, 0.17").Correct);
            Assert.IsFalse(AnswerKey.NumberList("1/6", "200").Check("200, 17/100").Correct);
        }

        [Test]
        public void ThousandsMayHaveACommaInANumber()
        {
            Assert.IsTrue(AnswerKey.Number("16200").Check("16,200").Correct);
            Assert.IsTrue(AnswerKey.Number("1250000").Check("x = 1,250,000").Correct);
            Assert.IsFalse(AnswerKey.Number("1250").Check("1,25").Understood);
            Assert.IsTrue(AnswerKey.NumberList("1", "250").Check("1,250").Correct, "two answers in a list");
        }

        [Test]
        public void AFactorialIsNotAnExclamation()
        {
            Assert.IsTrue(AnswerKey.Number("1/24").Check("1/4!").Correct);
            Assert.IsFalse(AnswerKey.Number("1/4").Check("1/4!").Correct);
            Assert.IsTrue(AnswerKey.Expression("x^3/6").Check("x^3/3!").Correct);
            Assert.IsTrue(AnswerKey.Number("120").Check("(2+3)!").Correct);
            Assert.IsTrue(AnswerKey.Keyword(AnswerWord.DoesNotExist).Check("DNE!").Correct);
        }

        [TestCase("6x(x^2+1)^2", "6(x^2+1)^2 x")]
        [TestCase("6x(x^2+1)^2", "6(x^2+1)^2x")]   // the keypad has no space key
        [TestCase("x*sin(x)^2", "sin(x)^2x")]
        [TestCase("e^2*x", "e^2 x")]
        [TestCase("e^(2x)", "e^2x")]
        [TestCase("arcsin(x)", "sin^-1(x)")]
        [TestCase("arctan(2x)", "tan^(-1) 2x")]
        [TestCase("1/sin(x)", "sin(x)^-1")]
        public void ExpressionsAreReadTheWayTheyAreWritten(string key, string typed)
        {
            var r = AnswerKey.Expression(key).Check(typed);
            Assert.IsTrue(r.Correct, "read as " + r.ReadAs);
        }

        [Test]
        public void ANumberWithTwoPointsIsATypo() => Assert.IsFalse(AnswerKey.Number("0.36").Check("1.2.3").Understood);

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
