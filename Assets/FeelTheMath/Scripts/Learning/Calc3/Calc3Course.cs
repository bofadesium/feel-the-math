namespace FeelTheMath.Learning.Calc3
{
    /// <summary>
    /// Calculus 3 in six units: vectors, curves in space, partial derivatives, highs and lows, multiple integrals and
    /// vector fields. Part of story mode.
    /// </summary>
    public static partial class Calc3Course
    {
        public const string Id = "calc3";

        private static Course _course;
        public static Course Course => _course ??= Build();

        public static Course Build() => new Course(Id, "Calculus 3", new[] { Unit1(), Unit2(), Unit3(), Unit4(), Unit5(), Unit6() });
    }
}
