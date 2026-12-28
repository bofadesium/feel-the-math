using System;

namespace FeelTheMath.Learning.Precalc
{
    public static partial class PrecalcCourse
    {
        private static Unit Unit3() => new Unit(3, "Algebra for calculus", "Algebra for calculus",
            "The moves that calculus takes for granted: powers and roots, factoring, fractions with x, quadratics, and the difference quotient. Most mistakes in calculus are really mistakes in this.",
            quizAfter: new[] { 1, 4 },
            sections: new[]
            {
                S("Powers and roots",
                    new[] { "Rules of exponents", "Negative exponents", "Roots as fractions" },
                    "Same base: multiply by adding exponents, divide by subtracting them, and a power of a power multiplies them.\n" +
                    "A negative exponent means one over: x^(-2) = 1/x^2.\n" +
                    "A fraction in the exponent is a root: x^(1/2) = sqrt(x), and x^(3/2) = sqrt(x)^3. The power rule needs every root written like this.",
                    "x^5 * x^2 / x^4 = x^(5 + 2 - 4) = x^3. And 8^(2/3): the cube root of 8 is 2, and 2^2 = 4.",
                    P(Q.Num("x^3 * x^4 = x^n. What is n?", "7",
                            "The same base is multiplied, so the exponents add: 3 + 4 = 7.")
                        .WithHint("Write it out: three x's times four x's. How many x's is that?")
                        .Verify(() => 3 + 4.0)),
                    Q.Num("What is 2^(-3)?", "1/8",
                        "One over 2^3, which is 1/8.")
                        .Verify(() => Math.Pow(2, -3)),
                    Q.Num("What is 27^(2/3)?", "9",
                        "The cube root of 27 is 3, and 3^2 = 9.")
                        .Verify(() => Math.Pow(27, 2 / 3.0)),
                    Q.Num("1/sqrt(x) = x^n. What is n?", "-1/2",
                        "The root is the exponent 1/2, and one over makes it negative.")
                        .Verify(() => -0.5),
                    Q.Choose("What is (x^3)^2?",
                        "A power of a power multiplies the exponents: x^3 * x^3 = x^6.",
                        "x^6", "x^5", "x^9", "2x^3"),
                    Q.Choose("Which one is the same as x^(3/2), for x > 0?",
                        "The 2 below is the square root, the 3 above is the power: sqrt(x^3).",
                        "sqrt(x^3)", "x^3 / 2", "The cube root of x^2", "1.5x")),

                S("Factoring",
                    new[] { "Common factors", "Difference of squares", "x^2 + bx + c" },
                    "Factoring turns a sum into a product. A product is 0 only where one of its factors is 0, and factors can cancel in a fraction.\n" +
                    "First take out what all terms share. Then look for a^2 - b^2 = (a - b)(a + b).\n" +
                    "For x^2 + bx + c, find two numbers that multiply to c and add to b.",
                    "x^2 + 5x + 6: 2 and 3 multiply to 6 and add to 5, so it is (x + 2)(x + 3). And x^2 - 16 = (x - 4)(x + 4).",
                    P(Q.List("x^2 + 7x + 12 = (x + a)(x + b). What are a and b?",
                            "3 * 4 = 12 and 3 + 4 = 7.", "3", "4")
                        .WithHint("Which two numbers multiply to 12 and add to 7?")),
                    Q.List("Solve x^2 - 2x - 15 = 0 by factoring. What are the two solutions?",
                        "It is (x - 5)(x + 3), which is 0 at x = 5 and at x = -3.", "-3", "5"),
                    Q.Expr("Divide x^2 - 49 by x - 7. What is left?", "x + 7",
                        "x^2 - 49 = (x - 7)(x + 7), and x - 7 cancels.")
                        .Verify(x => (x * x - 49) / (x - 7)),
                    Q.Num("3x^2 - 12x = 3x(x - a). What is a?", "4",
                        "Take out 3x: 3x^2 / 3x = x and 12x / 3x = 4.")
                        .Verify(() => 12 / 3.0),
                    Q.Choose("Factor x^2 - 25.",
                        "A difference of squares: a^2 - b^2 = (a - b)(a + b) with b = 5.",
                        "(x - 5)(x + 5)", "(x - 5)^2", "(x + 5)^2", "(x - 25)(x + 1)"),
                    Q.Choose("Why is factoring useful for solving an equation like (x - 2)(x + 6) = 0?",
                        "Nothing but 0 makes a product 0, so each factor gives one solution.",
                        "A product is 0 only when one of its factors is 0", "It gets rid of x", "Both factors must be equal", "It makes the graph a line")),

                S("Fractions with x",
                    new[] { "Cancelling factors", "Adding fractions", "Fractions in fractions" },
                    "Only factors cancel, never single terms: (x + 3)/3 is x/3 + 1, not x + 1.\n" +
                    "To add fractions, bring them to the same bottom first.\n" +
                    "Dividing by a fraction is multiplying by it upside down. In limits, cancelling is how a 0/0 gets resolved.",
                    "(x^2 - 4)/(x - 2) = (x - 2)(x + 2)/(x - 2) = x + 2, for every x but 2. And 1/x + 1/3 = (3 + x)/(3x).",
                    P(Q.Expr("Simplify (x^2 + 5x)/x.", "x + 5",
                            "x^2 + 5x = x(x + 5), and x cancels.")
                        .WithHint("Take out x on top first. Then cancel it.")
                        .Verify(x => (x * x + 5 * x) / x)),
                    Q.Expr("Simplify (x^2 - x - 6)/(x - 3).", "x + 2",
                        "x^2 - x - 6 = (x - 3)(x + 2), and x - 3 cancels.")
                        .Verify(x => (x * x - x - 6) / (x - 3)),
                    Q.Expr("Write 1/x + 2 as one fraction.", "(1 + 2x)/x",
                        "2 = 2x/x, so together that is (1 + 2x)/x.")
                        .Verify(x => 1 / x + 2),
                    Q.Num("What is (1/3) divided by (2/9)?", "3/2",
                        "Turn 2/9 upside down and multiply: (1/3) * (9/2) = 9/6 = 3/2.")
                        .Verify(() => 1 / 3.0 / (2 / 9.0)),
                    Q.Choose("Which one is (x + 6)/6?",
                        "Each term on top is divided by 6: x/6 + 6/6. You can't cancel the 6 against only one term.",
                        "x/6 + 1", "x", "x + 1", "x/6"),
                    Q.Choose("In (x - 1)(x + 4)/(x - 1), why may x - 1 cancel?",
                        "It multiplies the whole top and the whole bottom, so for x other than 1 it divides to 1.",
                        "It is a factor of the top and of the bottom", "It appears twice", "It is smaller than x + 4", "Because x = 1")),

                S("Quadratic equations",
                    new[] { "The quadratic formula", "The discriminant", "The vertex" },
                    "ax^2 + bx + c = 0 has the solutions x = (-b + sqrt(D))/(2a) and x = (-b - sqrt(D))/(2a), with D = b^2 - 4ac.\n" +
                    "D is the discriminant. D > 0: two solutions. D = 0: one. D < 0: no real one.\n" +
                    "The parabola y = ax^2 + bx + c turns at x = -b/(2a), halfway between the solutions.",
                    "2x^2 - 3x - 2 = 0: D = 9 + 16 = 25, so x = (3 + 5)/4 = 2 or x = (3 - 5)/4 = -1/2.",
                    P(Q.Num("x^2 + 6x + 5 = 0. What is the discriminant b^2 - 4ac?", "16",
                            "6^2 - 4 * 1 * 5 = 36 - 20 = 16.")
                        .WithHint("a = 1, b = 6 and c = 5.")
                        .Verify(() => 6 * 6 - 4 * 1 * 5.0)),
                    Q.List("Solve 2x^2 + x - 6 = 0.",
                        "D = 1 + 48 = 49, so x = (-1 + 7)/4 = 3/2 or x = (-1 - 7)/4 = -2.", "-2", "3/2"),
                    Q.Num("At which x does the parabola y = x^2 - 8x + 3 turn?", "4",
                        "x = -b/(2a) = 8/2 = 4.")
                        .Verify(() => 8 / 2.0),
                    Q.Num("For which c has x^2 + 10x + c = 0 exactly one solution?", "25",
                        "D = 100 - 4c = 0 means c = 25. Then it is (x + 5)^2 = 0.")
                        .Verify(() => 100 / 4.0),
                    Q.Choose("The discriminant of a quadratic equation is negative. How many real solutions are there?",
                        "The formula would need the square root of a negative number. The parabola never meets the x-axis.",
                        "None", "One", "Two", "It depends on c"),
                    Q.Choose("Where does a parabola turn, compared with its two zeros?",
                        "It is symmetric, so the turning point is exactly in the middle.",
                        "Halfway between them", "At the smaller zero", "At the larger zero", "Always at x = 0")),

                S("The difference quotient",
                    new[] { "f(x + h)", "Simplifying before h gets small", "Rationalizing" },
                    "(f(x + h) - f(x))/h is the average rate of change over a step h. It is the most important fraction in Calculus 1.\n" +
                    "Put x + h in, multiply out, take away f(x). Everything without an h cancels, and then the h below cancels, too.\n" +
                    "With square roots, multiply top and bottom by the same thing with a plus: (sqrt(a) - b)(sqrt(a) + b) = a - b^2.",
                    "f(x) = x^2 at x = 3: ((3 + h)^2 - 9)/h = (6h + h^2)/h = 6 + h. For a tiny h that is nearly 6.",
                    P(Q.Num("f(x) = x^2. The fraction (f(5 + h) - f(5))/h simplifies to a + h. What is a?", "10",
                            "(25 + 10h + h^2 - 25)/h = 10 + h.")
                        .WithHint("(5 + h)^2 = 25 + 10h + h^2. Take away 25, then divide by h.")
                        .Verify(() => ((5 + 1e-6) * (5 + 1e-6) - 25) / 1e-6)),
                    Q.Num("f(x) = 4x + 7. What is (f(x + h) - f(x))/h, whatever x and h are?", "4",
                        "(4x + 4h + 7 - 4x - 7)/h = 4h/h = 4. A line has the same rate everywhere.")
                        .Verify(() => (4 * (2 + 0.3) + 7 - (4 * 2 + 7)) / 0.3),
                    Q.Num("f(x) = x^2 + 3x. What does (f(1 + h) - f(1))/h head to when h shrinks to 0?", "5",
                        "(1 + 2h + h^2 + 3 + 3h - 4)/h = 5 + h, which heads to 5.")
                        .Verify(() => D(x => x * x + 3 * x, 1)),
                    Q.Num("(sqrt(x) - 3)(sqrt(x) + 3) = x - a. What is a?", "9",
                        "The middle terms cancel: x - 9.")
                        .Verify(() => 9),
                    Q.Choose("In (f(x + h) - f(x))/h, what is h?",
                        "h is the run: how far the second point is from the first.",
                        "The step from one x to the next", "The height of the graph", "The slope", "The starting point"),
                    Q.Choose("Why don't we simply put h = 0 into (f(x + h) - f(x))/h?",
                        "Top and bottom both become 0, and 0/0 has no value. First simplify, then h can shrink.",
                        "It would be 0/0", "It would be negative", "It would be the same as h = 1", "h must be a whole number")),
            },
            examPool: new[]
            {
                Q.Num("What is 16^(3/4)?", "8",
                    "The fourth root of 16 is 2, and 2^3 = 8.")
                    .Verify(() => Math.Pow(16, 0.75)),
                Q.List("Solve x^2 + 3x - 10 = 0.",
                    "(x + 5)(x - 2) = 0, so x = -5 or x = 2.", "-5", "2"),
                Q.Expr("Simplify (x^2 - 1)/(x + 1).", "x - 1",
                    "x^2 - 1 = (x - 1)(x + 1), and x + 1 cancels.")
                    .Verify(x => (x * x - 1) / (x + 1)),
                Q.Num("At which x does the parabola y = 2x^2 + 12x + 1 turn?", "-3",
                    "x = -b/(2a) = -12/4 = -3.")
                    .Verify(() => -12 / 4.0),
                Q.Num("f(x) = x^2. The fraction (f(-4 + h) - f(-4))/h simplifies to a + h. What is a?", "-8",
                    "(16 - 8h + h^2 - 16)/h = -8 + h.")
                    .Verify(() => D(x => x * x, -4)),
                Q.Expr("Write 3/x - 1 as one fraction.", "(3 - x)/x",
                    "1 = x/x, so it is (3 - x)/x.")
                    .Verify(x => 3 / x - 1),
            });
    }
}
