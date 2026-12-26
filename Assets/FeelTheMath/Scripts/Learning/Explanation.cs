using System.Collections.Generic;
using System.Linq;

namespace FeelTheMath.Learning
{
    /// <summary>How a key idea came out while explaining.</summary>
    public enum IdeaState
    {
        /// <summary>Not said yet.</summary>
        Open,
        /// <summary>Said without being asked.</summary>
        OnTheirOwn,
        /// <summary>Said when a student asked.</summary>
        WhenAsked,
        /// <summary>Said after going back to the source.</summary>
        AfterReview
    }

    /// <summary>Whether the learner understands the concept, going by the student model's estimate.</summary>
    public enum Verdict { NotYet, Almost, Understood }

    /// <summary>
    /// One concept explained to a class, the way Feynman learned things: explain it simply, find the gap, go back to the
    /// source, explain again. This keeps track of what was said and what a student asks next, and turns it into answers
    /// for the student model. An idea that comes across, unasked or at the first question about it, is a right answer. A gap
    /// is a wrong one (a misunderstanding, a first answer that missed it, going back to the source, or giving up), and
    /// closing it later is a right one, marked as explained again. <c>simulate_explain.py</c> logs its learners by the
    /// same rules, so a change here belongs there too.
    /// </summary>
    public sealed class Explanation
    {
        public sealed class Point
        {
            public ExplainPoint Info { get; internal set; }
            public IdeaState State { get; internal set; }
            /// <summary>For a misunderstanding: it was said. It stays true once it is cleared up.</summary>
            public bool Said { get; internal set; }
            /// <summary>For a misunderstanding: the learner has put it right.</summary>
            public bool Cleared { get; internal set; }
            /// <summary>The learner's words that counted.</summary>
            public string Words { get; internal set; } = "";
            /// <summary>The class couldn't follow the answers and has moved on.</summary>
            public bool PassedOver { get; internal set; }
            internal bool Graded;
            /// <summary>The learner went back to the source for it.</summary>
            internal bool Read;
            /// <summary>For a misunderstanding: put right in the same breath ("it isn't the average speed, it is..."). Nobody knows yet whether they have it.</summary>
            internal bool OnlyNamed;
        }

        /// <summary>One answer for the student model.</summary>
        public readonly struct Answer
        {
            public readonly ExplainPoint Point;
            public readonly bool Correct;
            public readonly AnswerSource Kind;
            public Answer(ExplainPoint point, bool correct, AnswerSource kind) { Point = point; Correct = correct; Kind = kind; }
        }

        /// <summary>
        /// The estimates from which the verdict is "almost" and "understood". Of the simulated learners who bring out all
        /// four ideas unasked, the average one solves three new questions in four, so the line for "yes" is a little below that.
        /// </summary>
        public const double AlmostFrom = 0.5, UnderstoodFrom = 0.7;
        public static Verdict Judge(double mastery) => mastery >= UnderstoodFrom ? Verdict.Understood : mastery >= AlmostFrom ? Verdict.Almost : Verdict.NotYet;

        public ExplainConcept Concept { get; }
        public IReadOnlyList<Point> Points { get; }
        public IEnumerable<Point> Ideas => Points.Where(p => !p.Info.IsMistake);
        public IEnumerable<Point> Mistakes => Points.Where(p => p.Info.IsMistake && p.Said);

        /// <summary>The learner has explained something.</summary>
        public bool Started { get; private set; }
        /// <summary>The gap a student is asking about, or null when nobody has a question.</summary>
        public Point Asked { get; private set; }
        /// <summary>True once the learner went back to the source for the question being asked.</summary>
        public bool Reviewed => Asked != null && Asked.Read;
        /// <summary>The class moves on after so many answers in a row that it can't follow. Going back to the source starts the count again.</summary>
        public const int MaxTries = 3;
        private int _tries;
        private bool _justReviewed;

        public int IdeasSaid => Ideas.Count(p => p.State != IdeaState.Open);
        /// <summary>Nothing is missing, and every misunderstanding has been put right.</summary>
        public bool Complete => Points.All(p => p.Info.IsMistake ? !p.Said || p.Cleared : p.State != IdeaState.Open);

        /// <summary>
        /// The student model has the last word, but it can't say more than the class has heard: no "understood" while
        /// something is missing, and no "almost" when not one idea came across.
        /// </summary>
        public Verdict Conclude(double mastery)
        {
            var most = Complete ? Verdict.Understood : IdeasSaid > 0 ? Verdict.Almost : Verdict.NotYet;
            var verdict = Judge(mastery);
            return verdict > most ? most : verdict;
        }

        public Explanation(ExplainConcept concept)
        {
            Concept = concept;
            Points = concept.Points.Select(p => new Point { Info = p }).ToList();
        }

        /// <summary>The learner has finished the first explanation. Then <see cref="Asked"/> is the first gap.</summary>
        public List<Answer> Finish(string text, IReadOnlyList<Heard> heard)
        {
            var answers = new List<Answer>();
            Started = true;
            for (int i = 0; i < Points.Count; i++)
            {
                var p = Points[i];
                if (!heard[i].Yes) continue;
                p.Words = ExplainModel.Quote(text, heard[i]);
                if (p.Info.IsMistake)
                {
                    p.Said = true;
                    p.OnlyNamed = PutRight(p, heard);
                    if (p.OnlyNamed) continue;   // the class asks, and the answer counts
                }
                else p.State = IdeaState.OnTheirOwn;
                Grade(answers, p, !p.Info.IsMistake, AnswerSource.Explain);
            }
            NextGap();
            return answers;
        }

