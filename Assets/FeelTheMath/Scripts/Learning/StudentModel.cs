using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;

namespace FeelTheMath.Learning
{
    /// <summary>
    /// Where an answer was given (the "kind" of answer). The numbers match <c>KIND_*</c> in <c>Tools~/StudentModel/simulate.py</c>,
    /// <c>simulate_explain.py</c> and <c>simulate_tutor.py</c>.
    /// </summary>
    public enum AnswerSource
    {
        Practice = 0, Quiz = 1, UnitTest = 2, Exam = 3, SmartPractice = 4,
        /// <summary>A key idea in an explanation to the class: right when it came out unasked or when a student asked.</summary>
        Explain = 5,
        /// <summary>The same idea again: a gap closed (or not) after the first answer to it.</summary>
        ExplainAgain = 6,
        /// <summary>Professor Quill's placement: one of the first questions, before anything is explained.</summary>
        TutorPlacement = 7,
        /// <summary>Quill's question about the skill in focus, first try.</summary>
        TutorQuestion = 8,
        /// <summary>The same idea from another side, right after Quill explained it: it says less about what is kept.</summary>
        TutorRetest = 9,
        /// <summary>A skill from before, without warning.</summary>
        TutorReview = 10,
        /// <summary>The simpler question after a wrong answer.</summary>
        TutorStepBack = 11,
        /// <summary>Another try at a question, after the simpler one or with a hint.</summary>
        TutorHelped = 12,
        /// <summary>Quill doubted a picked answer: right when the learner ends up with the right one, by staying or changing.</summary>
        TutorDoubt = 13,
        /// <summary>Quill's final questions, with nothing explained until the end.</summary>
        TutorFinal = 14
    }

    /// <summary>
    /// The trained student model: deep knowledge tracing with a GRU, trained by <c>Tools~/StudentModel/train_tutor.py</c>
    /// and shipped as JSON in <c>Resources/StudentModel</c>. After every answer it updates a short summary of the
    /// learner and estimates, for every section, the chance of getting a fresh typed question right (mastery).
    /// This is the same computation as <c>model.py</c>'s NumpyModel; the tests check them against each other.
    /// </summary>
    public sealed class StudentModel
    {
        public const string Format = "feelthemath-dkt-gru-2";

        private readonly int _s, _h, _in, _kinds;
        private readonly double[] _wx, _wh, _bx, _bh, _wo, _bo, _bq, _g, _wr, _ww, _bk, _countRight, _countWrong;
        private readonly double _cChoice;
        private readonly Dictionary<string, int> _skillIndex = new Dictionary<string, int>();
        private readonly Dictionary<string, int> _questionIndex = new Dictionary<string, int>();

        public IReadOnlyList<string> Skills { get; }
        public IReadOnlyList<string> SkillTitles { get; }
        public int Hidden => _h;
        /// <summary>The training metrics stored with the weights (test AUC and so on), for display.</summary>
        public IReadOnlyDictionary<string, double> Metrics { get; }

        public StudentModel(string json)
        {
            var root = (Dictionary<string, object>)MiniJson.Parse(json);
            if (!root.TryGetValue("format", out var fmt) || (string)fmt != Format)
                throw new FormatException($"Not a student model file (expected format {Format}).");
            _h = (int)(double)root["hidden"];
            var skills = MiniJson.Strings(root["skills"]);
            Skills = skills;
            SkillTitles = root.TryGetValue("skillTitles", out var t) ? MiniJson.Strings(t) : skills;
            var questions = MiniJson.Strings(root["questions"]);
            _s = skills.Length;
            _kinds = root.TryGetValue("kindInputs", out var k) ? (int)(double)k : 0;
            _in = 2 * _s + 2 + _kinds;
            for (int i = 0; i < skills.Length; i++) _skillIndex[skills[i]] = i;
            for (int i = 0; i < questions.Length; i++) _questionIndex[questions[i]] = i;
            _wx = Read(root, "Wx", _in * 3 * _h);
            _wh = Read(root, "Wh", _h * 3 * _h);
            _bx = Read(root, "bx", 3 * _h);
            _bh = Read(root, "bh", 3 * _h);
            _wo = Read(root, "Wo", _h * _s);
            _bo = Read(root, "bo", _s);
            _bq = Read(root, "bq", questions.Length);
            _g = Read(root, "g", _s);
            _wr = Read(root, "wr", _s);
            _ww = Read(root, "ww", _s);
            _cChoice = (double)root["cChoice"];
            // How much easier an answer of each kind is, such as one with a hint (models trained by train_tutor.py on).
            _bk = root.ContainsKey("bk") ? Read(root, "bk", _kinds) : new double[_kinds];
            // What one right or wrong answer of each kind adds to the counts of its skill: with a hint, say, less than one from memory.
            _countRight = root.ContainsKey("countRight") ? Read(root, "countRight", _kinds) : null;
            _countWrong = root.ContainsKey("countWrong") ? Read(root, "countWrong", _kinds) : null;
            var metrics = new Dictionary<string, double>();
            if (root.TryGetValue("metrics", out var m) && m is Dictionary<string, object> md)
                foreach (var kv in md) if (kv.Value is double d) metrics[kv.Key] = d;
            Metrics = metrics;
        }

