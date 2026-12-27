using System;
using System.Collections.Generic;
using FeelTheMath.Core;
using FeelTheMath.Learning;
using FeelTheMath.Learning.Calc1;
using FeelTheMath.Lessons.RealWorld;
using UnityEngine;

namespace FeelTheMath.Lessons.Calc1
{
    /// <summary>
    /// Calculus 1 as a mastery course: 8 units from limits to applications of integrals, each unlocked by
    /// mastering the unit test of the one before, then a typed cumulative exam. The content lives in
    /// <see cref="Calc1Course"/>; <see cref="MasteryCourse"/> turns it into lesson steps, and this class adds the
    /// hands-on activities.
    /// </summary>
    [Course]
    public sealed class Calc1MasteryCourse : MasteryCourse
    {
        public Calc1MasteryCourse() : base(Calc1Course.Course, Activities) { }

        public override string Tagline => "Unit tests need 80% to unlock the next unit.";
        public override int Order => 1;

        // ------------------------------------------------------------------ hands-on activities

        /// <summary>Interactive steps that follow a section's idea, keyed by (unit, section index).</summary>
        private static readonly Dictionary<(int unit, int section), Func<LessonStep[]>> Activities = new Dictionary<(int, int), Func<LessonStep[]>>
        {
            [(1, 0)] = () => new LessonStep[] { new LimitApproachStep() },
            [(2, 0)] = () => new LessonStep[] { new TangentStep() },
            [(4, 1)] = () => new LessonStep[] { new MotionGraphStep(), new WalkStep() },
            [(5, 2)] = () => new LessonStep[] { RelativeMaxPointing() },
            [(5, 6)] = () => new LessonStep[] { new FoldABoxStep() },
            [(6, 0)] = () => new LessonStep[] { new FillATankStep() },
            [(6, 1)] = () => new LessonStep[] { new IntegralStep() },
            [(7, 1)] = () => new LessonStep[] { new SlopeFieldStep() },
            [(8, 1)] = () => new LessonStep[] { new StopTheCarStep() },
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
    }
}
