using System;
using System.Collections.Generic;

namespace FeelTheMath.Maths
{
    /// <summary>Which point of each block sets its height in a Riemann sum.</summary>
    public enum RiemannRule { Left, Midpoint, Right }

    /// <summary>
    /// Plain numerical calculus with no Unity dependency, so lessons and tests share one source of truth.
    /// </summary>
    public static class Calculus
    {
        /// <summary>Central-difference derivative f'(x).</summary>
        public static double Derivative(Func<double, double> f, double x, double h = 1e-4)
        {
            if (f == null) throw new ArgumentNullException(nameof(f));
            return (f(x + h) - f(x - h)) / (2.0 * h);
        }

        /// <summary>Total area of n blocks of equal width under f on [a, b] (signed).</summary>
        public static double RiemannSum(Func<double, double> f, double a, double b, int n, RiemannRule rule = RiemannRule.Midpoint)
        {
            if (f == null) throw new ArgumentNullException(nameof(f));
            if (n <= 0) throw new ArgumentOutOfRangeException(nameof(n), "Need at least one block.");
            double dx = (b - a) / n;
            double sum = 0;
            for (int i = 0; i < n; i++) sum += f(BlockSampleX(a, dx, i, rule)) * dx;
            return sum;
        }

        /// <summary>The x where block i (of width dx starting at a) samples f.</summary>
        public static double BlockSampleX(double a, double dx, int i, RiemannRule rule)
        {
            switch (rule)
            {
                case RiemannRule.Left: return a + i * dx;
                case RiemannRule.Right: return a + (i + 1) * dx;
                default: return a + (i + 0.5) * dx;
            }
        }

        /// <summary>Composite Simpson's rule; n is rounded up to an even number.</summary>
        public static double Integrate(Func<double, double> f, double a, double b, int n = 2000)
        {
            if (f == null) throw new ArgumentNullException(nameof(f));
            if (n < 2) n = 2;
            if (n % 2 == 1) n++;
            double h = (b - a) / n;
            double sum = f(a) + f(b);
            for (int i = 1; i < n; i++) sum += f(a + i * h) * (i % 2 == 1 ? 4 : 2);
            return sum * h / 3.0;
        }

        /// <summary>Volume of the solid made by spinning y = r(x) a full turn around the x axis (disk method).</summary>
        public static double VolumeOfRevolution(Func<double, double> r, double a, double b, int n = 2000)
        {
            if (r == null) throw new ArgumentNullException(nameof(r));
            return Math.PI * Integrate(x => r(x) * r(x), a, b, n);
        }

        /// <summary>Volume swept after spinning by <paramref name="angleRadians"/> (a wedge of the full solid).</summary>
        public static double SweptVolume(Func<double, double> r, double a, double b, double angleRadians, int n = 2000)
        {
            double fraction = Clamp(angleRadians / (2.0 * Math.PI), 0.0, 1.0);
            return VolumeOfRevolution(r, a, b, n) * fraction;
        }

        /// <summary>
        /// Every x in [a, b] where f crosses zero: scans <paramref name="samples"/> intervals for a sign change
        /// and refines each by bisection. Used to grade "point where the slope is zero" questions.
        /// </summary>
        public static List<double> FindRoots(Func<double, double> f, double a, double b, int samples = 400, double tolerance = 1e-9)
        {
            var roots = new List<double>();
            double dx = (b - a) / samples;
            double x0 = a, f0 = f(a);
            for (int i = 1; i <= samples; i++)
            {
                double x1 = a + i * dx, f1 = f(x1);
                if (f0 == 0) roots.Add(x0);
                else if (f0 * f1 < 0)
                {
                    double lo = x0, hi = x1, flo = f0;
                    while (hi - lo > tolerance)
                    {
                        double mid = 0.5 * (lo + hi), fm = f(mid);
                        if (flo * fm <= 0) hi = mid; else { lo = mid; flo = fm; }
                    }
                    roots.Add(0.5 * (lo + hi));
                }
                x0 = x1; f0 = f1;
            }
            if (f0 == 0) roots.Add(x0);
            return roots;
        }
        public static double Clamp(double v, double lo, double hi) => v < lo ? lo : (v > hi ? hi : v);
    }

    /// <summary>
    /// Estimates the slope of a value over time from noisy samples (least squares over a sliding time window).
    /// Used to turn the walker's position into a speed: the slope of the position graph.
    /// </summary>
    public sealed class SlopeEstimator
    {
        private readonly Queue<(double t, double v)> _samples = new Queue<(double t, double v)>();
        private readonly double _window;

        public SlopeEstimator(double windowSeconds)
        {
            if (windowSeconds <= 0) throw new ArgumentOutOfRangeException(nameof(windowSeconds));
            _window = windowSeconds;
        }

        public int Count => _samples.Count;

        public void Add(double t, double value)
        {
            _samples.Enqueue((t, value));
            while (_samples.Count > 2 && t - _samples.Peek().t > _window) _samples.Dequeue();
        }

        public void Clear() => _samples.Clear();

        /// <summary>Best-fit slope dv/dt over the window, or 0 with fewer than two distinct times.</summary>
        public double Slope
        {
            get
            {
                int n = _samples.Count;
                if (n < 2) return 0;
                double st = 0, sv = 0;
                foreach (var s in _samples) { st += s.t; sv += s.v; }
                double mt = st / n, mv = sv / n;
                double num = 0, den = 0;
                foreach (var s in _samples)
                {
                    double dt = s.t - mt;
                    num += dt * (s.v - mv);
                    den += dt * dt;
                }
                return den < 1e-12 ? 0 : num / den;
            }
        }
    }

    /// <summary>Tracks how much of an interval a learner has explored, in equal bins.</summary>
    public sealed class CoverageTracker
    {
        private readonly bool[] _bins;
        private readonly double _a, _b;

        public CoverageTracker(double a, double b, int bins)
        {
            if (bins <= 0) throw new ArgumentOutOfRangeException(nameof(bins));
            _a = a; _b = b; _bins = new bool[bins];
        }

        public void Visit(double x)
        {
            if (x < _a || x > _b) return;
            int i = (int)((x - _a) / (_b - _a) * _bins.Length);
            if (i == _bins.Length) i--;
            _bins[i] = true;
        }

        public double Fraction
        {
            get
            {
                int c = 0;
                foreach (var b in _bins) if (b) c++;
                return (double)c / _bins.Length;
            }
        }
    }
}
