using System;
using System.Collections.Generic;

namespace FeelTheMath.Maths
{
    /// <summary>
    /// Turns a walker's noisy position into velocity and acceleration: the best parabola through the last moments. Both
    /// belong to the middle of that stretch of time (<see cref="Time"/>), where they are most accurate.
    /// </summary>
    public sealed class MotionEstimator
    {
        private readonly Queue<(double t, double x)> _samples = new Queue<(double t, double x)>();
        private readonly double _window;

        public MotionEstimator(double windowSeconds)
        {
            if (windowSeconds <= 0) throw new ArgumentOutOfRangeException(nameof(windowSeconds));
            _window = windowSeconds;
        }

        public double Time { get; private set; }
        public double Position { get; private set; }
        public double Velocity { get; private set; }
        public double Acceleration { get; private set; }
        /// <summary>False until the samples cover most of the window; the numbers jump about before that.</summary>
        public bool Ready { get; private set; }

        public void Clear()
        {
            _samples.Clear();
            Time = Position = Velocity = Acceleration = 0;
            Ready = false;
        }

        public void Add(double t, double x)
        {
            _samples.Enqueue((t, x));
            while (_samples.Count > 3 && t - _samples.Peek().t > _window) _samples.Dequeue();
            double span = t - _samples.Peek().t;
            Ready = _samples.Count >= 5 && span >= _window * 0.8;
            Time = t - span / 2;
            Fit();
        }

        /// <summary>Least squares for x = p + v u + a u^2 / 2, with u measured from the middle of the window.</summary>
        private void Fit()
        {
            double n = _samples.Count, s1 = 0, s2 = 0, s3 = 0, s4 = 0, y0 = 0, y1 = 0, y2 = 0;
            foreach (var s in _samples)
            {
                double u = s.t - Time, uu = u * u;
                s1 += u; s2 += uu; s3 += uu * u; s4 += uu * uu;
                y0 += s.x; y1 += u * s.x; y2 += uu * s.x;
            }
            double det = n * (s2 * s4 - s3 * s3) - s1 * (s1 * s4 - s3 * s2) + s2 * (s1 * s3 - s2 * s2);
            if (n < 3 || Math.Abs(det) < 1e-12) { Position = y0 / n; return; }
            Position = (y0 * (s2 * s4 - s3 * s3) - s1 * (y1 * s4 - s3 * y2) + s2 * (y1 * s3 - s2 * y2)) / det;
            Velocity = (n * (y1 * s4 - y2 * s3) - y0 * (s1 * s4 - s3 * s2) + s2 * (s1 * y2 - y1 * s2)) / det;
            Acceleration = 2 * (n * (s2 * y2 - s3 * y1) - s1 * (s1 * y2 - y1 * s2) + y0 * (s1 * s3 - s2 * s2)) / det;
        }
    }

    /// <summary>A car that keeps its speed while the driver reacts, then brakes evenly to a stop. Metres and seconds.</summary>
    public readonly struct Braking
    {
        public readonly double Speed, Brakes, Reaction;
        public Braking(double speed, double brakes, double reaction) { Speed = speed; Brakes = brakes; Reaction = reaction; }

        public double StopTime => Reaction + Speed / Brakes;
        public double ReactionDistance => Speed * Reaction;
        /// <summary>v^2 / (2a): twice the speed needs four times the distance.</summary>
        public double BrakingDistance => Speed * Speed / (2 * Brakes);
        public double StopDistance => ReactionDistance + BrakingDistance;

        public double Velocity(double t) => t <= Reaction ? Speed : Math.Max(0, Speed - Brakes * (t - Reaction));

        public double Position(double t)
        {
            if (t <= Reaction) return Speed * t;
            double b = Math.Min(t, StopTime) - Reaction;
            return ReactionDistance + Speed * b - Brakes * b * b / 2;
        }

        /// <summary>When the car gets to x, or infinity when it stops before that.</summary>
        public double TimeAt(double x)
        {
            if (x <= ReactionDistance) return x / Speed;
            if (x > StopDistance) return double.PositiveInfinity;
            double u = x - ReactionDistance;
            return Reaction + (Speed - Math.Sqrt(Math.Max(0, Speed * Speed - 2 * Brakes * u))) / Brakes;
        }
    }

    /// <summary>A sheet of card with a square of side x cut from each corner, folded up into an open box. Centimetres.</summary>
    public readonly struct FoldedBox
    {
        public readonly double Length, Width;
        public FoldedBox(double length, double width) { Length = length; Width = width; }

        public double MaxCut => Math.Min(Length, Width) / 2;
        public double Volume(double x) => x * (Length - 2 * x) * (Width - 2 * x);
        /// <summary>dV/dx = 12x^2 - 4(L + W)x + LW.</summary>
        public double Slope(double x) => 12 * x * x - 4 * (Length + Width) * x + Length * Width;
        /// <summary>Where dV/dx = 0 and the sides can still be folded.</summary>
        public double BestCut => (Length + Width - Math.Sqrt(Length * Length - Length * Width + Width * Width)) / 6;
    }

    /// <summary>The same dose again and again, while the body halves what is left every <see cref="HalfLife"/> hours.</summary>
    public readonly struct Dosing
    {
        public readonly double Dose, Interval, HalfLife;
        public Dosing(double dose, double interval, double halfLife) { Dose = dose; Interval = interval; HalfLife = halfLife; }

        /// <summary>The part still there when the next dose comes: the ratio r of the geometric series.</summary>
        public double Kept => Math.Pow(0.5, Interval / HalfLife);
        /// <summary>Right after dose n (1, 2, ...): D + Dr + Dr^2 + ... + Dr^(n-1).</summary>
        public double Peak(int n) => Dose * (1 - Math.Pow(Kept, n)) / (1 - Kept);
        /// <summary>The sum of the whole series, D / (1 - r): where the peaks level off.</summary>
        public double HighestPeak => Dose / (1 - Kept);
        /// <summary>Just before a dose, once the peaks have levelled off.</summary>
        public double SteadyLow => HighestPeak * Kept;

        /// <summary>Amount left t hours after the first dose.</summary>
        public double Amount(double t)
        {
            if (t < 0) return 0;
            int n = (int)Math.Floor(t / Interval + 1e-9);
            return Peak(n + 1) * Math.Pow(0.5, (t - n * Interval) / HalfLife);
        }
    }
}
