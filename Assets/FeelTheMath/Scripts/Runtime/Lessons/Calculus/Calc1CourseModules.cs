using System;
using System.Collections.Generic;
using System.Linq;
using FeelTheMath.Core;
using FeelTheMath.Learning;
using FeelTheMath.Learning.Calc1;
using UnityEngine;

namespace FeelTheMath.Lessons.Calc1
{
    /// <summary>
    /// Calculus 1 as a mastery course: 8 units from limits to applications of integrals, each unlocked by
    /// mastering the unit test of the one before, then a typed cumulative exam. The content lives in
    /// <see cref="Calc1Course"/>; this class turns it into lesson steps and adds the hands-on activities.
    /// </summary>
    [Course]
    public sealed class Calc1MasteryCourse : ICourse
    {
        private readonly Course _course = Calc1Course.Course;

        public string Id => Calc1Course.Id;
        public string Title => _course.Title;
        public string Tagline => "Unit tests need 80% to unlock the next unit. The final exam covers all eight.";
        public CourseProgress Progress { get; }
        public int UnitCount => _course.Units.Count;

        public Calc1MasteryCourse()
        {
            Progress = new CourseProgress(new PlayerPrefsProgressStore(), Calc1Course.Id, _course.Units.Count);
        }

        public string UnitLabel(int unit) => _course.Unit(unit).ShortTitle;

        public ILessonModule CreateUnit(int unit) => new UnitModule(this, _course.Unit(unit), testOnly: false);
        public ILessonModule CreateUnitTest(int unit) => new UnitModule(this, _course.Unit(unit), testOnly: true);
        public ILessonModule CreateChallenge() => new ChallengeModule(this);
        public ILessonModule CreateSmartPractice() => new SmartPracticeModule(this);

        public double UnitPassChance(int unit)
        {
            var learner = Tutor.Learner;
            if (learner == null || !Tutor.HasAnswersIn(unit)) return -1;
            return learner.UnitTestPassChance(_course.Unit(unit));
        }

        /// <summary>What the model says about a unit, for the end of a unit: pass chance and weakest sections.</summary>
        private string ModelSummary(Unit unit)
        {
            var learner = Tutor.Learner;
            if (learner == null || !Tutor.HasAnswersIn(unit.Number)) return "";
            var m = learner.UnitMastery(unit);
            var weak = Enumerable.Range(0, m.Length).OrderBy(i => m[i]).Take(2)
                .Select(i => $"{unit.Sections[i].Title} ({SmartPractice.Percent(m[i])})");
            return $"\n\nThe student model gives you a {SmartPractice.Percent(StudentModel.PassChance(m))} chance of mastering the unit test right now. " +
                   $"Your weakest sections: {string.Join(" and ", weak)}. Smart practice on the menu works on them.";
        }

        // ------------------------------------------------------------------ hands-on activities

        /// <summary>Interactive steps that follow a section's idea, keyed by (unit, section index).</summary>
        private static readonly Dictionary<(int unit, int section), Func<LessonStep[]>> Activities = new Dictionary<(int, int), Func<LessonStep[]>>
        {
            [(1, 0)] = () => new LessonStep[] { new LimitApproachStep() },
            [(2, 0)] = () => new LessonStep[] { new TangentStep() },
            [(4, 1)] = () => new LessonStep[] { new MotionGraphStep() },
            [(5, 2)] = () => new LessonStep[] { RelativeMaxPointing() },
            [(6, 1)] = () => new LessonStep[] { new IntegralStep() },
            [(7, 1)] = () => new LessonStep[] { new SlopeFieldStep() },
            [(8, 5)] = () => new LessonStep[] { new RevolutionStep() },
        };

        private static LessonStep RelativeMaxPointing()
        {
            Func<double, double> f = x => x * x * x - 3 * x;
            return new PointQuizStep("Point at a peak",
                "f(x) = x^3 - 3x. Point at the relative maximum: the spot where f stops rising and starts falling.",
                f, new Rect(-2.2f, -4.5f, 4.4f, 9f),
                x => Math.Abs(x + 1) <= 0.3,
                x =>
                {
                    double m = 3 * x * x - 3;
                    if (Math.Abs(x + 1) <= 0.3) return $"That's the peak near x = -1: the slope there is {Draw.F(m)}, and f' changes from + to -.";
                    if (Math.Abs(x - 1) <= 0.3) return "That's the valley at x = 1, a relative minimum: f' changes from - to + there.";
                    return $"The slope there is {Draw.F(m)}, so the tangent isn't flat. A peak has a flat tangent with the curve falling on both sides.";
                }) { Required = true };
        }