        private static double[] Read(Dictionary<string, object> root, string key, int length)
        {
            var a = MiniJson.Numbers(root[key]);
            if (a.Length != length) throw new FormatException($"Student model: {key} has {a.Length} numbers, expected {length}.");
            return a;
        }

        public bool KnowsSkill(string skillKey) => skillKey != null && _skillIndex.ContainsKey(skillKey);
        /// <summary>The model was trained with this kind of answer as an input.</summary>
        public bool KnowsKind(AnswerSource kind) => (int)kind >= 0 && (int)kind < _kinds;
        public bool KnowsQuestion(string id) => id != null && _questionIndex.ContainsKey(id);
        public int SkillIndex(string skillKey) => skillKey != null && _skillIndex.TryGetValue(skillKey, out var i) ? i : -1;

        /// <summary>What the model knows about one learner: the GRU summary and right / wrong counts per skill.</summary>
        public sealed class State
        {
            internal readonly double[] H, Right, Wrong;
            internal State(int hidden, int skills) { H = new double[hidden]; Right = new double[skills]; Wrong = new double[skills]; }
        }

        /// <summary>A learner with no answers yet.</summary>
        public State NewState() => new State(_h, _s);

        private static double Sigmoid(double x) => 1.0 / (1.0 + Math.Exp(-x));

        /// <summary>Updates the state with one answer (the GRU step). Unknown skills leave the state as it is.</summary>
        /// <param name="kind">Where the answer was given; used by models trained with the kind of question as an input.</param>
        public void Observe(State state, string skillKey, bool correct, bool isChoice, double gapDays, AnswerSource kind = AnswerSource.Quiz)
        {
            int s = SkillIndex(skillKey);
            if (s < 0) return;
            var h = state.H;
            var weights = correct ? _countRight : _countWrong;
            double count = weights != null && KnowsKind(kind) ? weights[(int)kind] : 1;
            if (correct) state.Right[s] += count; else state.Wrong[s] += count;
            int H = _h, H3 = 3 * H;
            int row = 2 * s + (correct ? 1 : 0);
            double logGap = Math.Log(1 + Math.Max(0, gapDays));
            int kindRow = _kinds > 0 && (int)kind >= 0 && (int)kind < _kinds ? 2 * _s + 2 + (int)kind : -1;
            var gx = new double[H3];
            var gh = new double[H3];
            for (int j = 0; j < H3; j++)
            {
                gx[j] = _wx[row * H3 + j] + (isChoice ? _wx[(2 * _s) * H3 + j] : 0) + logGap * _wx[(2 * _s + 1) * H3 + j] + _bx[j]
                        + (kindRow >= 0 ? _wx[kindRow * H3 + j] : 0);
                double acc = _bh[j];
                for (int k = 0; k < H; k++) acc += h[k] * _wh[k * H3 + j];
                gh[j] = acc;
            }
            for (int j = 0; j < H; j++)
            {
                double r = Sigmoid(gx[j] + gh[j]);
                double z = Sigmoid(gx[H + j] + gh[H + j]);
                double n = Math.Tanh(gx[2 * H + j] + r * gh[2 * H + j]);
                h[j] = (1 - z) * n + z * h[j];
            }
        }

