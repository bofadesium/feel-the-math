using System;

namespace FeelTheMath.Learning.Calc1
{
    public static partial class Calc1Course
    {
        private static Unit Unit2() => new Unit(2, "Derivatives: definition and basic rules", "Derivatives: basics",
            "The derivative as the slope of a curve, its limit definition, and the rules that make it quick.",
            quizAfter: new[] { 2, 4, 6 },
            sections: new[]
            {
                S("Average and instantaneous rate of change",
                    new[] { "Secant lines and average rate of change", "Derivative as slope of curve", "The derivative and tangent line equations" },
                    "The average rate of change of f on [a, b] is (f(b) - f(a))/(b - a): the slope of the secant line through the two points.\n" +
                    "Shrink the interval and the secant turns into the tangent line. Its slope is the derivative f'(a), the instantaneous rate of change.\n" +
                    "Tangent line at x = a:  y = f(a) + f'(a)(x - a).",
                    "f(x) = x^2 on [1, 3]: (9 - 1)/(3 - 1) = 4. On [1, 1.1]: (1.21 - 1)/0.1 = 2.1. Shrinking toward x = 1, the slopes head to f'(1) = 2.",
                    P(Q.Num("Find the average rate of change of f(x) = x^3 on [0, 2].", "4",
                            "(f(2) - f(0))/(2 - 0) = (8 - 0)/2 = 4.")
                        .WithHint("Change in f divided by change in x.")),
                    Q.Expr("f(2) = 5 and f'(2) = 3. Write the tangent line at x = 2 as y = ...", "3x - 1",
                        "y = 5 + 3(x - 2) = 3x - 1."),
                    Q.Num("Find the average rate of change of g(x) = 1/x on [1, 4].", "-1/4",
                        "(1/4 - 1)/(4 - 1) = (-3/4)/3 = -1/4.")),

                S("The derivative as a limit",
                    new[] { "Secant lines & average rate of change with arbitrary points", "Derivative as a limit", "Estimate derivatives" },
                    "f'(a) = lim h->0 ( f(a + h) - f(a) )/h: the slope of a secant over a gap h, as the gap closes.\n" +
                    "The same thing written with a second point x: f'(a) = lim x->a ( f(x) - f(a) )/(x - a).\n" +
                    "From a table, estimate f'(a) with the secant through the nearest points on either side.",
                    "f(x) = x^2 at a = 3: ((3 + h)^2 - 9)/h = (6h + h^2)/h = 6 + h, which heads to 6. So f'(3) = 6.",
                    P(Q.Choose("lim h->0 ( (2 + h)^3 - 8 )/h is the derivative of which function, at which x?",
                            "It matches (f(a + h) - f(a))/h with f(x) = x^3 and a = 2, since 2^3 = 8.",
                            "f(x) = x^3 at x = 2", "f(x) = x^3 at x = 8", "f(x) = x^2 at x = 2", "f(x) = 2x^3 at x = 1")
                        .WithHint("Match it to ( f(a + h) - f(a) )/h. What is f, and what is a?")),
                    Q.Expr("Use the limit definition to find f'(x) for f(x) = x^2 + 5x.", "2x + 5",
                        "((x + h)^2 + 5(x + h) - x^2 - 5x)/h = (2xh + h^2 + 5h)/h = 2x + h + 5, which heads to 2x + 5.")
                        .Verify(Deriv(x => x * x + 5 * x)),
                    Q.Num("A cart's position s at times t = 2, 2.5, 3 seconds is 10, 13, 17 metres. Estimate its velocity at t = 2.5 using the points on either side.", "7",
                        "(17 - 10)/(3 - 2) = 7 metres per second.")),

                S("Differentiability",
                    new[] { "Differentiability at a point: graphical", "Differentiability at a point: algebraic" },
                    "f is differentiable at a when f'(a) exists: the graph has a single, non-vertical tangent there.\n" +
                    "Differentiable implies continuous, but not the other way round. A function fails to be differentiable at a corner (|x| at 0), " +
                    "a cusp, a vertical tangent, or any discontinuity.",
                    "f(x) = |x| is continuous at 0, but the slope is -1 on the left and +1 on the right. No single tangent, so f'(0) does not exist.",
                    P(Q.Choose("Where is f(x) = |x - 3| not differentiable?",
                            "|x - 3| has its corner where x - 3 = 0, at x = 3.",
                            "x = 3", "x = 0", "x = -3", "Nowhere")
                        .WithHint("Where is the corner of the V shape?")),
                    Q.Choose("f is continuous at x = 1. Must f be differentiable at x = 1?",
                        "No. Continuity is needed for differentiability, but a continuous graph can still have a corner, cusp or vertical tangent.",
                        "No: there could be a corner, cusp or vertical tangent", "Yes, always", "Only if f(1) = 0", "Only if f is a polynomial"),
                    Q.Choose("f(x) = x^2 for x < 1 and f(x) = 2x - 1 for x >= 1. Is f differentiable at x = 1?",
                        "Both pieces give 1 at x = 1, so f is continuous, and both slopes at x = 1 are 2. So yes.",
                        "Yes: it is continuous and both one-sided slopes are 2", "No: piecewise functions never are", "No: the slopes are 2 and 1", "No: it is not continuous")),

                S("The power rule and basic rules",
                    new[] { "Power rule (positive integer powers)", "Power rule (negative & fractional powers)", "Power rule (with rewriting the expression)",
                            "Basic derivative rules: find the error", "Basic derivative rules: table", "Differentiate polynomials",
                            "Differentiate integer powers (mixed positive and negative)", "Tangents of polynomials" },
                    "Power rule: d/dx x^n = n x^(n - 1), for any real n.\n" +
                    "The derivative of a constant is 0. Constant multiples and sums go straight through: (3f + g)' = 3f' + g'.\n" +
                    "Rewrite roots and fractions as powers first: sqrt(x) = x^(1/2), 1/x^2 = x^(-2).",
                    "d/dx (4x^3 - 2/x + sqrt(x)) = 12x^2 + 2/x^2 + 1/(2 sqrt(x)).",
                    P(Q.Expr("Differentiate f(x) = 5x^4 - 3x^2 + 7x - 9.", "20x^3 - 6x + 7",
                            "Power rule term by term: 20x^3 - 6x + 7, and the constant -9 gives 0.")
                        .WithHint("Bring the power down, then lower it by one. Constants vanish.")
                        .Verify(Deriv(x => 5 * Math.Pow(x, 4) - 3 * x * x + 7 * x - 9))),
                    Q.Expr("Differentiate y = 6/x^3.", "-18/x^4",
                        "6x^(-3) differentiates to -18x^(-4) = -18/x^4.")
                        .Verify(Deriv(x => 6 / (x * x * x))),
                    Q.Expr("Differentiate y = 4 sqrt(x).", "2/sqrt(x)",
                        "4x^(1/2) differentiates to 2x^(-1/2) = 2/sqrt(x).")
                        .Verify(Deriv(x => 4 * Math.Sqrt(x))),
                    Q.Num("Find the slope of the tangent to y = x^3 - 2x at x = 2.", "10",
                        "y' = 3x^2 - 2, and at x = 2 that is 12 - 2 = 10.")
                        .Verify(() => D(x => x * x * x - 2 * x, 2)),
                    Q.Choose("Which of these derivatives is wrong?",
                        "sqrt(x) = x^(1/2) differentiates to (1/2)x^(-1/2), not (1/2)x^(1/2): the power must drop by one.",
                        "d/dx sqrt(x) = (1/2)x^(1/2)", "d/dx x^5 = 5x^4", "d/dx 7 = 0", "d/dx x^(-1) = -x^(-2)")),

                S("Derivatives of sin, cos, e^x and ln x",
                    new[] { "Derivatives of sin(x) and cos(x)", "Derivatives of e^x and ln(x)" },
                    "(sin x)' = cos x       (cos x)' = -sin x\n(e^x)' = e^x           (ln x)' = 1/x\n" +
                    "e^x is the function that is its own slope. The slope of ln x at x is 1/x.",
                    "d/dx (2 sin x + e^x) = 2 cos x + e^x. The slope of cos x at x = pi/2 is -sin(pi/2) = -1.",
                    P(Q.Expr("Differentiate y = 3 sin(x) - 2e^x.", "3cos(x) - 2e^x",
                            "(sin x)' = cos x and (e^x)' = e^x, so y' = 3cos(x) - 2e^x.")
                        .WithHint("sin becomes cos, and e^x stays e^x.")
                        .Verify(Deriv(x => 3 * Math.Sin(x) - 2 * Math.Exp(x)))),
                    Q.Expr("Differentiate y = 4 ln(x) + cos(x).", "4/x - sin(x)",
                        "(ln x)' = 1/x and (cos x)' = -sin x.")
                        .Verify(Deriv(x => 4 * Math.Log(x) + Math.Cos(x))),
                    Q.Num("Find the slope of y = e^x at x = 0.", "1", "The slope of e^x is e^x, and e^0 = 1.")
                        .Verify(() => D(Math.Exp, 0))),

                S("The product and quotient rules",
                    new[] { "Differentiate products", "Product rule with tables", "Differentiate quotients", "Quotient rule with tables", "Differentiate rational functions" },
                    "Product rule: (f g)' = f' g + f g'.\nQuotient rule: (f/g)' = (f' g - f g')/g^2.\n" +
                    "The derivative of a product is not the product of the derivatives.",
                    "d/dx (x^2 sin x) = 2x sin x + x^2 cos x.   d/dx (x/(x + 1)) = ((x + 1) - x)/(x + 1)^2 = 1/(x + 1)^2.",
                    P(Q.Expr("Differentiate y = x^3 e^x.", "3x^2 e^x + x^3 e^x",
                            "Product rule: (x^3)' e^x + x^3 (e^x)' = 3x^2 e^x + x^3 e^x.")
                        .WithHint("First times the derivative of the second, plus the second times the derivative of the first.")
                        .Verify(Deriv(x => x * x * x * Math.Exp(x)))),
                    Q.Num("f(2) = 3, f'(2) = -1, g(2) = 4, g'(2) = 5. Find h'(2) for h(x) = f(x)g(x).", "11",
                        "h'(2) = f'(2)g(2) + f(2)g'(2) = (-1)(4) + (3)(5) = 11."),
                    Q.Num("f(2) = 3, f'(2) = -1, g(2) = 4, g'(2) = 5. Find q'(2) for q(x) = f(x)/g(x).", "-19/16",
                        "q'(2) = (f'g - fg')/g^2 = ((-1)(4) - (3)(5))/16 = -19/16."),
                    Q.Expr("Differentiate y = x/(x + 1).", "1/(x + 1)^2",
                        "((1)(x + 1) - x(1))/(x + 1)^2 = 1/(x + 1)^2.")
                        .Verify(Deriv(x => x / (x + 1)))),

                S("Derivatives of tan, cot, sec and csc",
                    new[] { "Derivatives of tan(x), cot(x), sec(x), and csc(x)" },
                    "(tan x)' = sec^2 x        (cot x)' = -csc^2 x\n(sec x)' = sec x tan x    (csc x)' = -csc x cot x\n" +
                    "Each one comes from writing the function with sin and cos and using the quotient rule.",
                    "tan x = sin x/cos x, so (tan x)' = (cos x cos x + sin x sin x)/cos^2 x = 1/cos^2 x = sec^2 x.",
                    P(Q.Choose("d/dx tan(x) = ?", "tan x = sin x/cos x, and the quotient rule gives 1/cos^2 x = sec^2 x.",
                            "sec^2(x)", "sec(x)tan(x)", "-csc^2(x)", "cot(x)")
                        .WithHint("Write tan x as sin x/cos x and use the quotient rule.")),
                    Q.Expr("Differentiate y = sec(x) + 2tan(x).", "sec(x)tan(x) + 2sec(x)^2",
                        "(sec x)' = sec x tan x and (tan x)' = sec^2 x.")
                        .Verify(Deriv(x => 1 / Math.Cos(x) + 2 * Math.Tan(x))),
                    Q.Num("Find the slope of y = tan(x) at x = 0.", "1", "sec^2(0) = 1/cos^2(0) = 1.")
                        .Verify(() => D(Math.Tan, 0))),
            },
            examPool: new[]
            {
                Q.Expr("Differentiate f(x) = 3x^5 - 4x + 1/x.", "15x^4 - 4 - 1/x^2", "Power rule: 15x^4 - 4 - x^(-2).")
                    .WithHint("Write 1/x as x^(-1). Then use the power rule on every term.")
                    .Verify(Deriv(x => 3 * Math.Pow(x, 5) - 4 * x + 1 / x)),
                Q.Expr("Differentiate y = x^2 cos(x).", "2x cos(x) - x^2 sin(x)", "Product rule: 2x cos x + x^2(-sin x).")
                    .WithHint("Product rule with u = x^2 and v = cos x: u' v + u v'.")
                    .Verify(Deriv(x => x * x * Math.Cos(x))),
                Q.Expr("Differentiate y = (x^2 + 1)/x.", "1 - 1/x^2", "Split it first: x + 1/x, so y' = 1 - 1/x^2.")
                    .Verify(Deriv(x => (x * x + 1) / x)),
                Q.Expr("Find the tangent line to y = x^2 + 1 at x = 1. y = ...", "2x", "y(1) = 2 and y'(1) = 2, so y = 2 + 2(x - 1) = 2x."),
                Q.Num("lim h->0 ( sqrt(9 + h) - 3 )/h", "1/6", "This is the derivative of sqrt(x) at x = 9: 1/(2 sqrt(9)) = 1/6.")
                    .Verify(() => D(Math.Sqrt, 9)),
                Q.Expr("Differentiate y = e^x sin(x).", "e^x sin(x) + e^x cos(x)", "Product rule: e^x sin x + e^x cos x.")
                    .WithHint("Product rule with u = e^x and v = sin x: u' v + u v'.")
                    .Verify(Deriv(x => Math.Exp(x) * Math.Sin(x))),
            });
    }
}
