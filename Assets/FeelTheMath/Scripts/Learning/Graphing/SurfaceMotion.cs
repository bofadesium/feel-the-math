using System;

namespace FeelTheMath.Learning.Graphing
{
    /// <summary>
    /// Moving on a surface z = f(x, y), in math units: walking on it (Graph world) and a ball rolling down it.
    /// Pure C# so the numbers can be tested without Unity.
    /// </summary>
    public static class SurfaceMotion
    {
        /// <summary>Slopes along x and along y (the gradient), by central differences. NaN where f has no value.</summary>
        public static (double gx, double gy) Gradient(Func<double, double, double> f, double x, double y)
        {
            const double h = 1e-4;
            return ((f(x + h, y) - f(x - h, y)) / (2 * h), (f(x, y + h) - f(x, y - h)) / (2 * h));
        }

        /// <summary>True where you can stand: inside the box on all three axes and f has a real value.</summary>
        public static bool Walkable(Func<double, double, double> f, double x, double y, double range)
        {
            if (Math.Abs(x) > range || Math.Abs(y) > range) return false;
            double z = f(x, y);
            return !double.IsNaN(z) && !double.IsInfinity(z) && Math.Abs(z) <= range;
        }

        /// <summary>Steepest slope you can walk up or down; past it the ground is a wall.</summary>
        public const double MaxWalkSlope = 3.0;

        /// <summary>
        /// One walking step. (dirX, dirY) is the direction you push, length 0 to 1. <paramref name="speed"/> is the
        /// speed along the ground itself, so climbing a steep part covers less floor: up and down never get faster
        /// than walking. Returns false (and stays put) at an edge, a gap or a wall; if you already stand on a wall, you
        /// can step off it.
        /// </summary>
        public static bool Walk(Func<double, double, double> f, ref double x, ref double y, double dirX, double dirY,
            double speed, double dt, double range)
        {
            double push = Math.Sqrt(dirX * dirX + dirY * dirY);
            if (push < 1e-6 || dt <= 0) return false;
            double ux = dirX / push, uy = dirY / push;
            var (gx, gy) = Gradient(f, x, y);
            double slope = gx * ux + gy * uy;   // rise per unit of floor in the direction you walk
            if (double.IsNaN(slope)) return false;
            double floor = Math.Min(push, 1) * speed * dt / Math.Sqrt(1 + slope * slope);
            double nx = x + ux * floor, ny = y + uy * floor;
            if (!Walkable(f, nx, ny, range)) return false;
            (gx, gy) = Gradient(f, nx, ny);
            double ahead = Math.Abs(gx * ux + gy * uy);
            if (double.IsNaN(ahead) || ahead > MaxWalkSlope && ahead > Math.Abs(slope) - 1e-6) return false;   // a wall that doesn't get less steep
            x = nx; y = ny;
            return true;
        }
    }

    /// <summary>
    /// A ball rolling on z = f(x, y) under gravity, slowed by friction. Its floor acceleration is
    /// -g * gradient / (1 + |gradient|^2): straight downhill, strongest on a 45 degree slope's worth of steepness,
    /// zero on flat ground. So the path it takes shows "downhill" is the opposite of the gradient.
    /// </summary>
    public sealed class RollingBall
    {
        public double X, Y, Vx, Vy;
        /// <summary>Stopped: settled in a dip, left the box, or reached a gap.</summary>
        public bool Stopped { get; private set; }
        public double Time { get; private set; }

        public readonly double Gravity, Friction, Range;
        private const double SubStep = 1.0 / 240, MaxTime = 40;

        public RollingBall(double x, double y, double range, double gravity = 4.0, double friction = 0.5)
        {
            X = x; Y = y; Range = range; Gravity = gravity; Friction = friction;
        }

        public double Speed => Math.Sqrt(Vx * Vx + Vy * Vy);

        /// <summary>Advances the ball by dt seconds (in small fixed substeps so it is the same at any frame rate).</summary>
        public void Step(Func<double, double, double> f, double dt)
        {
            while (dt > 1e-9 && !Stopped)
            {
                double h = Math.Min(dt, SubStep);
                dt -= h;
                Time += h;
                var (gx, gy) = SurfaceMotion.Gradient(f, X, Y);
                if (double.IsNaN(gx) || double.IsNaN(gy)) { Stopped = true; return; }
                double k = -Gravity / (1 + gx * gx + gy * gy);
                Vx += (k * gx - Friction * Vx) * h;
                Vy += (k * gy - Friction * Vy) * h;
                double nx = X + Vx * h, ny = Y + Vy * h;
                if (!SurfaceMotion.Walkable(f, nx, ny, Range)) { Stopped = true; return; }
                X = nx; Y = ny;
                bool settled = Speed < 0.02 && Math.Sqrt(gx * gx + gy * gy) < 0.02;
                if (settled || Time > MaxTime) { Stopped = true; return; }
            }
        }
    }
}
