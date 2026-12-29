using System;
using System.Linq;

namespace FeelTheMath.Learning.Story
{
    /// <summary>
    /// What a bought hint says about a question with a typed answer: how it is done, with the answer left out. That is
    /// the question's own hint, or else its explanation with a gap wherever the answer stands.
    /// </summary>
    public static class StoryHints
    {
        public const string Gap = "____";
        /// <summary>Words that come right before a result.</summary>
        private static readonly string[] Announce = { "is", "are", "gives", "about", "total", "stays", "to", "has", "by", "be" };

        public static string For(Question q)
        {
            if (q.Hint != null) return q.Hint;
            string text = q.Explanation;
            // The longest right answer that starts at each word, from the left. "2 * 3 = 6" keeps its left side: that is the way there.
            for (int from = 0; from < text.Length; from++)
            {
                int end = End(q, text, from);
                if (end < 0) continue;
                text = text.Substring(0, from) + Gap + text.Substring(end);
                from += Gap.Length - 1;
            }
            return text;
        }

        /// <summary>Where the longest right answer that starts here ends, or -1.</summary>
        private static int End(Question q, string text, int from)
        {
            if (!IsMath(text[from]) || from > 0 && IsMath(text[from - 1])) return -1;
            char before = Before(text, from);
            if ("+*/^".IndexOf(before) >= 0) return -1;
            bool announced = before == '=' || before == ':' || Announce.Contains(WordBefore(text, from));
            int clause = Clause(text, from);
            for (int to = clause; to > from; to--)
            {
                if (!IsMath(text[to - 1]) || to < clause && IsMath(text[to]) || "+-*/^=".IndexOf(After(text, to)) >= 0) continue;
                string part = text.Substring(from, to - from);
                if (part.IndexOf('=') >= 0 || char.IsUpper(part[0]) && part.Length > 1 && char.IsLower(part[1])) continue;
                // In the middle of a sentence, a number may be a given one that happens to be the same.
                if (!announced && !(to == clause && Same(part, q.CorrectText))) continue;
                if (Same(part, q.CorrectText) || q.Check(part).Correct) return to;
            }
            return -1;
        }

        /// <summary>The end of the clause: a full stop, a comma or a colon with a space behind it, or the end of the text.</summary>
        private static int Clause(string text, int from)
        {
            for (int i = from; i < text.Length; i++)
                if (".,;:?".IndexOf(text[i]) >= 0 && (i + 1 == text.Length || char.IsWhiteSpace(text[i + 1]))) return i;
            return text.Length;
        }

        private static bool Same(string a, string b) => string.Equals(a.Replace(" ", ""), b.Replace(" ", ""), StringComparison.OrdinalIgnoreCase);
        private static bool IsMath(char c) => char.IsLetterOrDigit(c) || "()-^/*'!.".IndexOf(c) >= 0;
        private static char Before(string text, int i) { while (--i >= 0) if (text[i] != ' ') return text[i]; return ' '; }
        private static char After(string text, int i) { for (; i < text.Length; i++) if (text[i] != ' ') return text[i]; return ' '; }
        private static string WordBefore(string text, int i) => text.Substring(0, i).TrimEnd().Split(' ').Last();
    }
}
