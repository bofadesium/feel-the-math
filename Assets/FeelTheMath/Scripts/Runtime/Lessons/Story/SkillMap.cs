using FeelTheMath.Core;
using FeelTheMath.Learning.Story;
using FeelTheMath.Lessons.RealWorld;
using UnityEngine;

namespace FeelTheMath.Lessons.Story
{
    /// <summary>The learner's levels in a topic: as bars on the board, and as towers of five blocks on the bench below it.</summary>
    internal sealed class SkillMap
    {
        private const float GrowSeconds = 0.7f;
        private readonly Transform _new;
        private readonly Vector3 _size;
        private float _time;

        private static Color ColorOf(int level, int goal) => level >= goal ? Palette.Area : level >= 2 ? Palette.Highlight : Palette.Slope;

        /// <summary>Five boxes in a row, filled up to the level.</summary>
        public static void Bar(Transform parent, float x, float y, float width, float tall, int level, int goal)
        {
            float step = width / TutorSkill.Top;
            for (int i = 0; i < TutorSkill.Top; i++)
                Draw.Shape(PrimitiveType.Quad, parent, new Vector3(x + (i + 0.5f) * step, y, -0.006f), new Vector3(step - 0.008f, tall, 1), Draw.Palette.Unlit(i < level ? ColorOf(level, goal) : Palette.Grid));
        }

        /// <summary>One line, cut off where the space ends.</summary>
        public static string Short(string text, float width, float height)
        {
            if (Draw.LineWidth(text, height) <= width) return text;
            while (text.Length > 1 && Draw.LineWidth(text + "...", height) > width) text = text.Substring(0, text.Length - 1);
            return text.TrimEnd(' ', ',', ':') + "...";
        }

        /// <param name="raised">A skill that has just gone up, or -1: its new block grows.</param>
        public SkillMap(LessonContext ctx, TutorRecord record, int raised = -1)
        {
            var bench = Scene.Bench(ctx);
            int n = record.Skills.Count;
            float pitch = Mathf.Min(0.24f, 1.3f / n), wide = pitch * 0.62f;
            const float block = 0.03f, gap = 0.006f;
            for (int i = 0; i < n; i++)
            {
                float x = (i - (n - 1) / 2f) * pitch;
                int level = record.Skills[i].Level;
                Draw.Shape(PrimitiveType.Cylinder, bench, new Vector3(x, 0.004f, 0), new Vector3(wide * 1.35f, 0.004f, wide * 1.35f), ctx.Palette.Lit(i == record.Focus ? Palette.Highlight : Palette.Grid));
                for (int k = 0; k < level; k++)
                {
                    var size = new Vector3(wide, block, wide);
                    var at = Draw.Shape(PrimitiveType.Cube, bench, new Vector3(x, 0.01f + block / 2 + k * (block + gap), 0), size, ctx.Palette.Lit(ColorOf(level, record.Goal))).transform;
                    if (i != raised || k != level - 1) continue;
                    _new = at;
                    _size = size;
                    at.localScale = Vector3.zero;
                }
            }
        }

        public void Tick(float dt)
        {
            if (_new == null || _time >= GrowSeconds) return;
            _time += dt;
            float t = Mathf.Clamp01(_time / GrowSeconds);
            _new.localScale = _size * (Mathf.SmoothStep(0, 1, Mathf.Min(1, t * 1.6f)) * (1 + 0.5f * Mathf.Sin(t * Mathf.PI)));
        }
    }
}
