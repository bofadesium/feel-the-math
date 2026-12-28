using System;
using static FeelTheMath.Learning.CourseChecks;
using static FeelTheMath.Learning.CourseParts;

namespace FeelTheMath.Learning.Odes
{
    public static partial class OdeCourse
    {
        private static Unit Unit6() => new Unit(6, "Systems of equations", "Systems",
            "Foxes and rabbits, drones and weather: several things that change each other, and a picture of all they can do.",
            quizAfter: new[] { 1, 3 },
            sections: new[]
            {
                S("Two at once",
                    new[] { "Functions that need each other", "From second order to a system", "Equilibrium" },
                    "Often several things change together: foxes and rabbits, two tanks, place and speed. Each gets its own equation, like x' = 2x - y and y' = x.\n" +
                    "A second-order equation becomes a system, too. Call the speed v: then y'' = -4y turns into y' = v and v' = -4y.\n" +
                    "In an equilibrium, all derivatives are 0 at once.",
                    "x' = 3 - x and y' = x - y: the first gives x = 3, and then the second gives y = 3. That is the equilibrium.",
                    P(Q.Num("x' = 2x + y. What is x' at x = 3 and y = 4?", "10",
                            "6 + 4 = 10.")
                        .WithHint("Put both numbers in.")
                        .Verify(() => 2 * 3 + 4.0)),
                    Q.Num("y'' + 5y' + 6y = 0 with v = y' becomes v' = -6y + kv. What is k?", "-5",
                        "y'' = -6y - 5y'.")
                        .Verify(() => -5),
                    Q.Num("x' = 8 - 2x and y' = x - y. What is y in the equilibrium?", "4",
                        "x = 4, and y = x.")
                        .Verify(() => Follow((t, u) => V(8 - 2 * u[0], u[0] - u[1]), V(0, 0), 0, 20)[1]),
                    Q.Num("x' = y and y' = -9x give x'' = kx. What is k?", "-9",
                        "x'' = y' = -9x.")
                        .Verify(() => -9),
                    Q.Choose("Why turn a second-order equation into a system?",
                        "Computers and matrices only need to know one form.",
                        "All systems of first order can be treated the same way", "It has fewer unknowns", "The solution becomes a number", "The starting values disappear"),
                    Q.Choose("x counts rabbits and y counts foxes, and x' = 2x - xy. What does -xy stand for?",
                        "The more there are of both, the more often they meet.",
                        "Rabbits that meet foxes get eaten", "New rabbits are born", "Foxes starve", "Foxes are born")),

                S("Eigenvalues solve it",
                    new[] { "x' = Ax", "Along the eigenvectors", "Adding the parts" },
                    "Write the system as x' = Ax with a matrix A, and try x = e^(kt) v. It works exactly if Av = kv: k is an eigenvalue, and v is its eigenvector.\n" +
                    "The general solution adds these parts: x = c1 e^(k1 t) v1 + c2 e^(k2 t) v2.\n" +
                    "The start says how much of each part you need.",
                    "A has the rows (1, 2), (2, 1): 3 belongs to (1, 1), and -1 to (1, -1). So x = c1 e^(3t) (1, 1) + c2 e^(-t) (1, -1).",
                    P(Q.Num("Av = -2v. The solution of x' = Ax that starts at v is e^(kt) v. What is k?", "-2",
                            "The eigenvalue goes into the exponent.")
                        .WithHint("k is the eigenvalue.")
                        .Verify(() => -2)),
                    Q.List("x' = Ax, and A has the rows (4, 1) and (2, 3). Which two numbers stand before t in the exponents?",
                        "The eigenvalues: trace 7 and determinant 10 give 5 and 2.",
                        "5", "2"),
                    Q.Num("x = c1 e^(3t) (1, 1) + c2 e^(-t) (1, -1) starts at (6, 2). What is c1?", "4",
                        "c1 + c2 = 6 and c1 - c2 = 2.")
                        .Verify(() => Solve(Rows(V(1, 1), V(1, -1)), V(6, 2))[0]),
                    Q.Num("A has the rows (1, 3) and (1, -1). What is its positive eigenvalue?", "2",
                        "Trace 0 and determinant -4: k^2 = 4.")
                        .Verify(() => LargestEigenvalue(V(1 + 1, 3), V(1, -1 + 1)) - 1),
                    Q.Choose("A solution of x' = Ax starts exactly on an eigenvector. Which path does it take?",
                        "Ax points along the same line.",
                        "It stays on that line", "It runs in a circle", "It jumps to the other eigenvector", "It never moves"),
                    Q.Choose("The eigenvalues are 3 and -1. Which part do you see in the long run?",
                        "The other one fades.",
                        "The part with e^(3t)", "The part with e^(-t)", "Both equally", "Neither")),

                S("The phase plane",
                    new[] { "Nodes", "Saddles", "Spirals and loops" },
                    "Draw y against x, without t. That is the phase plane, and each start gives one path.\n" +
                    "Two negative eigenvalues: all paths run into the origin, a stable node. Two positive ones: they all run out. Mixed signs: a saddle, in along one line and out along another.\n" +
                    "Complex ones give spirals, inward if the real part is negative. If the real part is 0, the paths are closed loops.",
                    "y'' + 2y' + 5y = 0 has the eigenvalues -1 + 2i and -1 - 2i: a spiral into the origin. It is a swing that fades.",
                    P(Q.Num("A has the rows (0, 1) and (-4, 0), and its eigenvalues solve k^2 = c. What is c?", "-4",
                            "Trace 0 and determinant 4, so k = 2i or -2i: closed loops.")
                        .WithHint("k^2 - trace * k + det = 0.")
                        .Verify(() => -Det(V(0, 1), V(-4, 0)))),
                    Q.Num("The eigenvalues are -1 + 3i and -1 - 3i. How long does one turn of the spiral take? Give the exact answer.", "2pi/3",
                        "It turns with 3 per unit of time, so 2pi/3.")
                        .Verify(() => 2 * Math.PI / 3),
                    Q.Num("The determinant of A is -6, and one eigenvalue is 2. What is the other?", "-3",
                        "Their product is -6: a saddle.")
                        .Verify(() => -6 / 2.0),
                    Q.Num("x' = x and y' = -y start at (2, 3). What is x * y at every later time?", "6",
                        "2e^t * 3e^(-t) = 6. The paths are hyperbolas.")
                        .Verify(() => { var p = Follow((t, u) => V(u[0], -u[1]), V(2, 3), 0, 1.7); return p[0] * p[1]; }),
                    Q.Choose("The eigenvalues are 2 and -3. What is the origin?",
                        "Out along one line, and in along the other.",
                        "A saddle", "A stable node", "A spiral", "The center of closed loops"),
                    Q.Choose("The eigenvalues are 4i and -4i. What do the paths look like?",
                        "Nothing grows, and nothing fades.",
                        "Closed loops around the origin", "Straight lines into the origin", "Spirals that run outward", "A saddle")),

                S("Stable or not?",
                    new[] { "Negative real parts", "Trace and determinant", "Steering drones" },
                    "An equilibrium is stable if all eigenvalues have negative real parts: then every small push dies out.\n" +
                    "For a 2 by 2 matrix you needn't compute them. It is stable exactly if the trace is negative and the determinant is positive.\n" +
                    "Engineers steer drones and airplanes that way: they build A so that it is stable.",
                    "The rows (-3, 1), (2, -4): the trace is -7 and the determinant is 10, so it is stable. The eigenvalues are -2 and -5.",
                    P(Q.Num("A has the rows (-2, 3) and (1, -5). What is its trace?", "-7",
                            "-2 - 5 = -7. The determinant is 7, so it is stable.")
                        .WithHint("Add the numbers on the diagonal.")
                        .Verify(() => -2 - 5.0)),
                    Q.Num("A has the rows (-1, k) and (2, -4). At which k does the determinant become 0, the border of stability?", "2",
                        "4 - 2k = 0.")
                        .Verify(() => 4 / 2.0),
                    Q.Num("A has the rows (k, 1) and (-50, -3), and must have a negative trace. From which k on does that fail?", "3",
                        "k - 3 must be below 0.")
                        .Verify(() => 3),
                    Q.Num("The eigenvalues are -0.5 and -4. After a long time the path comes closer like e^(-at). What is a?", "0.5",
                        "The slowest part is the last one you see.")
                        .Verify(() => 0.5),
                    Q.Choose("The trace is 3 and the determinant is 2. What is the equilibrium?",
                        "The eigenvalues are 1 and 2: everything runs away.",
                        "Unstable", "Stable", "A saddle", "The center of closed loops"),
                    Q.Choose("The determinant is negative. What is the equilibrium?",
                        "The eigenvalues have different signs.",
                        "A saddle, so it is unstable", "Stable", "A spiral", "The center of closed loops")),

                S("When it isn't linear",
                    new[] { "Zoom in", "The matrix of partial derivatives", "Foxes and rabbits" },
                    "Real systems are rarely linear. But close to an equilibrium, every smooth system looks linear.\n" +
                    "Take all partial derivatives there. They form a matrix, the Jacobian, and its eigenvalues usually say if the equilibrium is stable.\n" +
                    "Far away anything can happen: loops, several equilibria, even chaos, as in the weather.",
                    "x' = x(3 - x - y), y' = y(x - 1): with both alive, x = 1 and y = 2. There the matrix has the rows (-1, -1), (2, 0): trace -1 and determinant 2, so it is stable.",
                    P(Q.Num("x' = x(4 - y) and y' = y(x - 2). What is x in the equilibrium where neither is 0?", "2",
                            "y' = 0 with y other than 0 means x = 2.")
                        .WithHint("x - 2 must be 0.")
                        .Verify(() => 2)),
                    Q.Num("x' = 6x - 2xy and y' = xy - 5y. What is y in the equilibrium where neither is 0?", "3",
                        "6 - 2y = 0.")
                        .Verify(() => 6 / 2.0),
                    Q.Num("x' = x^2 - y. What is the partial derivative of the right side with respect to x, at x = 3?", "6",
                        "2x = 6.")
                        .Verify(() => Dx((x, y) => x * x - y, 3, 1)),
                    Q.Num("A swing obeys y'' = -sin y. Close to y = 0, sin y is about ky. What is k?", "1",
                        "The slope of the sine at 0 is cos 0 = 1.")
                        .Verify(() => D(Math.Sin, 0)),
                    Q.Choose("What does the matrix of partial derivatives give you at an equilibrium?",
                        "It is the tangent plane of the system.",
                        "The linear system that fits best there", "The exact solution everywhere", "The number of equilibria", "The starting values"),
                    Q.Choose("Foxes and rabbits go up and down in turns, again and again. What does their path look like in the phase plane?",
                        "After one round they are back where they were.",
                        "A closed loop", "A straight line", "A single point", "A parabola")),
            },
            examPool: new[]
            {
                Q.Num("x' = 10 - 5x and y' = x - 2y. What is y in the equilibrium?", "1",
                    "x = 2, and 2y = x.")
                    .Verify(() => Follow((t, u) => V(10 - 5 * u[0], u[0] - 2 * u[1]), V(0, 0), 0, 20)[1]),
                Q.Num("x' = Ax, and A has the rows (2, 1) and (1, 2). What is the larger number before t in the exponents?", "3",
                    "The eigenvalues are 3 and 1.")
                    .Verify(() => LargestEigenvalue(V(2, 1), V(1, 2))),
                Q.Num("A has the rows (-6, 2) and (1, -3). What is its determinant?", "16",
                    "18 - 2 = 16. The trace is negative, so it is stable.")
                    .Verify(() => Det(V(-6, 2), V(1, -3))),
                Q.Num("x = c1 e^(2t) (1, 0) + c2 e^t (1, 1) starts at (5, 3). What is c1?", "2",
                    "c2 = 3, and c1 + c2 = 5.")
                    .Verify(() => Solve(Rows(V(1, 1), V(0, 1)), V(5, 3))[0]),
                Q.Num("x' = 8x - 4xy and y' = xy - 3y. What is x in the equilibrium where neither is 0?", "3",
                    "x - 3 = 0.")
                    .Verify(() => 3),
                Q.Num("y'' + 7y' + 2y = 0 with v = y' becomes v' = ky - 7v. What is k?", "-2",
                    "y'' = -2y - 7y'.")
                    .Verify(() => -2),
            });
    }
}
