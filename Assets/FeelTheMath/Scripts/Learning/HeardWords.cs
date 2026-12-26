using System;
using System.Collections.Generic;
using System.Linq;

namespace FeelTheMath.Learning
{
    /// <summary>
    /// Works out what was said from what a speech recognizer wrote down: words that sound like the ones that were meant are put
    /// right, words that got lost are filled in, and brackets that nobody says are added. Typed text never comes here.
    /// </summary>
    internal static class HeardWords
    {
        public static void PutRight(List<string> words)
        {
            SortOutSoundAlikes(words);
            AddBrackets(words);
        }

        private static string At(List<string> words, int i) => i >= 0 && i < words.Count ? words[i] : "";

        /// <summary>A variable or constant; "a" is nearly always the word.</summary>
        private static bool IsLetter(string w) => w.Length == 1 && w != "a" && char.IsLetter(w[0]);

        private static bool IsNumber(string w) => SpokenMath.IsNumberWord(w);

        private static bool IsOrdinal(string w) => SpokenMath.Ordinals.ContainsKey(w);

        /// <summary>The first word after the number that starts at i.</summary>
        private static int AfterNumber(List<string> w, int i)
        {
            while (IsNumber(At(w, i)) || At(w, i) == "point") i++;
            return i;
        }

        // ------------------------------------------------------------------ words

        /// <summary>"To x" is 2x, "e two the x" is e^x, "close sine" is the cosine, "a pi" is 8pi, "five n a half" is 5 1/2.</summary>
        private static void SortOutSoundAlikes(List<string> words)
        {
            bool decimals = false;   // "point" and digits came before
            for (int i = 0; i < words.Count; i++)
            {
                string before = At(words, i - 1), next = At(words, i + 1);
                switch (words[i])
                {
                    case "to": case "too":
                        if (before == "root" && next == "the") { words[i] = "of"; break; }
                        if (next == "the" || before == "equal" || before == "raised" || before == "goes") break;
                        if (before == "e" || next == "negative" || IsLetter(before) && (next == "minus" || next == "a" || IsNumber(next)))
                        {
                            words[i] = "to";   // "e to x", "x to negative two"
                            words.Insert(i + 1, "the");
                        }
                        else words[i] = "two";
                        break;
                    case "two":
                        if (next == "the") { if (!IsReallyE(words, i + 1)) words[i] = "to"; }
                        else if (before == "e" && IsLetter(next)) { words[i] = "to"; words.Insert(i + 1, "the"); }
                        break;
                    case "for": words[i] = "four"; break;
                    case "a": case "an":
                        if (next == "hundred" || next == "thousand") words[i] = "one";
                        else if (SpokenMath.Ordinals.ContainsKey(next)) { if (IsNumber(before)) words.Insert(i, "and"); }   // "five a half"
                        else if (next == "point" || next == "pi" || next == "divided" || next == "over" || next == "" && SpokenMath.Tens.ContainsKey(before)) words[i] = "eight";
                        else if (IsNumber(next) || i == 0 && (next == "minus" || next == "negative")) words[i] = "uh";
                        break;
                    case "ten": if (before == "arc" || before == "inverse" || next == "inverse" || IsLetter(before) && IsLetter(next)) words[i] = "tan"; break;   // "secant x tan x"
                    case "i": if (!IsNumber(before) && next != "think" && next != "believe" && next != "got" && next != "get") words[i] = "five"; break;
                    case "half": if (before != "a" && before != "the" && !IsNumber(before)) words.Insert(i, "one"); break;
                    // It is a power or a fraction in "to the eighth", "an eighth" and "three eighth", and else a number.
                    case "eighth":
                        if (decimals || before != "the" && before != "a" && before != "an" && before != "pi" && !IsNumber(before)) words[i] = "eight";
                        else if (SpokenMath.Tens.ContainsKey(before)) i = Compound(words, i);
                        break;
                    case "second": case "third": case "fourth": case "fifth": case "sixth": case "seventh": case "ninth":
                    case "seconds": case "thirds": case "fourths": case "fifths": case "sixths": case "sevenths": case "eighths": case "ninths":
                    case "tenth": case "twelfth": case "fifteenth": case "sixteenth":
                        if (SpokenMath.Tens.ContainsKey(before)) i = Compound(words, i);
                        else if (before == "by" || before == "over") words[i] = Cardinal(words[i]);
                        break;
                    case "cube": if (next != "root") words[i] = "cubed"; break;
                    case "close": case "co": if (next == "sine" || next == "sign") { words[i] = "cosine"; words.RemoveAt(i + 1); } break;
                    case "c": if (IsReallyE(words, i) && next != "squared" && next != "cubed") words[i] = "e"; break;
                    case "x": if (next == "x" && before != "of") words[i] = "six"; break;   // nobody says "x x"
                    case "the": if (before != "to" && IsReallyE(words, i)) words[i] = "e"; break;
                    case "seventy": case "eighty": case "ninety":
                        if (IsPower(words, i + 1) && next != "squared" && next != "cubed")
                        {
                            words[i] = words[i] == "seventy" ? "seven" : words[i] == "eighty" ? "eight" : "nine";
                            words.Insert(i + 1, "e");
                        }
                        break;
                    case "eleven": if (next == "of") words[i] = "ln"; break;
                    case "by": if (before != "divided" && before != "multiplied") words[i] = "pi"; break;
                    case "end": case "and": case "in": if (before == "l") words[i] = "n"; break;   // "l n of x"
                    case "n": if (IsNumber(before) && (IsNumber(next) || next == "negative" || next == "minus" || next == "a" || next == "half")) words[i] = "and"; break;
                    case "is": if (IsLetter(before) && next != "equal") words[i] = "equals"; break;   // "x is five"
                    case "e":
                        if (next == "x" || next == "t") { words.Insert(i + 1, "to"); words.Insert(i + 2, "the"); }
                        else if (next == "absolute") words[i] = "the";
                        break;
                    case "or": if (before == "plus" && next == "minus") i = PlusOrMinus(words, i); break;
                }
                decimals = words[i] == "point" || decimals && SpokenMath.Units.ContainsKey(words[i]);
            }
        }

