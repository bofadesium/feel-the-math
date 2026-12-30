using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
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
        internal static readonly Dictionary<string, int> Units = new Dictionary<string, int>
        {
            ["zero"] = 0, ["oh"] = 0, ["one"] = 1, ["two"] = 2, ["three"] = 3, ["four"] = 4, ["five"] = 5, ["six"] = 6,
            ["seven"] = 7, ["eight"] = 8, ["nine"] = 9, ["ten"] = 10, ["eleven"] = 11, ["twelve"] = 12, ["thirteen"] = 13,
            ["fourteen"] = 14, ["fifteen"] = 15, ["sixteen"] = 16, ["seventeen"] = 17, ["eighteen"] = 18, ["nineteen"] = 19,
        };

        internal static readonly Dictionary<string, int> Tens = new Dictionary<string, int>
        {
            ["twenty"] = 20, ["thirty"] = 30, ["forty"] = 40, ["fifty"] = 50, ["sixty"] = 60, ["seventy"] = 70, ["eighty"] = 80, ["ninety"] = 90,
        };

        /// <summary>Ordinals: after "to the" they are powers ("to the third"), after a number they are fractions ("two thirds").</summary>
        internal static readonly Dictionary<string, int> Ordinals = new Dictionary<string, int>
        {
            ["half"] = 2, ["halves"] = 2, ["second"] = 2, ["seconds"] = 2, ["third"] = 3, ["thirds"] = 3, ["fourth"] = 4, ["fourths"] = 4,
            ["quarter"] = 4, ["quarters"] = 4, ["fifth"] = 5, ["fifths"] = 5, ["sixth"] = 6, ["sixths"] = 6, ["seventh"] = 7,
            ["sevenths"] = 7, ["eighth"] = 8, ["eighths"] = 8, ["ninth"] = 9, ["ninths"] = 9, ["tenth"] = 10, ["tenths"] = 10,
            ["twelfth"] = 12, ["twelfths"] = 12, ["fifteenth"] = 15, ["fifteenths"] = 15, ["sixteenth"] = 16, ["sixteenths"] = 16,
            ["hundredth"] = 100, ["hundredths"] = 100,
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
            ("sine inverse", "arcsin"), ("cosine inverse", "arccos"), ("tangent inverse", "arctan"), ("tan inverse", "arctan"),
            ("sine of", "sin"), ("cosine of", "cos"), ("tangent of", "tan"), ("secant of", "sec"), ("cosecant of", "csc"), ("cotangent of", "cot"),
            ("divided by", "/"), ("multiplied by", "*"), ("all over", "/"),
            ("open parenthesis", "("), ("open paren", "("), ("open bracket", "("), ("left parenthesis", "("), ("left paren", "("), ("left bracket", "("),
            ("close parenthesis", ")"), ("close paren", ")"), ("close bracket", ")"), ("right parenthesis", ")"), ("right paren", ")"), ("right bracket", ")"),
            ("closed parenthesis", ")"), ("closed paren", ")"), ("end parenthesis", ")"),
            ("plus a constant", "+ C"), ("plus constant", "+ C"), ("plus see", "+ C"), ("plus sea", "+ C"),
            ("is equal to", "="), ("equal to", "="), ("is equal", "="),
            ("the quantity", ""), ("all of", ""),
            // What people say before the answer.
            ("i think", ""), ("i believe", ""), ("i got", ""), ("i get", ""), ("we get", ""), ("it is", ""), ("it would be", ""), ("it should be", ""), ("that would be", ""), ("my answer is", ""), ("it goes to", ""), ("goes to", ""),
            ("f prime of x", "f'(x)"), ("f prime", "f'"), ("y prime", "y'"), ("d y d x", "dy/dx"),
            ("absolute value of", "abs"), ("absolute value", "abs"),
        });

        private static readonly Dictionary<string, string> Words = new Dictionary<string, string>
        {
            ["plus"] = "+", ["and"] = ",", ["or"] = ",", ["comma"] = ",", ["minus"] = "-", ["negative"] = "-", ["times"] = "*", ["over"] = "/",
            ["squared"] = "^2", ["cubed"] = "^3", ["power"] = "",
            ["point"] = ".", ["pi"] = "pi", ["pie"] = "pi", ["pye"] = "pi", ["pis"] = "pi",
            ["ex"] = "x", ["eks"] = "x", ["exe"] = "x", ["why"] = "y",
            ["sine"] = "sin", ["sign"] = "sin", ["cosine"] = "cos", ["coz"] = "cos", ["tangent"] = "tan", ["secant"] = "sec",
            ["cosecant"] = "csc", ["cotangent"] = "cot", ["logarithm"] = "log",
            ["infinity"] = "inf", ["infinite"] = "inf", ["dne"] = "DNE", ["undefined"] = "DNE",
            ["equals"] = "=", ["equal"] = "=", ["is"] = "", ["the"] = "", ["of"] = "", ["quantity"] = "", ["answer"] = "", ["it's"] = "", ["its"] = "", ["it"] = "", ["that's"] = "", ["so"] = "", ["okay"] = "", ["ok"] = "", ["well"] = "",
            ["maybe"] = "", ["hmm"] = "", ["yeah"] = "", ["just"] = "", ["like"] = "", ["root"] = "sqrt",
            ["limit"] = "", ["derivative"] = "", ["integral"] = "", ["slope"] = "", ["area"] = "", ["volume"] = "", ["value"] = "",
            ["um"] = "", ["uh"] = "", ["constant"] = "C",
        };

        /// <summary>
        /// What a speech recognizer should expect to hear in an answer: numbers, letters and the ways to say a formula, separated
        /// by commas. Words may follow each other in any order, and what stands here more often counts as more likely. Of words
        /// that sound the same it has only one, so nothing comes back as "too eggs" or "co sign of ex". What people say before the
        /// answer is on it, too; otherwise "it's seven" would come back as "eight seven".
        /// </summary>
        public const string Expected = Digits + "," + Digits + "," + Digits + "," + Digits +
            ",eleven,twelve,thirteen,fourteen,fifteen,sixteen,seventeen,eighteen,nineteen,twenty,thirty,forty,fifty,sixty,seventy,eighty,ninety,hundred,thousand,point" +
            ",twenty five,one hundred,two hundred fifty,one thousand two hundred,zero point five,negative one,negative two,minus two" +
            ",one half,three halves,one third,two thirds,one fourth,three fourths,one quarter,three quarters,one fifth,two fifths,one sixth,five sixths,one seventh" +
            ",two sevenths,one eighth,three eighths,one ninth,two ninths,one tenth,three tenths,a half,a third,half,a hundred" +
            ",one twelfth,one fifteenth,one sixteenth,three sixteenths,one twenty fifth,one twenty seventh,thirty seconds" +
            ",one and a half,two and a half,and a half,and two thirds,and one third,and a third,and a quarter,and one fourth" +
            ",plus,minus,negative,times,over,equals,and,comma,divided by,multiplied by,is equal to,times x,all over,over two,over three,over x,one over x" +
            ",x,x,x,y,y,t,z,k,n,e,e,c,c,plus c,plus a constant,pi,pi,pi over two,two pi,infinity,negative infinity,undefined,does not exist,no limit" +
            ",two x,three x,x plus one,x minus one,y equals two x,x squared,x cubed,x to the fourth,x to the fifth,x to the sixth,to the seventh,to the eighth" +
            ",to the power of,raised to the,e to the x,e to the two x,e to the negative x,two to the x,squared,cubed" +
            ",two e to the x,three e to the x,two e to the two x" +
            ",sine,cosine,cosine,tangent,log,ln,sine of x,cosine of x,tangent of x,sine squared of x,cosine squared of x" +
            ",sine x,cosine x,tan x,tan of x,cos x,cos of x" +
            ",natural log of x,natural log of two,log of x,square root of x,square root of two,cube root of x,absolute value of x" +
            ",root x,root two,two root three,root five,root ten,absolute value of x plus one,end absolute value,close absolute value" +
            ",arc tangent of x,arc sine of x,inverse tangent of x,inverse sine of x,arc tan x,arc tan of x,inverse tan of x,tan inverse of x,sine inverse of x" +
            ",secant of x,secant squared of x,cosecant of x,cotangent of x,l n,l n of x,natural logarithm of x" +
            ",open parenthesis one third close parenthesis,open parenthesis two thirds close parenthesis" +
            ",it's,it's,it's,it is,that's,so that's,so it's,the answer is,my answer is,i think it's,i got,i get,okay,okay,so,maybe,well,um,um,uh,uh,just,like" +
            ",it should be,that would be,i believe it's,the value is,the slope is,the derivative is,the limit is,the area is,the integral is,the volume is" +
            ",the derivative equals,f prime of x equals,d y d x equals,it goes to infinity,it goes to negative infinity" +
            ",open parenthesis x,close parenthesis,close parenthesis squared,close parenthesis over two,close parenthesis to the,left bracket,right bracket" +
            ",the quantity,the quantity x plus one,the quantity x squared plus one,the quantity e minus one,e minus one,end quantity,end quantity" +
            ",all squared,x plus one all over two";
        private const string Digits = "zero,one,two,three,four,five,six,seven,eight,nine,ten";

        private static (string[] words, string replacement)[] Build((string phrase, string replacement)[] list)
        {
            var result = new (string[] words, string replacement)[list.Length];
            for (int i = 0; i < list.Length; i++) result[i] = (list[i].phrase.Split(' '), list[i].replacement);
            Array.Sort(result, (a, b) => b.words.Length.CompareTo(a.words.Length));
            return result;
        }

        /// <param name="heard">It comes from a speech recognizer, so words that sound like others are put right. Typed text means what it says.</param>
        public static string Normalize(string input, bool heard = false)
        {
            if (string.IsNullOrWhiteSpace(input)) return string.Empty;
            var words = Split(WithoutEnd(input.Trim()).ToLowerInvariant());
            if (heard) HeardWords.PutRight(words);
            var output = new List<string>();
            int power = -1;   // the length of the output after an exponent that was said to be complete, such as "squared" or "to the fourth"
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

                // Number words: "twenty five", "three hundred and two" (the "and" only inside a number), "point nine eight".
                if (IsNumberWord(w) || w == "point" && i + 1 < words.Count && Units.TryGetValue(words[i + 1], out int tenths) && tenths < 10)
                {
                    // Two numbers in a row are two answers, "one two" for "one and two". But "natural log of five five to the x" is a product.
                    if (output.Count > 0 && IsNumber(output[output.Count - 1]) && !(i + 1 < words.Count && words[i + 1] == "to" && CloseFunction(output))) output.Add(",");
                    long total = 0, current = 0;
                    int room = 100;   // the next word has to be smaller than this: after "twenty" comes a digit, after a digit nothing
                    while (i < words.Count)
                    {
                        var n = words[i];
                        if (Units.TryGetValue(n, out int u) && u < room && (u > 0 || room == 100)) { current += u; room = 0; }
                        else if (Tens.TryGetValue(n, out int t) && t < room) { current += t; room = 10; }
                        else if (n == "hundred") { current = Math.Max(current, 1) * 100; room = 100; }
                        else if (n == "thousand") { total += Math.Max(current, 1) * 1000; current = 0; room = 100; }
                        else if (n == "and" && i + 1 < words.Count && IsNumberWord(words[i + 1]) && (current >= 100 || words[i - 1] == "thousand")) { }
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
                    // "Two and a half" is five halves, "four and two thirds" fourteen thirds. The fraction itself follows below.
                    else if (i + 2 < words.Count && words[i] == "and" && total + current > 0 && Ordinals.TryGetValue(words[i + 2], out int whole))
                    {
                        int parts = words[i + 1] == "a" || words[i + 1] == "an" ? 1 : Units.TryGetValue(words[i + 1], out int k) ? k : 0;
                        if (parts > 0 && parts < whole)
                        {
                            output[output.Count - 1] = ((total + current) * whole + parts).ToString(CultureInfo.InvariantCulture);
                            i += 2;
                        }
                    }
                    continue;
                }

                // Ordinals: a power after "^", a denominator after a number, "a half" = 1/2.
                if (Ordinals.TryGetValue(w, out int ord))
                {
                    string prev = output.Count > 0 ? output[output.Count - 1] : null, below = ord.ToString(CultureInfo.InvariantCulture);
                    i++;
                    if (prev == "^")
                    {
                        output.Add(w == "half" || w == "quarter" ? "(1/" + below + ")" : below);
                        if (output.Count > 2 && !Functions.Contains(output[output.Count - 3])) power = output.Count;
                    }
                    // "Eight pi thirds" and "x thirds" are fractions, too. But "x third" could be a power.
                    else if (prev == null || !IsNumber(prev) && prev != "pi" && !(prev.Length == 1 && char.IsLetter(prev[0]) && w.EndsWith("s", StringComparison.Ordinal))) output.Add(w);
                    else if (!HoldsTogether(output)) output.Add("/" + below);
                    else   // "x to the three halves" is x^(3/2), "e to the one half x" is e^(1/2x)
                    {
                        string x = i < words.Count ? Words.TryGetValue(words[i], out var known) ? known : words[i] : "";
                        bool more = x.Length == 1 && char.IsLetter(x[0]) && x != "e";
                        output[output.Count - 1] = "(" + prev + "/" + below + (more ? x : "") + ")";
                        if (more) i++;
                    }
                    continue;
                }
                if ((w == "a" || w == "an") && i + 1 < words.Count && Ordinals.ContainsKey(words[i + 1]))
                {
                    output.Add("1");
                    i++;
                    continue;
                }

                if (w == "e" && i + 1 < words.Count && words[i + 1] == "to") CloseFunction(output);

                if (IsMixedNumber(output, w)) { i++; continue; }

                if (!Words.TryGetValue(w, out var rep)) rep = w;
                if (rep.Length == 1 && char.IsLetter(rep[0]) && rep != "e" && power == output.Count) output.Add("*");   // "x squared y" is not x^(2y)
                if (rep.Length > 0) output.Add(rep);
                if ((w == "squared" || w == "cubed") && output.Count > 1 && !Functions.Contains(output[output.Count - 2])) power = output.Count;
                i++;
            }
            if (heard && output.Count > 1 && output[0] == "=") output.RemoveAt(0);   // "the derivative equals two x"
            return Join(output);
        }

        /// <summary>"2 1/2" is 5/2, not 2 times 1/2. Puts both together.</summary>
        private static bool IsMixedNumber(List<string> output, string w)
        {
            int last = output.Count - 1, bar = w.IndexOf('/');
            if (last < 0 || bar < 1 || !IsWhole(w.Substring(0, bar), out long top) || !IsWhole(w.Substring(bar + 1), out long bottom) || top >= bottom) return false;
            bool negative = output[last][0] == '-';
            if (!IsWhole(negative ? output[last].Substring(1) : output[last], out long whole)) return false;
            output[last] = (negative ? "-" : "") + (whole * bottom + top).ToString(CultureInfo.InvariantCulture);
            output.Add("/" + bottom.ToString(CultureInfo.InvariantCulture));
            return true;
        }

        private static bool IsWhole(string s, out long value) => long.TryParse(s, NumberStyles.None, CultureInfo.InvariantCulture, out value) && value < 1000000;

        private static readonly HashSet<string> Functions = new HashSet<string>
            { "sin", "cos", "tan", "sec", "csc", "cot", "arcsin", "arccos", "arctan", "ln", "log", "sqrt", "cbrt", "abs" };

        /// <summary>"Sine of two x e to the x" is a product. Written as "sin 2xe^x" all of it would belong to the sine, so the 2x gets brackets.</summary>
        private static bool CloseFunction(List<string> output)
        {
            int last = output.Count - 1;
            if (last < 1 || !IsNumber(output[last]) && (output[last].Length != 1 || !char.IsLetter(output[last][0]))) return false;
            int first = IsNumber(output[last - 1]) ? last - 1 : last, f = first - 1;
            if (f > 0 && output[f][0] == '^') f--;
            if (f < 0 || !Functions.Contains(output[f])) return false;
            string inside = string.Concat(output.Skip(first));
            output.RemoveRange(first, output.Count - first);
            output.Add("(" + inside + ")");
            return true;
        }

        /// <summary>The number at the end is an exponent or what a function works on, so a fraction that starts with it needs brackets.</summary>
        private static bool HoldsTogether(List<string> output)
        {
            int at = output.Count - 2;
            if (at >= 0 && output[at] == "-") at--;
            return at >= 0 && (output[at] == "^" || Functions.Contains(output[at]));
        }

        private static bool Matches(List<string> words, int at, string[] phrase)
        {
            if (at + phrase.Length > words.Count) return false;
            for (int k = 0; k < phrase.Length; k++) if (words[at + k] != phrase[k]) return false;
            return true;
        }

        internal static bool IsNumberWord(string w) => Units.ContainsKey(w) || Tens.ContainsKey(w) || w == "hundred" || w == "thousand";

        private static bool IsNumber(string s) => double.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out _);

        /// <summary>Without the point at the end of a sentence. "DNE!" is cheerful, but "3!" is a factorial.</summary>
        private static string WithoutEnd(string s)
        {
            int end = s.Length;
            while (end > 0 && (s[end - 1] == '.' || s[end - 1] == '?' || s[end - 1] == '!' && !(end > 1 && (char.IsDigit(s[end - 2]) || s[end - 2] == ')')))) end--;
            return s.Substring(0, end);
        }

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

        /// <summary>"x^2" or "(x+1)^-3" in one piece, so what follows it came after a space.</summary>
        private static bool EndsInPower(string typed)
        {
            int i = typed.Length;
            while (i > 0 && (char.IsDigit(typed[i - 1]) || typed[i - 1] == '.')) i--;
            if (i == typed.Length) return false;
            if (i > 0 && typed[i - 1] == '-') i--;
            return i > 1 && typed[i - 1] == '^';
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
                    else if (char.IsDigit(sb[sb.Length - 1]) && char.IsDigit(p[0])) sb.Append(' ');
                    else if (prev != null && IsWord(prev) && p[0] != '^' && p[0] != '/' && p[0] != '(' && p != ")") sb.Append(' ');
                    else if (Functions.Contains(p) && EndsAFactor(sb)) sb.Append(' ');
                    // Typed with a space after the power: "e^2 x" is e^2 times x, and "e^2x" is not.
                    else if (char.IsLetter(p[0]) && EndsInPower(prev)) sb.Append(' ');
                }
                sb.Append(p);
                prev = p;
            }
            // "-" at the start or after an operator is a sign: "- 3" reads better as "-3".
            var s = sb.ToString();
            if (s.StartsWith("- ", StringComparison.Ordinal)) s = "-" + s.Substring(2);
            s = s.Replace("( ", "(").Replace("^ ", "^").Replace("^- ", "^-").Replace("= - ", "= -").Replace(", - ", ", -").Replace("(- ", "(-");
            return s.Trim();
        }

        /// <summary>"x cos x" and "x^2 cos x" are easier to read with the space; "2cos x" is fine without.</summary>
        private static bool EndsAFactor(StringBuilder sb)
        {
            int i = sb.Length - 1;
            while (i > 0 && char.IsDigit(sb[i])) i--;
            return char.IsLetter(sb[i]) || sb[i] == ')' || sb[i] == '^' && i < sb.Length - 1;
        }

        private static bool IsWord(string s)
        {
            foreach (char c in s) if (!char.IsLetter(c)) return false;
            return s.Length > 1;
        }
    }
}
