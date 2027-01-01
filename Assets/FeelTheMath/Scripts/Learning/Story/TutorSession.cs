using System;
using System.Collections.Generic;
using System.Linq;

namespace FeelTheMath.Learning.Story
{
    /// <summary>Why the tutor asks a question.</summary>
    public enum TutorAsk
    {
        /// <summary>One of the first questions, which find out where to start. Nothing is explained.</summary>
        Placement,
        /// <summary>A question about the skill in focus.</summary>
        Focus,
        /// <summary>Another question about an idea that was just explained.</summary>
        Retest,
        /// <summary>A skill from before, without warning.</summary>
        Review,
        /// <summary>A simpler question on the way to one that went wrong.</summary>
        StepBack,
        /// <summary>One of the final questions. Nothing is said until the end.</summary>
        Final
    }

    /// <summary>What comes after an answer.</summary>
    public enum TutorTurn
    {
        /// <summary>The next question of the placement or of the final.</summary>
        NextQuestion,
        /// <summary>The placement is done, and the skill map is ready.</summary>
        Placed,
        /// <summary>The final is done.</summary>
        Graded,
        /// <summary>The tutor doubts the answer, right or wrong: see <see cref="TutorSession.Mine"/> and <see cref="TutorSession.Other"/>.</summary>
        Doubt,
        /// <summary>It was wrong: a simpler question comes first.</summary>
        StepBack,
        /// <summary>The simpler question is answered: back to the one that went wrong.</summary>
        BackToIt,
        /// <summary>Still wrong: the same question again, now with <see cref="TutorSession.Hint"/>.</summary>
        Hint,
        Right,
        /// <summary>The answer is explained.</summary>
        Told
    }

    /// <summary>
    /// A lesson with the tutor, by questions instead of explanations. It begins with a few questions that find out where the
    /// learner stands. Then it works on one skill at a time: a wrong answer leads to a narrower question, and only after
    /// several tries to an explanation, with another question about the same idea right behind it. Levels go up only on
    /// evidence, and skills from before come back without warning. When every skill is at the goal, final questions about
    /// everything close the lesson.
    /// </summary>
    public sealed class TutorSession
    {
        public const int PlacementQuestions = 5, ReviewEvery = 4;

        private readonly StoryTopic _topic;
        private readonly StoryProgress _progress;
        private readonly StoryExams _exams;
        private readonly Random _rng;
        private readonly List<(int section, Question question)> _list = new List<(int, Question)>();   // placement or final
        private readonly List<bool> _answers = new List<bool>();
        private readonly Dictionary<int, int> _seen = new Dictionary<int, int>();   // when each skill was asked last
        private readonly HashSet<int> _introduced = new HashSet<int>();
        private Question _main;      // the question that a step back leads away from
        private TutorAsk _mainAsk;
        private int _wrong, _count, _explainedAt = -10, _explained = -1;
        private bool _retest, _excused;   // excused: the learner asked for the answer

        public TutorRecord Record { get; }
        public IReadOnlyList<TutorSkill> Skills => Record.Skills;

        public TutorSession(StoryTopic topic, StoryProgress progress, StoryExams exams, Random rng = null)
        {
            _topic = topic; _progress = progress; _exams = exams; _rng = rng ?? new Random();
            Record = progress.Tutored(topic);
        }

        // ---------------------------------------------------------------- what is being asked

        public Question Question { get; private set; }
        public TutorAsk Ask { get; private set; }
        /// <summary>The skill of the question, or -1 when it takes all of them together.</summary>
        public int Section { get; private set; }
        /// <summary>The way to the answer with the answer left out, after two wrong tries; else null.</summary>
        public string Hint { get; private set; }
        /// <summary>In a doubt: the choice the learner made, and the one that is held against it.</summary>
        public int Mine { get; private set; }
        public int Other { get; private set; }
        /// <summary>The level of <see cref="Section"/> before the last answer.</summary>
        public int LevelBefore { get; private set; }
        /// <summary>Credits for the last answer.</summary>
        public int Credits { get; private set; }

