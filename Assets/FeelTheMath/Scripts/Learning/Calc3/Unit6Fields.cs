using System;
using static FeelTheMath.Learning.CourseChecks;
using static FeelTheMath.Learning.CourseParts;

namespace FeelTheMath.Learning.Calc3
{
    public static partial class Calc3Course
    {
        private static Unit Unit6() => new Unit(6, "Vector fields and the big theorems", "Vector fields",
            "Wind, water and forces: adding up along paths and through surfaces, and three theorems that connect an edge with its inside.",
            quizAfter: new[] { 1, 3 },
            sections: new[]
            {
                S("Vector fields",
                    new[] { "An arrow at every point", "Potentials", "Conservative fields" },
                    "A vector field puts an arrow at every point: the wind on a map, the flow of a river, the pull of gravity.\n" +
                    "A field F = (P, Q) is conservative if it is the gradient of some function f, its potential.\n" +
                    "Test in the plane: Q_x = P_y, on a region without holes.",
                    "F = (2xy, x^2): P_y = 2x and Q_x = 2x, so it is conservative. Its potential is f = x^2 y.",
                    P(Q.Num("F = (x + y, 3x). What is the first number of the arrow at (2, 1)?", "3",
                            "2 + 1 = 3.")
                        .WithHint("Put x = 2 and y = 1 into the first part.")
                        .Verify(() => 2 + 1.0)),
                    Q.Num("F = (ky, 5x). For which k is F conservative?", "5",
                        "P_y = k must equal Q_x = 5.")
                        .Verify(() => D(x => 5 * x, 1)),
                    Q.Anti("F = (2x, 3) is the gradient of a function f(x, y). What is f?", "x^2 + 3y",
                        "f_x = 2x and f_y = 3. Any constant may be added."),
                    Q.Num("F = (y, -x). How long is the arrow at (3, 4)?", "5",
                        "The arrow is (4, -3), and its length is 5.")
                        .Verify(() => Length(4, -3)),
                    Q.Choose("What is a potential of a field F?",
                        "Its slopes are the arrows of F.",
                        "A function whose gradient is F", "The longest arrow of F", "The sum of all arrows of F", "A point where F is 0"),
                    Q.Choose("F = (-y, x) runs around the origin in circles. Is it conservative?",
                        "Once around with the flow gives you energy, so it can't be the slope of any landscape.",
                        "No, a gradient never runs in circles", "Yes, because it is symmetric", "Yes, because all its arrows have the same length", "Only at the origin")),

                S("Line integrals",
                    new[] { "Work along a path", "Using r(t)", "Only the ends count" },
                    "A line integral adds up a field along a path: F dot dr, so only the part of the arrow along your way counts. For a force that is the work.\n" +
                    "Put the path r(t) into F, take the dot product with r'(t), and integrate over t.\n" +
                    "In a conservative field only the ends count: the work is f(end) - f(start), and around a closed loop it is 0.",
                    "F = (2x, 3) from (0, 0) to (2, 1): with the potential f = x^2 + 3y the work is f(2, 1) - f(0, 0) = 7, on every path.",
                    P(Q.Num("A constant force (4, 0) acts on a straight way from (0, 0) to (5, 2). How much work is that?", "20",
                            "(4, 0) dot (5, 2) = 20.")
                        .WithHint("Force dot way.")
                        .Verify(() => Integral(t => Dot(V(4, 0), V(5, 2)), 0, 1))),
                    Q.Num("A field has the potential f = xy. What is the line integral from (1, 1) to (3, 4)?", "11",
                        "f(3, 4) - f(1, 1) = 12 - 1 = 11.")
                        .Verify(() => Integral(t => Dot(V(1 + 3 * t, 1 + 2 * t), V(2, 3)), 0, 1)),
                    Q.Num("F = (y, x) along r(t) = (t, t), for t from 0 to 2. What is the line integral?", "4",
                        "F dot r' = t + t = 2t, and its integral from 0 to 2 is 4.")
                        .Verify(() => Integral(t => Dot(V(t, t), V(1, 1)), 0, 2)),
                    Q.Num("A conservative force moves something once around a circle, back to the start. How much work is that?", "0",
                        "The end is the start: f(end) - f(start) = 0.")
                        .Verify(() => Integral(a => Dot(V(Math.Sin(a), Math.Cos(a)), V(-Math.Sin(a), Math.Cos(a))), 0, 2 * Math.PI)),
                    Q.Choose("A force is perpendicular to your path all the way. How much work does it do?",
                        "The dot product with your way is 0 everywhere.",
                        "None", "Force times distance", "It depends on your speed", "A negative amount"),
                    Q.Choose("When does a line integral depend only on the two ends of the path?",
                        "Then there is a potential, and only its difference counts.",
                        "When the field is conservative", "When the path is straight", "When the path is short", "Always")),

                S("Green's theorem",
                    new[] { "A loop and its inside", "How much a field turns", "Areas" },
                    "Around a closed loop, counterclockwise, the line integral of F = (P, Q) equals the double integral of Q_x - P_y over the inside.\n" +
                    "Q_x - P_y says how much the field turns at each point. All the little turns inside add up to the turn around the edge.\n" +
                    "So you may pick the easier side.",
                    "F = (-y, x) around a circle with radius 1: Q_x - P_y = 1 + 1 = 2, times the area pi gives 2pi.",
                    P(Q.Num("F = (0, 3x). What is Q_x - P_y?", "3",
                            "Q_x = 3 and P_y = 0.")
                        .WithHint("Q is the second part, 3x. Differentiate it by x.")
                        .Verify(() => D(x => 3 * x, 1) - 0)),
                    Q.Num("F = (-y, x) once around a square with the side 2, counterclockwise. What is the line integral?", "8",
                        "Q_x - P_y = 2, times the area 4 gives 8.")
                        .Verify(() => 2 * Integral((x, y) => 1, 0, 2, 0, 2)),
                    Q.Num("F = (y^2, x). What is Q_x - P_y at y = 2?", "-3",
                        "1 - 2y = 1 - 4 = -3.")
                        .Verify(() => D(x => x, 1) - D(y => y * y, 2)),
                    Q.Num("Q_x - P_y = 5 everywhere. What is the line integral once around a region with the area 6, counterclockwise?", "30",
                        "5 * 6 = 30.")
                        .Verify(() => 5 * 6.0),
                    Q.Choose("What does Green's theorem connect?",
                        "On one side stands a line integral, on the other a double integral.",
                        "A closed loop, and the area inside it", "Two points, and the line between them", "A surface, and its height", "A curve, and its curvature"),
                    Q.Choose("You go around the loop clockwise instead. What changes?",
                        "Every little step points the other way.",
                        "The sign of the result", "Nothing", "The result doubles", "The result becomes 0")),

                S("Flux through a surface",
                    new[] { "How much flows through", "Only the perpendicular part", "Surface area" },
                    "Flux says how much of a field flows through a surface. Only the part perpendicular to the surface counts: F dot n, times the area.\n" +
                    "The area of a surface z = f(x, y) is the integral of sqrt(1 + f_x^2 + f_y^2) over the floor below it.\n" +
                    "Turn a window edge-on to the wind, and nothing flows through.",
                    "Wind of 5 straight through a window of 2 square meters: flux 10. Tilt the window by 60 degrees, and 10 * cos(60 degrees) = 5 is left.",
                    P(Q.Num("A field of 3 goes straight through an area of 4. What is the flux?", "12",
                            "3 * 4 = 12.")
                        .WithHint("Field times area.")
                        .Verify(() => Integral((x, y) => 3, 0, 2, 0, 2))),
                    Q.Num("A field of 8 meets an area of 5 at 60 degrees to its normal. What is the flux?", "20",
                        "8 * 5 * cos(60 degrees) = 20.")
                        .Verify(() => 8 * 5 * Math.Cos(Math.PI / 3)),
                    Q.Num("The plane z = 2x + 2y lies over a floor of area 4. What is the area of that piece of the plane?", "12",
                        "sqrt(1 + 4 + 4) = 3, times 4 gives 12.")
                        .Verify(() => 4 * Length(Cross(V(1, 0, 2), V(0, 1, 2)))),
                    Q.Num("A field of 2 points straight out everywhere on a sphere with radius 3. What is the flux? Give the exact answer.", "72pi",
                        "The sphere has the area 4pi * 9 = 36pi, times 2.")
                        .Verify(() => 2 * Integral(a => 2 * Math.PI * 9 * Math.Sin(a), 0, Math.PI)),
                    Q.Choose("The wind blows, but the flux through a window is 0. How can that be?",
                        "Then no air crosses it.",
                        "The wind blows along the window", "The wind is too strong", "The window is too large", "The wind blows straight at it"),
                    Q.Choose("Which part of a field counts for the flux through a surface?",
                        "The part along the surface doesn't cross it.",
                        "The part perpendicular to the surface", "The part along the surface", "Its whole length", "Only the vertical part")),

                S("Divergence, curl and two theorems",
                    new[] { "Sources and whirls", "The divergence theorem", "Stokes' theorem" },
                    "Divergence P_x + Q_y + R_z says how much flows out of a point: positive for a source, negative for a drain. Curl says how much the field turns there.\n" +
                    "Divergence theorem: the flux out of a closed surface is the integral of the divergence inside.\n" +
                    "Stokes' theorem: the line integral around a loop is the flux of the curl through any surface that the loop bounds.",
                    "F = (x, y, z) has the divergence 3. So the flux out of a ball with radius 1 is 3 * 4/3 pi = 4pi.",
                    P(Q.Num("F = (2x, 3y, z). What is the divergence?", "6",
                            "2 + 3 + 1 = 6.")
                        .WithHint("Differentiate the first part by x, the second by y, the third by z, and add.")
                        .Verify(() => D(x => 2 * x, 1) + D(y => 3 * y, 1) + D(z => z, 1))),
                    Q.Num("F = (x^2, y, 4). What is the divergence at x = 3?", "7",
                        "2x + 1 + 0 = 7.")
                        .Verify(() => D(x => x * x, 3) + D(y => y, 1)),
                    Q.Num("The divergence is 2 everywhere. What is the flux out of a box with the volume 10?", "20",
                        "2 * 10 = 20.")
                        .Verify(() => 2 * 10.0),
                    Q.Num("F = (-y, x, 0). The third number of its curl is Q_x - P_y. What is it?", "2",
                        "1 - (-1) = 2.")
                        .Verify(() => D(x => x, 1) - D(y => -y, 1)),
                    Q.Choose("The divergence at a point is positive. What is there?",
                        "It counts what flows out, minus what flows in.",
                        "A source: more flows out than in", "A drain: more flows in than out", "A whirl", "Nothing moves there"),
                    Q.Choose("What does Stokes' theorem connect?",
                        "It is Green's theorem for a loop in space.",
                        "A loop, and the curl through a surface it bounds", "A closed surface, and the divergence inside", "The two ends of a path", "A function, and its largest value")),
            },
            examPool: new[]
            {
                Q.Num("A field has the potential f = x^2 + y. What is the line integral from (0, 0) to (3, 2)?", "11",
                    "f(3, 2) - f(0, 0) = 11.")
                    .Verify(() => Integral(t => Dot(V(2 * 3 * t, 1), V(3, 2)), 0, 1)),
                Q.Num("F = (x, y, 2z). What is the divergence?", "4",
                    "1 + 1 + 2 = 4.")
                    .Verify(() => D(x => x, 1) + D(y => y, 1) + D(z => 2 * z, 1)),
                Q.Num("F = (3y, 8x). What is Q_x - P_y?", "5",
                    "8 - 3 = 5.")
                    .Verify(() => D(x => 8 * x, 1) - D(y => 3 * y, 1)),
                Q.Num("Q_x - P_y = 2 everywhere. What is the line integral once around a circle with radius 3, counterclockwise? Give the exact answer.", "18pi",
                    "2 * 9pi = 18pi.")
                    .Verify(() => Integral(a => Dot(V(-3 * Math.Sin(a), 3 * Math.Cos(a)), V(-3 * Math.Sin(a), 3 * Math.Cos(a))), 0, 2 * Math.PI)),
                Q.Num("The divergence is 3 everywhere. What is the flux out of a ball with radius 2? Give the exact answer.", "32pi",
                    "The volume is 4/3 * pi * 8 = 32pi/3, times 3.")
                    .Verify(() => 3 * Integral(r => 4 * Math.PI * r * r, 0, 2)),
                Q.Num("A field of 10 meets an area of 3 at 60 degrees to its normal. What is the flux?", "15",
                    "30 * cos(60 degrees) = 15.")
                    .Verify(() => 30 * Math.Cos(Math.PI / 3)),
            });
    }
}
