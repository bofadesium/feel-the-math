using System;

namespace FeelTheMath.Learning.Electromagnetism
{
    /// <summary>
    /// Applied Electromagnetism in six units: charges and fields, voltage, circuits, magnetism, induction and waves, always
    /// with the things that use them. Part of story mode.
    /// </summary>
    public static partial class ElectromagnetismCourse
    {
        public const string Id = "em";

        private static Course _course;
        public static Course Course => _course ??= Build();

        public static Course Build() => new Course(Id, "Applied Electromagnetism", new[] { Unit1(), Unit2(), Unit3(), Unit4(), Unit5(), Unit6() });

        // The constants of nature, for checking the answers.
        /// <summary>Coulomb's constant, as the course rounds it.</summary>
        private const double K = 9e9;
        /// <summary>The speed of light, as the course rounds it.</summary>
        private const double C = 3e8;
        private const double Mu0 = 4e-7 * Math.PI;

        /// <summary>Several resistors side by side, or capacitors in a row.</summary>
        private static double Reciprocal(double a, double b) => 1 / (1 / a + 1 / b);
        /// <summary>The force between two charges.</summary>
        private static double Coulomb(double q1, double q2, double r) => K * q1 * q2 / (r * r);
    }
}