        /// <summary>Of the placement or the final: the number of this question, from 1, and how many there are.</summary>
        public int Number => _answers.Count + 1;
        public int Total => _list.Count;

        // ---------------------------------------------------------------- where to start

        /// <summary>The skills that the placement asks about: all of them, or five from the first to the last.</summary>
        public static int[] Probes(int skills)
        {
            int n = Math.Min(PlacementQuestions, skills);
            return Enumerable.Range(0, n).Select(i => n == 1 ? 0 : (int)Math.Round(i * (skills - 1.0) / (n - 1))).ToArray();
        }

        /// <summary>From easy to hard: the first skills come first, and the first two questions have answers to pick from.</summary>
        public void StartPlacement()
        {
            Begin(TutorAsk.Placement, Probes(Skills.Count).Select((s, i) => (s, _exams.DrawFor(_topic, s, typed: i >= 2))));
        }

        private void Begin(TutorAsk ask, IEnumerable<(int, Question)> questions)
        {
            _list.Clear();
            _list.AddRange(questions);
            _answers.Clear();
            Ask = ask;
            Show(_list[0]);
        }

        private void Show((int section, Question question) item) { Section = item.section; Question = item.question; Hint = null; }

        private TutorTurn Listed(bool right, bool known = true)
        {
            _answers.Add(right);
            Credits = _progress.Earn(right ? 1 : 0);
            if (Ask == TutorAsk.Placement) Skills[Section].Level = right ? Question.IsTyped ? 3 : 2 : known ? 1 : 0;
            if (_answers.Count < _list.Count) { Show(_list[_answers.Count]); return TutorTurn.NextQuestion; }
            if (Ask == TutorAsk.Placement) { Place(); return TutorTurn.Placed; }
            Grade();
            return TutorTurn.Graded;
        }

        private void Place()
        {
            // A skill that wasn't asked about counts as less than the lower one of its neighbours, until it is asked about.
            var asked = _list.Select(i => i.section).ToArray();
            for (int i = 0; i < Skills.Count; i++)
                if (!asked.Contains(i)) Skills[i].Level = Math.Max(0, Math.Min(Skills[asked.Last(a => a < i)].Level, Skills[asked.First(a => a > i)].Level) - 1);
            Record.Placed = true;
            Record.Focus = Suggested;
            Record.Save();
        }

        /// <summary>The first skill that isn't at the goal yet.</summary>
        public int Suggested => Math.Max(0, Enumerable.Range(0, Skills.Count).Where(i => Skills[i].Level < Record.Goal).DefaultIfEmpty(0).First());

        // ---------------------------------------------------------------- what the learner can change

        public void FocusOn(int skill) { Record.Focus = skill; _retest = false; Record.Save(); }
        public void SetPace(TutorPace pace) { Record.Pace = pace; Record.Save(); }
        public void SetGoal(int goal) { Record.Goal = goal; if (Skills[Record.Focus].Level >= goal) Record.Focus = Suggested; Record.Save(); }

        // ---------------------------------------------------------------- one question at a time

        /// <summary>
        /// The skill in focus is at 4, and the goal is 5: the learner has kept an answer that was doubted, so now they
        /// explain it to the class.
        /// </summary>
        public bool ReadyToTeach => Record.Placed && !_retest && Record.Goal == TutorSkill.Top && Skills[Record.Focus].Level == TutorRecord.UsualGoal && Skills[Record.Focus].Defended;

        /// <summary>A skill the learner knows nothing about begins with its idea, in a few sentences. Null for all others, and the second time.</summary>
        public string Introduction()
        {
            int f = Record.Focus;
            if (_retest || Skills[f].Level > 0 || !_introduced.Add(f)) return null;
            Explained(f);
            return _topic.Unit.Sections[f].Idea;
        }

        private void Explained(int skill) { _explained = skill; _explainedAt = _count; }

