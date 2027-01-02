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
    /// <para>
    /// Every answer goes out through <see cref="Answered"/>, with its kind, for the student model. Where the model covers the
    /// course, the tutor also reads it (as <c>ModelPolicy</c> in <c>Tools~/StudentModel/simulate_tutor.py</c>, which has the
    /// same rules): a skill the placement didn't ask about starts where the model puts it; a review takes the skill from
    /// before that the model rates lowest (only with <see cref="ModelPicksReviews"/>, off in the app); a 4 waits until the model agrees, for at most <see cref="HoldAtMost"/> more right
    /// answers; and when the final looks unlikely, the weakest skill can come once more first.
    /// </para>
    /// </summary>
    public sealed class TutorSession
    {
        public const int PlacementQuestions = 5, ReviewEvery = 4;
        /// <summary>With the model: an unasked skill starts at 1 from PlaceOne and at 2 from PlaceTwo; a 4 takes an estimate of FourAt; under FinalBelow, a review comes before the final.</summary>
        public const double PlaceOne = 0.35, PlaceTwo = 0.6, FourAt = 0.6, FinalBelow = 0.5;
        /// <summary>With the model: a skill from before under this estimate is reviewed now, without waiting for every fourth question.</summary>
        public const double EarlyReviewBelow = 0.45;
        public const int HoldAtMost = 1;
        /// <summary>
        /// Whether the model picks the reviews (the skill from before it rates lowest, and early reviews under
        /// <see cref="EarlyReviewBelow"/>). Off: the rules pick them even with the model. On learners simulated with rates set
        /// against real students' answers (Tools~/StudentModel/report-real.md), the model's reviews gave deeper knowledge at
        /// the first final (0.693 against 0.675) but 8% fewer units passed, because learners gave up sooner.
        /// </summary>
        public static bool ModelPicksReviews = false;

        private readonly StoryTopic _topic;
        private readonly StoryProgress _progress;
        private readonly StoryExams _exams;
        private readonly Random _rng;
        private readonly Learner _model;   // null: the rules alone
        private readonly List<(int section, Question question)> _list = new List<(int, Question)>();   // placement or final
        private readonly List<bool> _answers = new List<bool>();
        private readonly Dictionary<int, int> _seen = new Dictionary<int, int>();   // when each skill was asked last
        private readonly HashSet<int> _introduced = new HashSet<int>();
        private Question _main;      // the question that a step back leads away from
        private TutorAsk _mainAsk;
        private int _wrong, _count, _explainedAt = -10, _explained = -1, _reviewFirst = -1, _lastReview = -100;
        private double _chanceBefore;
        private bool _retest, _excused;   // excused: the learner asked for the answer
        private bool _again;              // another try at a question, after the simpler one

        public TutorRecord Record { get; }
        public IReadOnlyList<TutorSkill> Skills => Record.Skills;

        /// <param name="model">The student model of the learner, or null. It is only read when it covers the topic's course.</param>
        public TutorSession(StoryTopic topic, StoryProgress progress, StoryExams exams, Random rng = null, Learner model = null)
        {
            _topic = topic; _progress = progress; _exams = exams; _rng = rng ?? new Random();
            _model = model != null && model.Model.KnowsSkill(topic.Unit.SectionKey(0)) ? model : null;
            Record = progress.Tutored(topic);
        }

        // ---------------------------------------------------------------- the student model

        /// <summary>
        /// Every answer, for the student model: the question, whether it was right, and its kind. It comes before the tutor
        /// decides anything about the answer, so that the model already has it then.
        /// </summary>
        public event Action<Question, bool, AnswerSource> Answered;

        /// <summary>The tutor reads the student model: it covers this course.</summary>
        public bool UsesModel => _model != null;

        /// <summary>The model's estimate for a skill of the topic, or for all of them together (-1): the chance on a fresh typed question. NaN without the model.</summary>
        public double Estimate(int skill) => _model == null ? double.NaN
            : _model.Mastery(skill < 0 ? Unit.ExamSkillKey(_topic.Unit.Number, _topic.Unit.CourseKey) : _topic.Unit.SectionKey(skill));

        /// <summary>What kind of answer the student model is told about for the question on the board.</summary>
        public AnswerSource AnswerKind =>
            Ask == TutorAsk.Placement ? AnswerSource.TutorPlacement
            : Ask == TutorAsk.Final ? AnswerSource.TutorFinal
            : Ask == TutorAsk.StepBack ? AnswerSource.TutorStepBack
            : Hint != null || _again ? AnswerSource.TutorHelped
            : Ask == TutorAsk.Retest ? AnswerSource.TutorRetest
            : Ask == TutorAsk.Review ? AnswerSource.TutorReview
            : AnswerSource.TutorQuestion;

        private void Report(bool right) => Answered?.Invoke(Question, right, AnswerKind);

        /// <summary>Where the model puts a skill that the placement didn't ask about. At most 2: a 3 takes a typed answer.</summary>
        public static int LevelFor(double estimate) => estimate >= PlaceTwo ? 2 : estimate >= PlaceOne ? 1 : 0;

        /// <summary>The skills the placement didn't ask about started where the model put them.</summary>
        public bool PlacedByModel { get; private set; }
        /// <summary>The model chose this review: the skill from before that it rates lowest.</summary>
        public bool ReviewByModel { get; private set; }
        /// <summary>This review came early: the model thought a skill from before was slipping.</summary>
        public bool EarlyReview { get; private set; }
        /// <summary>The last answer would have made a 4, but the model isn't sure yet: one more.</summary>
        public bool Held { get; private set; }
        /// <summary>After a hold: the next right answer without help makes the 4, whatever the model says then.</summary>
        public bool FourNext => Held && Skills[Section].Own + 1 >= 2 + HoldAtMost;

        /// <summary>The model's chance of passing the final now: one typed question about each skill and one about all of them, at the topic's grade. NaN without the model.</summary>
        public double FinalChance => _model == null ? double.NaN
            : StudentModel.ChanceOfAtLeast(Enumerable.Range(0, Skills.Count).Select(Estimate).Append(Estimate(-1)).ToList(), _topic.Level.Grade);

        /// <summary>With the model, when the final looks unlikely: the weakest skill, to see once more first. Else -1.</summary>
        public int BeforeTheFinal => _model == null || FinalChance >= FinalBelow ? -1 : Enumerable.Range(0, Skills.Count).OrderBy(Estimate).First();

        /// <summary>The next question is about this skill, as a review (before the final).</summary>
        public void ReviewFirst(int skill)
        {
            _reviewFirst = skill;
            _retest = false;
            OnceMore = _model == null ? -1 : skill;
            if (_model != null) (EstimateBefore, _chanceBefore) = (Estimate(skill), FinalChance);
        }

        /// <summary>The skill that came once more before the final (<see cref="ReviewFirst"/>), until the question after it. Else -1.</summary>
        public int OnceMore { get; private set; } = -1;
        /// <summary>The estimate of <see cref="OnceMore"/> before that question.</summary>
        public double EstimateBefore { get; private set; }
        /// <summary>
        /// That question helped its skill, but the chance to pass, in whole percent, is no higher. One skill of many moves it
        /// little, and the other estimates move a bit with every answer, so this is common and the learner should hear why.
        /// </summary>
        public bool OneSkillWasNotEnough => OnceMore >= 0 && Whole(Estimate(OnceMore)) > Whole(EstimateBefore) && Whole(FinalChance) <= Whole(_chanceBefore);
        private static double Whole(double p) => Math.Round(100 * p);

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
            _again = false;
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
            // With the model: where it puts the skill, after these answers and all before them.
            var asked = _list.Select(i => i.section).ToArray();
            for (int i = 0; i < Skills.Count; i++)
                if (!asked.Contains(i))
                    Skills[i].Level = _model != null ? LevelFor(Estimate(i)) : Math.Max(0, Math.Min(Skills[asked.Last(a => a < i)].Level, Skills[asked.First(a => a > i)].Level) - 1);
            PlacedByModel = _model != null && asked.Length < Skills.Count;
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
            _excused = _again = Held = ReviewByModel = EarlyReview = false;
            Hint = null;
            _main = null;
            if (_reviewFirst < 0) OnceMore = -1;
            var before = Question;
            if (_retest) { _retest = false; Ask = TutorAsk.Retest; }   // the same skill, from another side
            else
            {
                bool due = _count % ReviewEvery == 0;
                if (!due && _reviewFirst < 0 && SlippingBefore()) due = EarlyReview = true;
                int review = _reviewFirst >= 0 ? _reviewFirst : due ? ToReview() : -1;
                if (review < 0) EarlyReview = false;
                else _lastReview = _count;
                _reviewFirst = -1;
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

        /// <summary>
        /// The skill from before that wasn't asked for the longest time, or -1. With the model: the one it rates lowest, but
        /// not the one that was reviewed last time, if there are others.
        /// </summary>
        private int ToReview()
        {
            var before = Enumerable.Range(0, Skills.Count).Where(i => i != Record.Focus && Skills[i].Level >= 3).ToList();
            if (before.Count == 0) return -1;
            if (_model == null || !ModelPicksReviews) return before.OrderBy(i => Seen(i, 0)).First();
            var fresh = before.Where(i => _count - Seen(i, -100) >= 2 * ReviewEvery).ToList();
            ReviewByModel = true;
            return (fresh.Count > 0 ? fresh : before).OrderBy(Estimate).ThenBy(i => Seen(i, 0)).First();
        }

        /// <summary>With the model, at least two questions after the last review: a skill from before is under <see cref="EarlyReviewBelow"/>.</summary>
        private bool SlippingBefore()
        {
            if (_model == null || !ModelPicksReviews || _count - _lastReview < 2) return false;
            var before = Enumerable.Range(0, Skills.Count).Where(i => i != Record.Focus && Skills[i].Level >= 3).ToList();
            return before.Count > 0 && before.Min(Estimate) < EarlyReviewBelow;
        }

        private int Seen(int skill, int otherwise) => _seen.TryGetValue(skill, out int at) ? at : otherwise;

        /// <summary>A choice was picked; 0 is the right one.</summary>
        public TutorTurn Pick(int choice)
        {
            bool right = choice == 0;
            Report(right);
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
            Answered?.Invoke(Question, wasRight == stay, AnswerSource.TutorDoubt);   // right: ends up with the right answer
            if (wasRight != stay) return Tell();
            if (wasRight) Skills[Section].Defended = true;
            return Right(own: wasRight);
        }

        /// <summary>A typed answer that could be read.</summary>
        public TutorTurn Typed(bool right)
        {
            Report(right);
            if (Ask == TutorAsk.Placement || Ask == TutorAsk.Final) return Listed(right);
            if (right) return Right(own: _wrong == 0);
            return Narrower();
        }

        /// <summary>"I don't know": for a question with choices the answer is explained, for a typed one comes a narrower question.</summary>
        public TutorTurn DontKnow()
        {
            Report(false);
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
        public void BackToIt() { Question = _main; Ask = _mainAsk; _main = null; _again = true; }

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

        /// <summary>Two right answers, and one of them from memory. For the 4 both without help, one of them typed, and the model's agreement where it reads along. The 5 takes the class.</summary>
        private void Raise(TutorSkill s)
        {
            if (s.Level >= TutorRecord.UsualGoal || s.Own + s.Helped < 2 || !s.Recalled) return;
            if (s.Level == 3)
            {
                if (s.Own < 2 || !s.Typed && Has(Section, typed: true)) return;
                // With the model, it has to agree that the skill is there; else one more, at most HoldAtMost times.
                if (_model != null && s.Own < 2 + HoldAtMost && Estimate(Section) < FourAt) { Held = true; return; }
                s.Level = 4;
            }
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
