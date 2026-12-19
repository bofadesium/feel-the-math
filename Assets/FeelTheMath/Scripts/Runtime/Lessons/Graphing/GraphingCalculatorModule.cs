using System.Collections.Generic;
using FeelTheMath.Core;

namespace FeelTheMath.Lessons.Graphing
{
    /// <summary>
    /// A free-play 3D graphing calculator: surfaces z = f(x, y), curves y = f(x), space curves (f(t), g(t), h(t)),
    /// points and sliders, drawn in a cube of space you can turn, walk around and point at.
    /// </summary>
    [LessonModule]
    public sealed class GraphingCalculatorModule : ILessonModule
    {
        public string Id => "tools.graph3d";
        public string Title => "3D graphing calculator";
        public string Subject => "Tools";
        public string Summary => "Type or say z = x^2 - y^2, y = sin x or (cos t, sin t, t/4) and see it in 3D. Turn it, walk around it, and slide any extra letter.";
        public int Order => 100;

        public IReadOnlyList<LessonStep> CreateSteps() => new LessonStep[] { new GrapherStep() };
    }
}