        /// <summary>Chooses the next question. Call it while a skill is below the goal, and not when <see cref="ReadyToTeach"/>.</summary>
        public void Next()
        {
            _count++;
            _wrong = 0;
            _excused = false;
            Hint = null;
            _main = null;
            var before = Question;
            if (_retest) { _retest = false; Ask = TutorAsk.Retest; }   // the same skill, from another side
            else
            {
                int review = _count % ReviewEvery == 0 ? ToReview() : -1;
                Ask = review >= 0 ? TutorAsk.Review : TutorAsk.Focus;
                if (Skills[Record.Focus].Level >= Record.Goal) Record.Focus = Suggested;
                Section = review >= 0 ? review : Record.Focus;
            }
            _seen[Section] = _count;
            bool typed = Ask == TutorAsk.Retest && before != null ? !before.IsTyped : WantsTyped(Skills[Section]);
            Question = _exams.DrawFor(_topic, Section, typed, before);
            LevelBefore = Skills[Section].Level;
        }

        private bool WantsTyped(TutorSkill s)
        {
            if (s.Level >= TutorRecord.UsualGoal) return Ask == TutorAsk.Review;   // for the 5, a choice that can be doubted
            if (s.Level == 3) return !s.Typed;
            return Record.Pace == TutorPace.Harder || Record.Pace == TutorPace.Normal && s.Level == 2;
        }

        /// <summary>The skill from before that wasn't asked for the longest time, or -1.</summary>
        private int ToReview() => Enumerable.Range(0, Skills.Count).Where(i => i != Record.Focus && Skills[i].Level >= 3)
            .OrderBy(i => _seen.TryGetValue(i, out int at) ? at : 0).DefaultIfEmpty(-1).First();

        /// <summary>A choice was picked; 0 is the right one.</summary>
        public TutorTurn Pick(int choice)
        {
            bool right = choice == 0;
            if (Ask == TutorAsk.Placement || Ask == TutorAsk.Final) return Listed(right);
            if (Ask == TutorAsk.StepBack) return TutorTurn.BackToIt;
            // Every wrong answer is doubted, so a right one has to be doubted now and then as well, or the doubt gives it away.
            bool doubt = !right || Record.Pace == TutorPace.Harder || Skills[Section].Level >= 3 || _rng.Next(2) == 0;
            if (!doubt) return Right(own: true);
            Mine = choice;
            Other = right ? 1 + _rng.Next(Question.Choices.Count - 1) : 0;
            return TutorTurn.Doubt;
        }

        /// <summary>After a doubt: the learner stays with their answer, or takes the other one.</summary>
        public TutorTurn Decide(bool stay)
        {
            bool wasRight = Mine == 0;
            if (wasRight != stay) return Tell();
            if (wasRight) Skills[Section].Defended = true;
            return Right(own: wasRight);
        }

        /// <summary>A typed answer that could be read.</summary>
        public TutorTurn Typed(bool right)
        {
            if (Ask == TutorAsk.Placement || Ask == TutorAsk.Final) return Listed(right);
            if (right) return Right(own: _wrong == 0);
            return Narrower();
        }

        /// <summary>"I don't know": for a question with choices the answer is explained, for a typed one comes a narrower question.</summary>
        public TutorTurn DontKnow()
        {
            if (Ask == TutorAsk.Placement || Ask == TutorAsk.Final) return Listed(false, known: false);
            if (Ask == TutorAsk.StepBack) return TutorTurn.BackToIt;
            return Question.IsTyped ? Narrower() : Tell();
        }

        /// <summary>A simpler question first, then the way there with gaps, and only then the answer.</summary>
        private TutorTurn Narrower()
        {
            _wrong++;
            if (_wrong == 1)
            {
                var simple = _exams.DrawFor(_topic, Section, typed: false, Question);
                if (!simple.IsTyped)
                {
                    _main = Question; _mainAsk = Ask;
                    Question = simple; Ask = TutorAsk.StepBack;
                    return TutorTurn.StepBack;
                }
                _wrong++;
            }
            if (_wrong > 2) return Tell();
            Hint = StoryHints.For(Question);
            return TutorTurn.Hint;
        }

        /// <summary>Back to the question that went wrong, once the learner has read about the simpler one.</summary>
        public void BackToIt() { Question = _main; Ask = _mainAsk; _main = null; }

        /// <summary>"Just tell me": explains this answer. The level stays as it is.</summary>
        public TutorTurn JustTellMe()
        {
            if (Ask == TutorAsk.StepBack) BackToIt();
            _excused = true;
            return Tell();
        }