        /// <summary>A power follows at i: "squared", "to the", or "two the", which sounds the same.</summary>
        private static bool IsPower(List<string> words, int i)
        {
            string w = At(words, i);
            return w == "squared" || w == "cubed" || (w == "to" || w == "two") && At(words, i + 1) == "the" || w == "raised";
        }

        /// <summary>The "the" or "c" at i has a power, so it must be an e.</summary>
        private static bool IsReallyE(List<string> words, int i) => IsPower(words, i + 1);

        /// <summary>
        /// "One twenty seventh" is a fraction, and "twenty thirds", too; but "twenty seventh" alone was twenty seven.
        /// Returns where the last of these words is afterwards.
        /// </summary>
        private static int Compound(List<string> words, int i)
        {
            bool fraction = SpokenMath.Units.ContainsKey(At(words, i - 2));
            if (!fraction && words[i].EndsWith("s", StringComparison.Ordinal)) return i;
            words[i] = Cardinal(words[i]);
            if (!fraction) return i;
            words.Insert(i - 1, "over");
            return i + 1;
        }

        /// <summary>"Seven" for "seventh".</summary>
        private static string Cardinal(string ordinal)
        {
            int value = SpokenMath.Ordinals[ordinal];
            return SpokenMath.Units.First(u => u.Value == value).Key;
        }

        /// <summary>"Plus or minus two" is minus two and two, "one plus or minus two" is one minus two and one plus two.</summary>
        private static int PlusOrMinus(List<string> words, int or)
        {
            int from = or - 1;
            while (from > 0 && !BeforeAnAnswer.Contains(words[from - 1])) from--;
            var first = words.GetRange(from, or - 1 - from);
            var second = words.Skip(or + 2).ToList();
            words.RemoveRange(or - 1, 2);   // which leaves the minus
            words.Add("and");
            words.AddRange(first);
            if (first.Count > 0) words.Add("plus");
            words.AddRange(second);
            return or - 1;
        }

        private static readonly HashSet<string> BeforeAnAnswer = new HashSet<string>
            { "equals", "equal", "is", "it's", "that's", "be", "and", "comma", "or", "so", "okay", "well", "maybe", "um", "uh", "just", "like", "got", "get" };

