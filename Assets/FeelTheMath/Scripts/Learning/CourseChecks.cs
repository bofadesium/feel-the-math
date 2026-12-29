using System;
using System.Linq;
using FeelTheMath.Maths;

namespace FeelTheMath.Learning
{
    /// <summary>
    /// Small numeric tools with which a course checks its own answers: vectors, determinants, slopes, integrals and
    /// solutions of differential equations, all worked out by brute force and not by the formula that the question teaches.
    /// </summary>
    internal static class CourseChecks
    {
        // ------------------------------------------------------------------ vectors and matrices

        public static double[] V(params double[] numbers) => numbers;
        public static double Dot(double[] a, double[] b) => a.Zip(b, (p, q) => p * q).Sum();
        public static double Length(params double[] a) => Math.Sqrt(Dot(a, a));
        public static double[] Cross(double[] a, double[] b) => V(a[1] * b[2] - a[2] * b[1], a[2] * b[0] - a[0] * b[2], a[0] * b[1] - a[1] * b[0]);

        /// <summary>A matrix times a vector; the matrix is given by its rows.</summary>
        public static double[] Times(double[][] rows, double[] x) => rows.Select(r => Dot(r, x)).ToArray();
        public static double[][] Times(double[][] a, double[][] b) =>
            a.Select(r => b[0].Select((_, j) => r.Select((v, k) => v * b[k][j]).Sum()).ToArray()).ToArray();
        public static double[][] Rows(params double[][] rows) => rows;

        /// <summary>The determinant, by elimination.</summary>
        public static double Det(params double[][] rows)
        {
            var (_, det, _) = Eliminate(rows);
            return det;
        }

        /// <summary>The number of pivots.</summary>
        public static int Rank(params double[][] rows) => Eliminate(rows).rank;

        /// <summary>The one solution of a square system.</summary>
        public static double[] Solve(double[][] rows, double[] right)
        {
            var (reduced, _, _) = Eliminate(rows.Select((r, i) => r.Concat(V(right[i])).ToArray()).ToArray(), rows.Length);
            return reduced.Select(r => r[r.Length - 1]).ToArray();
        }

        private static (double[][] reduced, double det, int rank) Eliminate(double[][] rows, int columns = -1)
        {
            var m = rows.Select(r => (double[])r.Clone()).ToArray();
            if (columns < 0) columns = m[0].Length;
            double det = 1;
            int rank = 0;
            for (int c = 0; c < columns && rank < m.Length; c++)
            {
                int best = Enumerable.Range(rank, m.Length - rank).OrderByDescending(i => Math.Abs(m[i][c])).First();
                if (Math.Abs(m[best][c]) < 1e-9) { det = 0; continue; }
                if (best != rank) { (m[best], m[rank]) = (m[rank], m[best]); det = -det; }
                double pivot = m[rank][c];
                det *= pivot;
                m[rank] = m[rank].Select(v => v / pivot).ToArray();
                for (int i = 0; i < m.Length; i++)
                {
                    if (i == rank) continue;
                    double f = m[i][c];
                    m[i] = m[i].Select((v, j) => v - f * m[rank][j]).ToArray();
                }
                rank++;
            }
            return (m, rank < m.Length ? 0 : det, rank);
        }

        /// <summary>The eigenvalue with the larger size, by stretching a vector again and again.</summary>
        public static double LargestEigenvalue(params double[][] rows)
        {
            var x = Enumerable.Range(0, rows.Length).Select(i => 1 + 0.37 * i).ToArray();
            double size = 0;
            for (int k = 0; k < 500; k++)
            {
                var y = Times(rows, x);
                size = Dot(x, y) / Dot(x, x);
                double length = Length(y);
                x = y.Select(v => v / length).ToArray();
            }
            return size;
        }

