namespace FeelTheMath.Learning.Precalc
{
    /// <summary>
    /// Graph lines that lessons open in the 3D graphing calculator ("Explore in 3D"), kept here so a test can check
    /// that every one of them parses.
    /// </summary>
    public static class LessonGraphs
    {
        /// <summary>
        /// The secant lesson's hill f(x) = 4 - 0.4(x - 3)^2 in 3D: as a surface you can walk around, its outline,
        /// the tangent at P = (1.5, 3.1) with slope f'(1.5) = 1.2, and P itself.
        /// </summary>
        public static readonly string[] SecantHill3D =
        {
            "z = 4 - 0.4(x - 3)^2 - 0.3y^2",
            "y = 4 - 0.4(x - 3)^2",
            "y = 1.2x + 1.3",
            "(1.5, 3.1, 0)",
        };
    }
}
