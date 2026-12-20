using System;
using FeelTheMath.Maths;

namespace FeelTheMath.Learning.Calc2
{
    public static partial class Calc2Course
    {
        private static Unit Unit1() => new Unit(1, "Integrals review", "Integrals review",
            "Back to the integral before building on it: Riemann sums, sigma notation, the fundamental theorem, and the antiderivatives you'll use all course.",
            quizAfter: new[] { 1, 3 },
            sections: new[]
            {
                S("Accumulation and Riemann sums",
                    new[] { "Accumulations of change introduction", "Approximation with Riemann sums" },
                    "The area under a rate graph is the total change: litres per minute times minutes is litres.\n" +
                    "When you only have a few readings, cut the time into strips and add rate times width. Left and right sums take each strip's " +
                    "height from one end; a midpoint sum from its middle. A trapezoidal sum uses both ends, so it is the average of the left and right sums.\n" +
                    "Increasing f: left sums are too low, right sums too high. Concave up f: trapezoids sit above the curve, so they overestimate.",
                    "r(0) = 2, r(2) = 4, r(4) = 7 L/min. Left sum: 2*2 + 2*4 = 12 L. Right sum: 2*4 + 2*7 = 22 L. Trapezoid: (12 + 22)/2 = 17 L.",
                    P(Q.Num("A tank fills at r(t) litres per minute, with r(0) = 1, r(3) = 5 and r(6) = 6. Use a left Riemann sum with the two intervals shown to estimate the water added from t = 0 to t = 6.", "18",
                            "Each strip is 3 minutes wide and takes its height from the left end: 3*1 + 3*5 = 18 L.")
                        .WithHint("Two strips of width 3. Use r at t = 0 and at t = 3.")),
                    Q.Num("r(0) = 2, r(2) = 4 and r(4) = 7 (litres per minute). Estimate the litres added from t = 0 to t = 4 with a trapezoidal sum over the two intervals.", "17",
                        "Trapezoids: 2*(2 + 4)/2 + 2*(4 + 7)/2 = 6 + 11 = 17 L. That's also the average of the left sum 12 and the right sum 22."),
                    Q.Num("Find the right Riemann sum of f(x) = 1/x on [1, 3] with 2 equal rectangles.", "5/6",
                        "Width 1, heights from the right ends f(2) = 1/2 and f(3) = 1/3: 1/2 + 1/3 = 5/6.")
                        .Verify(() => Riemann(x => 1 / x, 1, 3, 2, RiemannRule.Right)),
                    Q.Num("Find the midpoint sum of f(x) = sqrt(x) on [0, 8] with 2 equal rectangles.", "4sqrt(2) + 4sqrt(6)",
                        "Width 4, midpoints x = 2 and x = 6: 4*sqrt(2) + 4*sqrt(6), about 15.45.")
                        .Verify(() => Riemann(Math.Sqrt, 0, 8, 2, RiemannRule.Midpoint)),
                    Q.Choose("f is increasing and concave up on [a, b]. Its trapezoidal sum is...",
                        "On a curve that bends upward, each trapezoid's slanted top is a chord, and chords lie above the curve.",
                        "an overestimate", "an underestimate", "exact", "impossible to judge")),

                S("Sigma notation and the definite integral",
                    new[] { "Summation notation review", "Riemann sums in summation notation", "Defining integrals with Riemann sums" },
                    "The sum from i = 1 to n of a_i means a_1 + a_2 + ... + a_n.\n" +
                    "With dx = (b - a)/n, a right Riemann sum is the sum from i = 1 to n of f(a + i*dx)*dx.\n" +
                    "The definite integral is the limit of these sums as n -> inf. To read a limit back as an integral, find dx (that gives b - a), " +
                    "the first sample point (that gives a), and the function applied to the sample point.",
                    "lim n->inf of the sum from i = 1 to n of (1 + 2i/n)^3 (2/n): dx = 2/n so b - a = 2, samples start at 1, the function is x^3. " +
                    "It equals the integral from 1 to 3 of x^3 dx.",
                    P(Q.Num("Evaluate the sum from k = 0 to 3 of 2^k.", "15", "1 + 2 + 4 + 8 = 15.")
                        .WithHint("Write out the four terms for k = 0, 1, 2, 3.")),
                    Q.Choose("Which integral equals lim n->inf of the sum from i = 1 to n of sqrt(2 + 3i/n) * (3/n)?",
                        "dx = 3/n so the interval is 3 long, the samples 2 + 3i/n start at 2, and the function is sqrt(x): [2, 5].",
                        "integral from 2 to 5 of sqrt(x) dx", "integral from 0 to 3 of sqrt(x) dx", "integral from 2 to 5 of 3sqrt(x) dx", "integral from 3 to 5 of sqrt(x) dx"),
                    Q.Num("Find the right Riemann sum of f(x) = x^2 on [0, 1] with n = 4.", "15/32",
                        "dx = 1/4: (1/4)(1/16 + 4/16 + 9/16 + 16/16) = (1/4)(30/16) = 15/32.")
                        .Verify(() => Riemann(x => x * x, 0, 1, 4, RiemannRule.Right)),
                    Q.Num("Evaluate the sum from i = 1 to 5 of (i^2 - i).", "40", "(1 + 4 + 9 + 16 + 25) - (1 + 2 + 3 + 4 + 5) = 55 - 15 = 40.")
                        .Verify(() => Sum(i => i * i - i, 1, 5)),
                    Q.Num("lim n->inf of the sum from i = 1 to n of (2i/n)(2/n) is a definite integral. What is its value?", "2",
                        "dx = 2/n on [0, 2] with f(x) = x: the integral from 0 to 2 of x dx = 2.")
                        .Verify(() => Sum(i => (2.0 * i / 100000) * (2.0 / 100000), 1, 100000))),

                S("The fundamental theorem and accumulation functions",
                    new[] { "Fundamental theorem of calculus and accumulation functions", "Interpreting the behavior of accumulation functions" },
                    "g(x) = integral from a to x of f(t) dt collects area as x moves. The fundamental theorem says g'(x) = f(x).\n" +
                    "With a function as a limit: d/dx of the integral from a to h(x) of f(t) dt = f(h(x)) h'(x). A lower limit of x gives a minus sign.\n" +
                    "So g rises where f > 0, has extremes where f changes sign, and is concave up where f is increasing.",
                    "d/dx of the integral from 0 to x^2 of sin(t) dt = sin(x^2) * 2x.",
                    P(Q.Expr("F(x) = integral from 2 to x of (t^3 - t) dt. Find F'(x).", "x^3 - x",
                            "The fundamental theorem: F' is the integrand, evaluated at x.")
                        .WithHint("The derivative of an area function is the height of the curve at x.")),
                    Q.Expr("Find d/dx of the integral from 0 to sin(x) of t^2 dt.", "sin(x)^2 cos(x)",
                        "The integrand at the upper limit, times the derivative of the upper limit: sin(x)^2 * cos(x).")
                        .Verify(Deriv(x => Math.Pow(Math.Sin(x), 3) / 3)),
                    Q.Expr("Find d/dx of the integral from x to 5 of e^(2t) dt.", "-e^(2x)",
                        "x is the lower limit, so flip it: -(integral from 5 to x), whose derivative is -e^(2x).")
                        .Verify(Deriv(x => (Math.Exp(10) - Math.Exp(2 * x)) / 2)),
                    Q.Num("g(x) = integral from 0 to x of (t - 3) dt. At what x does g have a relative minimum?", "3",
                        "g'(x) = x - 3 changes from negative to positive at x = 3."),
                    Q.Choose("g(x) = integral from 0 to x of f(t) dt. Where is g concave up?",
                        "g'' = f', so g is concave up where f is increasing.",
                        "where f is increasing", "where f is positive", "where f is negative", "where f is concave up")),

                S("Properties of definite integrals",
                    new[] { "Properties of definite integrals" },
                    "integral from a to a = 0. Swapping the limits flips the sign. Constants come out and sums split.\n" +
                    "Adjacent intervals add: integral from a to b + integral from b to c = integral from a to c.\n" +
                    "Area under the x-axis counts as negative, and simple shapes (triangles, rectangles, circles) give some integrals directly.",
                    "integral from 0 to 2 of f = 3 and integral from 0 to 5 of f = 8, so integral from 2 to 5 of f = 8 - 3 = 5.",
                    P(Q.Num("integral from 0 to 6 of f(x) dx = 10 and integral from 0 to 4 of f(x) dx = 7. Find integral from 4 to 6 of f(x) dx.", "3",
                            "[0, 4] and [4, 6] make [0, 6], so the piece from 4 to 6 is 10 - 7 = 3.")
                        .WithHint("The whole is the sum of the two adjacent pieces.")),
                    Q.Num("integral from 1 to 3 of f(x) dx = 4 and integral from 1 to 3 of g(x) dx = -1. Find integral from 1 to 3 of (2f(x) - 3g(x)) dx.", "11",
                        "2 * 4 - 3 * (-1) = 8 + 3 = 11."),
                    Q.Num("Use geometry: integral from 0 to 4 of (4 - x) dx.", "8", "A triangle with base 4 and height 4: area 8.")
                        .Verify(() => Int(x => 4 - x, 0, 4)),
                    Q.Num("Use geometry: integral from -3 to 3 of |x| dx.", "9", "Two triangles of base 3 and height 3: 4.5 + 4.5 = 9.")
                        .Verify(() => Int(Math.Abs, -3, 3)),
                    Q.Num("integral from 3 to 3 of e^(x^2) dx", "0", "An interval of width zero has no area, whatever the function.")),

                S("Antiderivatives of common functions",
                    new[] { "Reverse power rule", "Indefinite integrals of common functions" },
                    "Reverse power rule: integral of x^n dx = x^(n + 1)/(n + 1) + C for n not -1. Rewrite roots and fractions as powers first.\n" +
                    "integral of 1/x = ln|x|,  e^x = e^x,  cos x = sin x,  sin x = -cos x,  sec^2 x = tan x,  1/(1 + x^2) = arctan x,  1/sqrt(1 - x^2) = arcsin x (each + C).",
                    "integral of (3/sqrt(x)) dx = integral of 3x^(-1/2) dx = 3 * x^(1/2)/(1/2) = 6sqrt(x) + C.",
                    P(Q.Anti("Find the indefinite integral of (4x^3 - 6x + 2) dx.", "x^4 - 3x^2 + 2x",
                            "Term by term: x^4 - 3x^2 + 2x, plus C.")
                        .WithHint("Raise each power by one and divide by the new power. A constant k integrates to kx.")),
                    Q.Anti("Find the indefinite integral of (1/x + sec(x)^2) dx.", "ln(abs(x)) + tan(x)",
                        "1/x integrates to ln|x| and sec^2 x to tan x."),
                    Q.Anti("Find the indefinite integral of 3/sqrt(x) dx.", "6sqrt(x)", "3x^(-1/2) integrates to 3x^(1/2)/(1/2) = 6sqrt(x)."),
                    Q.Anti("Find the indefinite integral of (2e^x - 5sin(x)) dx.", "2e^x + 5cos(x)", "e^x stays e^x, and -5 sin x integrates to +5 cos x."),
                    Q.Anti("Find the indefinite integral of 1/(1 + x^2) dx.", "arctan(x)", "The derivative of arctan x is 1/(1 + x^2).")),

                S("Definite integrals of common functions",
                    new[] { "Fundamental theorem of calculus and definite integrals", "Definite integrals of common functions" },
                    "integral from a to b of f(x) dx = F(b) - F(a) for any antiderivative F. The + C cancels, so leave it out.\n" +
                    "Evaluate the top limit, then subtract the bottom limit, keeping the brackets.",
                    "integral from 0 to pi/2 of cos(x) dx = [sin x] from 0 to pi/2 = 1 - 0 = 1.",
                    P(Q.Num("integral from 1 to 4 of 3sqrt(x) dx", "14", "3sqrt(x) integrates to 2x^(3/2): 2*8 - 2*1 = 14.")
                        .WithHint("Rewrite 3sqrt(x) as 3x^(1/2), integrate, then top minus bottom.")
                        .Verify(() => Int(x => 3 * Math.Sqrt(x), 1, 4))),
                    Q.Num("integral from 0 to pi/4 of sec(x)^2 dx", "1", "[tan x] from 0 to pi/4 = 1 - 0 = 1.")
                        .Verify(() => Int(x => 1 / (Math.Cos(x) * Math.Cos(x)), 0, Math.PI / 4)),
                    Q.Num("integral from 0 to ln(2) of e^x dx", "1", "[e^x] from 0 to ln 2 = 2 - 1 = 1.")
                        .Verify(() => Int(Math.Exp, 0, Math.Log(2))),
                    Q.Num("integral from 1 to 2 of 1/x^2 dx", "1/2", "[-1/x] from 1 to 2 = -1/2 + 1 = 1/2.")
                        .Verify(() => Int(x => 1 / (x * x), 1, 2)),
                    Q.Num("integral from -1 to 1 of (x^3 + 2) dx", "4", "x^3 is odd, so it cancels on [-1, 1]; the 2 gives 2 * 2 = 4.")
                        .Verify(() => Int(x => x * x * x + 2, -1, 1))),
            },
            examPool: new[]
            {
                Q.Num("integral from 0 to 3 of (x^2 - 2x) dx", "0", "[x^3/3 - x^2] from 0 to 3 = 9 - 9 = 0: the area below the axis cancels the area above.")
                    .Verify(() => Int(x => x * x - 2 * x, 0, 3)),
                Q.Expr("Find d/dx of the integral from 1 to x^3 of ln(t) dt.", "3x^2 ln(x^3)", "ln at the upper limit times the derivative of x^3: ln(x^3) * 3x^2.")
                    .Verify(Deriv(x => { double u = x * x * x; return u * Math.Log(u) - u + 1; })),
                Q.Anti("Find the indefinite integral of (x^2 + 1/x^2) dx.", "x^3/3 - 1/x", "x^2 gives x^3/3 and x^(-2) gives -x^(-1), plus C."),
                Q.Num("Find the left Riemann sum of f(x) = 2^x on [0, 3] with 3 equal rectangles.", "7", "Width 1, heights f(0), f(1), f(2) = 1, 2, 4: total 7.")
                    .Verify(() => Riemann(x => Math.Pow(2, x), 0, 3, 3, RiemannRule.Left)),
                Q.Num("integral from 0 to 8 of f(x) dx = 12 and integral from 5 to 8 of f(x) dx = 9. Find integral from 0 to 5 of f(x) dx.", "3", "12 - 9 = 3."),
                Q.Num("integral from 0 to pi/3 of sin(x) dx", "1/2", "[-cos x] from 0 to pi/3 = -1/2 + 1 = 1/2.")
                    .Verify(() => Int(Math.Sin, 0, Math.PI / 3)),
            });
    }
}
