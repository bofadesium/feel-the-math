using System;
using System.Collections.Generic;
using System.Linq;
using FeelTheMath.Learning;

namespace FeelTheMath.Core
{
    /// <summary>
    /// Turns a <see cref="Learning.Course"/> into a playable mastery course: each unit is an overview, then for every
    /// section the idea, any hands-on activity, practice, and quizzes along the way, then the unit test and a
    /// "where you are" summary. A unit unlocks when the one before it is mastered; the typed course challenge
    /// unlocks when all are. Subclass it, pass the content and the activities, and mark the subclass [Course].
    /// Pre-calculus, Calculus 1 and Calculus 2 are built this way.
    /// </summary>
    public abstract class MasteryCourse : ICourse
    {
        private readonly Course _course;
        private readonly IReadOnlyDictionary<(int unit, int section), Func<LessonStep[]>> _activities;

        public string Id => _course.Id;
        public string Title => _course.Title;
        public abstract string Tagline { get; }
        public virtual int Order => 0;
        public virtual string ChallengeName => "course challenge";
        public virtual IReadOnlyList<string> PlannedUnits => Array.Empty<string>();
        /// <summary>How many questions each unit gives the final exam.</summary>
        public virtual int ExamQuestionsPerUnit => Course.ExamQuestionsPerUnit;
        public CourseProgress Progress { get; }
        public int UnitCount => _course.Units.Count;

        /// <param name="activities">Interactive steps that follow a section's idea, keyed by (unit number, 0-based section index).</param>
        protected MasteryCourse(Course course, IReadOnlyDictionary<(int unit, int section), Func<LessonStep[]>> activities, IProgressStore store = null)
        {
            _course = course;
            _activities = activities ?? new Dictionary<(int, int), Func<LessonStep[]>>();
            Progress = new CourseProgress(store ?? new PlayerPrefsProgressStore(), course.Id, course.Units.Count);
        }

        public string UnitLabel(int unit) => _course.Unit(unit).ShortTitle;

        public ILessonModule CreateUnit(int unit) => new UnitModule(this, _course.Unit(unit), testOnly: false);
        public ILessonModule CreateUnitTest(int unit) => new UnitModule(this, _course.Unit(unit), testOnly: true);
        public ILessonModule CreateChallenge() => new ChallengeModule(this);

        // ------------------------------------------------------------------ the trained student model (Calculus 1 only so far)

        // The course map's pass chances and smart practice use Calculus 1's model; other courses' models serve story mode for now.
        public bool HasStudentModel => Id == Unit.Calc1Key && Tutor.Covers(Id);
        public ILessonModule CreateSmartPractice() => HasStudentModel ? new SmartPracticeModule(this) : null;

        public double UnitPassChance(int unit)
        {
            if (!HasStudentModel || !Tutor.HasAnswersIn(Id, unit)) return -1;
            return Tutor.Learner.UnitTestPassChance(_course.Unit(unit));
        }

        /// <summary>What the model says about a unit, for the end of a unit: pass chance and weakest sections.</summary>
        private string ModelSummary(Unit unit)
        {
            if (!HasStudentModel || !Tutor.HasAnswersIn(Id, unit.Number)) return "";
            var m = Tutor.Learner.UnitMastery(unit);
            var weak = Enumerable.Range(0, m.Length).OrderBy(i => m[i]).Take(2)
                .Select(i => $"{unit.Sections[i].Title} ({SmartPractice.Percent(m[i])})");
            return $"\n\nThe student model gives you a {SmartPractice.Percent(StudentModel.PassChance(m))} chance of mastering the unit test right now. " +
                   $"Your weakest sections: {string.Join(" and ", weak)}. Smart practice on the menu works on them.";
        }

        /// <summary>A name from the middle of a sentence, for a title or a button.</summary>
        internal static string Capital(string name) => char.ToUpperInvariant(name[0]) + name.Substring(1);

