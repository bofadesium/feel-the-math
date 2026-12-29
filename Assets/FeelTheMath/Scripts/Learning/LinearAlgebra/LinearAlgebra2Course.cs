namespace FeelTheMath.Learning.LinearAlgebra
{
    /// <summary>
    /// Linear Algebra, part 2, in five units: eigenvalues, powers of matrices, right angles, best fits, and the singular
    /// value decomposition. Part of story mode.
    /// </summary>
    public static partial class LinearAlgebra2Course
    {
        public const string Id = "linalg2";

        private static Course _course;
        public static Course Course => _course ??= Build();

        public static Course Build() => new Course(Id, "Linear Algebra 2", new[] { Unit1(), Unit2(), Unit3(), Unit4(), Unit5() });
    }
}
