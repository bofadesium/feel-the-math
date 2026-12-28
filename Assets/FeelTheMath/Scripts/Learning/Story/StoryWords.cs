using System;
using System.Collections.Generic;
using System.Linq;

namespace FeelTheMath.Learning.Story
{
    /// <summary>The words a course uses, the most common ones first: what the on-screen keyboard suggests in the verbal exam.</summary>
    public static class StoryWords
    {
        /// <param name="more">Words that come after the course's own.</param>
        public static IReadOnlyList<string> For(StoryCourse course, IEnumerable<string> more = null)
        {
            var count = new Dictionary<string, int>();
            foreach (var text in course.Topics.SelectMany(Texts))
            foreach (var word in Split(text))
                count[word] = count.TryGetValue(word, out int n) ? n + 1 : 1;
            var words = count.OrderByDescending(w => w.Value).ThenBy(w => w.Key, StringComparer.Ordinal).Select(w => w.Key).ToList();
            if (more != null) words.AddRange(more.Where(w => !count.ContainsKey(w)));
            return words;
        }

        private static IEnumerable<string> Texts(StoryTopic t) =>
            t.Unit.Sections.Select(s => s.Idea)
             .Concat(t.Talk.Terms.SelectMany(w => w.Ideas.Select(i => i.Idea).Append(w.Word).Append(w.Meaning)))
             .Concat(t.Talk.Prompts.SelectMany(p => p.Ideas.Select(i => i.Idea).Append(p.Question)));

        /// <summary>Whole words of three letters and more: "it" and "is" are typed as fast as they are found.</summary>
        private static IEnumerable<string> Split(string text)
        {
            int from = -1;
            for (int i = 0; i <= text.Length; i++)
            {
                bool letter = i < text.Length && (char.IsLetter(text[i]) || text[i] == '\'' && from >= 0);
                if (letter) { if (from < 0) from = i; continue; }
                if (from < 0) continue;
                string word = text.Substring(from, i - from).TrimEnd('\'').ToLowerInvariant();
                from = -1;
                if (word.Length >= 3) yield return word;
            }
        }
    }
}
