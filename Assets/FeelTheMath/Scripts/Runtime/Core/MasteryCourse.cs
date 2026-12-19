using System;
using System.Collections.Generic;
using System.Linq;
using FeelTheMath.Learning;

namespace FeelTheMath.Core
{
    /// <summary>
    /// A mastery course built from a <see cref="Course"/>: each unit is unlocked by mastering the unit test of the
    /// one before, then a typed cumulative exam. A subclass gives the content, a tagline, and the hands-on
    /// activities that follow a section's idea. Shared by Calculus 1 and Pre-calculus.
    /// </summary>
    public abstract class MasteryCourse : ICourse
    {
        protected readonly Course Content;

        protected MasteryCourse(Course content)
        {
            Content = content;
            Progress = new CourseProgress(new PlayerPrefsProgressStore(), content.Id, content.Units.Count);
        }

        public string Id => Content.Id;
        public string Title => Content.Title;
        public abstract string Tagline { get; }
        public abstract int Order { get; }
        /// <summary>Name of the final exam on the menu and its intro, such as "Course challenge".</summary>
        public virtual string ChallengeName => "Course challenge";
        public virtual IReadOnlyList<string> PlannedUnits => Array.Empty<string>();
        /// <summary>How many exam questions each unit gives the final exam.</summary>
        protected virtual int ExamQuestionsPerUnit => Course.ExamQuestionsPerUnit;
        public CourseProgress Progress { get; }
        public int UnitCount => Content.Units.Count;

        public string UnitLabel(int unit) => Content.Unit(unit).ShortTitle;

        public ILessonModule CreateUnit(int unit) => new UnitModule(this, Content.Unit(unit), testOnly: false);
        public ILessonModule CreateUnitTest(int unit) => new UnitModule(this, Content.Unit(unit), testOnly: true);
        public ILessonModule CreateChallenge() => new ChallengeModule(this);
        public ILessonModule CreateSmartPractice() => new SmartPracticeModule(this);

        /// <summary>Does the trained student model know this course? Only then are pass chances and smart practice shown.</summary>
        public bool HasStudentModel => Tutor.Covers(Id);

