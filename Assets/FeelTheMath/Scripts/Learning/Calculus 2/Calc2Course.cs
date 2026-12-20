using System;
using FeelTheMath.Maths;

namespace FeelTheMath.Learning.Calc2
{
    /// <summary>
    /// Calculus 2 in six units, from a review of integrals to infinite series: the usual second-semester (AP
    /// Calculus BC) sequence. It is built the same way as Calculus 1: each unit is a run of sections (idea, worked
    /// example, practice), quizzes along the way, and a unit test that must be mastered to unlock the next unit.
    /// The course challenge is a typed final exam. The plan is in LESSON_PLAN.md next to this file.
    /// Notation in the questions is the same as the answer syntax: x^2, sqrt(x), pi, e^x, ln(x), arctan(x).
    /// </summary>
    public static partial class Calc2Course
    {
        public const string Id = "calc2";

        private static Course _course;
        public static Course Course => _course ??= Build();

        public static Course Build() => new Course(Id, "Calculus 2", new[]
        {
            Unit1(), Unit2(), Unit3(), Unit4(), Unit5(), Unit6(),
        });

        // ------------------------------------------------------------------ helpers for answer checks

        private static double Int(Func<double, double> f, double a, double b) => Calculus.Integrate(f, a, b, 4000);
        private static Func<double, double> Deriv(Func<double, double> f) => x => Calculus.Derivative(f, x, 1e-5);
        private static double Riemann(Func<double, double> f, double a, double b, int n, RiemannRule rule) => Calculus.RiemannSum(f, a, b, n, rule);

        /// <summary>Euler's method: n steps of size h from (x0, y0).</summary>
        private static double Euler(Func<double, double, double> f, double x0, double y0, double h, int n)
        {
            double x = x0, y = y0;
            for (int i = 0; i < n; i++) { y += h * f(x, y); x += h; }
            return y;
        }

        /// <summary>The solution of dy/dx = f(x, y), y(x0) = y0, at x, by RK4: checks a solved differential equation.</summary>
        private static double Solve(Func<double, double, double> f, double x0, double y0, double x)
        {
            const int n = 2000;
            double h = (x - x0) / n, xi = x0, y = y0;
            for (int i = 0; i < n; i++)
            {
                double k1 = f(xi, y), k2 = f(xi + h / 2, y + h * k1 / 2), k3 = f(xi + h / 2, y + h * k2 / 2), k4 = f(xi + h, y + h * k3);
                y += h * (k1 + 2 * k2 + 2 * k3 + k4) / 6;
                xi += h;
            }
            return y;
        }

        /// <summary>A partial sum: term(n) for n = from..to.</summary>
        private static double Sum(Func<int, double> term, int from, int to)
        {
            double s = 0;
            for (int n = to; n >= from; n--) s += term(n);   // small terms first, for accuracy
            return s;
        }

        private static double Factorial(int n) { double f = 1; for (int i = 2; i <= n; i++) f *= i; return f; }

        private static Section S(string title, string[] skills, string idea, string example, Question[] practice, params Question[] pool) =>
            new Section(title, skills, idea, example, practice, pool);

        private static Question[] P(params Question[] q) => q;
    }
}
