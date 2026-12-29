using System;
using static FeelTheMath.Learning.CourseChecks;
using static FeelTheMath.Learning.CourseParts;

namespace FeelTheMath.Learning.Odes
{
    public static partial class OdeCourse
    {
        /// <summary>y(end) for y'' = f(t, y, y'), from y(0) and y'(0).</summary>
        private static double Follow2(Func<double, double, double, double> f, double y0, double v0, double end) =>
            Follow((t, y) => V(y[1], f(t, y[0], y[1])), V(y0, v0), 0, end)[0];

        private static Unit Unit3() => new Unit(3, "Second-order linear equations", "Second-order equations",
            "Equations with y'': the key is one quadratic equation, and its roots tell you everything.",
            quizAfter: new[] { 1, 3 },
            sections: new[]
            {
                S("Try e^(rt)",
                    new[] { "The characteristic equation", "Two roots, two solutions", "Adding solutions" },
                    "Take ay'' + by' + cy = 0 and try y = e^(rt). Each derivative brings down one r, and what is left is ar^2 + br + c = 0: the characteristic equation.\n" +
                    "Two real roots r and s give y = A e^(rt) + B e^(st).\n" +
                    "The equation is linear, so sums and multiples of solutions are solutions, too. That is called superposition.",
                    "y'' - 5y' + 6y = 0: r^2 - 5r + 6 = 0 gives 2 and 3. So y = A e^(2t) + B e^(3t).",
                    P(Q.List("y'' - 3y' + 2y = 0. What are the roots of the characteristic equation?",
                            "(r - 1)(r - 2) = 0.",
                            "1", "2")
                        .WithHint("Write r^2 - 3r + 2 = 0, and factor.")),
                    Q.List("y'' + 5y' + 4y = 0. What are the roots of the characteristic equation?",
                        "(r + 1)(r + 4) = 0.",
                        "-1", "-4"),
                    Q.Num("y'' = 9y. What is the positive root of the characteristic equation?", "3",
                        "r^2 = 9.")
                        .Verify(() => Math.Log(Follow2((t, y, v) => 9 * y, 1, 0, 6) / Follow2((t, y, v) => 9 * y, 1, 0, 5))),
                    Q.Num("The roots are -2 and 5, and the equation is y'' + by' + cy = 0. What is c?", "-10",
                        "(r + 2)(r - 5) = r^2 - 3r - 10.")
                        .Verify(() => -2 * 5.0),
                    Q.Choose("Both roots are negative. What does every solution do in the long run?",
                        "e^(-2t) and its friends all fade.",
                        "It goes to 0", "It grows without limit", "It swings forever", "It goes to 1"),
                    Q.Choose("u and w both solve y'' + 3y' + 2y = 0. What solves it, too?",
                        "Sums and multiples of solutions are solutions.",
                        "3u - 2w", "u times w", "u + 1", "u/w")),

                S("Two starting values",
                    new[] { "Place and speed", "Solving for A and B", "Exactly one solution" },
                    "Order two means two constants, A and B. So you need two facts: where you start, y(0), and how fast, y'(0).\n" +
                    "Put t = 0 into y and into y'. That gives two equations for A and B.\n" +
                    "Then there is exactly one solution.",
                    "y = A e^(2t) + B e^(3t) with y(0) = 1 and y'(0) = 0: A + B = 1 and 2A + 3B = 0. So A = 3 and B = -2.",
                    P(Q.Num("y = A e^t + B e^(-t), y(0) = 6 and y'(0) = 2. What is A?", "4",
                            "A + B = 6 and A - B = 2.")
                        .WithHint("At t = 0: A + B = 6, and from y': A - B = 2.")
                        .Verify(() => Solve(Rows(V(1, 1), V(1, -1)), V(6, 2))[0])),
                    Q.Num("y = A e^(2t) + B e^(5t), y(0) = 3 and y'(0) = 9. What is B?", "1",
                        "A + B = 3 and 2A + 5B = 9 give 3B = 3.")
                        .Verify(() => Solve(Rows(V(1, 1), V(2, 5)), V(3, 9))[1]),
                    Q.Num("y'' = 4y, y(0) = 3 and y'(0) = 0. So y = A e^(2t) + B e^(-2t). What is A?", "3/2",
                        "A + B = 3 and A = B.")
                        .Verify(() => Solve(Rows(V(1, 1), V(2, -2)), V(3, 0))[0]),
                    Q.Num("y'' = -10, y(0) = 0 and y'(0) = 20. What is y(3)?", "15",
                        "y = 20t - 5t^2 = 60 - 45.")
                        .Verify(() => Follow2((t, y, v) => -10, 0, 20, 3)),
                    Q.Choose("Why does a second-order equation need two starting values?",
                        "One for A, and one for B.",
                        "Its solution has two free constants", "It has two unknown functions", "It is about two variables", "The second one is only a check"),
                    Q.Choose("You throw a ball straight up. Which two facts fix its whole flight?",
                        "Gravity does the rest.",
                        "Its starting height and its starting speed", "Its mass and its size", "Only its starting height", "Only its starting speed")),

                S("Complex roots mean waves",
                    new[] { "Roots a + bi", "e^(at) cos(bt)", "Growing or fading" },
                    "If the roots are a + bi and a - bi, the solutions are e^(at) cos(bt) and e^(at) sin(bt).\n" +
                    "b says how fast it swings. a says if the swings grow (a > 0), fade (a < 0) or stay (a = 0).\n" +
                    "The bridge is Euler's formula: e^(ix) = cos x + i sin x.",
                    "y'' + 2y' + 5y = 0 has the roots -1 + 2i and -1 - 2i. So y = e^(-t)(A cos 2t + B sin 2t): a wave that fades.",
                    P(Q.Num("y'' + 9y = 0 has the solutions cos(bt) and sin(bt), with a positive b. What is b?", "3",
                            "r^2 = -9, so r = 3i or -3i.")
                        .WithHint("Solve r^2 = -9.")
                        .Verify(() => Math.Sqrt(-Second(t => Math.Cos(3 * t), 0)))),
                    Q.Num("y'' + 4y' + 13y = 0 has the roots a + bi and a - bi. What is a?", "-2",
                        "The two roots add up to -4.")
                        .Verify(() => -4 / 2.0),
                    Q.Num("y'' + 2y' + 17y = 0 has the roots a + bi and a - bi. What is the positive b?", "4",
                        "(r + 1)^2 = -16.")
                        .Verify(() => Math.Sqrt(4 * 17 - 2 * 2) / 2),
                    Q.Num("y'' + 4y = 0, y(0) = 3 and y'(0) = 0. What is y(pi)?", "3",
                        "y = 3 cos 2t, and cos(2pi) = 1.")
                        .Verify(() => Follow2((t, y, v) => -4 * y, 3, 0, Math.PI)),
                    Q.Choose("The roots are 0.5 + 3i and 0.5 - 3i. What does the solution do?",
                        "The real part 0.5 is positive.",
                        "It swings, and the swings grow", "It swings, and the swings fade", "It swings evenly forever", "It doesn't swing"),
                    Q.Choose("What is e^(i pi)?",
                        "cos(pi) + i sin(pi) = -1 + 0.",
                        "-1", "1", "i", "0")),

                S("A double root",
                    new[] { "One root twice", "The extra t", "The border case" },
                    "If the characteristic equation has only one root r, counted twice, then e^(rt) is just one solution. The second one is t e^(rt).\n" +
                    "So y = (A + Bt) e^(rt).\n" +
                    "This is the border between two real roots and waves. The sign of b^2 - 4ac decides: positive, zero or negative.",
                    "y'' + 6y' + 9y = 0: (r + 3)^2 = 0, so r = -3 twice, and y = (A + Bt) e^(-3t).",
                    P(Q.Num("y'' - 4y' + 4y = 0. What is the double root?", "2",
                            "(r - 2)^2 = 0.")
                        .WithHint("Write r^2 - 4r + 4 as a square.")
                        .Verify(() => 4 / 2.0)),
                    Q.Num("y'' + 10y' + cy = 0 has a double root. What is c?", "25",
                        "(r + 5)^2 = r^2 + 10r + 25.")
                        .Verify(() => 10 * 10 / 4.0),
                    Q.Num("y = (A + Bt) e^(-2t), y(0) = 3 and y'(0) = 0. What is B?", "6",
                        "A = 3, and y'(0) = B - 2A = 0.")
                        .Verify(() => Follow2((t, y, v) => -4 * v - 4 * y, 3, 0, 1) * Math.Exp(2) - 3),
                    Q.Num("y'' + by' + 16y = 0 has a double root, and b is positive. What is b?", "8",
                        "b^2 = 4 * 16.")
                        .Verify(() => Math.Sqrt(4 * 16)),
                    Q.Choose("For y'' + by' + cy = 0, b^2 - 4c is negative. What do the solutions do?",
                        "The roots are complex.",
                        "They swing", "They don't swing", "They are straight lines", "There are none"),
                    Q.Choose("r = -1 is a double root. What is the general solution?",
                        "The second solution needs the extra t.",
                        "(A + Bt) e^(-t)", "A e^(-t) + B e^(-t)", "A e^(-t) + B e^t", "A cos t + B sin t")),

                S("A push from outside",
                    new[] { "One particular solution", "Guess the same kind", "Add the free solutions" },
                    "If the right side isn't 0, it is a push from outside. Find one particular solution, and add all solutions of the equation without the push.\n" +
                    "Guess the same kind as the push: a number for a number, a line for a line, K e^(3t) for e^(3t), sine and cosine for a sine. Then find its numbers.\n" +
                    "If the guess already solves the equation without the push, multiply it by t.",
                    "y'' + 3y' + 2y = 10: try y = K. Then 2K = 10, so K = 5, and y = 5 + A e^(-t) + B e^(-2t).",
                    P(Q.Num("y'' + y' + 4y = 20 has a constant as a particular solution. Which one?", "5",
                            "For a constant, y'' and y' are 0, so 4K = 20.")
                        .WithHint("The derivatives of a constant are 0.")
                        .Verify(() => Follow2((t, y, v) => 20 - v - 4 * y, 0, 0, 60))),
                    Q.Num("y'' + y = 20e^(3t), and the guess is K e^(3t). What is K?", "2",
                        "9K + K = 20.")
                        .Verify(() => 20 / (Second(t => Math.Exp(3 * t), 0) + 1)),
                    Q.Num("y'' + 2y' + y = 6t, and the guess is at + b. What is b?", "-12",
                        "2a + at + b = 6t gives a = 6 and b = -12.")
                        .Verify(() => Follow2((t, y, v) => 6 * t - 2 * v - y, 0, 0, 30) - 6 * 30),
                    Q.Num("y'' + 4y = 5 sin 3t, and the guess is K sin 3t. What is K?", "-1",
                        "-9K + 4K = 5.")
                        .Verify(() => 5 / (-9 + 4.0)),
                    Q.Choose("y'' + y = cos t. Why isn't A cos t + B sin t a good guess?",
                        "Put it in, and the left side is 0. So multiply it by t.",
                        "It already solves the equation without the push", "It has too many constants", "It is never negative", "It has the wrong period"),
                    Q.Choose("How do you get all solutions of an equation with a push?",
                        "Two solutions differ by a solution without the push.",
                        "One particular solution, plus all solutions without the push", "Only the particular solution", "Twice the particular solution", "The particular solution times e^t")),
            },
            examPool: new[]
            {
                Q.List("y'' - y' - 6y = 0. What are the roots of the characteristic equation?",
                    "(r - 3)(r + 2) = 0.",
                    "3", "-2"),
                Q.Num("y'' + 25y = 0 has the solutions cos(bt) and sin(bt), with a positive b. What is b?", "5",
                    "r^2 = -25.")
                    .Verify(() => Math.Sqrt(-Second(t => Math.Cos(5 * t), 0))),
                Q.Num("y = A e^t + B e^(-2t), y(0) = 4 and y'(0) = 1. What is A?", "3",
                    "A + B = 4 and A - 2B = 1 give B = 1.")
                    .Verify(() => Solve(Rows(V(1, 1), V(1, -2)), V(4, 1))[0]),
                Q.Num("y'' + 12y' + cy = 0 has a double root. What is c?", "36",
                    "(r + 6)^2 = r^2 + 12r + 36.")
                    .Verify(() => 12 * 12 / 4.0),
                Q.Num("y'' + 5y' + 6y = 18 has a constant as a particular solution. Which one?", "3",
                    "6K = 18.")
                    .Verify(() => Follow2((t, y, v) => 18 - 5 * v - 6 * y, 0, 0, 20)),
                Q.Num("y'' + 6y' + 10y = 0 has the roots a + bi and a - bi. What is a?", "-3",
                    "The two roots add up to -6.")
                    .Verify(() => -6 / 2.0),
            });
    }
}
