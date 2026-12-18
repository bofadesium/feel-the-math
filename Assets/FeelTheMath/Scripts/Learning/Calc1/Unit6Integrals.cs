using System;

namespace FeelTheMath.Learning.Calc1
{
    public static partial class Calc1Course
    {
        private static Unit Unit6() => new Unit(6, "Integrals", "Integrals",
            "Adding up change: Riemann sums, the definite integral, the fundamental theorem of calculus, antiderivatives and substitution.",
            quizAfter: new[] { 2, 4, 6 },
            sections: new[]
            {
                S("Accumulating change",
                    new[] { "Accumulation of change" },
                    "If you know a rate, the area under its graph is the total change. Speed times time is distance; flow rate times time is volume.\n" +
                    "When the rate varies, cut the time into pieces and add rate times time for each piece. That sum becomes an integral.",
                    "A car drives 20 m/s for 10 s, then 30 m/s for 5 s: the area under the speed graph is 200 + 150 = 350 m travelled.",
                    P(Q.Num("Water flows into a tank at 5 L/min for 6 minutes, then at 2 L/min for 4 minutes. How many litres flow in?", "38",
                            "Area under the rate graph: 5 * 6 + 2 * 4 = 30 + 8 = 38 L.")
                        .WithHint("Rate times time for each part, then add.")),
                    Q.Choose("r(t) is the rate water leaks from a tank, in litres per hour. What does the area under r from t = 0 to t = 3 mean?",
                        "Litres per hour times hours is litres: the total amount that leaked in the first 3 hours.",
                        "The litres that leaked in the first 3 hours", "The leak rate at t = 3", "The litres left in the tank", "The average leak rate"),
                    Q.Num("A cyclist rides at 6 m/s for 20 s, then at 4 m/s for 30 s. How far do they go, in metres?", "240",
                        "6 * 20 + 4 * 30 = 120 + 120 = 240 m.")),

                S("Riemann sums",
                    new[] { "Left and right Riemann sums", "Over- and under-estimation of Riemann sums", "Midpoint & trapezoidal sums" },
                    "Split [a, b] into n strips of width dx = (b - a)/n. Each rectangle's height comes from the left end, the right end or the midpoint of its strip. " +
                    "Trapezoids use both ends: the trapezoidal sum is the average of the left and right sums.\n" +
                    "For an increasing f, left sums underestimate and right sums overestimate. For a decreasing f it's the other way round.",
                    "f(x) = x^2 on [0, 2] with 2 strips (dx = 1): left sum = 1*(0 + 1) = 1, right sum = 1*(1 + 4) = 5, trapezoid = 3. The true area is 8/3.",
                    P(Q.Num("Find the left Riemann sum of f(x) = x^2 on [0, 2] with 2 equal rectangles.", "1",
                            "dx = 1, heights f(0) = 0 and f(1) = 1, so 1*(0 + 1) = 1.")
                        .WithHint("Width 1. Take heights at the left ends: x = 0 and x = 1.")
                        .Verify(() => FeelTheMath.Maths.Calculus.RiemannSum(x => x * x, 0, 2, 2, FeelTheMath.Maths.RiemannRule.Left))),
                    Q.Num("Find the midpoint sum of f(x) = x^2 on [0, 4] with 2 rectangles.", "20",
                        "dx = 2, midpoints 1 and 3: 2*(1 + 9) = 20.")
                        .Verify(() => FeelTheMath.Maths.Calculus.RiemannSum(x => x * x, 0, 4, 2, FeelTheMath.Maths.RiemannRule.Midpoint)),
                    Q.Num("Find the trapezoidal sum of f(x) = x^2 on [0, 2] with 2 trapezoids.", "3",
                        "The average of the left sum (1) and the right sum (5) is 3."),
                    Q.Choose("f is decreasing on [a, b]. A right Riemann sum is...",
                        "On a falling curve each right end is the lowest point of its strip, so every rectangle sits under the curve.",
                        "an underestimate", "an overestimate", "exact", "impossible to judge")),

                S("Summation notation and the definite integral",
                    new[] { "Summation notation", "Riemann sums in summation notation", "Definite integral as the limit of a Riemann sum" },
                    "sum from i = 1 to n of a_i means a_1 + a_2 + ... + a_n.\n" +
                    "A right Riemann sum is: sum from i = 1 to n of f(a + i*dx) * dx, with dx = (b - a)/n.\n" +
                    "The definite integral from a to b of f(x) dx is the limit of these sums as n -> inf: the exact signed area.",
                    "sum from i = 1 to 3 of i^2 = 1 + 4 + 9 = 14. And lim n->inf sum from i = 1 to n of (i/n)^2 (1/n) = integral from 0 to 1 of x^2 dx.",
                    P(Q.Num("Evaluate the sum from i = 1 to 4 of (2i + 1).", "24", "3 + 5 + 7 + 9 = 24.")
                        .WithHint("Write out the four terms for i = 1, 2, 3, 4.")),
                    Q.Choose("lim n->inf of the sum from i = 1 to n of (1 + 2i/n)^2 * (2/n) equals which integral?",
                        "dx = 2/n, so b - a = 2, and the sample points 1 + 2i/n run from 1 to 3. The function is x^2.",
                        "integral from 1 to 3 of x^2 dx", "integral from 0 to 1 of x^2 dx", "integral from 1 to 3 of 2x dx", "integral from 0 to 2 of x dx"),
                    Q.Num("Evaluate the sum from i = 1 to 3 of i^2.", "14", "1 + 4 + 9 = 14.")),

                S("The fundamental theorem and accumulation functions",
                    new[] { "Functions defined by definite integrals (accumulation functions)", "Finding derivative with fundamental theorem of calculus",
                            "Finding derivative with fundamental theorem of calculus: chain rule", "Interpreting the behavior of accumulation functions" },
                    "g(x) = integral from a to x of f(t) dt adds up area as x moves. The fundamental theorem says g'(x) = f(x): " +
                    "the rate the area grows is the height of the curve.\n" +
                    "With a function as the upper limit: d/dx integral from a to h(x) of f(t) dt = f(h(x)) h'(x).\n" +
                    "So g increases where f > 0, decreases where f < 0, and has extrema where f changes sign.",
                    "d/dx integral from 0 to x of cos(t^2) dt = cos(x^2).   d/dx integral from 0 to 3x of e^t dt = e^(3x) * 3.",
                    P(Q.Expr("g(x) = integral from 0 to x of sqrt(1 + t^3) dt. Find g'(x).", "sqrt(1 + x^3)",
                            "By the fundamental theorem, g'(x) is the integrand evaluated at x.")
                        .WithHint("The derivative of the area function is the height of the curve at x.")),
                    Q.Expr("Find d/dx of the integral from 1 to x^2 of cos(t) dt.", "2x cos(x^2)",
                        "cos at the upper limit, times the derivative of the upper limit: cos(x^2) * 2x.")
                        .Verify(Deriv(x => Math.Sin(x * x) - Math.Sin(1))),
                    Q.Choose("g(x) = integral from 0 to x of f(t) dt, and f is positive on (0, 5). On (0, 5), g is...",
                        "g' = f > 0, so g is increasing: it keeps adding positive area.",
                        "increasing", "decreasing", "constant", "negative")),

                S("Properties of definite integrals",
                    new[] { "Finding definite integrals using area formulas", "Finding definite integrals using algebraic properties", "Definite integrals over adjacent intervals" },
                    "integral from a to a of f = 0. Swapping the limits flips the sign. Constants come out: integral of k f = k * integral of f. Sums split.\n" +
                    "Adjacent intervals add: integral from a to b + integral from b to c = integral from a to c.\n" +
                    "Area below the x-axis counts as negative. Geometry (rectangles, triangles, circles) often gives the value directly.",
                    "integral from -1 to 1 of x dx = 0: the triangle below the axis cancels the one above. integral from 0 to 2 of 3 dx = 6, a rectangle.",
                    P(Q.Num("integral from 0 to 3 of f(x) dx = 5 and integral from 3 to 7 of f(x) dx = -2. Find integral from 0 to 7 of f(x) dx.", "3",
                            "Adjacent intervals add: 5 + (-2) = 3.")
                        .WithHint("[0, 3] and [3, 7] join up to make [0, 7].")),
                    Q.Num("integral from 1 to 4 of f(x) dx = 6. Find integral from 4 to 1 of 2f(x) dx.", "-12",
                        "Swapping the limits flips the sign and the 2 comes out: 2 * (-6) = -12."),
                    Q.Num("Use geometry: integral from -2 to 2 of sqrt(4 - x^2) dx.", "2pi",
                        "y = sqrt(4 - x^2) is the top half of a circle of radius 2: area (1/2) pi 2^2 = 2 pi.")
                        .Verify(() => Int(x => Math.Sqrt(Math.Max(0, 4 - x * x)), -2, 2))),

                S("Antiderivatives and the reverse power rule",
                    new[] { "Antiderivatives and indefinite integrals", "Reverse power rule", "Reverse power rule: negative and fractional powers",
                            "Reverse power rule: sums and multiples", "Reverse power rule: rewriting before integrating",
                            "Indefinite integrals: e^x and 1/x", "Indefinite integrals: sine and cosine" },
                    "An antiderivative F of f has F' = f. The indefinite integral of f(x) dx = F(x) + C, the whole family.\n" +
                    "Reverse power rule: integral of x^n dx = x^(n + 1)/(n + 1) + C, for n not -1.\n" +
                    "integral of 1/x dx = ln|x| + C    integral of e^x dx = e^x + C    integral of cos x dx = sin x + C    integral of sin x dx = -cos x + C.",
                    "integral of (6x^2 - 4) dx = 2x^3 - 4x + C. Check by differentiating: (2x^3 - 4x)' = 6x^2 - 4.",
                    P(Q.Anti("Find the indefinite integral of (3x^2 + 4x) dx.", "x^3 + 2x^2",
                            "Reverse power rule: 3x^3/3 + 4x^2/2 = x^3 + 2x^2, plus C.")
                        .WithHint("Raise each power by one and divide by the new power.")),
                    Q.Anti("Find the indefinite integral of 1/x^2 dx.", "-1/x",
                        "x^(-2) integrates to x^(-1)/(-1) = -1/x, plus C."),
                    Q.Anti("Find the indefinite integral of (cos(x) + e^x) dx.", "sin(x) + e^x",
                        "cos x integrates to sin x and e^x to e^x."),
                    Q.Anti("Find the indefinite integral of sqrt(x) dx.", "(2/3)x^(3/2)",
                        "x^(1/2) integrates to x^(3/2)/(3/2) = (2/3)x^(3/2).")),

                S("Definite integrals with the fundamental theorem",
                    new[] { "The fundamental theorem of calculus and definite integrals", "Definite integrals: reverse power rule", "Definite integrals: common functions",
                            "Definite integrals of piecewise functions" },
                    "integral from a to b of f(x) dx = F(b) - F(a), where F is any antiderivative of f. (The C cancels.)\n" +
                    "For piecewise functions or |x|, split the integral where the formula changes.",
                    "integral from 1 to 3 of 2x dx = [x^2] from 1 to 3 = 9 - 1 = 8.",
                    P(Q.Num("integral from 0 to 2 of (x^2 + 1) dx", "14/3",
                            "[x^3/3 + x] from 0 to 2 = 8/3 + 2 = 14/3.")
                        .WithHint("Find an antiderivative, then top limit minus bottom limit.")
                        .Verify(() => Int(x => x * x + 1, 0, 2))),
                    Q.Num("integral from 0 to pi of sin(x) dx", "2", "[-cos x] from 0 to pi = -(-1) - (-1) = 2.")
                        .Verify(() => Int(Math.Sin, 0, Math.PI)),
                    Q.Num("integral from 1 to e of 1/x dx", "1", "[ln x] from 1 to e = 1 - 0 = 1.")
                        .Verify(() => Int(x => 1 / x, 1, Math.E)),
                    Q.Num("integral from -1 to 2 of |x| dx", "5/2", "Two triangles: area 1/2 on [-1, 0] and 2 on [0, 2], total 5/2.")
                        .Verify(() => Int(Math.Abs, -1, 2))),

                S("Substitution",
                    new[] { "u-substitution: defining u", "u-substitution: indefinite integrals", "u-substitution: definite integrals",
                            "Integration using long division", "Integration using completing the square", "Integration using trigonometric identities" },
                    "Look for an inner function u whose derivative is also in the integrand (up to a constant). Swap in u and du, integrate, and swap back.\n" +
                    "For a definite integral, either change the limits to u-values or swap back before evaluating.\n" +
                    "Sometimes rewrite first: divide polynomials, complete the square, or use a trig identity.",
                    "integral of 2x cos(x^2) dx: u = x^2, du = 2x dx, so it's integral of cos(u) du = sin(u) + C = sin(x^2) + C.",
                    P(Q.Anti("Find the indefinite integral of 2x(x^2 + 1)^3 dx.", "(x^2 + 1)^4/4",
                            "u = x^2 + 1, du = 2x dx: integral of u^3 du = u^4/4 + C.")
                        .WithHint("Let u = x^2 + 1. What is du?")),
                    Q.Anti("Find the indefinite integral of e^(5x) dx.", "e^(5x)/5", "u = 5x, du = 5 dx: (1/5)e^(5x) + C."),
                    Q.Num("integral from 0 to 1 of 2x e^(x^2) dx", "e - 1", "u = x^2 runs from 0 to 1: [e^u] from 0 to 1 = e - 1.")
                        .Verify(() => Int(x => 2 * x * Math.Exp(x * x), 0, 1)),
                    Q.Anti("Find the indefinite integral of sin(x)^2 cos(x) dx.", "sin(x)^3/3", "u = sin x, du = cos x dx: u^3/3 + C."),
                    Q.Choose("For the integral of x/(x^2 + 4) dx, the best choice of u is...",
                        "u = x^2 + 4 has du = 2x dx, and x dx is right there in the integrand. The answer is (1/2)ln(x^2 + 4) + C.",
                        "u = x^2 + 4", "u = x", "u = 1/(x^2 + 4)", "u = x^2")),
            },
            examPool: new[]
            {
                Q.Num("integral from 1 to 4 of (2x + 3) dx", "24", "[x^2 + 3x] from 1 to 4 = 28 - 4 = 24.")
                    .Verify(() => Int(x => 2 * x + 3, 1, 4)),
                Q.Anti("Find the indefinite integral of (6x^2 - 4x + 1) dx.", "2x^3 - 2x^2 + x", "Reverse power rule term by term, plus C."),
                Q.Expr("Find d/dx of the integral from 2 to x of e^(t^2) dt.", "e^(x^2)", "The fundamental theorem: the integrand at x."),
                Q.Num("integral from 0 to pi/2 of cos(x) dx", "1", "[sin x] from 0 to pi/2 = 1 - 0 = 1.")
                    .Verify(() => Int(Math.Cos, 0, Math.PI / 2)),
                Q.Anti("Find the indefinite integral of x sqrt(x^2 + 1) dx.", "(1/3)(x^2 + 1)^(3/2)",
                    "u = x^2 + 1, du = 2x dx: (1/2) * u^(3/2)/(3/2) = (1/3)u^(3/2), plus C."),
                Q.Num("Find the right Riemann sum of f(x) = x^3 on [0, 2] with 2 equal rectangles.", "9", "dx = 1, heights f(1) = 1 and f(2) = 8: total 9.")
                    .Verify(() => FeelTheMath.Maths.Calculus.RiemannSum(x => x * x * x, 0, 2, 2, FeelTheMath.Maths.RiemannRule.Right)),
            });
    }
}
