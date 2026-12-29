using System;
using System.Linq;

namespace FeelTheMath.Learning.Statistics
{
    /// <summary>
    /// Statistics in six units: describing data, two variables, probability, random variables, samples, and tests. Part of
    /// story mode. Where a question needs a table of the normal curve, it gives the value.
    /// </summary>
    public static partial class StatisticsCourse
    {
        public const string Id = "stats";

        private static Course _course;
        public static Course Course => _course ??= Build();

        public static Course Build() => new Course(Id, "Statistics", new[] { Unit1(), Unit2(), Unit3(), Unit4(), Unit5(), Unit6() });

        // ------------------------------------------------------------------ helpers for answer checks

        /// <summary>The standard deviation of a sample (divides by n - 1), or of a whole population (divides by n).</summary>
        private static double Sd(bool sample, params double[] x)
        {
            double mean = x.Average();
            return Math.Sqrt(x.Sum(v => (v - mean) * (v - mean)) / (sample ? x.Length - 1 : x.Length));
        }

        /// <summary>The share of a normal curve left of z, from the series for the error function.</summary>
        private static double Below(double z)
        {
            double sum = z, term = z;
            for (int k = 1; k < 200; k++) sum += term *= z * z / (2 * k + 1);
            return 0.5 + sum * Math.Exp(-z * z / 2) / Math.Sqrt(2 * Math.PI);
        }

        /// <summary>n choose k.</summary>
        private static double Ways(int n, int k) => k == 0 ? 1 : Ways(n - 1, k - 1) * n / k;
        private static double Binomial(int n, int k, double p) => Ways(n, k) * Math.Pow(p, k) * Math.Pow(1 - p, n - k);
        /// <summary>The standard error of a proportion.</summary>
        private static double Se(double p, double n) => Math.Sqrt(p * (1 - p) / n);
    }
}