        // ------------------------------------------------------------------ modules

        private string UnitTestMessage(Unit unit, int correct, int total)
        {
            bool wasMastered = Progress.IsMastered(unit.Number);
            var r = Progress.RecordUnitTest(unit.Number, correct, total);
            int needed = (int)Math.Ceiling(CourseProgress.MasteryPercent / 100.0 * total - 1e-9);
            if (r.Passed && r.UnlockedNext) return $"Unit {unit.Number} mastered! Unit {unit.Number + 1}: {UnitLabel(unit.Number + 1)} is now unlocked.";
            if (r.Passed && !wasMastered && unit.Number == UnitCount) return "Unit mastered! That's all 8 units. The course challenge (final exam) is now unlocked.";
            if (r.Passed) return $"Mastered again{(r.NewBest ? ", with a new best score" : "")}.";
            if (wasMastered) return $"You've already mastered this unit (best {Progress.BestTestPercent(unit.Number)}%), so it stays unlocked. This attempt: {r.Percent}%.";
            return $"Mastery needs {needed} of {total} ({CourseProgress.MasteryPercent}%). Review the sections you missed, then retake: each retake draws new questions." +
                   (unit.Number < UnitCount ? $" Unit {unit.Number + 1} stays locked until then." : "");
        }

        private sealed class UnitModule : ILessonModule
        {
            private readonly Calc1MasteryCourse _owner;
            private readonly Unit _unit;
            private readonly bool _testOnly;

            public UnitModule(Calc1MasteryCourse owner, Unit unit, bool testOnly) { _owner = owner; _unit = unit; _testOnly = testOnly; }

            public string Id => $"{Calc1Course.Id}.unit{_unit.Number}{(_testOnly ? ".test" : "")}";
            public string Title => _testOnly ? $"Unit {_unit.Number} test" : $"Unit {_unit.Number}: {_unit.ShortTitle}";
            public string Subject => $"Calculus 1 · Unit {_unit.Number}";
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
                        if (Activities.TryGetValue((_unit.Number, i), out var make)) steps.AddRange(make());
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
                        (_unit.Number < _owner.UnitCount ? $" and unlock Unit {_unit.Number + 1}." : " and unlock the course challenge.") +
                        "\n\nPress Next to begin."));
                }
                steps.Add(new ScoredQuizStep("Unit test",
                    $"Unit {_unit.Number} test: one question from every section. Score {CourseProgress.MasteryPercent}% or more to master the unit.",
                    rng => _unit.DrawUnitTest(rng),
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
                        p.IsExamUnlocked ? "\n\nAll units mastered: the course challenge is open on the menu." : "")
                    : "";
                return status + next + _owner.ModelSummary(_unit) + $"\n\nCourse progress: {p.MasteredCount} of {_owner.UnitCount} units mastered.\n\nPress Finish to go back to the menu.";
            }
        }

        private sealed class SmartPracticeModule : ILessonModule
        {
            private readonly Calc1MasteryCourse _owner;
            public SmartPracticeModule(Calc1MasteryCourse owner) { _owner = owner; }

            public string Id => $"{Calc1Course.Id}.smart";
            public string Title => "Smart practice";
            public string Subject => "Calculus 1 · student model";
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
            private readonly Calc1MasteryCourse _owner;
            public ChallengeModule(Calc1MasteryCourse owner) { _owner = owner; }

            public string Id => $"{Calc1Course.Id}.challenge";
            public string Title => "Course challenge";
            public string Subject => "Calculus 1";
            public string Summary => "A typed final exam across all eight units.";
            public int Order => 100;

            public IReadOnlyList<LessonStep> CreateSteps() => new LessonStep[]
            {
                new ExamStep("Calculus 1 course challenge",
                    rng => _owner._course.DrawExam(rng),
                    unit => _owner.UnitLabel(unit),
                    Course.ExamMinutes, CourseProgress.ExamPassPercent,
                    (correct, total) =>
                    {
                        var r = _owner.Progress.RecordExam(correct, total);
                        return (r.Passed ? $"Passed! You need {CourseProgress.ExamPassPercent}% and scored {r.Percent}%." : $"Not passed yet: {r.Percent}%, and {CourseProgress.ExamPassPercent}% passes. Review the units with misses, then retake.") +
                               (r.NewBest ? " New best score." : $" Best so far: {_owner.Progress.BestExamPercent}%.");
                    }),
                new LiveTextStep("Course challenge", () =>
                    $"Best exam score: {_owner.Progress.BestExamPercent}%.\n\nPress Finish to go back to the menu."),
            };
        }
    }
}