        // ------------------------------------------------------------------ brackets

        private static bool IsDivision(string w) => w == "over" || w == "divided";

        /// <summary>A plus or minus between two terms; not the one in "to the minus two".</summary>
        private static bool IsSign(List<string> w, int i, int start = 0)
        {
            if (i <= start || At(w, i) != "plus" && At(w, i) != "minus") return false;
            string before = At(w, i - 1);
            return before != "the" && before != "of" && before != "times" && before != "by" && before != "(" && !IsDivision(before);
        }

        /// <summary>The name of a function ends at i. What it works on follows.</summary>
        private static bool IsFunction(List<string> w, int i)
        {
            switch (w[i])
            {
                case "sine": case "cosine": case "tangent": case "tan": case "cos": case "secant": case "cosecant": case "cotangent":
                case "log": case "logarithm": case "ln": case "root": case "value": return true;
                case "n": return At(w, i - 1) == "l";
                default: return false;
            }
        }

        /// <summary>A factor starts at i that needs no "times" before it.</summary>
        private static bool IsFactor(List<string> w, int i)
        {
            string word = At(w, i);
            switch (word)
            {
                case "natural": case "arc": case "inverse": case "square": case "cube": case "absolute": case "pi": case "(": return true;
                default: return word.Length > 0 && (IsLetter(word) && word != "c" || IsFunction(w, i));
            }
        }

        /// <summary>
        /// "The quantity x plus one squared", "x plus one all over two", "one over two x", "one over one plus x squared",
        /// "square root of x squared plus nine", "absolute value of x minus one", "arc sine of x over three": where the words
        /// allow two readings, it takes the one that makes sense as an answer.
        /// </summary>
        private static void AddBrackets(List<string> w)
        {
            Said(w);
            for (int i = 0; i < w.Count; i++)   // what a function works on
            {
                if (w[i] == "quantity" && !IsEverything(w, i)) Quantity(w, i);
                else if (IsOrdinal(w[i]) && At(w, i + 1) == "root") RootAsPower(w, i);
                else if (w[i] == "the" && At(w, i - 1) == "to") Exponent(w, i + 1);
                else if (w[i] == "root" && At(w, i - 1) != "cube") Root(w, Argument(w, i));
                else if (w[i] == "value") AbsoluteValue(w, Argument(w, i));
                else if (w[i] == "inverse" && i > 0 && IsFunction(w, i - 1)) Fraction(w, Argument(w, i));   // "tan inverse of x over three"
                else if (IsFunction(w, i))
                {
                    int from = Argument(w, i);
                    BeforeTheConstant(w, from);
                    if (At(w, i - 1) == "arc" || At(w, i - 1) == "inverse") Fraction(w, from);
                }
            }
            bool all = false;
            for (int i = 0; i < w.Count; i++)   // what is divided or raised to a power, and by what
            {
                if (IsEverything(w, i)) { i = CloseAll(w, i); all = true; continue; }
                if (w[i] == "divided") continue;
                if (w[i] == "over" || w[i] == "by" && At(w, i - 1) == "divided") Denominator(w, i + 1, all);
                all = false;
            }
        }

        /// <summary>"All" or "quantity" at i means everything that was said before: "all squared", "quantity over two".</summary>
        private static bool IsEverything(List<string> w, int i) => (w[i] == "all" || w[i] == "quantity") && (IsPower(w, i + 1) || IsDivision(At(w, i + 1)));

