using System;
using FeelTheMath.Maths;

namespace FeelTheMath.Learning.Precalc
{
    /// <summary>
    /// Pre-calculus with one goal: be ready for Calculus 1. Each unit builds the skill a Calc 1 unit leans on
    /// (lines and rates for derivatives, functions for limits and the chain rule, and so on). Same structure as
    /// Calculus 1: sections, quizzes, a mastery unit test, and a typed final exam, here called the readiness check.
    /// </summary>
    public static partial class PrecalcCourse
    {
        public const string Id = "precalc";

        private static Course _course;
        public static Course Course => _course ??= Build();

        public static Course Build() => new Course(Id, "Pre-calculus", new[]
        {
            Unit1(), Unit2(), Unit3(), Unit4(), Unit5(), Unit6(),
        });

        // ------------------------------------------------------------------ helpers for answer checks

        private static double AvgRate(Func<double, double> f, double a, double b) => (f(b) - f(a)) / (b - a);
        private static double D(Func<double, double> f, double x) => Calculus.Derivative(f, x, 1e-5);

        private static Section S(string title, string[] skills, string idea, string example, Question[] practice, params Question[] pool) =>
            new Section(title, skills, idea, example, practice, pool);

        private static Question[] P(params Question[] q) => q;
    }
}
