namespace FeelTheMath.Learning.LinearAlgebra
{
    /// <summary>
    /// Linear Algebra, part 1, in five units: systems, vectors, matrices as machines, determinants, and spaces with a
    /// basis. Part of story mode.
    /// </summary>
    public static partial class LinearAlgebra1Course
    {
        public const string Id = "linalg1";

        private static Course _course;
        public static Course Course => _course ??= Build();

        public static Course Build() => new Course(Id, "Linear Algebra 1", new[] { Unit1(), Unit2(), Unit3(), Unit4(), Unit5() });
    }
}