        private TutorTurn Tell()
        {
            var s = Skills[Section];
            LevelBefore = s.Level;
            Credits = 0;
            if (!_excused)
            {
                s.Missed++;
                bool lower = Ask == TutorAsk.Review || Ask == TutorAsk.Retest && s.Level > 1;
                if (lower) s.Level--;
                s.Clear();
                s.Defended = false;
            }
            if (Ask == TutorAsk.Review) Record.Focus = Section;   // that one first, then back
            Explained(Section);
            _retest = true;
            Record.Save();
            return TutorTurn.Told;
        }

        private TutorTurn Right(bool own)
        {
            var s = Skills[Section];
            LevelBefore = s.Level;
            Credits = _progress.Earn(1);
            if (own) s.Own++; else s.Helped++;
            if (own && !(_explained == Section && _count - _explainedAt < 2)) s.Recalled = true;
            if (own && Question.IsTyped) s.Typed = true;
            if (own && s.Level >= TutorRecord.UsualGoal && !Has(Section, typed: false)) s.Defended = true;   // nothing to doubt it with
            Raise(s);
            Record.Save();
            return TutorTurn.Right;
        }

        /// <summary>Two right answers, and one of them from memory. For the 4 both without help, and one of them typed. The 5 takes the class.</summary>
        private void Raise(TutorSkill s)
        {
            if (s.Level >= TutorRecord.UsualGoal || s.Own + s.Helped < 2 || !s.Recalled) return;
            if (s.Level == 3) { if (s.Own < 2 || !s.Typed && Has(Section, typed: true)) return; s.Level = 4; }
            else s.Level = s.Own >= 2 ? 3 : s.Level + 1;
            s.Clear();
            if (s.Level >= TutorRecord.UsualGoal) _progress.MarkStudied(_topic, Section);
        }

        private bool Has(int section, bool typed) => _topic.Unit.Sections[section].AllQuestions.Any(q => q.IsTyped == typed);

        // ---------------------------------------------------------------- teaching it

        /// <summary>What the learner explains to the class for the 5.</summary>
        public OralPrompt ToTeach => SkillTalk.For(_topic, Record.Focus);

        /// <summary>The class has heard it. Only when every idea came across is it a 5; else the tutor asks once more first.</summary>
        public bool Taught(OralExam exam)
        {
            Section = Record.Focus;
            var s = Skills[Section];
            LevelBefore = s.Level;
            Credits = _progress.Earn(exam.Right);
            bool all = exam.Right == exam.Total;
            if (all) s.Level = TutorSkill.Top; else { s.Defended = false; s.Missed++; }
            s.Clear();
            Record.Save();
            return all;
        }

        // ---------------------------------------------------------------- the final

        /// <summary>One question about every skill, and one that takes them together.</summary>
        public void StartFinal() => Begin(TutorAsk.Final, Enumerable.Range(0, Skills.Count).Select(i => (i, _exams.DrawFor(_topic, i, typed: true))).Append((-1, _exams.DrawWhole(_topic))));

        public int FinalRight => _answers.Count(a => a);
        public bool FinalPassed => _answers.Count == _list.Count && FinalRight * 100 >= _topic.Level.Grade * _list.Count;
        public IEnumerable<(int section, Question question, bool right)> FinalAnswers => _list.Select((x, i) => (x.section, x.question, _answers[i]));

        private void Grade()
        {
            if (FinalPassed) Record.Passed = true;
            else
                foreach (var (section, _, right) in FinalAnswers)
                    if (!right && section >= 0) { Skills[section].Level = TutorRecord.UsualGoal - 1; Skills[section].Missed++; Skills[section].Clear(); }
            Record.Focus = Suggested;
            Record.Save();
        }

        /// <summary>Up to two skills that needed the most explaining; none when nothing did.</summary>
        public IEnumerable<int> Weakest => Enumerable.Range(0, Skills.Count).Where(i => Skills[i].Missed > 0).OrderByDescending(i => Skills[i].Missed).Take(2);
    }
}
