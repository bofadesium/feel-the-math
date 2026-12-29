namespace FeelTheMath.Learning.Odes
{
    /// <summary>
    /// Ordinary differential equations in six units: first order, models, second order, oscillation, the Laplace transform
    /// and systems. Part of story mode.
    /// </summary>
    public static partial class OdeCourse
    {
        public const string Id = "ode";

        private static Course _course;
        public static Course Course => _course ??= Build();

        public static Course Build() => new Course(Id, "Differential Equations", new[] { Unit1(), Unit2(), Unit3(), Unit4(), Unit5(), Unit6() });
    }
}
