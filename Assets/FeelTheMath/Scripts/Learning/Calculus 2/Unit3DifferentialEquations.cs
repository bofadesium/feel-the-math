using System;

namespace FeelTheMath.Learning.Calc2
{
    public static partial class Calc2Course
    {
        private static Unit Unit3() => new Unit(3, "Differential equations", "Differential equations",
            "Equations about rates: check solutions, read slope fields, step along with Euler's method, solve separable equations, and model growth.",
            quizAfter: new[] { 1, 3 },
            sections: new[]
            {
                S("Differential equations and their solutions",
                    new[] { "Differential equations introduction", "Verifying solutions for differential equations" },
                    "A differential equation ties a function to its own derivatives, such as dy/dx = -y or y'' + y = 0.\n" +
                    "A solution is a function that makes it true for every x. To check one, differentiate it and substitute into both sides.",
                    "Does y = 3e^(2x) solve dy/dx = 2y? dy/dx = 6e^(2x), and 2y = 6e^(2x). Yes.",
                    P(Q.Choose("Which function solves dy/dx = -y?",
                            "y = 4e^(-x) has dy/dx = -4e^(-x) = -y.",
                            "y = 4e^(-x)", "y = -x", "y = e^x", "y = x^2")
                        .WithHint("Differentiate each choice and compare with -y.")),
                    Q.Num("y = e^(kx) solves y' = 5y. What is k?", "5", "y' = k e^(kx) = k y, so k = 5."),
                    Q.Choose("Does y = sin(2x) solve y'' = -4y?",
                        "y' = 2cos(2x) and y'' = -4sin(2x) = -4y. Yes.",
                        "Yes", "No, y'' = -2y", "No, y'' = 4y", "Only at x = 0"),
                    Q.Num("y = x^2 + C solves dy/dx = 2x and passes through (1, 4). What is C?", "3", "4 = 1 + C, so C = 3."),
                    Q.Num("For which r > 0 does y = e^(rx) solve y'' - 9y = 0?", "3", "y'' = r^2 e^(rx), so r^2 - 9 = 0 and r = 3.")),

                S("Slope fields",
                    new[] { "Sketching slope fields", "Reasoning using slope fields" },
                    "At each point (x, y), draw a short dash with the slope the equation gives there. Solution curves follow the dashes.\n" +
                    "Dashes that only change with x (same slope down each column) mean the equation has no y. Same slope along each row means no x.\n" +
                    "Flat dashes along a horizontal line y = c mean y = c is a constant solution, an equilibrium.",
                    "For dy/dx = y(3 - y): flat dashes along y = 0 and y = 3. Between them the slopes are positive, so curves rise toward 3.",
                    P(Q.Num("What slope is drawn at the point (1, 3) in the slope field for dy/dx = x + y?", "4", "1 + 3 = 4.")
                        .WithHint("Substitute x = 1 and y = 3 into the equation.")),
                    Q.Num("What slope is drawn at the point (2, -1) in the slope field for dy/dx = xy?", "-2", "2 * (-1) = -2."),
                    Q.Choose("In a slope field, the dashes in each vertical column are all parallel: the slope changes only from left to right. Which equation fits?",
                        "The slope depends only on x, so the equation has no y in it.",
                        "dy/dx = cos(x)", "dy/dx = y", "dy/dx = x - y", "dy/dx = y^2"),
                    Q.Choose("For dy/dx = y(3 - y), what does the solution that starts at y = 1 do?",
                        "Between 0 and 3 the slope y(3 - y) is positive, and it fades to 0 near y = 3: the curve rises and levels off at 3.",
                        "It rises toward y = 3", "It falls toward y = 0", "It stays at y = 1", "It grows without bound"),
                    Q.Num("dy/dx = 2y - 6 has one constant solution y = c. What is c?", "3", "A constant has slope 0: 2c - 6 = 0, so c = 3.")),

                S("Euler's method",
                    new[] { "Approximation with Euler's method" },
                    "Walk along the slope field in straight steps. From (x, y), step h to the right and climb h times the slope there:\n" +
                    "x_new = x + h,  y_new = y + h * f(x, y). Repeat.\n" +
                    "Smaller steps are more accurate. If the true solution is concave up, the tangent steps fall below it, so Euler underestimates.",
                    "dy/dx = y, y(0) = 1, h = 0.5: y(0.5) is about 1 + 0.5*1 = 1.5, then y(1) is about 1.5 + 0.5*1.5 = 2.25. The true value is e, about 2.718.",
                    P(Q.Num("dy/dx = x + y with y(0) = 1. Use one Euler step of size 0.1 to estimate y(0.1).", "1.1", "Slope at (0, 1) is 1: y is about 1 + 0.1 * 1 = 1.1.")
                        .WithHint("New y = old y + step size * slope at the old point.")
                        .Verify(() => Euler((x, y) => x + y, 0, 1, 0.1, 1))),
                    Q.Num("dy/dx = 2x with y(1) = 3. Use two Euler steps of size 0.5 to estimate y(2).", "11/2",
                        "Slope 2 at x = 1: y(1.5) is about 3 + 0.5*2 = 4. Slope 3 at x = 1.5: y(2) is about 4 + 0.5*3 = 5.5.")
                        .Verify(() => Euler((x, y) => 2 * x, 1, 3, 0.5, 2)),
                    Q.Num("dy/dx = y with y(0) = 2. Use two Euler steps of size 0.5 to estimate y(1).", "9/2", "2 -> 2 + 0.5*2 = 3 -> 3 + 0.5*3 = 4.5.")
                        .Verify(() => Euler((x, y) => y, 0, 2, 0.5, 2)),
                    Q.Num("dy/dx = x - y with y(0) = 0. Use two Euler steps of size 1 to estimate y(2).", "1", "Slope 0 at (0, 0) gives y(1) about 0; slope 1 at (1, 0) gives y(2) about 1.")
                        .Verify(() => Euler((x, y) => x - y, 0, 0, 1, 2)),
                    Q.Choose("The solution curve is concave up. Euler's method estimates of it...",
                        "Each step follows a tangent line, and tangent lines lie below a curve that bends upward.",
                        "underestimate", "overestimate", "are exact", "alternate above and below")),

                S("Separation of variables",
                    new[] { "Separation of variables", "Particular solutions to differential equations" },
                    "If dy/dx = g(x) h(y), put all the y's with dy and the x's with dx: integral of dy/h(y) = integral of g(x) dx. Integrate both sides, with one + C.\n" +
                    "An initial condition such as y(0) = 3 fixes C, giving the particular solution. Then solve for y.",
                    "dy/dx = x/y, y(0) = 2: y dy = x dx, so y^2/2 = x^2/2 + C. At (0, 2), C = 2, so y = sqrt(x^2 + 4).",
                    P(Q.Expr("Solve dy/dx = 3x^2 with y(0) = 5. Find y.", "x^3 + 5", "y = x^3 + C, and y(0) = 5 gives C = 5.")
                        .WithHint("Integrate both sides, then use the point (0, 5) to find C.")
                        .Verify(x => Solve((t, y) => 3 * t * t, 0, 5, x))),
                    Q.Expr("Solve dy/dx = 2y with y(0) = 3. Find y.", "3e^(2x)", "dy/y = 2 dx gives ln|y| = 2x + C, so y = A e^(2x), and A = 3.")
                        .Verify(x => Solve((t, y) => 2 * y, 0, 3, x)),
                    Q.Expr("Solve dy/dx = xy with y(0) = 1. Find y.", "e^(x^2/2)", "dy/y = x dx gives ln|y| = x^2/2 + C. y(0) = 1 gives C = 0.")
                        .Verify(x => Solve((t, y) => t * y, 0, 1, x)),
                    Q.Expr("Solve dy/dx = x/y with y(0) = 3 and y > 0. Find y.", "sqrt(x^2 + 9)", "y dy = x dx: y^2 = x^2 + C, and C = 9.")
                        .Verify(x => Solve((t, y) => t / y, 0, 3, x)),
                    Q.Choose("Separating the variables in dy/dx = y cos(x) gives...",
                        "Divide by y and multiply by dx: dy/y = cos(x) dx. Then ln|y| = sin(x) + C.",
                        "dy/y = cos(x) dx", "y dy = cos(x) dx", "dy = y cos(x)", "dy/cos(x) = y dx")),

                S("Exponential models",
                    new[] { "Exponential models" },
                    "\"The rate of change is proportional to the amount\" is dy/dt = ky, and its solutions are y = y0 e^(kt).\n" +
                    "k > 0 is growth, k < 0 decay. A doubling time T means e^(kT) = 2, so k = ln(2)/T; a half-life works the same way with 1/2.\n" +
                    "Newton's law of cooling, dT/dt = -k(T - room temperature), is the same idea applied to the gap to room temperature.",
                    "Bacteria double every 3 hours: k = ln(2)/3. After 12 hours (4 doublings) there are 2^4 = 16 times as many.",
                    P(Q.Num("dP/dt = 0.2P and P(0) = 100. Find P(10).", "100e^2", "P = 100e^(0.2t), so P(10) = 100e^2, about 738.9.")
                        .WithHint("The solution is P(0) e^(kt). Put in k = 0.2 and t = 10.")
                        .Verify(() => Solve((t, p) => 0.2 * p, 0, 100, 10))),
                    Q.Num("A population grows by dP/dt = kP and doubles every 5 years. Find k.", "ln(2)/5", "e^(5k) = 2, so k = ln(2)/5, about 0.139 per year."),
                    Q.Num("A substance has a half-life of 10 years. Starting from 80 g, how many grams are left after 30 years?", "10", "Three half-lives: 80 -> 40 -> 20 -> 10 g."),
                    Q.Num("y' = ky, y(0) = 4 and y(1) = 12. Find y(2).", "36", "Each unit of time multiplies y by e^k = 12/4 = 3, so y(2) = 12 * 3 = 36."),
                    Q.Choose("Newton's law of cooling, dT/dt = -k(T - 20) with k > 0, says...",
                        "The gap T - 20 satisfies (gap)' = -k(gap), so it decays exponentially and T levels off at 20.",
                        "the gap between T and 20 shrinks exponentially", "the temperature falls at a constant rate", "the temperature drops to 0", "the temperature oscillates around 20")),

                S("Logistic models",
                    new[] { "Logistic models" },
                    "Growth that runs out of room: dP/dt = kP(1 - P/L). Small P grows almost exponentially; near the carrying capacity L growth stops.\n" +
                    "Solutions starting between 0 and L rise toward L; above L they fall toward L.\n" +
                    "P grows fastest at P = L/2, where the curve has its inflection point.",
                    "dP/dt = 0.5P(1 - P/1000): carrying capacity 1000, fastest growth at P = 500, and lim t->inf of P(t) = 1000 for any P(0) > 0.",
                    P(Q.Num("dP/dt = 0.3P(1 - P/600). What is the carrying capacity?", "600", "Growth stops when 1 - P/600 = 0, at P = 600.")
                        .WithHint("Where does the factor (1 - P/L) become zero?")),
                    Q.Num("dP/dt = 0.3P(1 - P/600). At what population is P growing fastest?", "300", "Half the carrying capacity: 600/2 = 300."),
                    Q.Num("dP/dt = 2P(1 - P/50) and P(0) = 10. Find lim t->inf of P(t).", "50", "A positive start below the carrying capacity rises toward it: 50."),
                    Q.Num("dP/dt = 0.01P(200 - P). How fast is P growing when P = 100?", "100", "0.01 * 100 * (200 - 100) = 100 per unit of time."),
                    Q.Choose("A logistic population starts above its carrying capacity. Over time it...",
                        "Above L the factor (1 - P/L) is negative, so P decreases, slowing as it nears L.",
                        "decreases toward the carrying capacity", "grows without bound", "drops to 0", "stays where it started")),
            },
            examPool: new[]
            {
                Q.Num("dy/dx = x + 2y with y(0) = 1. Use two Euler steps of size 0.5 to estimate y(1).", "17/4",
                    "Slope 2 at (0, 1): y(0.5) is about 2. Slope 4.5 at (0.5, 2): y(1) is about 2 + 2.25 = 4.25.")
                    .Verify(() => Euler((x, y) => x + 2 * y, 0, 1, 0.5, 2)),
                Q.Expr("Solve dy/dx = 4y with y(0) = 2. Find y.", "2e^(4x)", "Exponential growth with k = 4 and y(0) = 2.")
                    .Verify(x => Solve((t, y) => 4 * y, 0, 2, x)),
                Q.Num("A population follows dP/dt = 0.04P(1 - P/2500). What is its carrying capacity?", "2500", "The L in dP/dt = kP(1 - P/L)."),
                Q.Num("A sample decays exponentially with a half-life of 6 hours. What fraction of it remains after 18 hours?", "1/8", "Three half-lives: (1/2)^3 = 1/8."),
                Q.Expr("Solve dy/dx = 6x^2 with y(1) = 0. Find y.", "2x^3 - 2", "y = 2x^3 + C, and 0 = 2 + C gives C = -2.")
                    .Verify(x => Solve((t, y) => 6 * t * t, 1, 0, x)),
                Q.Num("What slope is drawn at (3, 2) in the slope field for dy/dx = x^2 - y^2?", "5", "9 - 4 = 5."),
            });
    }
}
