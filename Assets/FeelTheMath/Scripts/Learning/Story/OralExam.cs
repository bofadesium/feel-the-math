using System.Collections.Generic;
using System.Linq;

namespace FeelTheMath.Learning.Story
{
    /// <summary>How an idea came across in a verbal exam.</summary>
    public enum OralMark { Missing, OnTheirOwn, WhenAsked }

    /// <summary>
    /// A verbal exam while it runs. The learner answers a question in their own words; for every idea that was missing the
    /// class asks one more question, and then comes the next one. The grade is the share of the ideas that came across.
    /// </summary>
    public sealed class OralExam
    {
        public sealed class Answer
        {
            public OralPrompt Prompt { get; }
            public OralMark[] Marks { get; }
            /// <summary>The learner's own words for each idea, or null.</summary>
            public string[] Words { get; }
            public Answer(OralPrompt p) { Prompt = p; Marks = new OralMark[p.Ideas.Count]; Words = new string[p.Ideas.Count]; }
        }

        private readonly Queue<int> _toAsk = new Queue<int>();   // ideas of this question the class will still ask about

        public IReadOnlyList<Answer> Answers { get; }
        /// <summary>Which question it is at, from 0.</summary>
        public int Index { get; private set; }
        /// <summary>The missing idea the class is asking about, or null while the question itself is open.</summary>
        public OralIdea Asked { get; private set; }

        public OralExam(IEnumerable<OralPrompt> prompts) { Answers = prompts.Select(p => new Answer(p)).ToArray(); }

        public bool Finished => Index >= Answers.Count;
        public OralPrompt Prompt => Finished ? null : Answers[Index].Prompt;
        /// <summary>What the learner is answering right now.</summary>
        public string Question => Finished ? "" : Asked != null ? Asked.Ask : Prompt.Question;
        public int Right => Answers.Sum(a => a.Marks.Count(m => m != OralMark.Missing));
        public int Total => Answers.Sum(a => a.Marks.Length);

        /// <summary>Takes the learner's answer to <see cref="Question"/> and moves on. Returns how many new ideas it had.</summary>
        public int Reply(string text)
        {
            if (Finished) return 0;
            text ??= "";
            var answer = Answers[Index];
            var heard = answer.Prompt.Hear(text, Asked);
            int found = 0;
            for (int i = 0; i < heard.Length; i++)
            {
                if (!heard[i].Yes || answer.Marks[i] != OralMark.Missing) continue;
                answer.Marks[i] = Asked == null ? OralMark.OnTheirOwn : OralMark.WhenAsked;
                answer.Words[i] = string.Join(" ", ExplainModel.Split(text).Skip(heard[i].From).Take(heard[i].To - heard[i].From + 1));
                found++;
            }
            if (Asked == null)
            {
                _toAsk.Clear();
                for (int i = 0; i < heard.Length; i++) _toAsk.Enqueue(i);
            }
            while (_toAsk.Count > 0 && answer.Marks[_toAsk.Peek()] != OralMark.Missing) _toAsk.Dequeue();   // said in the meantime
            Asked = _toAsk.Count > 0 ? answer.Prompt.Ideas[_toAsk.Dequeue()] : null;
            if (Asked == null) Index++;
            return found;
        }

        private readonly HashSet<OralIdea> _hinted = new HashSet<OralIdea>();

        /// <summary>
        /// A bought hint: the idea that is asked about, or one that the words so far don't have, as a sentence with gaps.
        /// It is another idea every time. Null when there is none left to hint at.
        /// </summary>
        public string Hint(string textSoFar)
        {
            if (Finished) return null;
            var heard = Asked == null ? Prompt.Hear(textSoFar ?? "", null) : null;
            for (int i = 0; i < Prompt.Ideas.Count; i++)
            {
                var idea = Prompt.Ideas[i];
                if (heard == null ? idea == Asked : !heard[i].Yes)
                    if (_hinted.Add(idea)) return idea.WithGaps;
            }
            return null;
        }
    }
}