        public double UnitPassChance(int unit)
        {
            if (!HasStudentModel || !Tutor.HasAnswersIn(Id, unit)) return -1;
            return Tutor.Learner.UnitTestPassChance(Content.Unit(unit));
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

        /// <summary>Interactive steps that follow a section's idea, keyed by (unit, section index), both as numbered in the content.</summary>
        protected abstract IReadOnlyDictionary<(int unit, int section), Func<LessonStep[]>> Activities { get; }

        /// <summary>"the unit" or "all 8 units", for messages.</summary>
        private string AllUnits => UnitCount == 1 ? "the unit" : $"all {UnitCount} units";

        private string UnitTestMessage(Unit unit, int correct, int total)
        {
            bool wasMastered = Progress.IsMastered(unit.Number);
            var r = Progress.RecordUnitTest(unit.Number, correct, total);
            int needed = (int)Math.Ceiling(CourseProgress.MasteryPercent / 100.0 * total - 1e-9);
            if (r.Passed && r.UnlockedNext) return $"Unit {unit.Number} mastered! Unit {unit.Number + 1}: {UnitLabel(unit.Number + 1)} is now unlocked.";
            if (r.Passed && !wasMastered && unit.Number == UnitCount) return $"Unit mastered! That's {AllUnits}. The {ChallengeName} (final exam) is now unlocked.";
            if (r.Passed) return $"Mastered again{(r.NewBest ? ", with a new best score" : "")}.";
            if (wasMastered) return $"You've already mastered this unit (best {Progress.BestTestPercent(unit.Number)}%), so it stays unlocked. This attempt: {r.Percent}%.";
            return $"Mastery needs {needed} of {total} ({CourseProgress.MasteryPercent}%). Review the sections you missed, then retake: each retake draws new questions." +
                   (unit.Number < UnitCount ? $" Unit {unit.Number + 1} stays locked until then." : "");
        }

        private sealed class UnitModule : ILessonModule
        {
            private readonly MasteryCourse _owner;
            private readonly Unit _unit;
            private readonly bool _testOnly;

            public UnitModule(MasteryCourse owner, Unit unit, bool testOnly) { _owner = owner; _unit = unit; _testOnly = testOnly; }

            public string Id => $"{_owner.Id}.unit{_unit.Number}{(_testOnly ? ".test" : "")}";
            public string Title => _testOnly ? $"Unit {_unit.Number} test" : $"Unit {_unit.Number}: {_unit.ShortTitle}";
            public string Subject => $"{_owner.Title}, Unit {_unit.Number}";
            public string Summary => _unit.Summary;
            public int Order => _unit.Number;

            public IReadOnlyList<LessonStep> CreateSteps()
            {
                _owner.Progress.MarkStarted(_unit.Number);
                var steps = new List<LessonStep>();
                if (!_testOnly)
                {
                    steps.Add(new UnitOverviewStep(_unit, _owner.UnitCount));
                    int quiz = 0;
                    for (int i = 0; i < _unit.Sections.Count; i++)
                    {
                        var section = _unit.Sections[i];
                        steps.Add(new ConceptStep(section, i + 1, _unit.Sections.Count));
                        if (_owner.Activities.TryGetValue((_unit.Number, i), out var make)) steps.AddRange(make());
                        foreach (var q in section.Practice) steps.Add(PracticeStep.For(q));
                        if (quiz < _unit.QuizAfter.Count && _unit.QuizAfter[quiz] == i)
                        {
                            int k = quiz++;
                            var (first, last) = _unit.QuizRange(k);
                            steps.Add(new ScoredQuizStep($"Quiz {k + 1}",
                                $"Quiz {k + 1} of {_unit.QuizAfter.Count}: sections {first + 1}-{last + 1}. It doesn't count toward mastery; it shows you what to review before the unit test.",
                                rng => _unit.DrawQuiz(k, rng)));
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
                    rng => _unit.DrawUnitTest(rng),
                    (correct, total) => _owner.UnitTestMessage(_unit, correct, total)));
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
                        p.IsExamUnlocked ? $"\n\n{(_owner.UnitCount == 1 ? "The unit is" : $"All {_owner.UnitCount} units are")} mastered: the {_owner.ChallengeName} is open on the menu." : "")
                    : "";
                return status + next + _owner.ModelSummary(_unit) + $"\n\nCourse progress: {p.MasteredCount} of {_owner.UnitCount} units mastered.\n\nPress Finish to go back to the menu.";
            }
        }

        private sealed class SmartPracticeModule : ILessonModule
        {
            private readonly MasteryCourse _owner;
            public SmartPracticeModule(MasteryCourse owner) { _owner = owner; }

            public string Id => $"{_owner.Id}.smart";
            public string Title => "Smart practice";
            public string Subject => $"{_owner.Title}, student model";
            public string Summary => "Questions the student model picks from your weakest sections.";
            public int Order => 90;

            private List<(Unit unit, int section)> Open() => SmartPractice.Candidates(_owner.Content, _owner.Progress);

            public IReadOnlyList<LessonStep> CreateSteps() => new LessonStep[]
            {
                new SkillReportStep(_owner.Content, _owner.UnitLabel, Open),
                new SmartPracticeStep(Open),
            };
        }

        private sealed class ChallengeModule : ILessonModule
        {
            private readonly MasteryCourse _owner;
            public ChallengeModule(MasteryCourse owner) { _owner = owner; }

            public string Id => $"{_owner.Id}.challenge";
            public string Title => _owner.ChallengeName;
            public string Subject => _owner.Title;
            public string Summary => $"A typed final exam across {_owner.AllUnits}.";
            public int Order => 100;

            public IReadOnlyList<LessonStep> CreateSteps() => new LessonStep[]
            {
                new ExamStep($"{_owner.Title}: {_owner.ChallengeName}",
                    rng => _owner.Content.DrawExam(rng, _owner.ExamQuestionsPerUnit),
                    unit => _owner.UnitLabel(unit),
                    Course.ExamMinutes, CourseProgress.ExamPassPercent,
                    (correct, total) =>
                    {
                        var r = _owner.Progress.RecordExam(correct, total);
                        return (r.Passed ? $"Passed! You need {CourseProgress.ExamPassPercent}% and scored {r.Percent}%." : $"Not passed yet: {r.Percent}%, and {CourseProgress.ExamPassPercent}% passes. Review the units with misses, then retake.") +
                               (r.NewBest ? " New best score." : $" Best so far: {_owner.Progress.BestExamPercent}%.");
                    }),
                new LiveTextStep(_owner.ChallengeName, () =>
                    $"Best exam score: {_owner.Progress.BestExamPercent}%.\n\nPress Finish to go back to the menu."),
            };
        }
    }
}
