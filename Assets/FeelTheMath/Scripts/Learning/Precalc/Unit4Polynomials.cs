using System;

namespace FeelTheMath.Learning.Precalc
{
    public static partial class PrecalcCourse
    {
        private static Unit Unit4() => new Unit(4, "Polynomials and rational functions", "Polynomials & rationals",
            "How the shape of a graph shows in its formula: ends, turns, zeros, holes and asymptotes. Limits and graph analysis read the same signs.",
            quizAfter: new[] { 2, 4 },
            sections: new[]
            {
                S("The shape of a polynomial",
                    new[] { "Degree and leading term", "End behavior", "Turning points" },
                    "The degree is the highest power of x. Far from 0, that term is all that matters: it decides where the ends go.\n" +
                    "Even degree: both ends go the same way. Odd degree: one end goes up, the other down. A minus in front flips it.\n" +
                    "A polynomial of degree n turns at most n - 1 times.",
                    "y = -2x^3 + 100x: the degree is 3 and the leading term is -2x^3. For large x it goes down, for very negative x it goes up. It turns at most twice.",
                    P(Q.Num("What is the degree of y = 4x^2 - 7x^5 + 3x?", "5",
                            "The highest power is x^5. The order in which the terms are written doesn't matter.")
                        .WithHint("Look for the highest power of x, not for the first term.")
                        .Verify(() => 5)),
                    Q.Num("How many times can the graph of a polynomial of degree 6 turn at most?", "5",
                        "At most one time less than the degree.")
                        .Verify(() => 6 - 1.0),
                    Q.Word("y = 3x^4 - 50x^3. Where does y go when x gets very large and negative?", AnswerWord.Infinity,
                        "3x^4 wins, and an even power of a negative number is positive: y goes up without end."),
                    Q.Word("y = -x^3 + 20x^2. Where does y go when x gets very large?", AnswerWord.NegativeInfinity,
                        "-x^3 wins over 20x^2 as soon as x is over 20, so y goes down without end."),
                    Q.Choose("Which polynomial has both ends pointing up?",
                        "An even degree with a positive leading number: both ends go up.",
                        "y = x^4 - 9x^2", "y = x^3 + 1", "y = -x^2 + 4", "y = 5x"),
                    Q.Choose("Why does the leading term decide what happens far from 0?",
                        "For large x the highest power is much bigger than all the others together.",
                        "It grows faster than all the other terms", "It is written first", "It has the biggest number in front", "The other terms are always negative")),

                S("Zeros and factors",
                    new[] { "Zeros from factors", "Multiplicity", "Crossing or touching" },
                    "If x - a is a factor, the graph meets the x-axis at x = a. The zeros are where the height is 0.\n" +
                    "A factor that appears once: the graph crosses the axis there. Twice: it only touches the axis and turns back.\n" +
                    "A polynomial of degree n has at most n zeros.",
                    "y = (x + 1)(x - 3)^2 has the zeros -1 and 3. It crosses at -1, and it touches the axis at 3 and turns back.",
                    P(Q.List("What are the zeros of y = (x - 4)(x + 6)?",
                            "x - 4 = 0 gives 4, x + 6 = 0 gives -6.", "-6", "4")
                        .WithHint("Set each factor to 0 on its own.")),
                    Q.List("What are the zeros of y = x^3 - 9x?",
                        "x^3 - 9x = x(x - 3)(x + 3): zeros at 0, 3 and -3.", "-3", "0", "3"),
                    Q.Num("y = (x - 2)^2 (x + 5). At which zero does the graph touch the x-axis without crossing it?", "2",
                        "The factor x - 2 appears twice, so the sign doesn't change there.")
                        .Verify(() => 2),
                    Q.Num("A parabola y = a(x - 1)(x - 5) goes through (0, 10). What is a?", "2",
                        "At x = 0: a * (-1) * (-5) = 5a = 10, so a = 2.")
                        .Verify(() => 10 / 5.0),
                    Q.Choose("The graph of a polynomial meets the x-axis at x = 7. Which factor must it have?",
                        "x - 7 is the factor that is 0 at x = 7.",
                        "x - 7", "x + 7", "7x", "x^7"),
                    Q.Choose("What does the graph of y = (x + 2)^3 (x - 1)^2 do at x = 1?",
                        "The factor x - 1 appears an even number of times, so y keeps its sign: it touches and turns back.",
                        "It touches the axis and turns back", "It crosses the axis", "It has a hole", "It goes to infinity")),

                S("Dividing polynomials",
                    new[] { "Long division", "The remainder", "Testing a factor" },
                    "Dividing polynomials works like long division with numbers: how often does the leading term fit, multiply back, take away, go on.\n" +
                    "The remainder after dividing f(x) by x - a is simply f(a).\n" +
                    "So x - a is a factor of f exactly when f(a) = 0.",
                    "(x^2 + 5x + 7)/(x + 2) = x + 3 with remainder 1, because (x + 2)(x + 3) = x^2 + 5x + 6. Check: f(-2) = 4 - 10 + 7 = 1.",
                    P(Q.Num("What is the remainder when x^2 + 3x + 4 is divided by x - 1?", "8",
                            "It is f(1) = 1 + 3 + 4 = 8.")
                        .WithHint("The remainder is the value of the polynomial at x = 1.")
                        .Verify(() => 1 + 3 + 4.0)),
                    Q.Num("What is the remainder when x^3 - 2x + 5 is divided by x + 2?", "1",
                        "f(-2) = -8 + 4 + 5 = 1.")
                        .Verify(() => -8 + 4 + 5.0),
                    Q.Expr("Divide 2x^2 + 7x + 3 by x + 3.", "2x + 1",
                        "(x + 3)(2x + 1) = 2x^2 + 7x + 3.")
                        .Verify(x => (2 * x * x + 7 * x + 3) / (x + 3)),
                    Q.Num("For which k is x - 2 a factor of x^2 + kx - 10?", "3",
                        "f(2) = 4 + 2k - 10 = 0 gives k = 3.")
                        .Verify(() => 6 / 2.0),
                    Q.Choose("f(5) = 0 for a polynomial f. What does that tell you?",
                        "The remainder after dividing by x - 5 is f(5) = 0, so it divides without a rest.",
                        "x - 5 is a factor of f", "x + 5 is a factor of f", "f has degree 5", "f(x) = 5x"),
                    Q.Choose("A polynomial of degree 5 is divided by one of degree 2. What is the degree of the result?",
                        "Dividing powers subtracts the exponents: 5 - 2 = 3.",
                        "3", "7", "10", "2.5")),

                S("Holes and vertical asymptotes",
                    new[] { "Where the bottom is zero", "Hole or asymptote", "Which way it goes" },
                    "A rational function is one polynomial over another. Where the bottom is 0, it has no value.\n" +
                    "If the factor cancels, only a point is missing: a hole. If it doesn't cancel, the graph shoots up or down along a vertical line, an asymptote.\n" +
                    "The signs just left and right of that line tell which way it goes.",
                    "y = (x - 1)(x + 2)/((x - 1)(x - 4)): x - 1 cancels, so there is a hole at x = 1. x - 4 stays, so x = 4 is a vertical asymptote.",
                    P(Q.Num("Where is the vertical asymptote of y = 3/(x - 8)? x = ?", "8",
                            "At x = 8 the bottom is 0 and the top is not.")
                        .WithHint("Where is the bottom 0?")
                        .Verify(() => 8)),
                    Q.Num("y = (x^2 - 9)/(x - 3) has a hole at x = 3. At which height y is the hole?", "6",
                        "After cancelling, y = x + 3, which heads to 6 at x = 3.")
                        .Verify(() => (2.999999 * 2.999999 - 9) / (2.999999 - 3)),
                    Q.Num("y = (x + 1)/((x + 1)(x - 6)). At which x is the vertical asymptote?", "6",
                        "x + 1 cancels and leaves a hole at -1. The factor x - 6 stays below.")
                        .Verify(() => 6),
                    Q.Word("y = 1/(x - 2). Where does y go when x comes to 2 from the right?", AnswerWord.Infinity,
                        "Just right of 2, x - 2 is a tiny positive number, and one over that is huge."),
                    Q.Choose("What makes a hole in the graph of a rational function?",
                        "The factor cancels, so the graph is as if nothing were wrong, except that the point itself is missing.",
                        "A factor that cancels from top and bottom", "A factor only in the bottom", "A factor only in the top", "A zero of the top"),
                    Q.Choose("Why does a graph shoot up or down near a vertical asymptote?",
                        "Dividing by a number that is nearly 0 gives a huge result.",
                        "The bottom gets close to 0", "The top gets close to 0", "x gets very large", "The function has a zero there")),

                S("Horizontal asymptotes",
                    new[] { "Comparing degrees", "Limits at infinity", "Fast and slow" },
                    "Far from 0, only the leading terms matter. So compare the degrees of top and bottom.\n" +
                    "Bottom higher: y heads to 0. The same degree: y heads to the ratio of the leading numbers. Top higher: y grows without end.\n" +
                    "A graph may cross its horizontal asymptote. It only says what happens far out.",
                    "y = (6x^2 + x)/(2x^2 - 5): the same degree, so y heads to 6/2 = 3. At x = 100 it is already 3.006.",
                    P(Q.Num("y = (4x + 1)/(2x - 7). Which number does y head to for very large x?", "2",
                            "The same degree on top and below: 4/2 = 2.")
                        .WithHint("For a huge x, the 1 and the 7 hardly matter. What is left?")
                        .Verify(() => (4 * 1e7 + 1) / (2 * 1e7 - 7))),
                    Q.Num("y = (5x + 3)/(x^2 + 1). Which number does y head to for very large x?", "0",
                        "The bottom has the higher degree, so it wins and y shrinks to 0.")
                        .Verify(() => (5 * 1e7 + 3) / (1e14 + 1)),
                    Q.Num("y = (9x^3 - x)/(3x^3 + 8). Which number does y head to for very large x?", "3",
                        "The leading numbers: 9/3 = 3.")
                        .Verify(() => (9 * 1e15 - 1e5) / (3 * 1e15 + 8)),
                    Q.Word("y = x^3/(x^2 + 4). Where does y go for very large x?", AnswerWord.Infinity,
                        "The top has the higher degree. Far out, y is nearly x, which grows without end."),
                    Q.Choose("y = (ax^2 + 1)/(5x^2 - 3) heads to 4. What is a?",
                        "The ratio of the leading numbers is a/5 = 4, so a = 20.",
                        "20", "4", "5", "9"),
                    Q.Choose("Can a graph cross its horizontal asymptote?",
                        "The asymptote describes the graph far out. Near 0 it may do anything.",
                        "Yes, it only describes what happens far out", "No, never", "Only at x = 0", "Only if it also has a hole")),
            },
            examPool: new[]
            {
                Q.List("What are the zeros of y = x^3 - x^2 - 6x?",
                    "x(x - 3)(x + 2): zeros at 0, 3 and -2.", "-2", "0", "3"),
                Q.Num("What is the remainder when x^4 - 3x^2 + 2 is divided by x - 2?", "6",
                    "f(2) = 16 - 12 + 2 = 6.")
                    .Verify(() => 16 - 12 + 2.0),
                Q.Num("y = (10x^2 - 3)/(4x^2 + x). Which number does y head to for very large x?", "5/2",
                    "The leading numbers: 10/4 = 5/2.")
                    .Verify(() => (10 * 1e14 - 3) / (4 * 1e14 + 1e7)),
                Q.Num("y = (x^2 + x - 6)/(x - 2) has a hole at x = 2. At which height y is the hole?", "5",
                    "(x - 2)(x + 3)/(x - 2) = x + 3, which is 5 at x = 2.")
                    .Verify(() => (1.999999 * 1.999999 + 1.999999 - 6) / (1.999999 - 2)),
                Q.List("At which two values of x has y = 7/(x^2 - 3x - 4) vertical asymptotes?",
                    "The bottom is (x - 4)(x + 1), and nothing cancels.", "-1", "4"),
                Q.Expr("Divide x^2 - 3x - 28 by x + 4.", "x - 7",
                    "(x + 4)(x - 7) = x^2 - 3x - 28.")
                    .Verify(x => (x * x - 3 * x - 28) / (x + 4)),
            });
    }
}