        private double SkillLogit(State state, int s)
        {
            double z = _bo[s] + _wr[s] * Math.Log(1 + state.Right[s]) + _ww[s] * Math.Log(1 + state.Wrong[s]);
            var h = state.H;
            for (int k = 0; k < _h; k++) z += h[k] * _wo[k * _s + s];
            return z;
        }

        /// <summary>Estimated chance of a right answer to a fresh typed question on this skill: the mastery estimate.</summary>
        public double Mastery(State h, string skillKey)
        {
            int s = SkillIndex(skillKey);
            return s < 0 ? double.NaN : Sigmoid(SkillLogit(h, s));
        }

        /// <summary>Chance of a right answer to this particular question, after <paramref name="gapDays"/> days away.</summary>
        /// <param name="kind">Where it is asked: with a hint from the tutor, say, it is easier than on its own.</param>
        public double PredictCorrect(State h, string skillKey, string questionId, bool isChoice, double gapDays, AnswerSource kind = AnswerSource.Quiz)
        {
            int s = SkillIndex(skillKey);
            if (s < 0) return double.NaN;
            double z = SkillLogit(h, s);
            if (questionId != null && _questionIndex.TryGetValue(questionId, out int q)) z += _bq[q];
            if (isChoice) z += _cChoice;
            z += _g[s] * Math.Log(1 + Math.Max(0, gapDays));
            if (KnowsKind(kind)) z += _bk[(int)kind];
            return Sigmoid(z);
        }

        /// <summary>
        /// Chance of scoring at least <see cref="CourseProgress.MasteryPercent"/>% on a unit test that asks one
        /// question per section (topped up to <see cref="Unit.MinUnitTestLength"/>), from the section estimates.
        /// </summary>
        public static double PassChance(IReadOnlyList<double> sectionMastery, int minimumQuestions = Unit.MinUnitTestLength)
        {
            if (sectionMastery.Count == 0) return 0;
            var ps = new List<double>(sectionMastery);
            for (int i = 0; ps.Count < minimumQuestions; i++) ps.Add(sectionMastery[i % sectionMastery.Count]);
            return ChanceOfAtLeast(ps, CourseProgress.MasteryPercent);
        }

        /// <summary>Chance of at least <paramref name="percent"/>% right, with one question for each chance in <paramref name="ps"/>.</summary>
        public static double ChanceOfAtLeast(IReadOnlyList<double> ps, int percent)
        {
            if (ps.Count == 0) return 0;
            var dist = new double[ps.Count + 1];
            dist[0] = 1;
            int n = 0;
            foreach (var p in ps)
            {
                n++;
                for (int k = n; k >= 1; k--) dist[k] = dist[k] * (1 - p) + dist[k - 1] * p;
                dist[0] *= 1 - p;
            }
            int need = (int)Math.Ceiling(percent / 100.0 * ps.Count - 1e-9);
            double total = 0;
            for (int k = need; k <= ps.Count; k++) total += dist[k];
            return total;
        }
    }

    /// <summary>One graded answer, as the student model sees it.</summary>
    public readonly struct AnswerRecord
    {
        public readonly string SkillKey, QuestionId;
        public readonly bool Correct, IsChoice;
        /// <summary>When it was answered, in seconds since 1970 (UTC).</summary>
        public readonly long Time;
        public readonly AnswerSource Kind;

        public AnswerRecord(string skillKey, string questionId, bool correct, bool isChoice, long time, AnswerSource kind = AnswerSource.Quiz)
        {
            SkillKey = skillKey; QuestionId = questionId; Correct = correct; IsChoice = isChoice; Time = time; Kind = kind;
        }
    }

    /// <summary>
    /// A learner's answers and what the model makes of them. The answers are saved as one line each, so the state
    /// can be rebuilt by replaying them (and replayed through a newer model after an update).
    /// </summary>
    public sealed class Learner
    {
        /// <summary>
        /// The model was trained on answer sequences up to 512 long, so only the most recent answers are kept: past
        /// <see cref="MaxAnswers"/>, the oldest are dropped down to <see cref="KeepAnswers"/> and the state is rebuilt.
        /// </summary>
        public const int MaxAnswers = 512, KeepAnswers = 448;

        public StudentModel Model { get; }
        private StudentModel.State _h;
        private readonly List<AnswerRecord> _answers = new List<AnswerRecord>();