        /// <summary>Brackets that are said: "open parenthesis", "end quantity", "close absolute value".</summary>
        private static void Said(List<string> w)
        {
            for (int i = 0; i + 1 < w.Count; i++)
            {
                bool open = w[i] == "open" || w[i] == "left", close = w[i] == "close" || w[i] == "closed" || w[i] == "end" || w[i] == "right"
                    || w[i] == "and" && (w[i + 1] == "quantity" || w[i + 1] == "absolute" && At(w, i + 3) != "of");   // which sounds like "end"
                int length = w[i + 1] == "parenthesis" || w[i + 1] == "paren" || w[i + 1] == "bracket" || w[i + 1] == "quantity" ? 1
                           : w[i + 1] == "absolute" || w[i + 1] == "square" ? 2 : 0;
                if (!open && !close || length == 0 || length > 1 && !close) continue;
                w[i] = open ? "(" : ")";
                w.RemoveRange(i + 1, Math.Min(length, w.Count - i - 1));
                if (open || Partner(w, i) >= 0) continue;
                // "Absolute value of x minus one, end absolute value": it began after the function.
                int from = i;
                while (from >= 0 && w[from] != "quantity" && !IsFunction(w, from)) from--;
                if (from < 0 || w[from] == "quantity") continue;
                w.Insert(Argument(w, from), "(");
                i++;
            }
        }

        /// <summary>Where the bracket at i, "(" or ")", has its other half, or -1. A "quantity" before a ")" counts as one, too.</summary>
        private static int Partner(List<string> w, int i)
        {
            int step = w[i] == "(" ? 1 : -1, depth = 0;
            for (int k = i; k >= 0 && k < w.Count; k += step)
            {
                if (w[k] == "(") depth++;
                else if (w[k] == ")") depth--;
                if (depth == 0) return k;
            }
            return -1;
        }

        private static void Bracket(List<string> w, int from, int to)
        {
            if (to <= from || w[from] == "(") return;
            w.Insert(to, ")");
            w.Insert(from, "(");
        }

        /// <summary>The first word that the function at i works on.</summary>
        private static int Argument(List<string> w, int i)
        {
            i++;
            while (At(w, i) == "of" || At(w, i) == "the") i++;
            return i;
        }

        /// <summary>The answer is over at i, or only "plus c" is left.</summary>
        private static bool IsEnd(List<string> w, int i) =>
            i >= w.Count || w[i] == ")" || w[i] == "equals" || w[i] == "equal" || w[i] == "comma" || w[i] == "and" || w[i] == "," || IsConstant(w, i);

        private static bool IsConstant(List<string> w, int i) =>
            At(w, i) == "plus" && (i == w.Count - 2 && w[i + 1] == "c" || w[w.Count - 1] == "constant" && i >= w.Count - 3);

        /// <summary>What a sum can't go on over, unless it has brackets.</summary>
        private static bool EndsSum(List<string> w, int i) => IsDivision(w[i]) || w[i] == "times" || w[i] == "multiplied" || w[i] == "all" || w[i] == "quantity" && IsPower(w, i + 1);

        /// <summary>Where the sum that starts at i ends, or only its first term.</summary>
        private static int EndOfSum(List<string> w, int i, bool term = false)
        {
            for (int start = i; !IsEnd(w, i); i++)
            {
                if (w[i] == "(") { int to = Partner(w, i); if (to < 0) return w.Count; i = to; }
                else if (EndsSum(w, i) || term && IsSign(w, i, start)) return i;
            }
            return i;
        }

        private static int EndOfTerm(List<string> w, int i) => EndOfSum(w, i, term: true);

        /// <summary>"The quantity" at i opens a bracket. Nobody says where it ends: with a sum in it, at the power of a number or where something else follows.</summary>
        /// <returns>Where it is closed.</returns>
        private static int Quantity(List<string> w, int i)
        {
            w[i] = "(";
            int to = Partner(w, i);
            if (to >= 0) return to;
            bool sum = false;
            for (to = i + 1; !IsEnd(w, to); to++)
            {
                if (w[to] == "(") { int close = Partner(w, to); if (close < 0) { to = w.Count; break; } to = close; }
                else if (IsSign(w, to, i + 1) && !(sum && StartsQuantity(w, to + 1))) sum = true;
                else if (sum && (IsSign(w, to, i + 1) || EndsSum(w, to) || IsPower(w, to) && IsNumber(w[to - 1]))) break;
            }
            w.Insert(to, ")");
            return to;
        }

        private static bool StartsQuantity(List<string> w, int i) => At(w, At(w, i) == "the" ? i + 1 : i) == "quantity";