        /// <summary>The largest factor by which a matrix with two columns stretches a vector, by trying all directions.</summary>
        public static double LargestStretch(params double[][] rows) => Highest(a => Length(Times(rows, V(Math.Cos(a), Math.Sin(a)))), 0, Math.PI);

        /// <summary>The x that brings a matrix times x closest to a goal, found by walking downhill.</summary>
        public static double[] Nearest(double[][] rows, double[] right)
        {
            var x = new double[rows[0].Length];
            double step = 1 / rows.Sum(r => Dot(r, r));
            for (int k = 0; k < 20000; k++)
            {
                var error = Times(rows, x).Zip(right, (a, b) => a - b).ToArray();
                x = x.Select((v, j) => v - step * rows.Select((r, i) => r[j] * error[i]).Sum()).ToArray();
            }
            return x;
        }

        /// <summary>Slope and height at 0 of the line y = mx + c that fits points best.</summary>
        public static double[] BestLine(params (double x, double y)[] points) =>
            Nearest(points.Select(p => V(p.x, 1)).ToArray(), points.Select(p => p.y).ToArray());

        // ------------------------------------------------------------------ calculus

        public static double D(Func<double, double> f, double x) => Calculus.Derivative(f, x, 1e-5);
        public static double Dx(Func<double, double, double> f, double x, double y) => D(u => f(u, y), x);
        public static double Dy(Func<double, double, double> f, double x, double y) => D(u => f(x, u), y);
        public static double Second(Func<double, double> f, double x) => (f(x + 1e-4) - 2 * f(x) + f(x - 1e-4)) / 1e-8;

        public static double Integral(Func<double, double> f, double a, double b, int n = 2000) => Calculus.Integrate(f, a, b, n);
        /// <summary>f(x, y) over x from a to b and, for each x, y between two limits.</summary>
        public static double Integral(Func<double, double, double> f, double a, double b, Func<double, double> from, Func<double, double> to) =>
            Integral(x => Integral(y => f(x, y), from(x), to(x), 200), a, b, 200);
        public static double Integral(Func<double, double, double> f, double a, double b, double from, double to) => Integral(f, a, b, _ => from, _ => to);

        /// <summary>The largest value of f between a and b.</summary>
        public static double Highest(Func<double, double> f, double a, double b) => Enumerable.Range(0, 20001).Max(i => f(a + (b - a) * i / 20000));
        public static double Lowest(Func<double, double> f, double a, double b) => -Highest(x => -f(x), a, b);
        /// <summary>Where f is largest between a and b.</summary>
        public static double WhereHighest(Func<double, double> f, double a, double b) =>
            Enumerable.Range(0, 20001).Select(i => a + (b - a) * i / 20000).OrderByDescending(f).First();

        /// <summary>y(end) for y' = f(t, y) with y(start) = y0, in many small steps.</summary>
        public static double Follow(Func<double, double, double> f, double y0, double start, double end) =>
            Follow((t, y) => V(f(t, y[0])), V(y0), start, end)[0];

        public static double[] Follow(Func<double, double[], double[]> f, double[] y0, double start, double end, int steps = 4000)
        {
            double h = (end - start) / steps, t = start;
            var y = y0;
            double[] Move(double[] from, double[] k, double by) => from.Select((v, i) => v + by * k[i]).ToArray();
            for (int s = 0; s < steps; s++, t += h)
            {
                var k1 = f(t, y);
                var k2 = f(t + h / 2, Move(y, k1, h / 2));
                var k3 = f(t + h / 2, Move(y, k2, h / 2));
                var k4 = f(t + h, Move(y, k3, h));
                y = y.Select((v, i) => v + h / 6 * (k1[i] + 2 * k2[i] + 2 * k3[i] + k4[i])).ToArray();
            }
            return y;
        }

        /// <summary>The Laplace transform of f at s, added up as far as it matters.</summary>
        public static double Laplace(Func<double, double> f, double s) => Integral(t => Math.Exp(-s * t) * f(t), 0, 60, 60000);
    }
}
