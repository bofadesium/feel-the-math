using System;
using FeelTheMath.Maths;

namespace FeelTheMath.Learning.Calc1
{
    /// <summary>
    /// Calculus 1 in eight units, from limits to applications of integrals: the usual first-semester (AP Calculus
    /// AB) sequence. Each unit is a run of sections (idea, worked example, practice), quizzes along the way, and a
    /// unit test that must be mastered to unlock the next unit. The course challenge is a typed final exam.
    /// Notation in the questions is the same as the answer syntax: x^2, sqrt(x), pi, e^x, ln(x), lim x->a.
    /// </summary>
    public static partial class Calc1Course
    {
        public const string Id = "calc1";

        private static Course _course;
        public static Course Course => _course ??= Build();

        public static Course Build() => new Course(Id, "Calculus 1", new[]
        {
            Unit1(), Unit2(), Unit3(), Unit4(), Unit5(), Unit6(), Unit7(), Unit8(),
        });

        // ------------------------------------------------------------------ helpers for answer checks

        /// <summary>Two-sided limit estimate: average of values just left and right of a.</summary>
        private static double Lim(Func<double, double> f, double a) => (f(a - 1e-6) + f(a + 1e-6)) / 2;
        private static double LimInf(Func<double, double> f) => f(1e7);
        private static double D(Func<double, double> f, double x) => Calculus.Derivative(f, x, 1e-5);
        private static double Int(Func<double, double> f, double a, double b) => Calculus.Integrate(f, a, b, 4000);
        private static Func<double, double> Deriv(Func<double, double> f) => x => Calculus.Derivative(f, x, 1e-5);

        private static Section S(string title, string[] skills, string idea, string example, Question[] practice, params Question[] pool) =>
            new Section(title, skills, idea, example, practice, pool);

        private static Question[] P(params Question[] q) => q;
    }
}
