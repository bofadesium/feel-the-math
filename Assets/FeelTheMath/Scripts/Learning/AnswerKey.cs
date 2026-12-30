using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.RegularExpressions;

namespace FeelTheMath.Learning
{
    public enum AnswerKind { Number, Expression, NumberList, Keyword }

    /// <summary>Answers that are words rather than numbers.</summary>
    public enum AnswerWord { DoesNotExist, Infinity, NegativeInfinity }

    /// <summary>The outcome of checking one typed or spoken answer.</summary>
    public readonly struct AnswerResult
    {
        /// <summary>The answer matches the key.</summary>
        public readonly bool Correct;
        /// <summary>False when the text could not be read as math at all (a typo, an unclosed bracket).</summary>
        public readonly bool Understood;
        /// <summary>How the answer was read, for example "2*x + 3".</summary>
        public readonly string ReadAs;
        /// <summary>Extra feedback: why it can't be read, or a reminder such as "+ C".</summary>
        public readonly string Note;

        public AnswerResult(bool correct, bool understood, string readAs, string note)
        {
            Correct = correct; Understood = understood; ReadAs = readAs; Note = note;
        }

        public static AnswerResult Unreadable(string note) => new AnswerResult(false, false, null, note);
    }

    /// <summary>
    /// What a typed question expects and how to grade it. Equivalent answers count: "3 + 2x" matches "2x + 3",
    /// "0.25" matches "1/4", and an antiderivative matches up to its constant.
    /// </summary>
    public sealed class AnswerKey
    {
        public AnswerKind Kind { get; }
        /// <summary>The answer as shown to the learner after grading.</summary>
        public string Display { get; }
        public double Value { get; }
        public IReadOnlyList<double> Values { get; }
        public AnswerWord Word { get; }
        public bool UpToConstant { get; }
        /// <summary>The expected expression, for expression answers.</summary>
        public MathExpression Expected => _expected;
        private readonly MathExpression _expected;

        /// <summary>Rounding allowed on number answers: correct to 2 decimal places, or 0.1% for big numbers.</summary>
        public const double AbsoluteTolerance = 0.0051, RelativeTolerance = 0.001;

        /// <summary>Whether each number is written without a decimal point, so only that very number is right.</summary>
        private readonly bool[] _exact;

        private AnswerKey(AnswerKind kind, string display, double value = 0, IReadOnlyList<double> values = null,
                          AnswerWord word = default, MathExpression expected = null, bool upToConstant = false, bool[] exact = null)
        {
            Kind = kind; Display = display; Value = value; Values = values; Word = word; _expected = expected; UpToConstant = upToConstant; _exact = exact;
        }

        /// <summary>A number, written exactly, such as "1/4", "8pi", "e - 1" or "sqrt(3)".</summary>
        public static AnswerKey Number(string exact)
        {
            var e = MathExpression.Parse(exact);
            if (e.Variables.Count > 0) throw new ArgumentException($"Number answer \"{exact}\" has a variable.");
            return new AnswerKey(AnswerKind.Number, exact, value: e.Evaluate(), exact: new[] { IsExact(exact) });
        }

        /// <summary>An expression such as "2x + 3" or "-y/x". With <paramref name="upToConstant"/>, any antiderivative counts.</summary>
        public static AnswerKey Expression(string expected, bool upToConstant = false)
        {
            var e = MathExpression.Parse(expected);
            return new AnswerKey(AnswerKind.Expression, upToConstant ? expected + " + C" : expected, expected: e, upToConstant: upToConstant);
        }

        /// <summary>Several numbers in any order, such as the critical points "-2, 2".</summary>
        public static AnswerKey NumberList(params string[] exact)
        {
            var sorted = exact.Select(s => (value: MathExpression.Parse(s).Evaluate(), exact: IsExact(s))).OrderBy(v => v.value).ToArray();
            return new AnswerKey(AnswerKind.NumberList, string.Join(", ", exact), values: sorted.Select(v => v.value).ToArray(), exact: sorted.Select(v => v.exact).ToArray());
        }

