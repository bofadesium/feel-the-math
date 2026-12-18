using System;
using FeelTheMath.Maths;

namespace FeelTheMath.Learning.Calc1
{
    public static partial class Calc1Course
    {
        private static Unit Unit8() => new Unit(8, "Applications of integrals", "Using integrals",
            "Integrals at work: average values, motion, net change, areas between curves and volumes of solids.",
            quizAfter: new[] { 2, 4 },
            sections: new[]
            {
                S("Average value of a function",
                    new[] { "Average value of a function" },
                    "The average value of f on [a, b] is (1/(b - a)) * integral from a to b of f(x) dx: the height of the rectangle with the same width and the same area.",
                    "f(x) = x on [0, 4]: (1/4) * integral from 0 to 4 of x dx = (1/4)(8) = 2.",
                    P(Q.Num("Find the average value of f(x) = x^2 on [0, 3].", "3",
                            "(1/3) * integral from 0 to 3 of x^2 dx = (1/3)(9) = 3.")
                        .WithHint("Integrate over the interval, then divide by its length.")
                        .Verify(() => Int(x => x * x, 0, 3) / 3)),
                    Q.Num("Find the average value of sin(x) on [0, pi].", "2/pi", "(1/pi) * 2 = 2/pi, about 0.64.")
                        .Verify(() => Int(Math.Sin, 0, Math.PI) / Math.PI),
                    Q.Num("Find the average value of f(x) = 2x + 1 on [1, 5].", "7", "(1/4) * [x^2 + x] from 1 to 5 = (1/4)(30 - 2) = 7.")
                        .Verify(() => Int(x => 2 * x + 1, 1, 5) / 4)),

                S("Motion with integrals",
                    new[] { "Analyzing motion problems (integral calculus)", "Motion problems (with integrals)" },
                    "Displacement from t = a to b is the integral of v(t): net change in position, where going back cancels going forward.\n" +
                    "Distance travelled is the integral of |v(t)|: everything counts as positive.\n" +
                    "Position: s(b) = s(a) + integral from a to b of v(t) dt.",
                    "v(t) = t - 2 on [0, 4]: displacement = 0 (2 m back, then 2 m forward), but distance = 4 m.",
                    P(Q.Num("v(t) = 3t^2 m/s. Find the displacement from t = 0 to t = 2, in metres.", "8",
                            "integral from 0 to 2 of 3t^2 dt = [t^3] from 0 to 2 = 8.")
                        .WithHint("Displacement is the integral of velocity.")
                        .Verify(() => Int(t => 3 * t * t, 0, 2))),
                    Q.Num("v(t) = t - 2 m/s on [0, 4]. Find the total distance travelled, in metres.", "4",
                        "|v| makes two triangles of area 2 each: 4 m.")
                        .Verify(() => Int(t => Math.Abs(t - 2), 0, 4)),
                    Q.Num("v(t) = 2t m/s and s(0) = 5 m. Find s(3).", "14", "s(3) = 5 + integral from 0 to 3 of 2t dt = 5 + 9 = 14."),
                    Q.Choose("What does the integral from 0 to 4 of |v(t)| dt measure?",
                        "Integrating speed |v| counts every metre, forward or back: the total distance.",
                        "The total distance travelled", "The displacement", "The final position", "The average velocity")),

                S("Definite integrals in context",
                    new[] { "Interpreting definite integrals in context", "Analyzing problems involving definite integrals", "Problems involving definite integrals (algebraic)" },
                    "The integral of a rate from a to b is the net change in the amount over [a, b]. Its units are the rate's units times the input's units.\n" +
                    "Amount at the end = amount at the start + integral of (rate in - rate out).",
                    "Oil leaks at r(t) = 4t litres per hour. In the first 3 hours, integral from 0 to 3 of 4t dt = 18 litres leak out.",
                    P(Q.Choose("R(t) is the rate people enter a park, in people per hour. What is the integral from 9 to 12 of R(t) dt?",
                            "People per hour times hours is people: how many entered between t = 9 and t = 12.",
                            "The number of people who entered between t = 9 and t = 12", "The rate people enter at t = 12",
                            "The number of people in the park at t = 12", "The average entry rate")
                        .WithHint("What are the units of a rate times a time?")),
                    Q.Num("Oil leaks at r(t) = 4t litres per hour. How many litres leak in the first 3 hours?", "18", "integral from 0 to 3 of 4t dt = 2 * 9 = 18.")
                        .Verify(() => Int(t => 4 * t, 0, 3)),
                    Q.Num("A tank holds 100 L at t = 0. Water flows in at r(t) = 6 - 2t L/min for 0 <= t <= 5. How much water is in the tank at t = 5, in litres?", "105",
                        "100 + integral from 0 to 5 of (6 - 2t) dt = 100 + (30 - 25) = 105.")
                        .Verify(() => 100 + Int(t => 6 - 2 * t, 0, 5))),

                S("Area between curves",
                    new[] { "Area between a curve and the x-axis", "Area between two curves given end points", "Area between two curves", "Horizontal areas between curves",
                            "Area between curves that intersect at more than two points (calculator-active)" },
                    "Area between a top curve f and a bottom curve g on [a, b] = integral from a to b of (f(x) - g(x)) dx. " +
                    "Find where the curves cross to get the limits, and check which one is on top.\n" +
                    "When the region is easier to describe sideways, integrate in y: integral of (right curve - left curve) dy.",
                    "Between y = x (top) and y = x^2 (bottom) on [0, 1]: integral of (x - x^2) dx = 1/2 - 1/3 = 1/6.",
                    P(Q.Num("Find the area between y = x and y = x^2 from x = 0 to x = 1.", "1/6",
                            "integral from 0 to 1 of (x - x^2) dx = 1/2 - 1/3 = 1/6.")
                        .WithHint("Top minus bottom. On [0, 1], x is above x^2.")
                        .Verify(() => Int(x => x - x * x, 0, 1))),
                    Q.Num("Find the area enclosed by y = 4 - x^2 and the x-axis.", "32/3",
                        "The curve meets the axis at x = -2 and 2: integral from -2 to 2 of (4 - x^2) dx = 16 - 16/3 = 32/3.")
                        .Verify(() => Int(x => 4 - x * x, -2, 2)),
                    Q.Num("Find the area between y = 2x and y = x^2.", "4/3",
                        "They cross at x = 0 and 2, with 2x on top: integral from 0 to 2 of (2x - x^2) dx = 4 - 8/3 = 4/3.")
                        .Verify(() => Int(x => 2 * x - x * x, 0, 2)),
                    Q.Num("Find the area between x = y^2 and x = 9, integrating in y.", "36",
                        "They meet at y = -3 and 3: integral from -3 to 3 of (9 - y^2) dy = 54 - 18 = 36.")
                        .Verify(() => Int(y => 9 - y * y, -3, 3))),

                S("Volumes with cross sections",
                    new[] { "Volumes with cross sections: squares and rectangles", "Volumes with cross sections: triangles and semicircles" },
                    "Slice the solid perpendicular to the x-axis. If each slice at x has area A(x), the volume is integral from a to b of A(x) dx.\n" +
                    "Square of side s: A = s^2. Semicircle with diameter s: A = (pi/8)s^2. Isosceles right triangle with leg s: A = s^2/2.",
                    "Base: the region under y = x on [0, 3]. Square slices have side x, so V = integral from 0 to 3 of x^2 dx = 9.",
                    P(Q.Num("A solid's base is the region under y = x on [0, 3]. Slices perpendicular to the x-axis are squares. Find its volume.", "9",
                            "Side s = x, area x^2: integral from 0 to 3 of x^2 dx = 9.")
                        .WithHint("Each square's side is the height of the base region at x.")
                        .Verify(() => Int(x => x * x, 0, 3))),
                    Q.Num("A solid's base is the region under y = sqrt(x) on [0, 4]. Slices perpendicular to the x-axis are squares. Find its volume.", "8",
                        "Area (sqrt(x))^2 = x: integral from 0 to 4 of x dx = 8.")
                        .Verify(() => Int(x => x, 0, 4)),
                    Q.Num("A solid's base is the region under y = 2x on [0, 2]. Slices perpendicular to the x-axis are semicircles with their diameter in the base. Find its volume.", "4pi/3",
                        "Area (pi/8)(2x)^2 = (pi/2)x^2: integral from 0 to 2 = (pi/2)(8/3) = 4pi/3.")
                        .Verify(() => Int(x => Math.PI / 8 * 4 * x * x, 0, 2))),

                S("Solids of revolution: discs and washers",
                    new[] { "Disc method: revolving around x- or y-axis", "Disc method: revolving around other axes", "Washer method: revolving around x- or y-axis",
                            "Washer method: revolving around other axes", "Contextual and analytical applications of integration (calculator-active)" },
                    "Spin a region around an axis. Each slice is a disc of area pi r^2, so V = pi * integral of r(x)^2 dx (disc method).\n" +
                    "With a hole, each slice is a washer: V = pi * integral of (R^2 - r^2) dx, outer radius R and inner radius r.\n" +
                    "Around another line, a radius is the distance from the curve to that line, such as 2 - f(x) around y = 2.",
                    "Spin y = sqrt(x) on [0, 4] around the x-axis: V = pi * integral from 0 to 4 of x dx = 8 pi.",
                    P(Q.Num("Spin y = sqrt(x) on [0, 4] around the x-axis. Find the volume.", "8pi",
                            "pi * integral from 0 to 4 of (sqrt(x))^2 dx = pi * 8.")
                        .WithHint("Each slice is a disc of radius sqrt(x).")
                        .Verify(() => Calculus.VolumeOfRevolution(Math.Sqrt, 0, 4))),
                    Q.Num("Spin the region between y = x and y = x^2 around the x-axis. Find the volume.", "2pi/15",
                        "Washers, R = x and r = x^2 on [0, 1]: pi * integral of (x^2 - x^4) dx = pi(1/3 - 1/5) = 2pi/15.")
                        .Verify(() => Math.PI * Int(x => x * x - Math.Pow(x, 4), 0, 1)),
                    Q.Num("Spin y = x^2 on [0, 1] around the x-axis. Find the volume.", "pi/5", "pi * integral from 0 to 1 of x^4 dx = pi/5.")
                        .Verify(() => Calculus.VolumeOfRevolution(x => x * x, 0, 1)),
                    Q.Num("Spin the region between y = 2 and the x-axis, for 0 <= x <= 3, around the line y = -1. Find the volume.", "24pi",
                        "Washers: outer radius 2 - (-1) = 3, inner radius 0 - (-1) = 1. pi * (3^2 - 1^2) * 3 = 24 pi.")
                        .Verify(() => Math.PI * Int(x => 9 - 1, 0, 3)),
                    Q.Choose("The region under y = sqrt(x) on [0, 4] is spun around the line y = 2. What is the inner radius of the washer at x?",
                        "The axis is at height 2 and the curve at height sqrt(x), which is never above 2 here. The gap between them is 2 - sqrt(x).",
                        "2 - sqrt(x)", "sqrt(x)", "sqrt(x) - 2", "2 + sqrt(x)")),
            },
            examPool: new[]
            {
                Q.Num("Find the average value of f(x) = 3x^2 on [0, 2].", "4", "(1/2) * integral from 0 to 2 of 3x^2 dx = (1/2)(8) = 4.")
                    .Verify(() => Int(x => 3 * x * x, 0, 2) / 2),
                Q.Num("Find the area between y = x^2 and y = 4.", "32/3", "They meet at x = -2 and 2: integral of (4 - x^2) dx = 32/3.")
                    .Verify(() => Int(x => 4 - x * x, -2, 2)),
                Q.Num("Spin y = x on [0, 2] around the x-axis. Find the volume.", "8pi/3", "pi * integral from 0 to 2 of x^2 dx = 8pi/3 (a cone).")
                    .Verify(() => Calculus.VolumeOfRevolution(x => x, 0, 2)),
                Q.Num("v(t) = 4 - t^2 m/s. Find the total distance travelled from t = 0 to t = 3, in metres.", "23/3",
                    "v changes sign at t = 2: integral from 0 to 2 of (4 - t^2) dt = 16/3, plus integral from 2 to 3 of (t^2 - 4) dt = 7/3. Total 23/3.")
                    .Verify(() => Int(t => Math.Abs(4 - t * t), 0, 3)),
                Q.Num("Spin the region between y = x^2 and y = 1 around the x-axis. Find the volume.", "8pi/5",
                    "Washers on [-1, 1], R = 1 and r = x^2: pi * integral of (1 - x^4) dx = pi(2 - 2/5) = 8pi/5.")
                    .Verify(() => Math.PI * Int(x => 1 - Math.Pow(x, 4), -1, 1)),
                Q.Num("A solid's base is the region between y = 1 - x^2 and the x-axis. Slices perpendicular to the x-axis are squares. Find its volume.", "16/15",
                    "integral from -1 to 1 of (1 - x^2)^2 dx = 2(1 - 2/3 + 1/5) = 16/15.")
                    .Verify(() => Int(x => Math.Pow(1 - x * x, 2), -1, 1)),
            });
    }
}
