using System;
using static FeelTheMath.Learning.CourseChecks;
using static FeelTheMath.Learning.CourseParts;

namespace FeelTheMath.Learning.Calc3
{
    public static partial class Calc3Course
    {
        private static Unit Unit2() => new Unit(2, "Curves and motion in space", "Curves in space",
            "Where you are, how fast you go, how sharply you turn, and how long the way is.",
            quizAfter: new[] { 1, 3 },
            sections: new[]
            {
                S("Position and velocity",
                    new[] { "Vector functions", "Velocity and speed", "From velocity to position" },
                    "r(t) = (x(t), y(t), z(t)) says where you are at time t. Its tip draws a curve.\n" +
                    "To differentiate it, differentiate each part. r'(t) is the velocity, an arrow along the curve, and its length is the speed.\n" +
                    "To go back, integrate each part, and use the starting point for the constants.",
                    "r(t) = (3 cos t, 3 sin t, 4t) is a spiral staircase. Its velocity is (-3 sin t, 3 cos t, 4), so the speed is sqrt(9 + 16) = 5 all the time.",
                    P(Q.Num("r(t) = (t^2, 3t). What is the first number of the velocity at t = 4?", "8",
                            "The derivative of t^2 is 2t, which is 8 at t = 4.")
                        .WithHint("Differentiate t^2, then put in 4.")
                        .Verify(() => D(t => t * t, 4))),
                    Q.Num("r(t) = (3t, 4t, 0). What is the speed?", "5",
                        "The velocity is (3, 4, 0), and its length is 5.")
                        .Verify(() => Length(3, 4, 0)),
                    Q.Num("r(t) = (t, t^2, t^3). What is the third number of r'(2)?", "12",
                        "3t^2 at t = 2 is 12.")
                        .Verify(() => D(t => t * t * t, 2)),
                    Q.Num("The velocity is (2t, 1, 0) and r(0) = (5, 0, 0). What is the first number of r(3)?", "14",
                        "x(t) = t^2 + 5, and x(3) = 14.")
                        .Verify(() => 5 + Integral(t => 2 * t, 0, 3)),
                    Q.Choose("Which way does the velocity point?",
                        "It is the limit of arrows from one point of the curve to the next.",
                        "Along the curve, the way you are going", "To the center of the curve", "Back to the starting point", "Always straight up"),
                    Q.Choose("What is the difference between velocity and speed?",
                        "Velocity is a vector. Speed is one number.",
                        "Velocity has a direction, and speed is only its length", "There is none", "Speed has a direction, and velocity doesn't", "Velocity is always larger")),

                S("Acceleration",
                    new[] { "The derivative of velocity", "Along and across", "Circles" },
                    "Acceleration is the rate of change of the velocity: a = v' = r''.\n" +
                    "It has two jobs. The part along the velocity makes you faster or slower. The part across it bends your path.\n" +
                    "In a circle at constant speed, all of it points to the center, and its size is v^2/R.",
                    "r(t) = (t^2, t): v = (2t, 1) and a = (2, 0). The acceleration is always 2 to the right, even while you mostly move up.",
                    P(Q.Num("r(t) = (t^3, 5t). What is the first number of the acceleration at t = 2?", "12",
                            "3t^2, then 6t, which is 12 at t = 2.")
                        .WithHint("Differentiate t^3 twice.")
                        .Verify(() => Second(t => t * t * t, 2))),
                    Q.Num("You drive at 10 m/s around a curve with the radius 50 m. How large is your acceleration to the center, in m/s^2?", "2",
                        "v^2/R = 100/50 = 2.")
                        .Verify(() => 10 * 10 / 50.0),
                    Q.Num("v = (3, 4) and a = (5, 10). How large is the part of a along v? That is a dot v, divided by |v|.", "11",
                        "(15 + 40)/5 = 11.")
                        .Verify(() => Dot(V(3, 4), V(5, 10)) / Length(3, 4)),
                    Q.Num("v = (0, 2) and a = (6, 3). How large is the part of a across v?", "6",
                        "v points straight up, so the part sideways is 6.")
                        .Verify(() => Length(Cross(V(0, 2, 0), V(6, 3, 0))) / 2),
                    Q.Choose("You drive in a circle at constant speed. Is there an acceleration?",
                        "The speed stays the same, but the direction of the velocity changes all the time.",
                        "Yes, toward the center", "No, because the speed doesn't change", "Yes, along the road", "Yes, away from the center"),
                    Q.Choose("a dot v = 0 all the time. What does that mean?",
                        "Nothing pushes along the path, so you only turn.",
                        "The speed stays the same", "The object stands still", "The path is a straight line", "The speed grows")),

                S("The length of a curve",
                    new[] { "Integrating the speed", "Arc length", "Any speed, same length" },
                    "Distance is speed times time. So the length of a curve is the integral of the speed: L = integral of |r'(t)| dt.\n" +
                    "It doesn't matter how fast you run along the curve: its length stays the same.",
                    "r(t) = (3 cos t, 3 sin t, 4t) for t from 0 to 2pi: the speed is 5, so one turn of the staircase is 5 * 2pi = 10pi long.",
                    P(Q.Num("The speed along a curve is 7 all the time. How long is the curve from t = 0 to t = 3?", "21",
                            "7 * 3 = 21.")
                        .WithHint("Speed times time.")
                        .Verify(() => Integral(t => 7, 0, 3))),
                    Q.Num("r(t) = (2t, 3t, 6t). How long is the curve from t = 0 to t = 2?", "14",
                        "The speed is sqrt(4 + 9 + 36) = 7, and 7 * 2 = 14.")
                        .Verify(() => Integral(t => Length(2, 3, 6), 0, 2)),
                    Q.Num("r(t) = (5 cos t, 5 sin t). How long is the curve from t = 0 to t = pi?", "5pi",
                        "The speed is 5: half a circle with radius 5.")
                        .Verify(() => Integral(t => Length(5 * Math.Sin(t), 5 * Math.Cos(t)), 0, Math.PI)),
                    Q.Num("The speed along a curve is 2t. How long is the curve from t = 0 to t = 6?", "36",
                        "The integral of 2t is t^2, and 6^2 = 36.")
                        .Verify(() => Integral(t => 2 * t, 0, 6)),
                    Q.Choose("You run along the same curve twice as fast. What happens to its length?",
                        "Twice the speed for half the time gives the same distance.",
                        "It stays the same", "It doubles", "It halves", "It grows four times"),
                    Q.Choose("What do you integrate to get the length of a curve?",
                        "Speed times a tiny time is a tiny distance.",
                        "The speed", "The position", "The acceleration", "The height")),

                S("Curvature",
                    new[] { "How sharply it bends", "Circles that fit", "Curvature of a graph" },
                    "Curvature says how sharply a curve bends: how fast its direction turns for each step of length. A straight line has the curvature 0.\n" +
                    "A circle with radius R has the curvature 1/R: small circles bend a lot.\n" +
                    "For any curve it is |v cross a|/|v|^3. Where a graph y = f(x) is level, that is just |f''|.",
                    "y = x^2 is level at x = 0, and f'' = 2. So the curvature there is 2, as in a circle with radius 1/2.",
                    P(Q.Num("What is the curvature of a circle with radius 4?", "1/4",
                            "1/R = 1/4.")
                        .WithHint("One over the radius.")
                        .Verify(() => 1 / 4.0)),
                    Q.Num("A curve has the curvature 0.2 at a point. What is the radius of the circle that fits it best there?", "5",
                        "R = 1/0.2 = 5.")
                        .Verify(() => 1 / 0.2),
                    Q.Num("What is the curvature of y = 3x^2 at x = 0?", "6",
                        "The graph is level there, and f'' = 6.")
                        .Verify(() => Second(x => 3 * x * x, 0)),
                    Q.Num("|v| = 2 and |v cross a| = 12. What is the curvature?", "3/2",
                        "12/2^3 = 12/8 = 3/2.")
                        .Verify(() => 12 / Math.Pow(2, 3)),
                    Q.Choose("What is the curvature of a straight line?",
                        "Its direction never turns.",
                        "0", "1", "It has none, not even 0", "It depends on the slope"),
                    Q.Choose("Which of these bends the most?",
                        "The curvature is 1/R, so the smallest circle has the largest one.",
                        "A circle with radius 1", "A circle with radius 10", "A circle with radius 100", "A straight line")),

                S("Ahead, toward the bend, and up",
                    new[] { "Unit tangent T", "Unit normal N", "Binormal B" },
                    "At each point of a curve you can carry three arrows of length 1 along. T points along the path, N toward the inside of the bend, and B = T cross N is perpendicular to both.\n" +
                    "T is the velocity divided by the speed. N is the direction in which T turns.\n" +
                    "Together they are the driver's view: ahead, toward the bend, and up.",
                    "Run counterclockwise on a flat circle: T points along the circle, N points to the center, and B points straight up all the time.",
                    P(Q.Num("The velocity is (3, 4). What is the first number of the unit tangent T?", "3/5",
                            "Divide by the speed 5: (3/5, 4/5).")
                        .WithHint("Divide the velocity by its length.")
                        .Verify(() => 3 / Length(3, 4))),
                    Q.Num("The velocity is (2, 1, 2). What is the second number of the unit tangent T?", "1/3",
                        "The speed is 3, so T = (2/3, 1/3, 2/3).")
                        .Verify(() => 1 / Length(2, 1, 2)),
                    Q.Num("T is the unit tangent and N the unit normal of a curve. What is T dot N?", "0",
                        "They are perpendicular.")
                        .Verify(() => 0),
                    Q.Num("T and N are perpendicular and have the length 1. How long is T cross N?", "1",
                        "1 * 1 * sin(90 degrees) = 1.")
                        .Verify(() => Length(Cross(V(1, 0, 0), V(0, 1, 0)))),
                    Q.Choose("You drive through a left turn. Where does the unit normal N point?",
                        "The path bends to the left, and N shows the inside of the bend.",
                        "To the left, to the inside of the bend", "To the right, to the outside", "Straight ahead", "Straight up"),
                    Q.Choose("A curve stays flat on the floor. What does its binormal B do?",
                        "T and N lie in the floor, and B is perpendicular to both.",
                        "It points straight up or straight down", "It turns with the curve", "It points to the center", "It points straight ahead")),
            },
            examPool: new[]
            {
                Q.Num("r(t) = (t^2, t^3). What is the second number of the velocity at t = 3?", "27",
                    "3t^2 at t = 3 is 27.")
                    .Verify(() => D(t => t * t * t, 3)),
                Q.Num("r(t) = (6t, 8t, 1). What is the speed?", "10",
                    "The velocity is (6, 8, 0), and its length is 10.")
                    .Verify(() => Length(6, 8, 0)),
                Q.Num("r(t) = (4 cos t, 4 sin t, 3t). How long is the curve from t = 0 to t = 2pi?", "10pi",
                    "The speed is sqrt(16 + 9) = 5, and 5 * 2pi = 10pi.")
                    .Verify(() => Integral(t => Length(4 * Math.Sin(t), 4 * Math.Cos(t), 3), 0, 2 * Math.PI)),
                Q.Num("What is the curvature of y = x^2/10 at x = 0?", "1/5",
                    "The graph is level there, and f'' = 2/10.")
                    .Verify(() => Second(x => x * x / 10, 0)),
                Q.Num("A train takes a curve with the radius 200 m at 30 m/s. How large is its acceleration to the center, in m/s^2?", "9/2",
                    "900/200 = 4.5.")
                    .Verify(() => 30 * 30 / 200.0),
                Q.Num("A ball has the acceleration (0, -10), and its velocity at t = 0 is (5, 20). What is the second number of its velocity at t = 3?", "-10",
                    "20 - 10 * 3 = -10: it is on its way down.")
                    .Verify(() => 20 + Integral(t => -10, 0, 3)),
            });
    }
}
