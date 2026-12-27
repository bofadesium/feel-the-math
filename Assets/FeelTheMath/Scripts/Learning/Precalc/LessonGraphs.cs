namespace FeelTheMath.Learning.Precalc
{
    /// <summary>
    /// Graph lines that lessons open in the 3D graphing calculator ("Explore in 3D"), kept here so a test can check
    /// that every one of them parses.
    /// </summary>
    public static class LessonGraphs
    {
        /// <summary>
        /// The secant lesson's hill f(x) = 4 - 0.4(x - 3)^2 in 3D: as a surface you can walk on, its outline along
        /// the ridge (the plane y = 0, where the surface is exactly f), the tangent at P with slope f'(1.5) = 1.2,
        /// and P = (1.5, 0, 3.1) itself, standing on the hill.
        /// </summary>
        public static readonly string[] SecantHill3D =
        {
            "z = 4 - 0.4(x - 3)^2 - 0.3y^2",
            "(t, 0, 4 - 0.4(t - 3)^2)",
            "(t, 0, 1.2t + 1.3)",
            "(1.5, 0, 3.1)",
        };

        /// <summary>Where Graph world stands you on the hill: beside P, facing it across the ridge (math +y).</summary>
        public const double HillStartX = 1.5, HillStartY = -1.5;
    }
}
