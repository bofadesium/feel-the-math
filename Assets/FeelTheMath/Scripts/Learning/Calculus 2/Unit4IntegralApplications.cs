using System;

namespace FeelTheMath.Learning.Calc2
{
    public static partial class Calc2Course
    {
        private static Unit Unit4() => new Unit(4, "Applications of integrals", "Applying integrals",
            "Integrals at work: average value, motion, accumulation in context, areas between curves, volumes by slices, discs and washers, and arc length.",
            quizAfter: new[] { 2, 4, 6 },
            sections: new[]
            {
                S("Average value of a function",
                    new[] { "Average value of a function" },
                    "The average height of f on [a, b] is the height of the rectangle with the same area: (1/(b - a)) * integral from a to b of f(x) dx.",
                    "The average of x^2 on [0, 3] is (1/3) * integral from 0 to 3 of x^2 dx = (1/3)(9) = 3.",
                    P(Q.Num("Find the average value of f(x) = 2x + 1 on [1, 5].", "7", "(1/4)[x^2 + x] from 1 to 5 = (1/4)(30 - 2) = 7.")
                        .WithHint("Integrate over [1, 5], then divide by the width, 4.")
                        .Verify(() => Int(x => 2 * x + 1, 1, 5) / 4)),
                    Q.Num("Find the average value of sin(x) on [0, pi].", "2/pi", "(1/pi) * 2 = 2/pi, about 0.64.")
                        .Verify(() => Int(Math.Sin, 0, Math.PI) / Math.PI),
                    Q.Num("Find the average value of f(x) = 1/x on [1, e].", "1/(e - 1)", "(1/(e - 1)) * [ln x] from 1 to e = 1/(e - 1).")
                        .Verify(() => Int(x => 1 / x, 1, Math.E) / (Math.E - 1)),
                    Q.Num("Find the average value of f(x) = x^3 on [0, 2].", "2", "(1/2) * [x^4/4] from 0 to 2 = (1/2)(4) = 2.")
                        .Verify(() => Int(x => x * x * x, 0, 2) / 2)),

                S("Straight-line motion",
                    new[] { "Straight-line motion" },
                    "Velocity integrates to displacement: x(b) = x(a) + integral from a to b of v(t) dt. Acceleration integrates to the change in velocity.\n" +
                    "Distance travelled counts every metre, forward or back: integrate |v(t)|, splitting where v changes sign.",
                    "v(t) = t - 2 on [0, 4]: displacement = 0 (2 m back, then 2 m forward), but the distance travelled is 4 m.",
                    P(Q.Num("v(t) = 3t^2 m/s. How far does the particle move from t = 0 to t = 2, in metres?", "8", "v is never negative, so distance = [t^3] from 0 to 2 = 8 m.")
                        .WithHint("Integrate the velocity from 0 to 2.")
                        .Verify(() => Int(t => 3 * t * t, 0, 2))),
                    Q.Num("v(t) = t - 2 m/s on [0, 4]. Find the displacement.", "0", "[t^2/2 - 2t] from 0 to 4 = 8 - 8 = 0.")
                        .Verify(() => Int(t => t - 2, 0, 4)),
                    Q.Num("v(t) = t - 2 m/s on [0, 4]. Find the total distance travelled.", "4", "Integrate |t - 2|: two triangles of area 2 each.")
                        .Verify(() => Int(t => Math.Abs(t - 2), 0, 4)),
                    Q.Num("a(t) = 6t, v(0) = 1 and x(0) = 0. Find x(2).", "10", "v = 3t^2 + 1, then x = t^3 + t, so x(2) = 10."),
                    Q.Num("A particle starts at x(0) = 5 and moves with v(t) = cos(t). Find x(pi/2).", "6", "5 + [sin t] from 0 to pi/2 = 5 + 1 = 6.")
                        .Verify(() => 5 + Int(Math.Cos, 0, Math.PI / 2))),

                S("Accumulation in context",
                    new[] { "Non-motion applications of integrals" },
                    "Any rate works like velocity: integrate the rate to get the change in the amount, and add the starting amount.\n" +
                    "With an inflow and an outflow, integrate (in - out). The units check the meaning: (litres per hour) * hours = litres.",
                    "Density 2 + x grams per cm along a 4 cm rod: mass = integral from 0 to 4 of (2 + x) dx = 8 + 8 = 16 g.",
                    P(Q.Num("Water flows into a tank at r(t) = 4t litres per minute. The tank holds 10 L at t = 0. How many litres are in it at t = 3?", "28",
                            "10 + integral from 0 to 3 of 4t dt = 10 + 18 = 28 L.")
                        .WithHint("Start amount plus the integral of the rate.")
                        .Verify(() => 10 + Int(t => 4 * t, 0, 3))),
                    Q.Num("People enter a store at 30 per hour and leave at 10t per hour, for 0 <= t <= 4 hours. Find the net change in the number of people inside.", "40",
                        "integral from 0 to 4 of (30 - 10t) dt = 120 - 80 = 40.")
                        .Verify(() => Int(t => 30 - 10 * t, 0, 4)),
                    Q.Choose("R(t) is the rate oil leaks from a tank, in gallons per hour. What does the integral from 2 to 5 of R(t) dt mean?",
                        "Gallons per hour times hours is gallons: the total that leaked between hour 2 and hour 5.",
                        "The gallons that leaked from hour 2 to hour 5", "The leak rate at hour 5", "The average leak rate", "The gallons left in the tank"),
                    Q.Num("A 3 m rod has density 6x^2 kg per metre at x metres from one end. Find its mass, in kg.", "54", "integral from 0 to 3 of 6x^2 dx = [2x^3] = 54 kg.")
                        .Verify(() => Int(x => 6 * x * x, 0, 3))),

                S("Area between curves",
                    new[] { "Area: vertical area between curves", "Area: horizontal area between curves", "Area: curves that intersect at more than two points" },
                    "Area between curves = integral of (top - bottom) dx, between the x-values where they meet.\n" +
                    "If the curves are easier as x = g(y), use horizontal strips: integral of (right - left) dy.\n" +
                    "If the curves cross more than twice, split at each crossing (or integrate |f - g|) so no piece counts as negative.",
                    "y = x and y = x^2 meet at x = 0 and 1, with x on top: area = integral from 0 to 1 of (x - x^2) dx = 1/2 - 1/3 = 1/6.",
                    P(Q.Num("Find the area between y = 2x and y = x^2.", "4/3", "They meet at x = 0 and 2; 2x is on top: [x^2 - x^3/3] from 0 to 2 = 4 - 8/3.")
                        .WithHint("Solve 2x = x^2 for the limits, then integrate top minus bottom.")
                        .Verify(() => Int(x => 2 * x - x * x, 0, 2))),
                    Q.Num("Find the area between y = 4 - x^2 and the x-axis.", "32/3", "It crosses at x = -2 and 2: [4x - x^3/3] from -2 to 2 = 32/3.")
                        .Verify(() => Int(x => 4 - x * x, -2, 2)),
                    Q.Num("Find the area between x = y^2 and x = y + 2, using horizontal strips.", "9/2",
                        "They meet where y^2 = y + 2: y = -1 and 2. Right minus left: integral from -1 to 2 of (y + 2 - y^2) dy = 9/2.")
                        .Verify(() => Int(y => y + 2 - y * y, -1, 2)),
                    Q.Num("Find the total area enclosed by y = x^3 and y = x.", "1/2", "They cross at -1, 0 and 1. Each loop has area 1/4, by symmetry.")
                        .Verify(() => Int(x => Math.Abs(x - x * x * x), -1, 1)),
                    Q.Num("Find the area between y = e^x and y = 1 from x = 0 to x = 1.", "e - 2", "integral from 0 to 1 of (e^x - 1) dx = (e - 1) - 1 = e - 2.")
                        .Verify(() => Int(x => Math.Exp(x) - 1, 0, 1))),

                S("Volume with cross sections",
                    new[] { "Volume: squares and rectangles cross sections", "Volume: triangles and semicircles cross sections" },
                    "Slice a solid like a loaf of bread. If a slice at x has area A(x), the volume is integral of A(x) dx.\n" +
                    "When the slice's side (or diameter) is the height s of the base region: square A = s^2, semicircle A = (pi/8)s^2, equilateral triangle A = (sqrt(3)/4)s^2.",
                    "Base: the region under y = x on [0, 2]. Square slices: V = integral from 0 to 2 of x^2 dx = 8/3.",
                    P(Q.Num("The base of a solid is the region under y = sqrt(x) on [0, 4]. Cross sections perpendicular to the x-axis are squares. Find the volume.", "8",
                            "Side sqrt(x), area x: integral from 0 to 4 of x dx = 8.")
                        .WithHint("Each square's side is the height of the base at x. Square it, then integrate.")
                        .Verify(() => Int(x => x, 0, 4))),
                    Q.Num("The base is the region under y = x on [0, 2]. Cross sections perpendicular to the x-axis are semicircles with their diameters in the base. Find the volume.", "pi/3",
                        "Diameter x, so area (pi/8)x^2: (pi/8)(8/3) = pi/3.")
                        .Verify(() => Int(x => Math.PI / 8 * x * x, 0, 2)),
                    Q.Num("The base is the region under y = sqrt(x) on [0, 4]. Cross sections perpendicular to the x-axis are equilateral triangles. Find the volume.", "2sqrt(3)",
                        "Area (sqrt(3)/4) x: (sqrt(3)/4)(8) = 2sqrt(3).")
                        .Verify(() => Int(x => Math.Sqrt(3) / 4 * x, 0, 4)),
                    Q.Num("The base is the region between y = 1 - x^2 and the x-axis. Cross sections perpendicular to the x-axis are squares. Find the volume.", "16/15",
                        "integral from -1 to 1 of (1 - x^2)^2 dx = 2 - 4/3 + 2/5 = 16/15.")
                        .Verify(() => Int(x => (1 - x * x) * (1 - x * x), -1, 1))),

                S("The disc method",
                    new[] { "Volume: disc method (revolving around x- and y-axes)", "Volume: disc method (revolving around other axes)" },
                    "Spin a region around an axis and every slice is a disc of area pi r^2: V = pi * integral of r^2.\n" +
                    "r is the distance from the axis to the curve. Around the x-axis r = f(x). Around the y-axis, slice in y and use x as a function of y. " +
                    "Around a line like y = 1, r is the gap between the curve and that line.",
                    "y = sqrt(x) on [0, 4] spun around the x-axis: V = pi * integral from 0 to 4 of x dx = 8pi.",
                    P(Q.Num("Revolve y = x^2, 0 <= x <= 1, around the x-axis. Find the volume.", "pi/5", "pi * integral from 0 to 1 of x^4 dx = pi/5.")
                        .WithHint("The radius is x^2, so each disc has area pi(x^2)^2.")
                        .Verify(() => Math.PI * Int(x => Math.Pow(x, 4), 0, 1))),
                    Q.Num("Revolve y = sqrt(x), 0 <= x <= 9, around the x-axis. Find the volume.", "81pi/2", "pi * integral from 0 to 9 of x dx = 81pi/2.")
                        .Verify(() => Math.PI * Int(x => x, 0, 9)),
                    Q.Num("The region bounded by y = x^2, the y-axis and y = 4 (x >= 0) is revolved around the y-axis. Find the volume.", "8pi",
                        "Slice in y: radius x = sqrt(y), so V = pi * integral from 0 to 4 of y dy = 8pi.")
                        .Verify(() => Math.PI * Int(y => y, 0, 4)),
                    Q.Num("The region between y = x^2 and y = 1 is revolved around the line y = 1. Find the volume.", "16pi/15",
                        "Radius 1 - x^2 from x = -1 to 1: pi * integral of (1 - x^2)^2 dx = 16pi/15.")
                        .Verify(() => Math.PI * Int(x => (1 - x * x) * (1 - x * x), -1, 1))),

                S("The washer method",
                    new[] { "Volume: washer method (revolving around x- and y-axes)", "Volume: washer method (revolving around other axes)" },
                    "If the region doesn't touch the axis, each slice is a washer, a disc with a hole: area pi(R^2 - r^2), outer radius R, inner radius r.\n" +
                    "V = pi * integral of (R^2 - r^2). Measure both radii from the axis of rotation.",
                    "The region between y = x and y = x^2, spun around the x-axis: R = x, r = x^2, V = pi * integral from 0 to 1 of (x^2 - x^4) dx = 2pi/15.",
                    P(Q.Num("The region between y = sqrt(x) and y = x is revolved around the x-axis. Find the volume.", "pi/6",
                            "R = sqrt(x), r = x on [0, 1]: pi * integral of (x - x^2) dx = pi(1/2 - 1/3) = pi/6.")
                        .WithHint("Which curve is farther from the axis on [0, 1]? That's R.")
                        .Verify(() => Math.PI * Int(x => x - x * x, 0, 1))),
                    Q.Num("The region between y = x and y = x^2 is revolved around the line y = -1. Find the volume.", "7pi/15",
                        "R = x + 1, r = x^2 + 1: pi * integral from 0 to 1 of ((x + 1)^2 - (x^2 + 1)^2) dx = 7pi/15.")
                        .Verify(() => Math.PI * Int(x => (x + 1) * (x + 1) - (x * x + 1) * (x * x + 1), 0, 1)),
                    Q.Num("The region between y = 2 and y = x^2 + 1 is revolved around the x-axis. Find the volume.", "64pi/15",
                        "They meet at x = -1 and 1. R = 2, r = x^2 + 1: pi * integral of (4 - (x^2 + 1)^2) dx = pi(8 - 56/15) = 64pi/15.")
                        .Verify(() => Math.PI * Int(x => 4 - (x * x + 1) * (x * x + 1), -1, 1)),
                    Q.Choose("A washer has outer radius R and inner radius r. Its area is...",
                        "The big disc minus the hole: pi R^2 - pi r^2.",
                        "pi(R^2 - r^2)", "pi(R - r)^2", "2pi R r", "pi R^2 - r^2")),

                S("Arc length",
                    new[] { "Arc length" },
                    "A tiny piece of a curve is the hypotenuse of a triangle with sides dx and dy, so its length is sqrt(1 + (dy/dx)^2) dx.\n" +
                    "L = integral from a to b of sqrt(1 + f'(x)^2) dx. Few of these have nice answers, so a calculator often finishes the job.",
                    "y = (2/3)x^(3/2) on [0, 3]: f' = sqrt(x), so L = integral from 0 to 3 of sqrt(1 + x) dx = (2/3)(8 - 1) = 14/3.",
                    P(Q.Num("Find the length of y = 2x + 1 from x = 0 to x = 3.", "3sqrt(5)", "f' = 2: integral from 0 to 3 of sqrt(5) dx = 3sqrt(5). (A straight line: check with Pythagoras.)")
                        .WithHint("f'(x) = 2 everywhere, so the integrand is a constant.")
                        .Verify(() => Int(x => Math.Sqrt(1 + 4), 0, 3))),
                    Q.Num("Find the length of y = (2/3)x^(3/2) from x = 0 to x = 8.", "52/3", "f' = sqrt(x): integral from 0 to 8 of sqrt(1 + x) dx = (2/3)(27 - 1) = 52/3.")
                        .Verify(() => Int(x => Math.Sqrt(1 + x), 0, 8)),
                    Q.Num("Find the length of y = x^(3/2) from x = 0 to x = 4.", "(8/27)(10sqrt(10) - 1)",
                        "f' = (3/2)sqrt(x): integral of sqrt(1 + 9x/4) dx = (8/27)[(1 + 9x/4)^(3/2)] from 0 to 4 = (8/27)(10sqrt(10) - 1), about 9.07.")
                        .Verify(() => Int(x => Math.Sqrt(1 + 2.25 * x), 0, 4)),
                    Q.Choose("Which integral gives the length of y = x^2 from x = 0 to x = 1?",
                        "f'(x) = 2x, so the integrand is sqrt(1 + (2x)^2) = sqrt(1 + 4x^2).",
                        "integral from 0 to 1 of sqrt(1 + 4x^2) dx", "integral from 0 to 1 of sqrt(1 + x^4) dx",
                        "integral from 0 to 1 of (1 + 2x) dx", "integral from 0 to 1 of sqrt(1 + 2x) dx")),
            },
            examPool: new[]
            {
                Q.Num("Find the average value of f(x) = 3x^2 on [0, 2].", "4", "(1/2)[x^3] from 0 to 2 = 4.")
                    .Verify(() => Int(x => 3 * x * x, 0, 2) / 2),
                Q.Num("Find the area between y = x and y = x^2.", "1/6", "integral from 0 to 1 of (x - x^2) dx = 1/2 - 1/3 = 1/6.")
                    .Verify(() => Int(x => x - x * x, 0, 1)),
                Q.Num("Revolve y = e^x, 0 <= x <= 1, around the x-axis. Find the volume.", "pi(e^2 - 1)/2", "pi * integral from 0 to 1 of e^(2x) dx = pi(e^2 - 1)/2.")
                    .Verify(() => Math.PI * Int(x => Math.Exp(2 * x), 0, 1)),
                Q.Num("v(t) = 4 - 2t m/s on [0, 3]. Find the total distance travelled, in metres.", "5", "Forward 4 m on [0, 2], then back 1 m on [2, 3]: 5 m.")
                    .Verify(() => Int(t => Math.Abs(4 - 2 * t), 0, 3)),
                Q.Num("The region between y = 1 and y = x^2 is revolved around the x-axis. Find the volume.", "8pi/5", "Washers R = 1, r = x^2 on [-1, 1]: pi(2 - 2/5) = 8pi/5.")
                    .Verify(() => Math.PI * Int(x => 1 - Math.Pow(x, 4), -1, 1)),
                Q.Num("Find the length of y = 3x - 2 from x = 1 to x = 5.", "4sqrt(10)", "f' = 3: 4 * sqrt(1 + 9) = 4sqrt(10).")
                    .Verify(() => Int(x => Math.Sqrt(10), 1, 5)),
            });
    }
}
