using System.Collections.Generic;
using FeelTheMath.Core;

namespace FeelTheMath.Lessons.Calc1
{
    /// <summary>
    /// The first lesson (about 5 minutes): position and speed, the derivative as the slope of a tangent line,
    /// the integral as blocks under a curve, and a solid of revolution swept by your hand.
    /// </summary>
    [LessonModule]
    public sealed class CalculusIntroModule : ILessonModule
    {
        public string Id => "calc1.intro";
        public string Title => "Calculus in your body";
        public string Subject => "Calculus 1";
        public string Summary => "Walk to draw a graph, slide a tangent line, stack blocks into an integral and spin a curve into a solid, with a quick check-yourself question after each. About 6 minutes.";
        public int Order => 0;

        public IReadOnlyList<LessonStep> CreateSteps() => new LessonStep[]
        {
            new TextStep("Welcome",
                "Calculus is the math of change. Before any formulas, you'll feel four big ideas with your own body.\n\n" +
                "Controls: point with the controller and hold the trigger to grab things on the board. A = Next, B = Back. " +
                "The left stick walks.\n\nIn the PICO Emulator: the mouse points, a click is the trigger, Delete = A, Space = B, and W A S D walk."),
            new MotionGraphStep(), CheckYourself.Speed(),
            new TangentStep(), CheckYourself.FlatTangent(),
            new IntegralStep(), CheckYourself.BlockEstimate(),
            new RevolutionStep(), CheckYourself.DoubleRadius(),
            new TextStep("What you just felt",
                "1. Speed is the slope of your position graph.\n" +
                "2. A derivative is the slope of the tangent line at each point.\n" +
                "3. An integral is the area of thinner and thinner blocks.\n" +
                "4. Spinning a curve sweeps out a solid whose volume is an integral too.\n\n" +
                "Next up: throws, springs and circuits, where the same ideas run real things."),
        };
    }
}
