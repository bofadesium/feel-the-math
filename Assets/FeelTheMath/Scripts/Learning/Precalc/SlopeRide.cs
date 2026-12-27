using System;

namespace FeelTheMath.Learning.Precalc
{
    /// <summary>
    /// The numbers behind riding a slope in VR: how long the track is, how fast the car goes, and where it is at
    /// time t. Pure C# so it can be tested without Unity.
    ///
    /// Comfort rules: the car speeds up gently for <see cref="EaseTime"/> seconds, cruises at a steady speed (steady
    /// motion is far easier on the stomach than changing speed), then slows down gently. Steeper slopes cruise
    /// faster, like a ball rolling down them, but never above <see cref="MaxSpeed"/>.
    /// </summary>
    public static class SlopeRide
    {
        /// <summary>Length of the track along the slope, in metres.</summary>
        public const double TrackLength = 6;
        /// <summary>Seconds spent speeding up at the start, and again slowing down at the end.</summary>
        public const double EaseTime = 1.0;
        /// <summary>
        /// Top speed along the track, in metres per second. Comfort research puts the onset of sickness near
        /// 1 to 1.5 m/s of steady forward motion without help; the level car, steady horizon and tunnel let us go a
        /// little faster, so steep slopes still feel faster than gentle ones.
        /// </summary>
        public const double MaxSpeed = 2.0;

        /// <summary>A vertical line (run 0) has no slope, so there is nothing to ride.</summary>
        public static bool CanRide(int run) => run != 0;

        /// <summary>How far the track tilts from flat, in radians (0 for flat, near pi/2 for very steep).</summary>
        public static double Angle(double slope) => Math.Atan(Math.Abs(slope));

        /// <summary>Steady speed along the track: 0 when flat, faster when steeper (scaled like gravity along a ramp).</summary>
        public static double CruiseSpeed(double slope) =>
            slope == 0 ? 0 : Math.Min(MaxSpeed, 0.8 + 1.2 * Math.Sin(Angle(slope)));

        /// <summary>Horizontal distance the ride covers (the run), in metres.</summary>
        public static double Run(double slope) => TrackLength * Math.Cos(Angle(slope));

        /// <summary>Height the ride drops (the size of the rise), in metres.</summary>
        public static double Drop(double slope) => TrackLength * Math.Sin(Angle(slope));

        /// <summary>Seconds from start to stop, or 0 when flat (the car never moves).</summary>
        public static double Duration(double slope)
        {
            double v = CruiseSpeed(slope);
            return v == 0 ? 0 : TrackLength / v + EaseTime;
        }

        /// <summary>
        /// Distance along the track after <paramref name="t"/> seconds. Speed rises in a straight line from 0 to the
        /// cruise speed over <see cref="EaseTime"/>, holds, then falls back to 0, ending exactly at the track's end.
        /// </summary>
        public static double Distance(double slope, double t)
        {
            double v = CruiseSpeed(slope), total = Duration(slope);
            if (v == 0 || t <= 0) return 0;
            if (t >= total) return TrackLength;
            if (t < EaseTime) return 0.5 * v * t * t / EaseTime;
            if (t > total - EaseTime)
            {
                double left = total - t;
                return TrackLength - 0.5 * v * left * left / EaseTime;
            }
            return 0.5 * v * EaseTime + v * (t - EaseTime);
        }

        /// <summary>Speed along the track after <paramref name="t"/> seconds, in metres per second.</summary>
        public static double Speed(double slope, double t)
        {
            double v = CruiseSpeed(slope), total = Duration(slope);
            if (v == 0 || t <= 0 || t >= total) return 0;
            if (t < EaseTime) return v * t / EaseTime;
            if (t > total - EaseTime) return v * (total - t) / EaseTime;
            return v;
        }
    }
}