        public IReadOnlyList<AnswerRecord> Answers => _answers;

        public Learner(StudentModel model) { Model = model ?? throw new ArgumentNullException(nameof(model)); _h = model.NewState(); }

        public long LastTime => _answers.Count > 0 ? _answers[_answers.Count - 1].Time : 0;

        public double DaysSinceLast(long now) => _answers.Count == 0 ? 0 : Math.Max(0, (now - LastTime) / 86400.0);

        /// <summary>Adds an answer and updates the model state. Returns the mastery estimate before and after.</summary>
        public (double before, double after) Record(AnswerRecord a)
        {
            double before = Model.Mastery(_h, a.SkillKey);
            double gap = DaysSinceLast(a.Time);
            _answers.Add(a);
            Model.Observe(_h, a.SkillKey, a.Correct, a.IsChoice, gap, a.Kind);
            if (_answers.Count > MaxAnswers) { _answers.RemoveRange(0, _answers.Count - KeepAnswers); Replay(); }
            return (before, Model.Mastery(_h, a.SkillKey));
        }

        public (double before, double after) Record(Question q, bool correct, long time, AnswerSource kind = AnswerSource.Quiz) =>
            Record(new AnswerRecord(q.SkillKey, q.Id, correct, !q.IsTyped, time, kind));

        private void Replay()
        {
            _h = Model.NewState();
            long prev = 0;
            for (int i = 0; i < _answers.Count; i++)
            {
                var a = _answers[i];
                double gap = i == 0 ? 0 : Math.Max(0, (a.Time - prev) / 86400.0);
                Model.Observe(_h, a.SkillKey, a.Correct, a.IsChoice, gap, a.Kind);
                prev = a.Time;
            }
        }

        public void Clear() { _answers.Clear(); _h = Model.NewState(); }

        public double Mastery(string skillKey) => Model.Mastery(_h, skillKey);

        public double Mastery(int unit, int section) => Mastery(Unit.SectionSkillKey(unit, section));

        public double PredictCorrect(Question q, long now, AnswerSource kind = AnswerSource.Quiz) => Model.PredictCorrect(_h, q.SkillKey, q.Id, !q.IsTyped, DaysSinceLast(now), kind);

        /// <summary>How many answers this learner has given on a skill.</summary>
        public int AnswerCount(string skillKey)
        {
            int n = 0;
            foreach (var a in _answers) if (a.SkillKey == skillKey) n++;
            return n;
        }

        public double[] UnitMastery(Unit unit)
        {
            var m = new double[unit.Sections.Count];
            for (int i = 0; i < m.Length; i++) m[i] = Mastery(unit.SectionKey(i));
            return m;
        }

        /// <summary>The model's chance that the learner would master this unit's test if they took it now.</summary>
        public double UnitTestPassChance(Unit unit) => StudentModel.PassChance(UnitMastery(unit));

        // ---------------------------------------------------------------- saving

        /// <summary>One answer per line: time, skill key, question id, 1 or 0 for right, c or t for choice or typed, and the kind (0-14).</summary>
        public string Save()
        {
            var sb = new StringBuilder();
            foreach (var a in _answers)
                sb.Append(a.Time.ToString(CultureInfo.InvariantCulture)).Append(' ').Append(a.SkillKey).Append(' ')
                  .Append(a.QuestionId ?? "-").Append(' ').Append(a.Correct ? '1' : '0').Append(' ').Append(a.IsChoice ? 'c' : 't').Append(' ')
                  .Append(((int)a.Kind).ToString(CultureInfo.InvariantCulture)).Append('\n');
            return sb.ToString();
        }

        /// <summary>Replaces the answers with saved ones and rebuilds the state. Lines it can't read are skipped.</summary>
        public void Load(string saved)
        {
            _answers.Clear();
            if (!string.IsNullOrEmpty(saved))
            {
                foreach (var line in saved.Split('\n'))
                {
                    var p = line.Trim().Split(' ');
                    if (p.Length < 5 || p.Length > 6 || !long.TryParse(p[0], NumberStyles.Integer, CultureInfo.InvariantCulture, out long time)) continue;
                    // Lines saved before the kind was recorded have 5 fields; those count as quiz answers.
                    var kind = AnswerSource.Quiz;
                    if (p.Length == 6 && int.TryParse(p[5], NumberStyles.Integer, CultureInfo.InvariantCulture, out int k) && k >= 0 && k <= (int)AnswerSource.TutorFinal) kind = (AnswerSource)k;
                    _answers.Add(new AnswerRecord(p[1], p[2] == "-" ? null : p[2], p[3] == "1", p[4] == "c", time, kind));
                }
                if (_answers.Count > MaxAnswers) _answers.RemoveRange(0, _answers.Count - KeepAnswers);
            }
            Replay();
        }
    }