        private string UnitTestMessage(Unit unit, int correct, int total)
        {
            bool wasMastered = Progress.IsMastered(unit.Number), last = unit.Number == UnitCount;
            bool nextWasOpen = !last && Progress.IsUnlocked(unit.Number + 1), examWasOpen = Progress.IsExamUnlocked;   // both open with "Open every unit"
            var r = Progress.RecordUnitTest(unit.Number, correct, total);
            int needed = (int)Math.Ceiling(CourseProgress.MasteryPercent / 100.0 * total - 1e-9);
            if (r.Passed && !wasMastered && Progress.MasteredCount == UnitCount) return $"Unit mastered! That's every unit, so the {ChallengeName} (final exam) is {(examWasOpen ? "next" : "now unlocked")}.";
            if (r.Passed && !wasMastered && (last || nextWasOpen)) return $"Unit {unit.Number} mastered! That makes {Progress.MasteredCount} of {UnitCount} units.";
            if (r.Passed && r.UnlockedNext) return $"Unit {unit.Number} mastered! Unit {unit.Number + 1}: {UnitLabel(unit.Number + 1)} is now unlocked.";
            if (r.Passed) return $"Mastered again{(r.NewBest ? ", with a new best score" : "")}.";
            if (wasMastered) return $"You've already mastered this unit (best {Progress.BestTestPercent(unit.Number)}%), so it stays unlocked. This attempt: {r.Percent}%.";
            return $"Mastery needs {needed} of {total} ({CourseProgress.MasteryPercent}%). Review the sections you missed, then retake: each retake draws new questions." +
                   (!last && !nextWasOpen ? $" Unit {unit.Number + 1} stays locked until then." : "");
        }

        private sealed class UnitModule : ILessonModule
        {
            private readonly MasteryCourse _owner;
            private readonly Unit _unit;
            private readonly bool _testOnly;

            public UnitModule(MasteryCourse owner, Unit unit, bool testOnly) { _owner = owner; _unit = unit; _testOnly = testOnly; }

            public string Id => $"{_owner.Id}.unit{_unit.Number}{(_testOnly ? ".test" : "")}";
            public string Title => _testOnly ? $"Unit {_unit.Number} test" : $"Unit {_unit.Number}: {_unit.ShortTitle}";
            public string Subject => $"{_owner.Title} · Unit {_unit.Number}";
            public string Summary => _unit.Summary;
            public int Order => _unit.Number;

            public IReadOnlyList<LessonStep> CreateSteps()
            {
                _owner.Progress.MarkStarted(_unit.Number);
                var steps = new List<LessonStep>();
                if (!_testOnly)
                {
                    steps.Add(new UnitOverviewStep(_unit, _owner.UnitCount, _owner.ChallengeName));
                    int quiz = 0;
                    for (int i = 0; i < _unit.Sections.Count; i++)
                    {
                        var section = _unit.Sections[i];
                        steps.Add(new ConceptStep(section, i + 1, _unit.Sections.Count));
                        if (_owner._activities.TryGetValue((_unit.Number, i), out var make)) steps.AddRange(make());
                        foreach (var q in section.Practice) steps.Add(PracticeStep.For(q));
                        if (quiz < _unit.QuizAfter.Count && _unit.QuizAfter[quiz] == i)
                        {
                            int k = quiz++;
                            var (first, last) = _unit.QuizRange(k);
                            steps.Add(new ScoredQuizStep($"Quiz {k + 1}",
                                $"Quiz {k + 1} of {_unit.QuizAfter.Count}: sections {first + 1}-{last + 1}. It doesn't count toward mastery; it shows you what to review before the unit test.",
                                (rng, before) => _unit.DrawQuiz(k, rng, before)));
                        }
                    }
                }
                else
                {
                    steps.Add(new TextStep($"Unit {_unit.Number} test",
                        $"Test out of Unit {_unit.Number}: {_unit.Title}.\n\nOne question from every section of the unit. " +
                        $"Score {CourseProgress.MasteryPercent}% or more to master the unit" +
                        (_unit.Number < _owner.UnitCount ? $" and unlock Unit {_unit.Number + 1}." : $" and unlock the {_owner.ChallengeName}.") +
                        "\n\nPress Next to begin."));
                }
                steps.Add(new ScoredQuizStep("Unit test",
                    $"Unit {_unit.Number} test: one question from every section. Score {CourseProgress.MasteryPercent}% or more to master the unit.",
                    (rng, before) => _unit.DrawUnitTest(rng, before),
                    (correct, total) => _owner.UnitTestMessage(_unit, correct, total)) { Kind = AnswerSource.UnitTest });
                steps.Add(new LiveTextStep("Where you are", () => WrapUp()));
                return steps;
            }

