using System;

namespace FeelTheMath.Learning.Phone
{
    /// <summary>Which way a phone's camera looks, and how wide: degrees. Yaw is to the right, pitch is down, Fov is the vertical field of view.</summary>
    public readonly struct PhoneLook
    {
        public readonly double Yaw, Pitch, Fov;
        public PhoneLook(double yaw, double pitch, double fov) { Yaw = yaw; Pitch = pitch; Fov = fov; }
    }

    /// <summary>The part of the picture that is free of buttons and rounded corners, in fractions of its width and height from the bottom left.</summary>
    public readonly struct PhoneFrame
    {
        public readonly double Left, Bottom, Right, Top;
        public PhoneFrame(double left, double bottom, double right, double top) { Left = left; Bottom = bottom; Right = right; Top = top; }
        public static readonly PhoneFrame Whole = new PhoneFrame(0, 0, 1, 1);
    }

    /// <summary>
    /// In a headset you turn your head to what you want to see. On a phone the camera does that by itself: it looks where the
    /// lesson is and makes it as large as the picture allows. All the learner's fingers do is counted here, too.
    /// </summary>
    public static class PhoneFraming
    {
        private const double Deg = Math.PI / 180;

        /// <summary>A direction from the eyes as the camera sees it: how far right and up in the picture, as tangents. False behind the camera.</summary>
        public static bool Project(PhoneLook look, double x, double y, double z, out double right, out double up)
        {
            double sy = Math.Sin(look.Yaw * Deg), cy = Math.Cos(look.Yaw * Deg), sp = Math.Sin(look.Pitch * Deg), cp = Math.Cos(look.Pitch * Deg);
            double side = x * cy - z * sy, ahead = x * sy + z * cy;
            double depth = ahead * cp - y * sp;
            double height = ahead * sp + y * cp;
            right = up = 0;
            if (depth <= 1e-6) return false;
            right = side / depth;
            up = height / depth;
            return true;
        }

        /// <summary>
        /// Fits a rectangle into the free part of the picture. The rectangle stands one metre in front of the eyes, square to
        /// "straight ahead": the board and everything in front of it, as they cover each other from here.
        /// </summary>
        /// <param name="aspect">The picture's width over its height.</param>
        /// <param name="minFov">No closer than this: a single button should not fill the screen.</param>
        /// <param name="maxFov">No wider than this, even if some of it is cut off: everything gets tiny and stretched.</param>
        public static PhoneLook Fit(double left, double bottom, double right, double top, double aspect, PhoneFrame free, double minFov, double maxFov)
        {
            double yaw = Math.Atan((left + right) / 2) / Deg, pitch = -Math.Atan((bottom + top) / 2 * Math.Cos(yaw * Deg)) / Deg, tan = 0.5;
            double wide = Math.Max(0.05, free.Right - free.Left) * 2, tall = Math.Max(0.05, free.Top - free.Bottom) * 2;
            double min = Math.Tan(minFov / 2 * Deg), max = Math.Tan(maxFov / 2 * Deg);
            for (int i = 0; i < 24; i++)
            {
                var look = new PhoneLook(yaw, pitch, 0);
                double x0 = double.MaxValue, x1 = double.MinValue, y0 = double.MaxValue, y1 = double.MinValue;
                for (int c = 0; c < 4; c++)
                {
                    if (!Project(look, c % 2 == 0 ? left : right, c < 2 ? bottom : top, 1, out double x, out double y)) continue;
                    x0 = Math.Min(x0, x); x1 = Math.Max(x1, x); y0 = Math.Min(y0, y); y1 = Math.Max(y1, y);
                }
                if (x1 < x0) break;
                tan = Math.Max(min, Math.Min(max, Math.Max((x1 - x0) / (wide * aspect), (y1 - y0) / tall)));
                // The middle of the rectangle belongs in the middle of the free part.
                double offX = (x0 + x1) / 2 - (free.Left + free.Right - 1) * tan * aspect, offY = (y0 + y1) / 2 - (free.Bottom + free.Top - 1) * tan;
                yaw += Math.Atan(offX) / Deg * 0.9;
                pitch -= Math.Atan(offY) / Deg * 0.9;
                pitch = Math.Max(-80, Math.Min(80, pitch));
                if (Math.Abs(offX) + Math.Abs(offY) < 1e-5) break;
            }
            return new PhoneLook(yaw, pitch, 2 * Math.Atan(tan) / Deg);
        }

        /// <summary>
        /// Fingers move the picture: what was under them stays under them. Positions are fractions of the picture from its
        /// bottom left; <paramref name="spread"/> is how much further apart two fingers are than before (1 = no pinch).
        /// </summary>
        public static PhoneLook Drag(PhoneLook look, double fromX, double fromY, double toX, double toY, double spread, double aspect, double minFov, double maxFov)
        {
            double before = Math.Tan(look.Fov / 2 * Deg);
            double after = Math.Max(Math.Tan(minFov / 2 * Deg), Math.Min(Math.Tan(maxFov / 2 * Deg), before / Math.Max(0.1, spread)));
            double yaw = look.Yaw + (Math.Atan((2 * fromX - 1) * before * aspect) - Math.Atan((2 * toX - 1) * after * aspect)) / Deg;
            double pitch = look.Pitch - (Math.Atan((2 * fromY - 1) * before) - Math.Atan((2 * toY - 1) * after)) / Deg;
            yaw -= 360 * Math.Floor((yaw + 180) / 360);
            return new PhoneLook(yaw, Math.Max(-80, Math.Min(80, pitch)), 2 * Math.Atan(after) / Deg);
        }
    }
}