        public static AnswerKey Keyword(AnswerWord word) => new AnswerKey(AnswerKind.Keyword, WordText(word), word: word);

        public static string WordText(AnswerWord w) =>
            w == AnswerWord.DoesNotExist ? "DNE (does not exist)" : w == AnswerWord.Infinity ? "infinity (inf)" : "negative infinity (-inf)";

        /// <summary>Grades an answer exactly as typed or as heard.</summary>
        public AnswerResult Check(string raw)
        {
            var s = SpokenMath.Normalize(raw ?? string.Empty);
            if (s.Length == 0) return AnswerResult.Unreadable("Enter an answer first.");

            if (Kind == AnswerKind.NumberList) return CheckList(s);

            var rhs = WithoutThousands(RightHandSide(s));
            var word = ReadWord(rhs);
            if (Kind == AnswerKind.Keyword)
            {
                if (word.HasValue) return new AnswerResult(word.Value == Word, true, WordText(word.Value), null);
                if (MathExpression.TryParse(rhs, out var e, out _)) return new AnswerResult(false, true, e.ToString(), null);
                return AnswerResult.Unreadable("Type a number, inf, -inf or DNE.");
            }
            if (word.HasValue) return new AnswerResult(false, true, WordText(word.Value), null);

            if (!MathExpression.TryParse(rhs, out var user, out var error)) return AnswerResult.Unreadable(error);
            string readAs = user.ToString();

            if (Kind == AnswerKind.Number)
            {
                if (user.Variables.Count > 0)
                    return new AnswerResult(false, true, readAs, $"The answer is a number, but yours contains {string.Join(", ", user.Variables)}.");
                double v = user.Evaluate();
                if (double.IsNaN(v) || double.IsInfinity(v)) return new AnswerResult(false, true, readAs, "That value isn't a real number.");
                return new AnswerResult(Matches(v, rhs, Value, _exact[0]), true, readAs, null);
            }

            // Expression.
            bool ok = Equivalent(user, _expected, UpToConstant);
            string note = null;
            if (ok && UpToConstant && !user.Variables.Contains("C")) note = "Remember the + C on an indefinite integral.";
            return new AnswerResult(ok, true, readAs, note);
        }

        private AnswerResult CheckList(string s)
        {
            var parts = s.Split(new[] { ',', ';' }, StringSplitOptions.RemoveEmptyEntries)
                         .Select(p => RightHandSide(p.Trim())).Where(p => p.Length > 0).ToList();
            if (parts.Count == 0) return AnswerResult.Unreadable("Enter the numbers separated by commas.");
            var got = new List<(double value, string typed)>();
            var shown = new List<string>();
            foreach (var p in parts)
            {
                if (!MathExpression.TryParse(p, out var e, out var error)) return AnswerResult.Unreadable(error);
                if (e.Variables.Count > 0) return AnswerResult.Unreadable("Enter numbers only, separated by commas, like: -2, 2");
                got.Add((e.Evaluate(), p));
                shown.Add(e.ToString());
            }
            got.Sort((a, b) => a.value.CompareTo(b.value));
            bool ok = got.Count == Values.Count;
            for (int i = 0; ok && i < got.Count; i++) ok = Matches(got[i].value, got[i].typed, Values[i], _exact[i]);
            string note = !ok && got.Count != Values.Count ? $"There {(Values.Count == 1 ? "is 1 value" : $"are {Values.Count} values")} in the answer." : null;
            return new AnswerResult(ok, true, string.Join(", ", shown), note);
        }

        private static bool IsExact(string typed) => typed.IndexOf('.') < 0;

        /// <summary>
        /// Rounding is for decimals: "0.06" is fine for 1/17, but "3/52" is another number, and so is 16201 for 16200.
        /// A whole number may stand for a big answer that isn't one, such as 1097 for e^7.
        /// </summary>
        private static bool Matches(double got, string typed, double expected, bool exactKey)
        {
            bool exact = exactKey && IsExact(typed) && (!IsWhole(got) || IsWhole(expected));
            return exact ? Math.Abs(got - expected) <= 1e-9 * Math.Max(1, Math.Abs(expected)) : Close(got, expected);
        }