            private string WrapUp()
            {
                var p = _owner.Progress;
                int n = _unit.Number;
                string status = p.IsMastered(n)
                    ? $"Unit {n} is mastered (best {p.BestTestPercent(n)}%)."
                    : p.BestTestPercent(n) >= 0
                        ? $"Unit {n} isn't mastered yet: best unit test {p.BestTestPercent(n)}%, and you need {CourseProgress.MasteryPercent}%. Go back to the unit test and retake it, or review the sections first."
                        : $"You haven't taken the Unit {n} test yet. It needs {CourseProgress.MasteryPercent}% to master the unit.";
                string next = p.IsMastered(n)
                    ? (n < _owner.UnitCount ? $"\n\nUp next: Unit {n + 1}, {_owner.UnitLabel(n + 1)}." :
                        p.MasteredCount == _owner.UnitCount ? $"\n\nEvery unit mastered: the {_owner.ChallengeName} is open on the menu." : "")
                    : "";
                return status + next + _owner.ModelSummary(_unit) + $"\n\n{_owner.Title} progress: {p.MasteredCount} of {_owner.UnitCount} units mastered.\n\nPress Finish to go back to the menu.";
            }
        }

        private sealed class SmartPracticeModule : ILessonModule
        {
            private readonly MasteryCourse _owner;
            public SmartPracticeModule(MasteryCourse owner) { _owner = owner; }

            public string Id => $"{_owner.Id}.smart";
            public string Title => "Smart practice";
            public string Subject => $"{_owner.Title} · student model";
            public string Summary => "Questions the student model picks from your weakest sections.";
            public int Order => 90;

            private List<(Unit unit, int section)> Open() => SmartPractice.Candidates(_owner._course, _owner.Progress);

            public IReadOnlyList<LessonStep> CreateSteps() => new LessonStep[]
            {
                new SkillReportStep(_owner._course, _owner.UnitLabel, Open),
                new SmartPracticeStep(Open),
            };
        }

        private sealed class ChallengeModule : ILessonModule
        {
            private readonly MasteryCourse _owner;
            public ChallengeModule(MasteryCourse owner) { _owner = owner; }

            public string Id => $"{_owner.Id}.challenge";
            public string Title => Capital(_owner.ChallengeName);
            public string Subject => _owner.Title;
            public string Summary => "A typed final exam across every unit.";
            public int Order => 100;

            public IReadOnlyList<LessonStep> CreateSteps() => new LessonStep[]
            {
                new ExamStep($"{_owner.Title}: {_owner.ChallengeName}",
                    (rng, before) => _owner._course.DrawExam(rng, _owner.ExamQuestionsPerUnit, before),
                    unit => _owner.UnitLabel(unit),
                    Course.ExamMinutes, CourseProgress.ExamPassPercent,
                    (correct, total) =>
                    {
                        var r = _owner.Progress.RecordExam(correct, total);
                        return (r.Passed ? $"Passed! You need {CourseProgress.ExamPassPercent}% and scored {r.Percent}%." : $"Not passed yet: {r.Percent}%, and {CourseProgress.ExamPassPercent}% passes. Review the units with misses, then retake.") +
                               (r.NewBest ? " New best score." : $" Best so far: {_owner.Progress.BestExamPercent}%.");
                    }, _owner.UnitCount * _owner.ExamQuestionsPerUnit),
                new LiveTextStep(Title, () =>
                    $"Best exam score: {_owner.Progress.BestExamPercent}%.\n\nPress Finish to go back to the menu."),
            };
        }
    }
}