    /// <summary>
    /// Smart practice: picks the next question from the model's estimates. It looks at every section of the units
    /// the learner has opened and takes the one the model rates lowest, but never the same section three times
    /// running. This is the "model-weakest" policy in <c>Tools~/StudentModel/evaluate_policy.py</c>. A section rated
    /// under <see cref="ReviewBelow"/> comes with its idea again, since a question alone is unlikely to help there.
    /// </summary>
    public static class SmartPractice
    {
        public const double RepeatPenalty = 0.25, ReviewBelow = 0.5;

        public readonly struct Pick
        {
            public readonly Question Question;
            public readonly Section Section;
            public readonly double Mastery;
            public readonly string Reason;
            /// <summary>True when the estimate is low enough that the section's idea should be shown again first.</summary>
            public bool ShowIdea => Mastery < ReviewBelow;
            public Pick(Question q, Section section, double mastery, string reason) { Question = q; Section = section; Mastery = mastery; Reason = reason; }
        }

        /// <summary>Sections smart practice may choose from: those in units the learner has started or that are unlocked and mastered.</summary>
        public static List<(Unit unit, int section)> Candidates(Course course, CourseProgress progress)
        {
            var list = new List<(Unit, int)>();
            foreach (var u in course.Units)
            {
                var st = progress.Status(u.Number);
                if (st == UnitStatus.InProgress || st == UnitStatus.Mastered)
                    for (int i = 0; i < u.Sections.Count; i++) list.Add((u, i));
            }
            if (list.Count == 0)
                for (int i = 0; i < course.Units[0].Sections.Count; i++) list.Add((course.Units[0], i));
            return list;
        }

        /// <param name="recentSkills">Skill keys picked so far this session, newest last.</param>
        /// <param name="recentQuestions">Question ids asked recently, so the same one isn't asked twice in a row.</param>
        public static Pick Next(Learner learner, List<(Unit unit, int section)> candidates, IReadOnlyList<string> recentSkills,
                                ICollection<string> recentQuestions, Random rng)
        {
            if (candidates.Count == 0) throw new ArgumentException("No sections to practise.", nameof(candidates));
            double best = double.MaxValue;
            (Unit unit, int section) pick = candidates[0];
            double pickMastery = 0;
            foreach (var c in candidates)
            {
                string key = c.unit.SectionKey(c.section);
                double m = learner.Mastery(key);
                if (double.IsNaN(m)) continue;
                int repeats = 0;
                for (int i = Math.Max(0, recentSkills.Count - 2); i < recentSkills.Count; i++) if (recentSkills[i] == key) repeats++;
                double score = m + RepeatPenalty * repeats + rng.NextDouble() * 1e-6;   // ties broken at random
                if (score < best) { best = score; pick = c; pickMastery = m; }
            }
            var section = pick.unit.Sections[pick.section];
            var questions = section.Pool.Concat(section.Practice).ToList();
            var fresh = questions.Where(q => !recentQuestions.Contains(q.Id)).ToList();
            if (fresh.Count == 0) fresh = questions;
            var question = fresh[rng.Next(fresh.Count)];
            string where = $"Unit {pick.unit.Number}, {section.Title}";
            string reason = pickMastery >= 0.8
                ? $"{where}: even your weakest open section is strong (the model rates you {Percent(pickMastery)}). A quick check keeps it fresh."
                : pickMastery >= ReviewBelow
                    ? $"{where}: the model rates you {Percent(pickMastery)} here, one of your weakest open sections."
                    : $"{where}: the model rates you only {Percent(pickMastery)} here, so here is the idea again first.";
            return new Pick(question, section, pickMastery, reason);
        }

        public static string Percent(double p) => $"{Math.Round(100 * p):0}%";
    }
}
