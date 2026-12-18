using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace FeelTheMath.Learning
{
    /// <summary>
    /// Turns speech-to-text output such as "two x squared plus three" or "negative three fourths" into the
    /// typed syntax ("2x^2 + 3", "-3/4"). Typed answers pass through unchanged apart from case and spacing,
    /// so every answer, typed or spoken, goes through the same checker.
    /// </summary>
    public static class SpokenMath
    {
        private static readonly Dictionary<string, int> Units = new Dictionary<string, int>
        {
            ["zero"] = 0, ["oh"] = 0, ["one"] = 1, ["two"] = 2, ["three"] = 3, ["four"] = 4, ["five"] = 5, ["six"] = 6,
            ["seven"] = 7, ["eight"] = 8, ["nine"] = 9, ["ten"] = 10, ["eleven"] = 11, ["twelve"] = 12, ["thirteen"] = 13,
            ["fourteen"] = 14, ["fifteen"] = 15, ["sixteen"] = 16, ["seventeen"] = 17, ["eighteen"] = 18, ["nineteen"] = 19,
        };

        private static readonly Dictionary<string, int> Tens = new Dictionary<string, int>
        {
            ["twenty"] = 20, ["thirty"] = 30, ["forty"] = 40, ["fifty"] = 50, ["sixty"] = 60, ["seventy"] = 70, ["eighty"] = 80, ["ninety"] = 90,
        };

        /// <summary>Ordinals: after "to the" they are powers ("to the third"), after a number they are fractions ("two thirds").</summary>
        private static readonly Dictionary<string, int> Ordinals = new Dictionary<string, int>
        {
            ["half"] = 2, ["halves"] = 2, ["second"] = 2, ["seconds"] = 2, ["third"] = 3, ["thirds"] = 3, ["fourth"] = 4, ["fourths"] = 4,
            ["quarter"] = 4, ["quarters"] = 4, ["fifth"] = 5, ["fifths"] = 5, ["sixth"] = 6, ["sixths"] = 6, ["seventh"] = 7,
            ["sevenths"] = 7, ["eighth"] = 8, ["eighths"] = 8, ["ninth"] = 9, ["ninths"] = 9, ["tenth"] = 10, ["tenths"] = 10,
        };

        /// <summary>Multi-word phrases first (longest match wins), then single words.</summary>
        private static readonly (string[] words, string replacement)[] Phrases = Build(new[]
        {
            ("does not exist", "DNE"), ("doesn't exist", "DNE"), ("do not exist", "DNE"), ("d n e", "DNE"), ("no limit", "DNE"),
            ("to the power of", "^"), ("raised to the power of", "^"), ("raised to the", "^"), ("raised to", "^"), ("to the power", "^"), ("to the", "^"),
            ("square root of", "sqrt"), ("square root", "sqrt"), ("root of", "sqrt"), ("cube root of", "cbrt"), ("cube root", "cbrt"),
            ("natural log of", "ln"), ("natural log", "ln"), ("natural logarithm of", "ln"), ("natural logarithm", "ln"), ("l n", "ln"),
            ("log of", "log"), ("logarithm of", "log"),
            ("inverse sine", "arcsin"), ("inverse sin", "arcsin"), ("arc sine", "arcsin"), ("arc sin", "arcsin"),
            ("inverse cosine", "arccos"), ("inverse cos", "arccos"), ("arc cosine", "arccos"), ("arc cos", "arccos"),
            ("inverse tangent", "arctan"), ("inverse tan", "arctan"), ("arc tangent", "arctan"), ("arc tan", "arctan"),
            ("sine of", "sin"), ("cosine of", "cos"), ("tangent of", "tan"), ("secant of", "sec"), ("cosecant of", "csc"), ("cotangent of", "cot"),
            ("divided by", "/"), ("multiplied by", "*"), ("all over", "/"),
            ("open parenthesis", "("), ("open paren", "("), ("open bracket", "("), ("left parenthesis", "("), ("left paren", "("), ("left bracket", "("),
            ("close parenthesis", ")"), ("close paren", ")"), ("close bracket", ")"), ("right parenthesis", ")"), ("right paren", ")"), ("right bracket", ")"),
            ("closed parenthesis", ")"), ("closed paren", ")"), ("end parenthesis", ")"),
            ("plus a constant", "+ C"), ("plus constant", "+ C"), ("plus see", "+ C"), ("plus sea", "+ C"),
            ("is equal to", "="), ("equal to", "="), ("is equal", "="),
            ("the quantity", ""), ("all of", ""),
        });

        private static readonly Dictionary<string, string> Words = new Dictionary<string, string>
        {
            ["plus"] = "+", ["and"] = ",", ["comma"] = ",", ["minus"] = "-", ["negative"] = "-", ["times"] = "*", ["over"] = "/",
            ["squared"] = "^2", ["cubed"] = "^3", ["power"] = "",
            ["point"] = ".", ["pi"] = "pi", ["pie"] = "pi", ["pye"] = "pi", ["pis"] = "pi",
            ["ex"] = "x", ["eks"] = "x", ["exe"] = "x", ["why"] = "y",
            ["sine"] = "sin", ["sign"] = "sin", ["cosine"] = "cos", ["coz"] = "cos", ["tangent"] = "tan", ["secant"] = "sec",
            ["cosecant"] = "csc", ["cotangent"] = "cot", ["logarithm"] = "log",
            ["infinity"] = "inf", ["infinite"] = "inf", ["dne"] = "DNE", ["undefined"] = "DNE",
            ["equals"] = "=", ["equal"] = "=", ["is"] = "", ["the"] = "", ["of"] = "", ["quantity"] = "", ["answer"] = "",
            ["um"] = "", ["uh"] = "", ["constant"] = "C",
        };

        private static (string[] words, string replacement)[] Build((string phrase, string replacement)[] list)
        {
            var result = new (string[] words, string replacement)[list.Length];
            for (int i = 0; i < list.Length; i++) result[i] = (list[i].phrase.Split(' '), list[i].replacement);
            Array.Sort(result, (a, b) => b.words.Length.CompareTo(a.words.Length));
            return result;
        }

        public static string Normalize(string input)
        {
            if (string.IsNullOrWhiteSpace(input)) return string.Empty;
            var words = Split(input.Trim().TrimEnd('.', '!', '?').ToLowerInvariant());
            var output = new List<string>();
            for (int i = 0; i < words.Count;)
            {
                // Phrases.
                bool matched = false;
                foreach (var (phrase, replacement) in Phrases)
                {
                    if (!Matches(words, i, phrase)) continue;
                    if (replacement.Length > 0) output.Add(replacement);
                    i += phrase.Length;
                    matched = true;
                    break;
                }
                if (matched) continue;

                var w = words[i];

                // Number words: "twenty five", "three hundred and two" (the "and" only inside a number).
                if (IsNumberWord(w))
                {
                    long total = 0, current = 0;
                    while (i < words.Count)
                    {
                        var n = words[i];
                        if (Units.TryGetValue(n, out int u)) current += u;
                        else if (Tens.TryGetValue(n, out int t)) current += t;
                        else if (n == "hundred") current = Math.Max(current, 1) * 100;
                        else if (n == "thousand") { total += Math.Max(current, 1) * 1000; current = 0; }
                        else if (n == "and" && i + 1 < words.Count && IsNumberWord(words[i + 1]) && current >= 100) { }
                        else break;
                        i++;
                    }
                    output.Add((total + current).ToString(CultureInfo.InvariantCulture));
                    // "three point one four": digits after the point are read one by one.
                    if (i + 1 < words.Count && words[i] == "point" && Units.TryGetValue(words[i + 1], out int firstDigit) && firstDigit < 10)
                    {
                        i++;
                        var digits = new StringBuilder();
                        while (i < words.Count && Units.TryGetValue(words[i], out int d) && d < 10) { digits.Append(d); i++; }
                        output[output.Count - 1] += "." + digits;
                    }
                    continue;
                }

                // Ordinals: a power after "^", a denominator after a number, "a half" = 1/2.
                if (Ordinals.TryGetValue(w, out int ord))
                {
                    string prev = output.Count > 0 ? output[output.Count - 1] : null;
                    if (prev == "^") output.Add(ord.ToString(CultureInfo.InvariantCulture));
                    else if (prev != null && IsNumber(prev)) output.Add("/" + ord.ToString(CultureInfo.InvariantCulture));
                    else output.Add(w);
                    i++;
                    continue;
                }
                if (w == "a" && i + 1 < words.Count && Ordinals.ContainsKey(words[i + 1]))
                {
                    output.Add("1");
                    i++;
                    continue;
                }

                if (Words.TryGetValue(w, out var rep))
                {
                    if (rep.Length > 0) output.Add(rep);
                }
                else output.Add(w);
                i++;
            }
            return Join(output);
        }

        private static bool Matches(List<string> words, int at, string[] phrase)
        {
            if (at + phrase.Length > words.Count) return false;
            for (int k = 0; k < phrase.Length; k++) if (words[at + k] != phrase[k]) return false;
            return true;
        }

        private static bool IsNumberWord(string w) => Units.ContainsKey(w) || Tens.ContainsKey(w) || w == "hundred" || w == "thousand";

        private static bool IsNumber(string s) => double.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out _);

        /// <summary>Splits on spaces, and also separates symbols that speech engines glue to words ("x+3" stays one token for typed input).</summary>
        private static List<string> Split(string s)
        {
            var list = new List<string>();
            foreach (var raw in s.Split(new[] { ' ', '\t', '\n' }, StringSplitOptions.RemoveEmptyEntries))
            {
                // Peel trailing punctuation from words, so "exist," matches "exist".
                var w = raw.TrimEnd(',', ';');
                if (w.Length > 0) list.Add(w);
                if (raw.Length > w.Length) list.Add(",");
            }
            return list;
        }

        private static string Join(List<string> parts)
        {
            var sb = new StringBuilder();
            string prev = null;
            foreach (var p in parts)
            {
                if (p.Length == 0) continue;
                bool spaced = p == "+" || p == "-" || p == "=" || p == ",";
                bool prevSpaced = prev == "+" || prev == "-" || prev == "=";
                if (sb.Length > 0)
                {
                    if (p == ",") { }
                    else if (spaced || prevSpaced || prev == ",") sb.Append(' ');
                    else if (prev != null && IsNumber(prev) && IsNumber(p)) sb.Append(' ');
                    else if (prev != null && IsWord(prev) && !p.StartsWith("^", StringComparison.Ordinal) && p != "(" && p != ")") sb.Append(' ');
                }
                sb.Append(p);
                prev = p;
            }
            // "-" at the start or after an operator is a sign: "- 3" reads better as "-3".
            var s = sb.ToString();
            if (s.StartsWith("- ", StringComparison.Ordinal)) s = "-" + s.Substring(2);
            s = s.Replace("( ", "(").Replace("^ ", "^").Replace("= - ", "= -").Replace(", - ", ", -").Replace("( - ", "(-");
            return s.Trim();
        }

        private static bool IsWord(string s)
        {
            foreach (char c in s) if (!char.IsLetter(c)) return false;
            return s.Length > 1;
        }
    }
}
