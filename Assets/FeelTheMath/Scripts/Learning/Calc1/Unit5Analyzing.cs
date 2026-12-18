using System;

namespace FeelTheMath.Learning.Calc1
{
    public static partial class Calc1Course
    {
        private static Unit Unit5() => new Unit(5, "Analyzing functions", "Analyzing functions",
            "What f' and f'' say about the shape of a graph: rising and falling, peaks and valleys, bending, and the best possible value.",
            quizAfter: new[] { 1, 3, 5 },
            sections: new[]
            {
                S("The mean value theorem",
                    new[] { "Using the mean value theorem", "Justification with the mean value theorem" },
                    "If f is continuous on [a, b] and differentiable on (a, b), then at some c between a and b the tangent is parallel to the secant:\n" +
                    "f'(c) = (f(b) - f(a))/(b - a).\n" +
                    "If you drive 120 km in 1.5 hours, at some instant your speed was exactly 80 km/h.",
                    "f(x) = x^2 on [0, 2]: the average slope is (4 - 0)/2 = 2, and f'(c) = 2c = 2 at c = 1.",
                    P(Q.Num("f(x) = x^2 on [1, 3]. Find the c promised by the mean value theorem.", "2",
                            "Average slope (9 - 1)/2 = 4, and f'(c) = 2c = 4 gives c = 2.")
                        .WithHint("Set f'(c) equal to the average rate of change.")),
                    Q.Num("f(x) = x^3 on [0, 3]. Find the c in (0, 3) promised by the mean value theorem.", "sqrt(3)",
                        "Average slope 27/3 = 9, and 3c^2 = 9 gives c = sqrt(3) (about 1.73)."),
                    Q.Choose("Why can't the mean value theorem be used for f(x) = |x| on [-1, 1]?",
                        "|x| is continuous, but it has a corner at 0, so it isn't differentiable on (-1, 1).",
                        "f is not differentiable at x = 0", "f is not continuous", "f(-1) and f(1) are equal", "It can be used")),

                S("Critical points and the extreme value theorem",
                    new[] { "Extreme value theorem", "Find critical points" },
                    "Extreme value theorem: a continuous function on a closed interval [a, b] has an absolute maximum and an absolute minimum there.\n" +
                    "Critical points are the x in the domain where f'(x) = 0 or f'(x) does not exist. Peaks and valleys can only happen at critical points (or at endpoints).",
                    "f(x) = x^3 - 3x: f'(x) = 3x^2 - 3 = 0 at x = -1 and x = 1. Those are the critical points.",
                    P(Q.List("Find the critical points of f(x) = x^3 - 12x. (separate with commas)",
                            "f'(x) = 3x^2 - 12 = 0 gives x^2 = 4, so x = -2 and x = 2.", "-2", "2")
                        .WithHint("Solve f'(x) = 0.")),
                    Q.List("Find the critical points of f(x) = x^4 - 2x^2. (separate with commas)",
                        "f'(x) = 4x^3 - 4x = 4x(x - 1)(x + 1), so x = -1, 0 and 1.", "-1", "0", "1"),
                    Q.Choose("f'(0) does not exist, but f(0) does. Is x = 0 a critical point of f?",
                        "Yes. A critical point is where f' is 0 or undefined, as long as f itself is defined there.",
                        "Yes", "No: only f'(x) = 0 counts", "Only if f(0) = 0", "Only if f is continuous everywhere")),

                S("Increasing, decreasing, and relative extrema",
                    new[] { "Increasing and decreasing intervals", "Relative minima and maxima" },
                    "f' > 0 on an interval means f is increasing there; f' < 0 means decreasing.\n" +
                    "First derivative test: at a critical point, if f' changes from + to -, f has a relative maximum; from - to +, a relative minimum; " +
                    "if f' keeps its sign, neither.",
                    "f(x) = x^3 - 3x: f' = 3(x - 1)(x + 1) is + before -1, - between -1 and 1, + after 1. So there's a relative max at x = -1 and a relative min at x = 1.",
                    P(Q.Num("f(x) = x^3 - 3x. At which x does f have a relative maximum?", "-1",
                            "f' = 3x^2 - 3 changes from + to - at x = -1.")
                        .WithHint("Find where f' changes from positive to negative.")),
                    Q.Choose("f'(x) = (x - 2)(x + 1). On which interval is f decreasing?",
                        "f' is negative between its zeros, -1 and 2 (the parabola opens up).",
                        "-1 < x < 2", "x < -1", "x > 2", "x < -1 and x > 2"),
                    Q.Num("f(x) = x e^(-x). At which x does f have a relative maximum?", "1",
                        "f'(x) = e^(-x)(1 - x), which changes from + to - at x = 1.")
                        .Verify(() => 1.0)),

                S("Absolute extrema",
                    new[] { "Absolute minima and maxima (closed intervals)", "Absolute minima and maxima (entire domain)" },
                    "Closed interval method: evaluate f at every critical point inside [a, b] and at both endpoints. The biggest value is the absolute maximum, " +
                    "the smallest is the absolute minimum.\n" +
                    "On an open interval or the whole real line, check the end behavior too: there may be no absolute max or min.",
                    "f(x) = x^2 - 4x on [0, 5]: f(0) = 0, f(2) = -4 at the critical point, f(5) = 5. Absolute max 5, absolute min -4.",
                    P(Q.Num("What is the absolute maximum value of f(x) = x^2 - 4x on [0, 5]?", "5",
                            "f(0) = 0, f(2) = -4, f(5) = 5. The biggest is 5.")
                        .WithHint("Check the critical point and both endpoints.")),
                    Q.Num("What is the absolute minimum value of f(x) = x^3 - 3x on [0, 2]?", "-2",
                        "f(0) = 0, f(1) = -2 at the critical point, f(2) = 2. The smallest is -2."),
                    Q.Choose("Does f(x) = 1/x have an absolute maximum on (0, 1]?",
                        "As x heads toward 0 from the right, 1/x grows without bound, so there is no largest value. (The interval isn't closed.)",
                        "No: f grows without bound near 0", "Yes, at x = 1", "Yes, at x = 0.5", "Yes, at x = 0")),

                S("Concavity, inflection points and the second derivative test",
                    new[] { "Concavity intro", "Inflection points intro", "Analyze concavity", "Find inflection points", "Second derivative test" },
                    "f'' > 0: concave up (a cup, slopes increasing). f'' < 0: concave down (a cap, slopes decreasing).\n" +
                    "An inflection point is where the concavity changes, so f'' changes sign. f'' = 0 alone isn't enough.\n" +
                    "Second derivative test: if f'(c) = 0 and f''(c) > 0, relative min; f''(c) < 0, relative max; f''(c) = 0, the test says nothing.",
                    "f(x) = x^3: f''(x) = 6x changes sign at 0, so (0, 0) is an inflection point. f(x) = x^4 has f''(0) = 0 but no inflection there, since 12x^2 >= 0.",
                    P(Q.Num("f(x) = x^3 - 6x^2 + 1. Find the x-coordinate of the inflection point.", "2",
                            "f''(x) = 6x - 12, which changes sign at x = 2.")
                        .WithHint("Find where f'' changes sign.")),
                    Q.Choose("f'(3) = 0 and f''(3) = -5. At x = 3, f has...",
                        "A flat tangent on a concave-down curve is a peak: a relative maximum.",
                        "a relative maximum", "a relative minimum", "an inflection point", "no special feature"),
                    Q.Choose("f(x) = x^4 has f''(0) = 0. Is (0, 0) an inflection point?",
                        "f''(x) = 12x^2 is never negative, so the concavity doesn't change at 0. It isn't an inflection point.",
                        "No: f'' = 12x^2 doesn't change sign", "Yes, because f''(0) = 0", "Yes, because f'(0) = 0", "Yes, every point of a quartic is")),

                S("Connecting f, f' and f''",
                    new[] { "Justification using first derivative", "Justification using second derivative", "Connecting f, f', and f'' graphically" },
                    "Zeros of f' are flat spots of f. Where f' is positive, f rises. Where f' increases, f is concave up. Peaks and valleys of f' are inflection points of f.\n" +
                    "A justification names the derivative's behavior: \"f has a relative max at x = 2 because f' changes from positive to negative there\", " +
                    "not \"because the graph looks like it\".",
                    "If the graph of f' crosses the x-axis going down at x = 1, then f rises before 1 and falls after: a relative maximum at x = 1.",
                    P(Q.Choose("The graph of f' crosses the x-axis from below to above at x = 4. What happens to f at x = 4?",
                            "f' goes from negative to positive, so f falls and then rises: a relative minimum.",
                            "f has a relative minimum", "f has a relative maximum", "f has an inflection point", "Nothing special")
                        .WithHint("Below the axis means f' < 0: f is falling. Then?")),
                    Q.Choose("f' has a relative maximum at x = 1. What does f have at x = 1?",
                        "f' switching from increasing to decreasing means f'' changes sign: f changes concavity, an inflection point.",
                        "An inflection point", "A relative maximum", "A relative minimum", "A zero"),
                    Q.Choose("Which is a complete justification that f has a relative maximum at x = 2?",
                        "The first derivative test needs both: f'(2) = 0 (or undefined) and a sign change of f' from positive to negative.",
                        "f'(2) = 0 and f' changes from positive to negative at x = 2", "f(2) is the highest point in the picture",
                        "f'(2) = 0", "f''(2) = 0")),

                S("Optimization",
                    new[] { "Optimization", "Tangents to graphs of implicit relations", "Analyze functions (calculator-active)" },
                    "1. Write the quantity to make biggest or smallest.\n2. Use the constraint to write it in terms of one variable, and note the allowed interval.\n" +
                    "3. Find the critical points.\n4. Check which gives the max or min (endpoints, or the sign of the derivative).",
                    "A rectangle with perimeter 20 has sides x and 10 - x, so A = x(10 - x). A' = 10 - 2x = 0 at x = 5. The biggest area is 25, a square.",
                    P(Q.Num("Two positive numbers add up to 12. What is the largest their product can be?", "36",
                            "P = x(12 - x), P' = 12 - 2x = 0 at x = 6, so the largest product is 6 * 6 = 36.")
                        .WithHint("Write the product in terms of one number, then find where its derivative is 0.")),
                    Q.Num("An open box is made from a 12 cm by 12 cm sheet by cutting squares of side x from the corners and folding up the sides. Which x (cm) gives the largest volume?", "2",
                        "V = x(12 - 2x)^2. V' = (12 - 2x)(12 - 6x) = 0 at x = 2 (x = 6 gives no box).")
                        .Verify(() => 2.0),
                    Q.Num("A farmer fences a rectangle along a river with 100 m of fence. No fence is needed on the river side. What is the largest area, in m^2?", "1250",
                        "With two sides y and one side 100 - 2y: A = y(100 - 2y), A' = 100 - 4y = 0 at y = 25. A = 25 * 50 = 1250.")),
            },
            examPool: new[]
            {
                Q.List("Find the critical points of f(x) = 2x^3 - 3x^2 - 12x. (separate with commas)",
                    "f'(x) = 6x^2 - 6x - 12 = 6(x - 2)(x + 1), so x = -1 and x = 2.", "-1", "2"),
                Q.Num("What is the absolute maximum value of f(x) = 3x - x^3 on [0, 2]?", "2",
                    "f'(x) = 3 - 3x^2 = 0 at x = 1. f(0) = 0, f(1) = 2, f(2) = -2. The biggest is 2."),
                Q.Num("Find the x-coordinate of the inflection point of f(x) = x^3 + 3x^2 - 5.", "-1",
                    "f''(x) = 6x + 6, which changes sign at x = -1."),
                Q.Num("f(x) = x^2 + 16/x for x > 0. At which x is f smallest?", "2",
                    "f'(x) = 2x - 16/x^2 = 0 gives x^3 = 8, so x = 2. f' goes from - to +, so it's a minimum."),
                Q.Num("f(x) = sqrt(x) on [0, 4]. Find the c promised by the mean value theorem.", "1",
                    "Average slope (2 - 0)/4 = 1/2. f'(c) = 1/(2 sqrt(c)) = 1/2 gives c = 1."),
                Q.Num("A rectangle has area 64 cm^2. What is the smallest possible perimeter, in cm?", "32",
                    "P = 2x + 128/x, P' = 2 - 128/x^2 = 0 at x = 8. An 8 by 8 square has perimeter 32."),
            });
    }
}
