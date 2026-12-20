using System;

namespace FeelTheMath.Learning.Calc2
{
    public static partial class Calc2Course
    {
        private static Unit Unit2() => new Unit(2, "Integration techniques", "Integration techniques",
            "A toolkit for integrals that don't fit a rule: substitution, rewriting, trig identities, trig substitution, parts, partial fractions and improper integrals.",
            quizAfter: new[] { 1, 3, 5 },
            sections: new[]
            {
                S("u-substitution",
                    new[] { "Integrating with u-substitution" },
                    "Find an inner function u whose derivative also appears in the integrand, up to a constant factor. " +
                    "Rewrite everything in u and du, integrate, then put x back.\n" +
                    "For a definite integral, change the limits to u-values too, so there's nothing to put back.",
                    "integral of x cos(x^2) dx: u = x^2, du = 2x dx, so x dx = du/2 and it becomes (1/2) integral of cos(u) du = (1/2)sin(x^2) + C.",
                    P(Q.Anti("Find the indefinite integral of 3x^2 (x^3 + 5)^4 dx.", "(x^3 + 5)^5/5",
                            "u = x^3 + 5, du = 3x^2 dx: integral of u^4 du = u^5/5 + C.")
                        .WithHint("Let u be the inside of the bracket. Its derivative is already in front.")),
                    Q.Anti("Find the indefinite integral of cos(x)/sin(x) dx.", "ln(abs(sin(x)))", "u = sin x, du = cos x dx: integral of du/u = ln|u| + C."),
                    Q.Anti("Find the indefinite integral of x e^(-x^2) dx.", "-e^(-x^2)/2", "u = -x^2, du = -2x dx: -(1/2) integral of e^u du."),
                    Q.Num("integral from 0 to 2 of x/(x^2 + 1) dx", "ln(5)/2", "u = x^2 + 1 runs from 1 to 5: (1/2)[ln u] from 1 to 5 = ln(5)/2.")
                        .Verify(() => Int(x => x / (x * x + 1), 0, 2)),
                    Q.Anti("Find the indefinite integral of ln(x)/x dx.", "ln(x)^2/2", "u = ln x, du = dx/x: integral of u du = u^2/2 + C.")),

                S("Long division and completing the square",
                    new[] { "Integrating using long division and completing the square" },
                    "If the top's degree is at least the bottom's, divide first: what's left is a polynomial plus a proper fraction.\n" +
                    "If the bottom is a quadratic that won't factor, complete the square and use " +
                    "integral of 1/((x - h)^2 + a^2) dx = (1/a) arctan((x - h)/a) + C.",
                    "(x + 3)/(x + 1) = 1 + 2/(x + 1), so its integral is x + 2ln|x + 1| + C.   " +
                    "x^2 + 2x + 2 = (x + 1)^2 + 1, so integral of 1/(x^2 + 2x + 2) dx = arctan(x + 1) + C.",
                    P(Q.Anti("Find the indefinite integral of (x + 5)/(x + 2) dx.", "x + 3ln(abs(x + 2))",
                            "(x + 5)/(x + 2) = 1 + 3/(x + 2), which integrates to x + 3ln|x + 2| + C.")
                        .WithHint("Write x + 5 as (x + 2) + 3, then split the fraction.")),
                    Q.Anti("Find the indefinite integral of 1/(x^2 + 4x + 5) dx.", "arctan(x + 2)", "x^2 + 4x + 5 = (x + 2)^2 + 1, so it's arctan(x + 2) + C."),
                    Q.Anti("Find the indefinite integral of 1/(x^2 - 4x + 13) dx.", "(1/3)arctan((x - 2)/3)",
                        "x^2 - 4x + 13 = (x - 2)^2 + 9 = (x - 2)^2 + 3^2: (1/3)arctan((x - 2)/3) + C."),
                    Q.Anti("Find the indefinite integral of (x^2 + 1)/(x - 1) dx.", "x^2/2 + x + 2ln(abs(x - 1))",
                        "Divide: x^2 + 1 = (x - 1)(x + 1) + 2, so the integrand is x + 1 + 2/(x - 1)."),
                    Q.Choose("To integrate 1/(x^2 + 6x + 10), the first step is to...",
                        "x^2 + 6x + 10 = (x + 3)^2 + 1 doesn't factor over the reals, so complete the square. The answer is arctan(x + 3) + C.",
                        "complete the square: (x + 3)^2 + 1", "use long division", "split it into partial fractions", "integrate by parts")),

                S("Trigonometric identities",
                    new[] { "Integrating using trigonometric identities" },
                    "Even powers of sine or cosine: use sin^2 x = (1 - cos 2x)/2 and cos^2 x = (1 + cos 2x)/2.\n" +
                    "An odd power: keep one factor for du and turn the rest into the other function with sin^2 x + cos^2 x = 1.\n" +
                    "tan^2 x = sec^2 x - 1, and sec^2 x integrates to tan x.",
                    "integral of sin^2 x dx = integral of (1 - cos 2x)/2 dx = x/2 - sin(2x)/4 + C.",
                    P(Q.Anti("Find the indefinite integral of cos(x)^2 dx.", "x/2 + sin(2x)/4",
                            "cos^2 x = (1 + cos 2x)/2 integrates to x/2 + sin(2x)/4 + C.")
                        .WithHint("Use the half-angle identity for cos^2 x first.")),
                    Q.Anti("Find the indefinite integral of tan(x)^2 dx.", "tan(x) - x", "tan^2 x = sec^2 x - 1 integrates to tan x - x + C."),
                    Q.Anti("Find the indefinite integral of sin(x)^3 dx.", "cos(x)^3/3 - cos(x)",
                        "sin^3 x = (1 - cos^2 x) sin x. With u = cos x, du = -sin x dx: -(u - u^3/3) = cos^3 x/3 - cos x + C."),
                    Q.Num("integral from 0 to pi of sin(x)^2 dx", "pi/2", "[x/2 - sin(2x)/4] from 0 to pi = pi/2.")
                        .Verify(() => Int(x => Math.Sin(x) * Math.Sin(x), 0, Math.PI)),
                    Q.Anti("Find the indefinite integral of sin(x)cos(x) dx.", "sin(x)^2/2",
                        "u = sin x gives sin^2 x/2 + C. (-cos^2 x/2 and -cos(2x)/4 are right too: they differ only by a constant.)")),

                S("Trigonometric substitution",
                    new[] { "Trigonometric substitution" },
                    "A square root of a sum or difference of squares turns into a single trig function:\n" +
                    "sqrt(a^2 - x^2): x = a sin(theta).   sqrt(a^2 + x^2): x = a tan(theta).   sqrt(x^2 - a^2): x = a sec(theta).\n" +
                    "Integrate in theta, then draw a right triangle to write the answer in x again.",
                    "integral of 1/sqrt(4 - x^2) dx: x = 2sin(theta), dx = 2cos(theta) d(theta), sqrt(4 - x^2) = 2cos(theta). " +
                    "It becomes integral of d(theta) = theta + C = arcsin(x/2) + C.",
                    P(Q.Choose("Which substitution suits the integral of sqrt(9 - x^2) dx?",
                            "a^2 - x^2 with a = 3: x = 3sin(theta) makes 9 - x^2 = 9cos^2(theta).",
                            "x = 3sin(theta)", "x = 3tan(theta)", "x = 3sec(theta)", "x = 9sin(theta)")
                        .WithHint("Which identity turns 9 - 9(something)^2 into a single square?")),
                    Q.Anti("Find the indefinite integral of 1/sqrt(9 - x^2) dx.", "arcsin(x/3)", "x = 3sin(theta) reduces it to integral of d(theta) = arcsin(x/3) + C."),
                    Q.Anti("Find the indefinite integral of 1/(x^2 + 25) dx.", "(1/5)arctan(x/5)",
                        "x = 5tan(theta): dx = 5sec^2(theta) d(theta) and x^2 + 25 = 25sec^2(theta), leaving (1/5) integral of d(theta)."),
                    Q.Num("integral from 0 to 1 of 1/sqrt(4 - x^2) dx", "pi/6", "[arcsin(x/2)] from 0 to 1 = arcsin(1/2) = pi/6.")
                        .Verify(() => Int(x => 1 / Math.Sqrt(4 - x * x), 0, 1)),
                    Q.Choose("With x = 2tan(theta), sqrt(4 + x^2) becomes...",
                        "4 + 4tan^2(theta) = 4sec^2(theta), and its square root is 2sec(theta).",
                        "2sec(theta)", "2tan(theta)", "2cos(theta)", "4sec(theta)^2"),
                    Q.Num("Use x = sin(theta) to evaluate the integral from 0 to 1 of sqrt(1 - x^2) dx.", "pi/4",
                        "It becomes the integral from 0 to pi/2 of cos^2(theta) d(theta) = pi/4: a quarter of the unit circle.")
                        .Verify(() => Int(x => Math.Sqrt(Math.Max(0, 1 - x * x)), 0, 1))),

                S("Integration by parts",
                    new[] { "Integration by parts" },
                    "The product rule in reverse: integral of u dv = uv - integral of v du.\n" +
                    "Pick u as the factor that gets simpler when you differentiate it. A good order to try: logs, inverse trig, algebra (powers of x), trig, exponentials.\n" +
                    "Sometimes you apply it twice.",
                    "integral of x e^x dx: u = x, dv = e^x dx, so du = dx and v = e^x. Answer: x e^x - integral of e^x dx = x e^x - e^x + C.",
                    P(Q.Anti("Find the indefinite integral of x cos(x) dx.", "x sin(x) + cos(x)",
                            "u = x, dv = cos x dx: x sin x - integral of sin x dx = x sin x + cos x + C.")
                        .WithHint("Let u = x, so du = dx, and dv = cos(x) dx.")),
                    Q.Anti("Find the indefinite integral of ln(x) dx.", "x ln(x) - x", "u = ln x, dv = dx: x ln x - integral of x (1/x) dx = x ln x - x + C."),
                    Q.Anti("Find the indefinite integral of x e^(2x) dx.", "x e^(2x)/2 - e^(2x)/4",
                        "u = x, v = e^(2x)/2: x e^(2x)/2 - integral of e^(2x)/2 dx = x e^(2x)/2 - e^(2x)/4 + C."),
                    Q.Num("integral from 0 to 1 of x e^x dx", "1", "[x e^x - e^x] from 0 to 1 = (e - e) - (0 - 1) = 1.")
                        .Verify(() => Int(x => x * Math.Exp(x), 0, 1)),
                    Q.Anti("Find the indefinite integral of x^2 e^x dx.", "e^x (x^2 - 2x + 2)", "Parts twice: x^2 e^x - 2(x e^x - e^x) = e^x (x^2 - 2x + 2) + C."),
                    Q.Choose("For the integral of x ln(x) dx, the best choice of u is...",
                        "Differentiating ln x gives the simpler 1/x, while x dx is easy to integrate. The answer is x^2 ln(x)/2 - x^2/4 + C.",
                        "u = ln(x)", "u = x", "u = x ln(x)", "u = 1")),

                S("Partial fractions",
                    new[] { "Integrating using linear partial fractions" },
                    "A fraction whose bottom factors into different linear factors splits: 1/((x - a)(x - b)) = A/(x - a) + B/(x - b).\n" +
                    "Find A by covering up its factor and putting x = a into what's left (and the same for B). Each piece integrates to a log.",
                    "1/(x^2 - 1) = (1/2)/(x - 1) - (1/2)/(x + 1), so its integral is (1/2)ln|x - 1| - (1/2)ln|x + 1| + C.",
                    P(Q.Anti("Find the indefinite integral of 1/(x(x + 1)) dx.", "ln(abs(x)) - ln(abs(x + 1))",
                            "1/(x(x + 1)) = 1/x - 1/(x + 1), which integrates to ln|x| - ln|x + 1| + C.")
                        .WithHint("Write it as A/x + B/(x + 1). Cover-up: A = 1/(0 + 1), B = 1/(-1).")),
                    Q.Anti("Find the indefinite integral of 3/((x - 1)(x + 2)) dx.", "ln(abs(x - 1)) - ln(abs(x + 2))",
                        "Cover-up: A = 3/(1 + 2) = 1 and B = 3/(-2 - 1) = -1."),
                    Q.Anti("Find the indefinite integral of (5x - 1)/((x + 1)(x - 2)) dx.", "2ln(abs(x + 1)) + 3ln(abs(x - 2))",
                        "Cover-up: at x = -1, A = -6/-3 = 2; at x = 2, B = 9/3 = 3."),
                    Q.Num("integral from 2 to 3 of 1/(x^2 - 1) dx", "ln(3/2)/2",
                        "(1/2)[ln|x - 1| - ln|x + 1|] from 2 to 3 = (1/2)(ln 2 - ln 4 + ln 3) = (1/2)ln(3/2).")
                        .Verify(() => Int(x => 1 / (x * x - 1), 2, 3)),
                    Q.Num("Write 4/(x^2 - 4) as A/(x - 2) + B/(x + 2). What is A?", "1", "Cover up x - 2 and put x = 2 into 4/(x + 2): A = 4/4 = 1.")),

                S("Improper integrals",
                    new[] { "Improper integrals" },
                    "An integral to infinity, or across a point where the function blows up, is a limit: integral from a to inf of f = lim b->inf of integral from a to b of f.\n" +
                    "If the limit is a number the integral converges; otherwise it diverges.\n" +
                    "The benchmark: the integral from 1 to inf of 1/x^p dx converges exactly when p > 1.",
                    "integral from 1 to inf of 1/x^2 dx = lim b->inf of [-1/x] from 1 to b = lim (1 - 1/b) = 1.",
                    P(Q.Num("integral from 1 to inf of 1/x^3 dx", "1/2", "lim b->inf of [-1/(2x^2)] from 1 to b = 0 + 1/2 = 1/2.")
                        .WithHint("Integrate from 1 to b, then let b go to infinity.")),
                    Q.Word("integral from 1 to inf of 1/sqrt(x) dx. Type the value, or inf if it grows without bound.", AnswerWord.Infinity,
                        "[2sqrt(x)] from 1 to b = 2sqrt(b) - 2, which grows without bound: p = 1/2 is not more than 1."),
                    Q.Num("integral from 0 to inf of e^(-2x) dx", "1/2", "lim b->inf of [-e^(-2x)/2] from 0 to b = 0 + 1/2."),
                    Q.Num("integral from 0 to 1 of 1/sqrt(x) dx", "2", "The function blows up at 0: lim a->0 of [2sqrt(x)] from a to 1 = 2."),
                    Q.Choose("For which p does the integral from 1 to inf of 1/x^p dx converge?",
                        "The antiderivative x^(1 - p)/(1 - p) shrinks to 0 at infinity only when p > 1. At p = 1 it's ln x, which grows forever.",
                        "p > 1", "p >= 1", "p < 1", "every p > 0"),
                    Q.Num("integral from 0 to inf of 1/(1 + x^2) dx", "pi/2", "lim b->inf of arctan(b) - arctan(0) = pi/2.")),
            },
            examPool: new[]
            {
                Q.Anti("Find the indefinite integral of x sin(x) dx.", "sin(x) - x cos(x)", "By parts with u = x: -x cos x + integral of cos x dx = sin x - x cos x + C."),
                Q.Anti("Find the indefinite integral of 2x/(x^2 + 9) dx.", "ln(x^2 + 9)", "u = x^2 + 9, du = 2x dx: ln|u| + C, and x^2 + 9 is always positive."),
                Q.Anti("Find the indefinite integral of 2/(x^2 - 1) dx.", "ln(abs(x - 1)) - ln(abs(x + 1))", "Partial fractions: 2/(x^2 - 1) = 1/(x - 1) - 1/(x + 1)."),
                Q.Num("integral from 1 to e of ln(x) dx", "1", "[x ln x - x] from 1 to e = (e - e) - (0 - 1) = 1.")
                    .Verify(() => Int(Math.Log, 1, Math.E)),
                Q.Num("integral from 2 to inf of 1/x^2 dx", "1/2", "lim b->inf of [-1/x] from 2 to b = 0 + 1/2."),
                Q.Num("integral from 0 to pi/2 of cos(x)^2 dx", "pi/4", "[x/2 + sin(2x)/4] from 0 to pi/2 = pi/4.")
                    .Verify(() => Int(x => Math.Cos(x) * Math.Cos(x), 0, Math.PI / 2)),
            });
    }
}
