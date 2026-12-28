using System;

namespace FeelTheMath.Learning.Calc1
{
    public static partial class Calc1Course
    {
        private static Unit Unit3() => new Unit(3, "Derivatives: chain rule and other advanced topics", "Chain rule and more",
            "Derivatives of functions inside functions, of curves that aren't y = f(x), of inverses, and second derivatives.",
            quizAfter: new[] { 1, 3, 5 },
            sections: new[]
            {
                S("The chain rule",
                    new[] { "Identify composite functions", "Chain rule intro", "Chain rule with tables" },
                    "For a function inside a function: d/dx f(g(x)) = f'(g(x)) * g'(x).\n" +
                    "In words: differentiate the outside and leave the inside alone, then multiply by the derivative of the inside.",
                    "d/dx (3x^2 + 1)^5 = 5(3x^2 + 1)^4 * 6x.   d/dx cos(x^3) = -sin(x^3) * 3x^2.",
                    P(Q.Expr("Differentiate y = (2x + 1)^3.", "6(2x + 1)^2",
                            "Outside: 3(2x + 1)^2. Inside: 2x + 1 has derivative 2. Together: 6(2x + 1)^2.")
                        .WithHint("Treat 2x + 1 as one block. Don't forget its derivative.")
                        .Verify(Deriv(x => Math.Pow(2 * x + 1, 3)))),
                    Q.Expr("Differentiate y = sin(x^2).", "2x cos(x^2)", "cos(x^2) times the inside's derivative 2x.")
                        .Verify(Deriv(x => Math.Sin(x * x))),
                    Q.Num("g(1) = 3, g'(1) = 2 and f'(3) = -4. Find the derivative of f(g(x)) at x = 1.", "-8",
                        "f'(g(1)) g'(1) = f'(3) * 2 = -4 * 2 = -8."),
                    Q.Choose("Write h(x) = sqrt(cos x) as f(g(x)).", "cos x is computed first (the inside), then the square root is taken (the outside).",
                        "f(u) = sqrt(u) and g(x) = cos x", "f(u) = cos u and g(x) = sqrt(x)", "f(u) = sqrt(u) and g(x) = x", "It isn't a composite")),

                S("Exponentials and logarithms in any base",
                    new[] { "Derivatives of a^x and log_a(x)", "Chain rule capstone" },
                    "(a^x)' = a^x ln(a)    and    (log_a x)' = 1/(x ln a).\n" +
                    "With the chain rule: (e^(g(x)))' = e^(g(x)) g'(x) and (ln g(x))' = g'(x)/g(x).",
                    "d/dx 10^x = 10^x ln(10).   d/dx e^(x^2) = 2x e^(x^2).   d/dx ln(3x + 1) = 3/(3x + 1).",
                    P(Q.Expr("Differentiate y = e^(3x).", "3e^(3x)", "e^(3x) times the inside's derivative, 3.")
                        .WithHint("e^(stuff) differentiates to e^(stuff) times the derivative of the stuff.")
                        .Verify(Deriv(x => Math.Exp(3 * x)))),
                    Q.Expr("Differentiate y = 2^x.", "2^x ln(2)", "(a^x)' = a^x ln a, with a = 2.")
                        .Verify(Deriv(x => Math.Pow(2, x))),
                    Q.Expr("Differentiate y = ln(x^2 + 1).", "2x/(x^2 + 1)", "The inside's derivative over the inside: 2x/(x^2 + 1).")
                        .Verify(Deriv(x => Math.Log(x * x + 1)))),

                S("Implicit differentiation",
                    new[] { "Implicit differentiation" },
                    "When x and y are mixed in one equation, differentiate both sides with respect to x. Treat y as a function of x, " +
                    "so every y term picks up a factor dy/dx (the chain rule). Then solve for dy/dx.",
                    "x^2 + y^2 = 25 (a circle). 2x + 2y dy/dx = 0, so dy/dx = -x/y. At (3, 4) the slope is -3/4.",
                    P(Q.Num("x^2 + y^2 = 25. Find dy/dx at the point (3, 4).", "-3/4",
                            "dy/dx = -x/y = -3/4.")
                        .WithHint("Differentiate both sides: 2x + 2y dy/dx = 0.")),
                    Q.Expr("xy = 6. Find dy/dx in terms of x and y.", "-y/x",
                        "Product rule: y + x dy/dx = 0, so dy/dx = -y/x."),
                    Q.Num("y^3 + x = 2. Find dy/dx at the point (1, 1).", "-1/3",
                        "3y^2 dy/dx + 1 = 0, so dy/dx = -1/(3y^2) = -1/3 at y = 1.")),

                S("Derivatives of inverse functions",
                    new[] { "Derivatives of inverse functions", "Derivatives of inverse trigonometric functions" },
                    "If g is the inverse of f and f(a) = b, then g'(b) = 1/f'(a): the inverse's slope is the reciprocal, at the mirrored point.\n" +
                    "(arcsin x)' = 1/sqrt(1 - x^2)    (arccos x)' = -1/sqrt(1 - x^2)    (arctan x)' = 1/(1 + x^2).",
                    "f(x) = x^3 has f(2) = 8 and f'(2) = 12. Its inverse g(x) = cbrt(x) has g'(8) = 1/12.",
                    P(Q.Num("f(2) = 5 and f'(2) = 4. g is the inverse of f. Find g'(5).", "1/4",
                            "g'(5) = 1/f'(2) = 1/4, because f(2) = 5.")
                        .WithHint("Which input of f gives 5? Take the reciprocal of the slope there.")),
                    Q.Expr("Differentiate y = arctan(2x).", "2/(1 + 4x^2)", "1/(1 + (2x)^2) times the inside's derivative 2.")
                        .Verify(Deriv(x => Math.Atan(2 * x))),
                    Q.Num("f(x) = x^3 + 2x and g is its inverse. Find g'(3).", "1/5",
                        "f(1) = 3 and f'(x) = 3x^2 + 2, so f'(1) = 5 and g'(3) = 1/5.")
                        .Verify(() => 1 / D(x => x * x * x + 2 * x, 1))),

                S("Strategy: using several rules",
                    new[] { "Differentiating functions: Find the error", "Manipulating functions before differentiation", "Differentiating using multiple rules: strategy",
                            "Differentiating using multiple rules", "Disguised derivatives", "Composite exponential function differentiation" },
                    "Find the outermost structure first: is it a product, a quotient or a composite? Apply that rule, then work inward.\n" +
                    "Simplify first when you can: (x^2 + x)/x = x + 1, and ln(x^3) = 3 ln x.\n" +
                    "A limit like lim h->0 (sin(x + h) - sin x)/h is a derivative in disguise: here it's cos x.",
                    "d/dx [x e^(2x)] = e^(2x) + x * 2e^(2x) = e^(2x) + 2x e^(2x) (product rule, then the chain rule).",
                    P(Q.Expr("Differentiate y = ln(x^5).", "5/x", "Simplify first: ln(x^5) = 5 ln x, whose derivative is 5/x.")
                        .WithHint("Use a log rule before differentiating.")
                        .Verify(Deriv(x => Math.Log(Math.Pow(x, 5))))),
                    Q.Expr("Differentiate y = x sin(3x).", "sin(3x) + 3x cos(3x)", "Product rule: sin(3x) + x * 3cos(3x).")
                        .WithHint("Product rule with u = x and v = sin(3x): u' v + u v'. The chain rule gives v'.")
                        .Verify(Deriv(x => x * Math.Sin(3 * x))),
                    Q.Expr("Differentiate y = e^(cos(x)).", "-sin(x) e^(cos(x))", "e^(cos x) times the inside's derivative -sin x.")
                        .Verify(Deriv(x => Math.Exp(Math.Cos(x)))),
                    Q.Choose("Ana wrote d/dx (x^2 + 1)^4 = 4(x^2 + 1)^3. What is missing?",
                        "The chain rule needs the inside's derivative: 4(x^2 + 1)^3 * 2x.",
                        "The factor 2x from the inside", "Nothing, it's right", "The power should be 5", "A minus sign")),

                S("Second derivatives",
                    new[] { "Second derivatives", "Second derivatives (implicit equations)" },
                    "The second derivative f'' is the derivative of f'. It measures how the slope itself changes: " +
                    "concavity for a graph, and acceleration when f is a position.",
                    "f(x) = x^3 - 2x: f'(x) = 3x^2 - 2 and f''(x) = 6x.",
                    P(Q.Expr("f(x) = x^4 - 3x^2. Find f''(x).", "12x^2 - 6", "f'(x) = 4x^3 - 6x, so f''(x) = 12x^2 - 6.")
                        .WithHint("Differentiate twice.")
                        .Verify(Deriv(Deriv(x => Math.Pow(x, 4) - 3 * x * x)))),
                    Q.Num("s(t) = t^3 - 6t^2 is a position. Find the acceleration s''(t) at t = 1.", "-6",
                        "s'(t) = 3t^2 - 12t and s''(t) = 6t - 12, so s''(1) = -6."),
                    Q.Expr("y = sin(2x). Find y''.", "-4sin(2x)", "y' = 2cos(2x) and y'' = -4sin(2x).")
                        .Verify(Deriv(Deriv(x => Math.Sin(2 * x))))),
            },
            examPool: new[]
            {
                Q.Expr("Differentiate y = sqrt(x^2 + 9).", "x/sqrt(x^2 + 9)", "(1/2)(x^2 + 9)^(-1/2) * 2x = x/sqrt(x^2 + 9).")
                    .Verify(Deriv(x => Math.Sqrt(x * x + 9))),
                Q.Expr("Differentiate y = cos(x)^3.", "-3cos(x)^2 sin(x)", "3cos^2 x times the inside's derivative -sin x.")
                    .Verify(Deriv(x => Math.Pow(Math.Cos(x), 3))),
                Q.Expr("Differentiate y = ln(cos(x)).", "-tan(x)", "(-sin x)/(cos x) = -tan x.")
                    .Verify(Deriv(x => Math.Log(Math.Cos(x)))),
                Q.Num("x^2 + xy + y^2 = 7. Find dy/dx at the point (1, 2).", "-4/5",
                    "2x + y + x dy/dx + 2y dy/dx = 0. At (1, 2): 4 + 5 dy/dx = 0, so dy/dx = -4/5."),
                Q.Expr("Differentiate y = arcsin(x^2).", "2x/sqrt(1 - x^4)", "1/sqrt(1 - (x^2)^2) times 2x.")
                    .Verify(Deriv(x => Math.Asin(x * x))),
                Q.Expr("Differentiate y = 5^(2x).", "2ln(5) 5^(2x)", "5^(2x) ln 5 times the inside's derivative 2.")
                    .Verify(Deriv(x => Math.Pow(5, 2 * x))),
            });
    }
}
