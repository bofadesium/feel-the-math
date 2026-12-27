using System;
using FeelTheMath.Maths;

namespace FeelTheMath.Learning.Precalc
{
    /// <summary>
    /// Pre-calculus with one goal: be ready for Calculus 1. Each unit builds the skill a Calc 1 unit leans on
    /// (lines and rates for derivatives, functions for limits and the chain rule, and so on). Same structure as
    /// Calculus 1: sections, quizzes, a mastery unit test, and a typed final exam, here called the readiness check.
    /// Unit 1 is built; the rest are planned (see <see cref="PlannedUnits"/>).
    /// </summary>
    public static partial class PrecalcCourse
    {
        public const string Id = "precalc";

        private static Course _course;
        public static Course Course => _course ??= Build();

        public static Course Build() => new Course(Id, "Pre-calculus", new[]
        {
            Unit1(),
        });

        /// <summary>The units still to build, in order, with the Calc 1 idea each one prepares for.</summary>
        public static readonly string[] PlannedUnits =
        {
            "Functions and graphs (for limits and the chain rule)",
            "Algebra for calculus (for limits and derivative rules)",
            "Polynomial and rational functions (for limits and graph analysis)",
            "Exponentials and logs (for derivatives and growth equations)",
            "Trig and the unit circle (for trig derivatives and integrals)",
        };

        // ------------------------------------------------------------------ helpers for answer checks

        private static double AvgRate(Func<double, double> f, double a, double b) => (f(b) - f(a)) / (b - a);
        private static double D(Func<double, double> f, double x) => Calculus.Derivative(f, x, 1e-5);

        private static Section S(string title, string[] skills, string idea, string example, Question[] practice, params Question[] pool) =>
            new Section(title, skills, idea, example, practice, pool);

        private static Question[] P(params Question[] q) => q;
    }
}
