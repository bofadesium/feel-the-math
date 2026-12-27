using System;
using System.Collections.Generic;
using FeelTheMath.Core;
using FeelTheMath.Learning.Calc2;
using FeelTheMath.Lessons.Calc1;
using FeelTheMath.Lessons.RealWorld;

namespace FeelTheMath.Lessons.Calc2
{
    /// <summary>
    /// Calculus 2 as a mastery course: 6 units from a review of integrals to series, each unlocked by mastering the
    /// unit test of the one before, then a typed cumulative exam. It is open from the start, alongside Calculus 1.
    /// The content lives in <see cref="Calc2Course"/>; this class adds the hands-on activities, reusing the
    /// Calculus 1 ones where the idea comes back.
    /// </summary>
    [Course]
    public sealed class Calc2MasteryCourse : MasteryCourse
    {
        public Calc2MasteryCourse() : base(Calc2Course.Course, Activities) { }

        public override string Tagline => "Unit tests need 80% to unlock the next unit.";
        public override int Order => 2;

        /// <summary>Interactive steps that follow a section's idea, keyed by (unit, section index).</summary>
        private static readonly Dictionary<(int unit, int section), Func<LessonStep[]>> Activities = new Dictionary<(int, int), Func<LessonStep[]>>
        {
            [(1, 0)] = () => new LessonStep[] { new IntegralStep() },       // Riemann sums
            [(3, 1)] = () => new LessonStep[] { new SlopeFieldStep() },     // slope fields
            [(4, 1)] = () => new LessonStep[] { new MotionGraphStep() },    // straight-line motion
            [(4, 5)] = () => new LessonStep[] { new RevolutionStep() },     // the disc method
            [(5, 0)] = () => new LessonStep[] { new ThrowStep() },          // parametric equations
            [(6, 0)] = () => new LessonStep[] { new PartialSumsStep() },    // convergent and divergent series
            [(6, 1)] = () => new LessonStep[] { new TimeTheDosesStep() },   // geometric series
            [(6, 6)] = () => new LessonStep[] { new TaylorStep() },         // Taylor polynomials
        };
    }
}
