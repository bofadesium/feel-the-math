using System;
using System.Collections.Generic;
using System.Linq;

namespace FeelTheMath.Learning.Story
{
    /// <summary>One idea that belongs in a good spoken answer.</summary>
    public sealed class OralIdea
    {
        /// <summary>The idea as one plain sentence. The results show it, so it is also what a good answer sounds like.</summary>
        public string Idea { get; }
        /// <summary>What the class asks when the idea is missing.</summary>
        public string Ask { get; }
        private readonly WordListener _listener, _reply;

        /// <param name="listen">How it can be said; see <see cref="WordListener"/>.</param>
        /// <param name="reply">More ways that are enough right after <paramref name="ask"/>, such as "zero".</param>
        public OralIdea(string idea, string ask, string listen, string reply = null)
        {
            Idea = idea; Ask = ask;
            _listener = new WordListener(listen);
            _reply = reply == null ? null : new WordListener(reply);
        }

        /// <param name="asked">The learner was just asked about this idea, so a short answer will do.</param>
        public bool HeardIn(string text, bool asked = false) => HeardIn(text, asked, out _, out _);

        public bool HeardIn(string text, bool asked, out int from, out int to)
        {
            if (_listener.Hears(text, out from, out to)) return true;
            return asked && _reply != null && _reply.Hears(text, out from, out to, reply: true);
        }

        /// <summary>A hint: the idea with the words that matter left out.</summary>
        public string WithGaps
        {
            get
            {
                var words = ExplainModel.Split(Idea);
                var gaps = _listener.WordsOf(Idea).ToList();
                if (gaps.Count == 0) gaps = LongWords(words);   // the trained model listens, so there are no key words
                for (int i = 0; i < words.Length; i++)
                {
                    if (!gaps.Contains(i)) continue;
                    string end = words[i].TrimEnd('.', ',', ':', ';', '?', '!');
                    words[i] = "____" + words[i].Substring(end.Length);
                }
                return string.Join(" ", words);
            }
        }

        private static readonly HashSet<string> SmallWords = new HashSet<string>
        {
            "about", "after", "again", "along", "always", "because", "before", "doesn't", "easily", "every", "exactly", "first", "going", "isn't",
            "otherwise", "second", "still", "their", "there", "these", "thing", "things", "those", "three", "under", "where", "which", "while", "whose",
        };

        /// <summary>The words that carry a sentence, as far as one can tell without knowing what it is about.</summary>
        private static List<int> LongWords(string[] words)
        {
            var all = Enumerable.Range(0, words.Length).ToList();
            string Plain(int i) => words[i].Trim('.', ',', ':', ';', '?', '!').ToLowerInvariant();
            var picked = all.Where(i => Plain(i).Length >= 5 && !SmallWords.Contains(Plain(i))).ToList();
            return picked.OrderByDescending(i => Plain(i).Length).Take(Math.Max(1, words.Length / 3)).ToList();
        }
    }

    public enum OralKind { Concept, Term, Application }

    /// <summary>One question of a verbal exam, and the ideas a good answer has.</summary>
    public class OralPrompt
    {
        public OralKind Kind { get; }
        public string Question { get; }
        public IReadOnlyList<OralIdea> Ideas { get; }
        /// <summary>Stable id, such as "precalc.u2.c0". Set when the topic is built.</summary>
        public string Id { get; internal set; }

        public OralPrompt(OralKind kind, string question, params OralIdea[] ideas) { Kind = kind; Question = question; Ideas = ideas; }

        /// <summary>For each idea, whether the text says it, and which words it went by.</summary>
        /// <param name="asked">The idea the learner was just asked about, or null for the question itself.</param>
        public virtual IdeaHeard[] Hear(string text, OralIdea asked) => Ideas.Select(i =>
        {
            bool yes = i.HeardIn(text, i == asked, out int from, out int to);
            return new IdeaHeard(yes, from, to);
        }).ToArray();

        /// <summary>What the question is about, for the results.</summary>
        public string KindName => Kind == OralKind.Concept ? "Concept" : Kind == OralKind.Term ? "Term" : "Application";
    }

    public readonly struct IdeaHeard
    {
        public readonly bool Yes;
        /// <summary>First and last word it went by, counted in the text split at spaces.</summary>
        public readonly int From, To;
        public IdeaHeard(bool yes, int from, int to) { Yes = yes; From = from; To = to; }
    }

    /// <summary>
    /// A concept from "Teach the class" as an exam question. The trained model listens to it, which goes by meaning and
    /// not only by single words. It knows eight concepts, all from Calculus 1.
    /// </summary>
    public sealed class TrainedPrompt : OralPrompt
    {
        private readonly ExplainModel _model;
        private readonly ExplainConcept _concept;

        public TrainedPrompt(ExplainModel model, ExplainConcept concept)
            : base(OralKind.Concept, concept.Question, concept.Ideas.Select(p => new OralIdea(p.Card, p.Ask, "=" + NeverSaid)).ToArray())
        {
            _model = model; _concept = concept;
            Id = "teach." + concept.Id;
        }

        private const string NeverSaid = "wordlisteners";   // the model listens instead

        public override IdeaHeard[] Hear(string text, OralIdea asked)
        {
            var ideas = _concept.Ideas.ToList();
            int at = -1;
            for (int i = 0; i < Ideas.Count; i++) if (Ideas[i] == asked) at = i;
            var heard = _model.Hear(_concept, text, at < 0 ? _concept.Question : ideas[at].Ask);
            var all = _concept.Points.ToList();
            return ideas.Select(p => heard[all.IndexOf(p)]).Select(h => new IdeaHeard(h.Yes, h.From, h.To)).ToArray();
        }
    }

    /// <summary>A word of the topic: what it means, and the ideas that explaining it takes.</summary>
    public sealed class Term
    {
        public string Word { get; }
        /// <summary>One plain sentence, without the word itself.</summary>
        public string Meaning { get; }
        public IReadOnlyList<OralIdea> Ideas { get; }
        public Term(string word, string meaning, params OralIdea[] ideas) { Word = word; Meaning = meaning; Ideas = ideas; }

        public string AsQuestion => $"In your own words: what does \"{Word}\" mean?";
    }

    /// <summary>What a topic needs besides its lessons: its part of the story, its words, and what the verbal exam asks.</summary>
    public sealed class TopicTalk
    {
        /// <summary>What happens at the observatory when the learner opens the topic.</summary>
        public string Scene { get; }
        public IReadOnlyList<Term> Terms { get; }
        public IReadOnlyList<OralPrompt> Prompts { get; }
        /// <summary>More multiple-choice questions, for topics whose lessons have few.</summary>
        public IReadOnlyList<Question> Extra { get; }

        public TopicTalk(string scene, Term[] terms, OralPrompt[] prompts, params Question[] extra)
        {
            Scene = scene; Terms = terms; Prompts = prompts; Extra = extra;
        }
    }

    /// <summary>Short names, so that a topic's words and questions read like a list.</summary>
    internal static class Say
    {
        public static OralIdea I(string idea, string ask, string listen, string reply = null) => new OralIdea(idea, ask, listen, reply);
        public static Term T(string word, string meaning, params OralIdea[] ideas) => new Term(word, meaning, ideas);
        public static OralPrompt Concept(string question, params OralIdea[] ideas) => new OralPrompt(OralKind.Concept, question, ideas);
        public static OralPrompt Use(string question, params OralIdea[] ideas) => new OralPrompt(OralKind.Application, question, ideas);
    }
}
