using UnityEngine;

namespace SunnyBackyard
{
    /// <summary>
    /// Pure progress math shared by the game and EditMode tests. The internal value is an exact
    /// integer count; display rounding happens only when the text is built.
    /// </summary>
    public static class ProgressCalculator
    {
        public const int Total = 15;

        public static float Normalized(int correct)
        {
            return Total <= 0 ? 0f : Mathf.Clamp01(correct / (float)Total);
        }

        public static string Percent(int correct)
        {
            var clamped = Mathf.Clamp(correct, 0, Total);
            if (clamped == 0) return "0%";
            if (clamped == Total) return "100%";
            return $"{clamped * 100f / Total:0.0}%";
        }

        public static string CountText(int correct)
        {
            return $"{Mathf.Clamp(correct, 0, Total)}/{Total} sorted";
        }

        public static float BarWidth(float normalized, float maxWidth)
        {
            return Mathf.Clamp01(normalized) * maxWidth;
        }
    }
}