        /// <summary>"All squared", "all over" and "quantity squared" mean everything that was said before. Returns where the loop goes on.</summary>
        private static int CloseAll(List<string> w, int i)
        {
            int from = i;
            for (int depth = 0; from > 0; from--)
            {
                string before = w[from - 1];
                if (before == ")") depth++;
                else if (before == "(" && --depth < 0 || before == "equals" || before == "comma" || before == "and" || before == ",") break;
            }
            bool sum = false;
            for (int k = from; k < i; k++)
            {
                if (w[k] == "(") k = Math.Max(k, Partner(w, k));
                else sum |= IsSign(w, k, from);
            }
            if (sum || IsPower(w, i + 1) && i - from > 1 && w[i - 1] != ")") { w[i] = ")"; w.Insert(from, "("); return i + 1; }
            w.RemoveAt(i);
            return i - 1;
        }

        /// <summary>
        /// "Two over three t" is 2/(3t), because 2/3 t is "two thirds t"; "over five halves" is /(5/2); nobody says "over one", so
        /// "over one plus x" is /(1 + x); and in "one over x natural log of two" nobody says "times", so both are below the line.
        /// </summary>
        /// <param name="all">It was "all over". Then the whole sum that follows is below the line, too.</param>
        private static void Denominator(List<string> w, int from, bool all)
        {
            while (At(w, from) == "the") from++;
            int sign = At(w, from) == "negative" || At(w, from) == "minus" ? 1 : 0, first = from + sign, k = AfterNumber(w, first);
            int fraction = EndOfFraction(w, first);
            if (fraction > 0) { Bracket(w, from, fraction); return; }

            bool number = k > first, one = k == first + 1 && w[first] == "one", index = At(w, k) == "n" || At(w, k) == "k";
            int term = EndOfTerm(w, first);
            if (IsSign(w, term) && !IsConstant(w, term) && (term == k ? one : all || index && term == k + 1 && IsNumber(At(w, term + 1))))
            {
                Bracket(w, from, EndOfSum(w, from));
                return;
            }
            string then = At(w, k);
            if (then.Length == 0 || then == "c" || then == "d" || then == "l" || then == "e" && IsPower(w, k + 1)) return;   // "one over two e to the x" is half of it
            bool root = then == "root" || (then == "square" || then == "cube") && At(w, k + 1) == "root", factor = then == "pi" || IsLetter(then) || root;
            if (factor && (number || !root && IsFactor(w, AfterPower(w, k + 1)))) Bracket(w, from, term);
        }

        /// <summary>The first word after a power at i, such as "squared" or "to the fourth"; i if there is none.</summary>
        private static int AfterPower(List<string> w, int i)
        {
            if (At(w, i) == "squared" || At(w, i) == "cubed") return i + 1;
            if (!IsPower(w, i)) return i;
            i += 2;
            if (At(w, i) == "negative" || At(w, i) == "minus") i++;
            int k = AfterNumber(w, i);
            if (IsOrdinal(At(w, k)) || k == i) k++;
            return At(w, k) == "power" ? k + 1 : k;
        }

        /// <summary>Where a fraction ends that starts at i, such as "five halves", "a half" or "two and a half"; or 0.</summary>
        private static int EndOfFraction(List<string> w, int i)
        {
            int k = At(w, i) == "a" || At(w, i) == "an" ? i + 1 : AfterNumber(w, i);
            return k == i ? 0 : IsOrdinal(At(w, k)) ? k + 1 : At(w, k) == "and" ? EndOfFraction(w, k + 1) : 0;
        }

        /// <summary>
        /// "Square root of x squared plus nine", "of twenty five minus x squared" or "of two x plus one" is that of the whole sum,
        /// because nobody leaves the root of x squared or of twenty five in an answer. But "square root of two minus one" and
        /// "square root of x plus one" stop at the first term.
        /// </summary>
        private static void Root(List<string> w, int from)
        {
            int term = EndOfTerm(w, from), to = EndOfSum(w, from), number = AfterNumber(w, from);
            if (!IsSign(w, term) || IsConstant(w, term)) return;
            if (number == from && (!IsLetter(At(w, from)) || term == from + 1)) return;
            if (At(w, number) == "pi") number++;
            if (number == term && !Squares.Contains(string.Join(" ", w.GetRange(from, term - from))) && !w.GetRange(term, to - term).Any(IsLetter)) return;
            Bracket(w, from, to);
        }