        /// <summary>
        /// The learner has answered the student's question. Returns whether that closed the gap; then <see cref="Asked"/>
        /// is the next one. Other ideas that come up count as said when asked. A new misunderstanding is asked about first.
        /// After <see cref="MaxTries"/> answers that didn't close the gap it stays open, and the class asks something else.
        /// </summary>
        public bool Reply(string text, IReadOnlyList<Heard> heard, List<Answer> answers)
        {
            bool justReviewed = _justReviewed, mixedUp = false;
            _justReviewed = false;
            _tries++;
            for (int i = 0; i < Points.Count; i++)
            {
                var p = Points[i];
                if (p == Asked) continue;
                if (p.Info.IsMistake)
                {
                    bool open = p.Said && !p.Cleared;
                    if (open && p.PassedOver && PutRight(p, heard))   // later than asked, but still
                    {
                        p.Cleared = true;
                        answers.Add(new Answer(p.Info, true, AnswerSource.ExplainAgain));
                    }
                    if (open || !heard[i].Yes || PutRight(p, heard)) continue;
                    p.Said = true; p.Cleared = p.PassedOver = false;
                    p.Words = ExplainModel.Quote(text, heard[i]);
                    p.Graded = false;
                    Grade(answers, p, false, AnswerSource.Explain);
                    mixedUp = true;
                }
                else if (heard[i].Yes && p.State == IdeaState.Open)
                {
                    // The source for a mix-up has just told them the idea behind it.
                    bool read = Reviewed && p.Info.Id == Asked.Info.Fix;
                    p.State = read || p.Read ? IdeaState.AfterReview : IdeaState.WhenAsked;
                    p.Words = ExplainModel.Quote(text, heard[i]);
                    if (!p.Graded) Grade(answers, p, true, read ? AnswerSource.ExplainAgain : AnswerSource.Explain);
                    else answers.Add(new Answer(p.Info, true, AnswerSource.ExplainAgain));
                }
            }

            int at = Points.ToList().IndexOf(Asked);
            bool right;
            if (Asked.Info.IsMistake)
            {
                right = PutRight(Asked, heard);
                if (right && Asked.Graded) Asked.Cleared = true;
                else if (right) Asked.Said = false;   // no mix-up after all
            }
            else
            {
                right = heard[at].Yes;
                if (right)
                {
                    Asked.State = Reviewed ? IdeaState.AfterReview : IdeaState.WhenAsked;
                    Asked.Words = ExplainModel.Quote(text, heard[at]);
                }
            }
            // The first answer counts, right or wrong. After that, closing the gap counts, and not managing it right after reading.
            if (!Asked.Graded) Grade(answers, Asked, right, AnswerSource.Explain);
            else if (right || justReviewed) answers.Add(new Answer(Asked.Info, right, AnswerSource.ExplainAgain));
            if (!right && _tries >= MaxTries) Asked.PassedOver = true;
            if (right || mixedUp || Asked.PassedOver) NextGap();
            return right;
        }

        /// <summary>
        /// They said that it isn't so, or what is true instead. Whoever does that in their own words may well name the
        /// mix-up, too; picking its ready sentence once more is another matter.
        /// </summary>
        public bool PutRight(Point mixUp, IReadOnlyList<Heard> heard)
        {
            bool right = false;
            for (int i = 0; i < Points.Count; i++)
            {
                if (Points[i].Info.Id == mixUp.Info.Fix) right |= heard[i].Yes;
                if (Points[i] == mixUp) right |= heard[i].Denied;
                if (Points[i] == mixUp && heard[i].Picked && heard[i].Yes) return false;
            }
            return right;
        }

        /// <summary>The learner goes back to the source. An idea they hadn't tried to explain yet counts as not known.</summary>
        public List<Answer> Review()
        {
            var answers = new List<Answer>();
            _tries = 0;
            if (Asked == null) return answers;
            Grade(answers, Asked, false, AnswerSource.Explain);
            Asked.Read = _justReviewed = true;
            return answers;
        }

        /// <summary>The learner stops here. The idea a student is asking about counts as not known, unless they tried it already.</summary>
        public List<Answer> End()
        {
            var answers = new List<Answer>();
            DropNamed();
            if (Asked != null && (Asked.Said || !Asked.Info.IsMistake)) Grade(answers, Asked, false, AnswerSource.Explain);
            return answers;
        }

        /// <summary>Nobody is going to ask any more. A mix-up the learner only named, to say what is true instead, is none.</summary>
        public void DropNamed()
        {
            foreach (var p in Points) if (p.OnlyNamed && !p.Graded) p.Said = false;
        }

        /// <summary>The biggest gap first: something wrong comes before something missing.</summary>
        private void NextGap()
        {
            _justReviewed = false;
            _tries = 0;
            Asked = Points.FirstOrDefault(p => p.Info.IsMistake && p.Said && !p.Cleared && !p.PassedOver)
                 ?? Points.FirstOrDefault(p => !p.Info.IsMistake && p.State == IdeaState.Open && !p.PassedOver);
        }

        private static void Grade(List<Answer> answers, Point p, bool correct, AnswerSource kind)
        {
            if (p.Graded) return;
            p.Graded = true;
            answers.Add(new Answer(p.Info, correct, kind));
        }

        /// <summary>What a chosen set of ready sentences says: no listening needed.</summary>
        public Heard[] HeardFromCards(ICollection<string> cards, string text) =>
            Points.Select(p =>
            {
                if (!cards.Contains(p.Info.Card)) return new Heard(0, 0, -1);
                int from = ExplainModel.Split(text.Substring(0, System.Math.Max(0, text.IndexOf(p.Info.Card, System.StringComparison.Ordinal)))).Length;
                return new Heard(1, from, from + ExplainModel.Split(p.Info.Card).Length - 1, picked: true);
            }).ToArray();
    }
}
