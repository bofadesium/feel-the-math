using System;
using System.Linq;
using FeelTheMath.Core;
using FeelTheMath.Maths;
using UnityEngine;

namespace FeelTheMath.Lessons.Calc1
{
    /// <summary>The "check yourself" question that follows each activity of the first lesson.</summary>
    public static class CheckYourself
    {
        private static ChoiceQuizStep.Choice C(string text, bool correct, string feedback) => new ChoiceQuizStep.Choice(text, correct, feedback);

        /// <summary>After "Speed is a slope": read speed off the steepness of a position graph.</summary>
        public static LessonStep Speed() => new ChoiceQuizStep(
            "Check yourself: speed",
            "This is someone's position over time. The graph keeps getting steeper. What is their speed doing?",
            (ctx, board) =>
            {
                Func<double, double> pos = t => 0.18 * t * t;
                var plot = board.AddPlot("Position", ChoiceQuizStep.PictureArea, new Rect(0, 0, 4, 3));
                plot.Axes("time (s)", "position (m)", 1, 1);
                plot.Curve(pos, Palette.Curve, 0.012f);
                // Two short tangents show the slope growing.
                foreach (double t in new[] { 1.0, 3.0 })
                {
                    var lr = Draw.Line(plot.Root, Palette.Slope, 0.006f);
                    plot.SetSlopeLine(lr, t, pos(t), 0.36 * t, 0.45);
                }
            },
            C("Speeding up", true, "Speed is the slope of the position graph. Steeper means a bigger slope, so they are speeding up."),
            C("Slowing down", false, "Slowing down would make the graph flatten out, because the slope would shrink."),
            C("Constant speed", false, "Constant speed is a straight line: the slope never changes."));

        /// <summary>After "The slope at a point": point to where the tangent is flat.</summary>
        public static LessonStep FlatTangent()
        {
            var flat = Calculus.FindRoots(x => Calculus.Derivative(TangentStep.F, x), TangentStep.A, TangentStep.B);
            const double tolerance = 0.3;
            return new PointQuizStep(
                "Check yourself: flat tangent",
                "Point at a spot on the curve where the slope (the derivative) is zero.",
                TangentStep.F,
                new Rect((float)TangentStep.A, -1.5f, (float)(TangentStep.B - TangentStep.A), 3.5f),
                x => flat.Any(r => Math.Abs(r - x) <= tolerance),
                x =>
                {
                    double m = Calculus.Derivative(TangentStep.F, x);
                    if (flat.Any(r => Math.Abs(r - x) <= tolerance))
                        return $"The tangent there is flat (slope {Draw.F(m)}). Hilltops and valley floors are where the derivative is zero.";
                    return $"The slope there is {Draw.F(m)}: the tangent still tilts {(m > 0 ? "up" : "down")}. Look for a hilltop or a valley floor.";
                });
        }

        /// <summary>After "Blocks become an integral": over- or underestimate with left-edge blocks.</summary>
        public static LessonStep BlockEstimate()
        {
            Func<double, double> g = x => 0.3 + 0.08 * x * x;
            const double a = 0, b = 4; const int n = 4;
            double blocks = Calculus.RiemannSum(g, a, b, n, RiemannRule.Left), exact = Calculus.Integrate(g, a, b);
            return new ChoiceQuizStep(
                "Check yourself: blocks",
                "Each block takes its height from its LEFT edge, and the curve keeps rising. Do these 4 blocks overestimate or underestimate the area under the curve?",
                (ctx, board) =>
                {
                    var plot = board.AddPlot("Blocks", ChoiceQuizStep.PictureArea, new Rect(0, 0, 4, 1.8f));
                    plot.Axes("x", "g(x)", 1, 0.5);
                    double dx = (b - a) / n;
                    var mat = ctx.Palette.Unlit(new Color(Palette.Area.r * 0.55f, Palette.Area.g * 0.55f, Palette.Area.b * 0.55f));
                    for (int i = 0; i < n; i++)
                    {
                        double x0 = a + i * dx, h = g(x0);
                        var lo = plot.Local(x0, 0, 0.5f); var hi = plot.Local(x0 + dx, h, 0.5f);
                        Draw.Shape(PrimitiveType.Quad, plot.Root, (lo + hi) / 2, new Vector3((hi.x - lo.x) * 0.97f, hi.y - lo.y, 1), mat);
                    }
                    plot.Curve(g, Palette.Curve, 0.012f);
                },
                C("Underestimate", true, $"Every block stops below the rising curve, so the blocks miss a sliver each time: {Draw.F(blocks)} vs the true {Draw.F(exact)}. Thinner blocks shrink the gap."),
                C("Overestimate", false, "Look at each block's top right corner: it sits below the curve, not above it."),
                C("Exactly right", false, "Only infinitely thin blocks give the exact area. Here you can see gaps under the curve."));
        }

        /// <summary>After "Spin a curve into a solid": how volume scales with radius.</summary>
        public static LessonStep DoubleRadius() => new ChoiceQuizStep(
            "Check yourself: volume",
            "Imagine every radius of the solid you just spun doubled, but its length stayed the same. Its volume would be...",
            (ctx, board) =>
            {
                Func<double, double> r = RevolutionStep.R;
                var plot = board.AddPlot("Radii", ChoiceQuizStep.PictureArea, new Rect(0, 0, (float)RevolutionStep.B, 0.5f));
                plot.Axes("x (m)", "radius (m)", 0.2, 0.1);
                plot.Curve(r, Palette.Solid, 0.012f);
                plot.Curve(u => 2 * r(u), Palette.Highlight, 0.008f);
                Draw.Text(plot.Root, "r", plot.Local(RevolutionStep.B * 0.9, r(RevolutionStep.B * 0.9) - 0.04), 0.035f, Palette.Solid);
                Draw.Text(plot.Root, "2r", plot.Local(RevolutionStep.B * 0.9, 2 * r(RevolutionStep.B * 0.9) + 0.04), 0.035f, Palette.Highlight);
            },
            C("2 times as big", false, "Each slice is a disk of area pi r^2. Doubling r does more than double that area."),
            C("4 times as big", true, "Each disk has area pi r^2, so doubling r makes every slice 4 times bigger, and the integral (the sum of slices) is 4 times bigger too."),
            C("8 times as big", false, "8 times would need the length to double as well. Only the radius changed."));
    }
}