        private static readonly HashSet<string> Squares = new HashSet<string>
            { "one", "four", "nine", "sixteen", "twenty five", "thirty six", "forty nine", "sixty four", "eighty one", "hundred", "one hundred" };

        /// <summary>"Fourth root of x" is x^(1/4). The words for it take its place.</summary>
        private static void RootAsPower(List<string> w, int i)
        {
            string ordinal = w[i];
            int from = Argument(w, i + 1);
            if (At(w, from) == "quantity") Quantity(w, from);
            int to = At(w, from) == "(" ? Partner(w, from) + 1 : EndOfTerm(w, from);
            if (to <= from) return;
            w.InsertRange(to, new[] { "to", "the", "one", ordinal });
            if (to > from + 1) Bracket(w, from, to);
            w.RemoveRange(i, from - i);
        }

        /// <summary>"X to the n plus one" is x^(n + 1), and "negative one to the n" is (-1)^n.</summary>
        private static void Exponent(List<string> w, int i)
        {
            if (At(w, i) != "n" && At(w, i) != "k") return;
            int to = AfterNumber(w, i + 2);
            if (IsSign(w, i + 1) && to > i + 2) Bracket(w, i, to);
            int sign = i - 4;
            if (At(w, i - 3) == "one" && (At(w, sign) == "negative" || At(w, sign) == "minus" && !IsSign(w, sign))) Bracket(w, sign, sign + 2);
        }

        /// <summary>
        /// "Absolute value of x minus one", "of two x minus one", "of x squared minus four", "of secant x plus tangent x". But in
        /// "absolute value of x plus tangent x" it is only that of x.
        /// </summary>
        private static void AbsoluteValue(List<string> w, int from)
        {
            int to = EndOfTerm(w, from);
            if (!IsSign(w, to) || IsConstant(w, to)) return;
            if (At(w, from) == "secant" && At(w, to + 1).StartsWith("tan", StringComparison.Ordinal) || At(w, from) == "cosecant" && At(w, to + 1) == "cotangent")
            {
                Bracket(w, from, EndOfTerm(w, to + 1));
                return;
            }
            if (!IsPolynomial(w, from, to)) return;
            bool letter = to == from + 1 && IsLetter(w[from]);
            int end = to;
            while (IsSign(w, end) && !IsConstant(w, end))
            {
                int next = EndOfTerm(w, end + 1);
                if (letter ? AfterNumber(w, end + 1) != next : !IsPolynomial(w, end + 1, next)) break;
                end = next;
            }
            if (end > to) Bracket(w, from, end);
        }

        /// <summary>Only numbers, letters and powers, such as "three x squared".</summary>
        private static bool IsPolynomial(List<string> w, int from, int to)
        {
            for (int i = from; i < to; i++)
                if (!IsNumber(w[i]) && !IsLetter(w[i]) && w[i] != "squared" && w[i] != "cubed") return false;
            return to > from;
        }

        /// <summary>"Arc sine of x over three" is that of x/3, and so is "arc tangent of the quantity x minus two over three".</summary>
        private static void Fraction(List<string> w, int from)
        {
            int over = IsLetter(At(w, from)) ? from + 1 : At(w, from) == "quantity" ? Quantity(w, from) + 1 : 0;
            if (over == 0 || !IsDivision(At(w, over))) return;
            w.Insert(EndOfTerm(w, over + 1), ")");
            w.Insert(from, "(");
        }

        /// <summary>"Natural log of x squared plus nine plus c": a number right before "plus c" makes no sense, so it belongs to the function.</summary>
        private static void BeforeTheConstant(List<string> w, int from)
        {
            int k = from;
            while (IsLetter(At(w, k)) || At(w, k) == "squared" || At(w, k) == "cubed" || IsNumber(At(w, k))) k++;
            if (k == from || !IsSign(w, k) || IsConstant(w, k)) return;
            int number = ++k;
            while (IsNumber(At(w, k))) k++;
            if (k > number && IsConstant(w, k)) Bracket(w, from, k);
        }
    }
}