        private static bool IsWhole(double v) => Math.Abs(v - Math.Round(v)) < 1e-9;

        /// <summary>"1,250" as 1250. Not for lists of numbers, where a comma stands between two answers.</summary>
        public static string WithoutThousands(string s) =>
            Regex.Replace(s, @"(?<![\d.,])\d{1,3}(,\d{3})+(?![\d,])", m => m.Value.Replace(",", ""));

        public static bool Close(double got, double expected) =>
            Math.Abs(got - expected) <= Math.Max(AbsoluteTolerance, RelativeTolerance * Math.Abs(expected));

        /// <summary>"y = 2x + 1", "f'(x) = 3" and "x = 4" all grade the part after the last "=".</summary>
        private static string RightHandSide(string s)
        {
            int eq = s.LastIndexOf('=');
            return eq >= 0 ? s.Substring(eq + 1).Trim() : s.Trim();
        }

        private static AnswerWord? ReadWord(string s)
        {
            var t = s.Replace(" ", "").ToLowerInvariant();
            switch (t)
            {
                case "dne": case "doesnotexist": case "undefined": case "none": case "nolimit": case "doesntexist":
                    return AnswerWord.DoesNotExist;
                case "inf": case "+inf": case "\u221e": case "+\u221e": case "oo": case "positiveinf": case "+infinity": case "infinity":
                    return AnswerWord.Infinity;
                case "-inf": case "-\u221e": case "-oo": case "negativeinf": case "-infinity": case "minusinf":
                    return AnswerWord.NegativeInfinity;
                default: return null;
            }
        }

        // ------------------------------------------------------------------ equivalence

        /// <summary>
        /// Two expressions are equivalent when they agree at many sample points where both are defined.
        /// With <paramref name="upToConstant"/> they may differ by a constant (antiderivatives); C is held at 0.
        /// </summary>
        public static bool Equivalent(MathExpression a, MathExpression b, bool upToConstant)
        {
            var vars = new HashSet<string>(a.Variables);
            vars.UnionWith(b.Variables);
            if (upToConstant) vars.Remove("C");
            var names = vars.OrderBy(v => v, StringComparer.Ordinal).ToArray();

            var env = new Dictionary<string, double>();
            if (upToConstant) env["C"] = 0;
            int valid = 0;
            double? offset = null;
            for (int k = 0; k < 60 && valid < 24; k++)
            {
                for (int j = 0; j < names.Length; j++) env[names[j]] = Sample(k, j);
                double va = a.Evaluate(env), vb = b.Evaluate(env);
                if (!Finite(va) || !Finite(vb)) continue;
                valid++;
                double diff = va - vb;
                if (upToConstant)
                {
                    // Scale the tolerance by the functions, not by the constant between them.
                    if (!offset.HasValue) { offset = diff; continue; }
                    double tol = 1e-7 + 1e-4 * Math.Max(Math.Abs(va - offset.Value), Math.Abs(vb));
                    if (Math.Abs(diff - offset.Value) > tol) return false;
                }
                else
                {
                    double tol = 1e-7 + 1e-4 * Math.Max(Math.Abs(va), Math.Abs(vb));
                    if (Math.Abs(diff) > tol) return false;
                }
            }
            return valid >= 6;
        }

        private static bool Finite(double v) => !double.IsNaN(v) && !double.IsInfinity(v) && Math.Abs(v) < 1e9;

        /// <summary>Deterministic, irregular sample values; every other sample is positive so sqrt and ln are defined.</summary>
        private static double Sample(int k, int varIndex)
        {
            double u = Frac(0.137 + 0.6180339887 * (k * 7 + varIndex * 13 + 1));
            return k % 2 == 0 ? 0.15 + 3.6 * u : -3.1 + 6.2 * u;
        }

        private static double Frac(double v) => v - Math.Floor(v);

        public override string ToString() => Display;

        public static string Format(double v) => v.ToString("0.####", CultureInfo.InvariantCulture);
    }
}
