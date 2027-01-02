using System;
using System.Collections.Generic;
using System.Linq;

namespace FeelTheMath.Learning.Story
{
    /// <summary>
    /// Draws the exams of a topic. It remembers what it asked while the app runs, so that a new try brings questions the
    /// learner hasn't had, for as long as there are any.
    /// </summary>
    public sealed class StoryExams
    {
        /// <summary>So many questions of a multiple-choice exam are about words, when the lessons have enough others.</summary>
        public const int TermsInChoice = 4;

        private readonly Random _rng;
        private readonly Dictionary<string, int> _asked = new Dictionary<string, int>();

        public StoryExams(Random rng = null) { _rng = rng ?? new Random(); }

        private int Asked(string id) => _asked.TryGetValue(id, out int n) ? n : 0;
        private void Remember(string id) => _asked[id] = Asked(id) + 1;

        /// <summary>The ones asked least often first, else in any order.</summary>
        private List<T> Fresh<T>(IEnumerable<T> all, Func<T, string> id) => all.OrderBy(x => Asked(id(x))).ThenBy(_ => _rng.Next()).ToList();

        // ---------------------------------------------------------------- multiple choice

        public List<Question> DrawChoice(StoryTopic topic)
        {
            var pool = topic.Unit.Sections.SelectMany(s => s.Pool).Where(q => !q.IsTyped).Concat(topic.Talk.Extra).ToList();
            var picked = Spread(pool, StoryRules.ExamQuestions - TermsInChoice);
            foreach (var t in Fresh(topic.Talk.Terms, t => TermId(topic, t)).Take(StoryRules.ExamQuestions - picked.Count))
            {
                picked.Add(AboutTerm(topic, t));
                Remember(TermId(topic, t));
            }
            foreach (var q in picked) Remember(q.Id);
            return picked.OrderBy(_ => _rng.Next()).ToList();
        }

        /// <summary>A question about a word of the topic, for practice.</summary>
        public Question DrawWord(StoryTopic topic)
        {
            var term = Fresh(topic.Talk.Terms, t => TermId(topic, t)).First();
            var q = AboutTerm(topic, term);
            Remember(TermId(topic, term));
            Remember(q.Id);
            return q;
        }

        private static string TermId(StoryTopic topic, Term t) => $"{topic.Key}.term.{t.Word}";

        /// <summary>"Which one is this?" or "What does it mean?", whichever was asked less. The wrong answers are other words of the topic.</summary>
        private Question AboutTerm(StoryTopic topic, Term term)
        {
            string id = TermId(topic, term);
            int find = Asked(id + ".find"), mean = Asked(id + ".mean");
            bool findIt = find < mean || find == mean && _rng.Next(2) == 0;
            return AboutTerm(topic, term, findIt, topic.Talk.Terms.Where(t => t != term).OrderBy(_ => _rng.Next()).Take(3).ToArray());
        }

        /// <param name="find">True asks for the word, false for its meaning.</param>
        public static Question AboutTerm(StoryTopic topic, Term term, bool find, Term[] others)
        {
            string why = $"{term.Word}: {char.ToLowerInvariant(term.Meaning[0])}{term.Meaning.Substring(1)}";
            var q = find ? Question.Choice($"Which one is this? \"{term.Meaning}\"", why, term.Word, others.Select(t => t.Word).ToArray())
                         : Question.Choice($"What does \"{term.Word}\" mean in this topic?", why, term.Meaning, others.Select(t => t.Meaning).ToArray());
            q.Id = TermId(topic, term) + (find ? ".find" : ".mean");
            q.Unit = topic.Number; q.Skill = "Words of the topic"; q.SkillKey = $"{topic.Key}.terms";
            return q;
        }

        // ---------------------------------------------------------------- short answers

        public List<Question> DrawShort(StoryTopic topic)
        {
            var picked = Spread(topic.Unit.Sections.SelectMany(s => s.Pool).Where(q => q.IsTyped).Concat(topic.Unit.ExamPool), StoryRules.ExamQuestions);
            foreach (var q in picked) Remember(q.Id);
            return picked.OrderBy(q => q.SectionIndex < 0 ? int.MaxValue : q.SectionIndex).ToList();
        }

        /// <summary>Takes from every section in turn, so that an exam covers the whole topic. What was asked before comes last.</summary>
        private List<Question> Spread(IEnumerable<Question> pool, int count)
        {
            var sections = Fresh(pool, q => q.Id).GroupBy(q => q.SkillKey).Select(g => new Queue<Question>(g)).OrderBy(_ => _rng.Next()).ToList();
            var picked = new List<Question>();
            while (picked.Count < count)
            {
                var left = sections.Where(s => s.Count > 0).ToList();
                if (left.Count == 0) break;
                int least = left.Min(s => Asked(s.Peek().Id));
                foreach (var s in left.Where(s => Asked(s.Peek().Id) == least)) if (picked.Count < count) picked.Add(s.Dequeue());
            }
            return picked;
        }

        // ---------------------------------------------------------------- the verbal exam

        /// <summary>One concept, two words and one application.</summary>
        /// <param name="model">The trained model of "Teach the class", which listens to the concepts it knows; may be null.</param>
        public OralExam DrawOral(StoryTopic topic, ExplainModel model = null)
        {
            var concepts = topic.Talk.Prompts.Where(p => p.Kind == OralKind.Concept).ToList();
            if (model != null)
                concepts.AddRange(model.Concepts.Where(c => c.SkillKey.StartsWith(topic.Key + ".", StringComparison.Ordinal)).Select(c => new TrainedPrompt(model, c)));
            var prompts = new List<OralPrompt> { Fresh(concepts, p => p.Id).First() };
            foreach (var t in Fresh(topic.Talk.Terms, t => TermId(topic, t) + ".say").Take(2))
                prompts.Add(AsPrompt(topic, t));
            prompts.Add(Fresh(topic.Talk.Prompts.Where(p => p.Kind == OralKind.Application), p => p.Id).First());
            foreach (var p in prompts) Remember(p.Id);
            return new OralExam(prompts);
        }

        internal static OralPrompt AsPrompt(StoryTopic topic, Term t) => new OralPrompt(OralKind.Term, t.AsQuestion, t.Ideas.ToArray()) { Id = TermId(topic, t) + ".say" };

        // ---------------------------------------------------------------- the tutor

        /// <summary>One question about a section, from its practice and its pool, one that was asked least often.</summary>
        /// <param name="typed">Typed or multiple choice; the other kind comes when the section has none of it.</param>
        /// <param name="not">A question that must not come again right away.</param>
        public Question DrawFor(StoryTopic topic, int section, bool typed, Question not = null)
        {
            var q = Fresh(topic.Unit.Sections[section].AllQuestions.Where(x => x != not), x => x.Id).OrderBy(x => x.IsTyped != typed).First();
            Remember(q.Id);
            return q;
        }

        /// <summary>A question that takes the whole topic together.</summary>
        public Question DrawWhole(StoryTopic topic)
        {
            var q = Fresh(topic.Unit.ExamPool, x => x.Id).First();
            Remember(q.Id);
            return q;
        }
    }
}
