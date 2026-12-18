using System;

namespace FeelTheMath.Learning.Calc1
{
    public static partial class Calc1Course
    {
        private static Unit Unit1() => new Unit(1, "Limits and continuity", "Limits and continuity",
            "What a function heads toward, how to compute it, and what it means for a graph to have no breaks.",
            quizAfter: new[] { 1, 3, 5, 7 },
            sections: new[]
            {
                S("What a limit is",
                    new[] { "Limits intro", "Estimating limit values from graphs", "One-sided limits from graphs", "Connecting limits and graphical behavior" },
                    "lim x->a f(x) = L means: when x gets close to a (but is not a), f(x) gets as close to L as you like. " +
                    "The value f(a) itself does not matter. It can be different from L, or not exist at all.\n" +
                    "One-sided limits look from one side only: x->a- from the left, x->a+ from the right. " +
                    "The two-sided limit exists only when both one-sided limits exist and are equal.",
                    "f(x) = (x^2 - 1)/(x - 1) is undefined at x = 1. But f(0.99) = 1.99 and f(1.01) = 2.01, so lim x->1 f(x) = 2. " +
                    "The graph is the line y = x + 1 with a hole at (1, 2).",
                    P(Q.Choose("A graph has a hole at (2, 5) and a solid dot at (2, 1). What is lim x->2 f(x)?",
                            "The limit is where the graph heads as x closes in on 2: the hole at height 5. The dot only gives f(2) = 1.",
                            "5", "1", "It does not exist", "3")
                        .WithHint("The limit is about the points near x = 2, not the point at x = 2.")),
                    Q.Choose("As x->3 from the left, f(x) -> 4. From the right, f(x) -> 6. What is lim x->3 f(x)?",
                        "The one-sided limits disagree (4 and 6), so the two-sided limit does not exist.",
                        "It does not exist", "4", "5", "6"),
                    Q.Num("f(x) = 2x for x < 1 and f(x) = x + 4 for x >= 1. Find lim x->1+ f(x).", "5",
                        "From the right we use x + 4, which heads to 1 + 4 = 5. (From the left, 2x heads to 2, so the two-sided limit does not exist.)")
                        .Verify(() => 1 + 4.0)),

                S("Estimating limits from tables",
                    new[] { "Creating tables for approximating limits", "Estimating limits from tables", "One-sided limits from tables" },
                    "Pick x values closer and closer to a from both sides, work out f(x), and see what the outputs settle on. " +
                    "Use points like a - 0.1, a - 0.01, a - 0.001 and a + 0.1, a + 0.01, a + 0.001. A table suggests a limit; it doesn't prove one.",
                    "g(x) = sin(x)/x: g(0.1) = 0.99833, g(0.01) = 0.99998, and the same on the negative side. So lim x->0 g(x) appears to be 1.",
                    P(Q.Choose("x = 1.9, 1.99, 1.999 gives f(x) = 3.61, 3.9601, 3.996. x = 2.1, 2.01, 2.001 gives 4.41, 4.0401, 4.004. Best estimate of lim x->2 f(x)?",
                            "Both sides close in on 4: from below 3.996, from above 4.004.",
                            "4", "3.996", "4.004", "It does not exist")
                        .WithHint("Where are both columns heading, not where do they stop?")),
                    Q.Choose("Which x values make the best table for estimating lim x->5 f(x)?",
                        "You need values approaching 5 from both sides, getting closer each time, and never 5 itself.",
                        "4.9, 4.99, 4.999 and 5.1, 5.01, 5.001", "4, 4.5, 5, 5.5, 6", "5 only", "4.9, 4.99, 4.999 only"),
                    Q.Num("h(-0.1) = 2.95, h(-0.01) = 2.995, h(-0.001) = 2.9995 and h(0.1) = 3.05, h(0.01) = 3.005, h(0.001) = 3.0005. Estimate lim x->0 h(x).",
                        "3", "Both sides close in on 3.")),

                S("Properties of limits",
                    new[] { "Limits of combined functions: sums and differences", "Limits of combined functions: products and quotients", "Limits of composite functions" },
                    "If lim f(x) = L and lim g(x) = M (both at the same a), then the limit of f + g is L + M, of f - g is L - M, " +
                    "of k*f is k*L, of f*g is L*M, and of f/g is L/M as long as M is not 0.\n" +
                    "Composites: lim f(g(x)) = f(lim g(x)) when f is continuous at that inner limit.",
                    "lim x->4 f(x) = 3 and lim x->4 g(x) = -2. Then lim x->4 (2f(x) - g(x)) = 2*3 - (-2) = 8 and lim x->4 f(x)g(x) = -6.",
                    P(Q.Num("lim x->1 f(x) = 4 and lim x->1 g(x) = 2. Find lim x->1 ( f(x)/g(x) + 3g(x) ).", "8",
                            "4/2 + 3*2 = 2 + 6 = 8.")
                        .WithHint("Replace each limit by its value, then do the arithmetic.")),
                    Q.Num("lim x->2 f(x) = -3 and lim x->2 g(x) = 5. Find lim x->2 ( f(x)g(x) - g(x) ).", "-20",
                        "(-3)(5) - 5 = -15 - 5 = -20."),
                    Q.Choose("lim x->0 f(x) = 7 and lim x->0 g(x) = 0. What can you say about lim x->0 f(x)/g(x)?",
                        "The quotient property needs the bottom's limit to be non-zero. A top heading to 7 over a bottom heading to 0 is not a finite limit.",
                        "The quotient property can't be used; the limit is not a finite number", "It equals 0", "It equals 7", "It equals 7/0 = 0")),

                S("Finding limits with algebra",
                    new[] { "Limits by direct substitution", "Direct substitution with limits that don't exist", "Limits of trigonometric functions", "Limits of piecewise functions",
                            "Limits by factoring", "Limits using conjugates", "Limits using trig identities", "Strategy in finding limits" },
                    "Start by plugging in. Polynomials, roots, trig, e^x and ln are continuous where defined, so substitution gives the limit.\n" +
                    "If you get 0/0, that's indeterminate: rewrite and try again. Factor and cancel, multiply by the conjugate of a root, or use a trig identity.\n" +
                    "If you get a non-zero number over 0, the limit is infinite or does not exist.",
                    "lim x->3 (x^2 - 9)/(x - 3) gives 0/0. Factor: (x - 3)(x + 3)/(x - 3) = x + 3, so the limit is 3 + 3 = 6.",
                    P(Q.Num("lim x->2 (x^2 - 4)/(x - 2)", "4",
                            "0/0, so factor: (x - 2)(x + 2)/(x - 2) = x + 2, which heads to 4.")
                        .WithHint("Plugging in gives 0/0. Factor the top.")
                        .Verify(() => Lim(x => (x * x - 4) / (x - 2), 2))),
                    Q.Num("lim x->4 (sqrt(x) - 2)/(x - 4)", "1/4",
                        "Multiply top and bottom by sqrt(x) + 2: (x - 4)/((x - 4)(sqrt(x) + 2)) = 1/(sqrt(x) + 2), which heads to 1/4.")
                        .Verify(() => Lim(x => (Math.Sqrt(x) - 2) / (x - 4), 4)),
                    Q.Num("lim x->-1 (x^2 + 3x + 2)/(x + 1)", "1",
                        "(x + 1)(x + 2)/(x + 1) = x + 2, which heads to -1 + 2 = 1.")
                        .Verify(() => Lim(x => (x * x + 3 * x + 2) / (x + 1), -1)),
                    Q.Choose("Substituting x = 0 into (x + 1)/x gives 1/0. What does that tell you about lim x->0 (x + 1)/x?",
                        "A non-zero number over 0 means the function blows up near 0, so there is no finite limit. (Here the sides go to -inf and +inf, so it does not exist.)",
                        "It is not a finite number", "It is 0", "Factor and cancel to find it", "It is 1")),

                S("The squeeze theorem",
                    new[] { "Squeeze theorem", "lim sin(x)/x and lim (1 - cos x)/x" },
                    "If g(x) <= f(x) <= h(x) near a, and g and h both head to L, then f is squeezed to L too.\n" +
                    "Two limits to know, proved with the squeeze theorem: lim x->0 sin(x)/x = 1 and lim x->0 (1 - cos x)/x = 0.",
                    "-x^2 <= x^2 sin(1/x) <= x^2, and both outer functions head to 0, so lim x->0 x^2 sin(1/x) = 0. " +
                    "Also lim x->0 sin(4x)/x = 4 * lim sin(4x)/(4x) = 4.",
                    P(Q.Num("lim x->0 sin(5x)/x", "5",
                            "sin(5x)/x = 5 * sin(5x)/(5x), and sin(u)/u heads to 1, so the limit is 5.")
                        .WithHint("Multiply and divide by 5 to make sin(u)/u.")
                        .Verify(() => Lim(x => Math.Sin(5 * x) / x, 0))),
                    Q.Num("lim x->0 sin(3x)/(2x)", "3/2",
                        "sin(3x)/(2x) = (3/2) * sin(3x)/(3x), which heads to 3/2.")
                        .Verify(() => Lim(x => Math.Sin(3 * x) / (2 * x), 0)),
                    Q.Choose("1 - x^2 <= f(x) <= 1 + x^2 for every x near 0. What is lim x->0 f(x)?",
                        "Both 1 - x^2 and 1 + x^2 head to 1, so f is squeezed to 1.",
                        "1", "0", "It can't be determined", "2")),

                S("Continuity",
                    new[] { "Classify discontinuities", "Continuity at a point (graphical)", "Continuity at a point (algebraic)", "Continuity over an interval",
                            "Continuity and common functions", "Removable discontinuities" },
                    "f is continuous at a when three things hold: f(a) exists, lim x->a f(x) exists, and the two are equal.\n" +
                    "Kinds of break: removable (a hole), jump (the one-sided limits differ) and infinite (a vertical asymptote).\n" +
                    "Polynomials, sin, cos and e^x are continuous everywhere. Rational functions are continuous wherever the bottom isn't 0.",
                    "f(x) = (x^2 - 4)/(x - 2) has a hole at x = 2 (a removable discontinuity). Defining f(2) = 4 fills it.",
                    P(Q.Choose("At x = 1 the left and right limits are both 3, but f(1) = 5. What kind of discontinuity is this?",
                            "The limit exists (3) but doesn't match the value (5). Redefining f(1) = 3 would fix it, so it's removable.",
                            "Removable", "Jump", "Infinite", "There is no discontinuity")
                        .WithHint("Do the two sides agree with each other? With f(1)?")),
                    Q.Num("f(x) = (x^2 - 9)/(x - 3) for x not 3, and f(3) = k. Which k makes f continuous at 3?", "6",
                        "The limit at 3 is lim (x + 3) = 6, so f(3) must be 6.")
                        .Verify(() => Lim(x => (x * x - 9) / (x - 3), 3)),
                    Q.Num("f(x) = kx + 1 for x < 2 and f(x) = x^2 for x >= 2. Which k makes f continuous?", "3/2",
                        "The pieces must meet at x = 2: 2k + 1 = 4, so k = 3/2."),
                    Q.Choose("Where is f(x) = (x + 1)/(x^2 - 4) discontinuous?",
                        "A rational function breaks where its bottom is 0: x^2 - 4 = 0 at x = 2 and x = -2.",
                        "x = -2 and x = 2", "x = -1", "x = 2 only", "Nowhere")),

                S("Infinite limits and limits at infinity",
                    new[] { "Infinite limits: graphical", "Infinite limits: algebraic", "Limits at infinity: graphical", "Limits at infinity of quotients",
                            "Limits at infinity of quotients with square roots", "Limits at infinity of quotients with trig" },
                    "lim x->a f(x) = inf means f grows without bound near a: a vertical asymptote.\n" +
                    "lim x->inf f(x) = L describes the end behavior: a horizontal asymptote y = L.\n" +
                    "For a quotient of polynomials compare the highest powers: top smaller gives 0, equal gives the ratio of the leading coefficients, top bigger gives +-inf. " +
                    "With roots, sqrt(x^2) behaves like |x|.",
                    "lim x->inf (3x^2 + 1)/(5x^2 - x) = 3/5. And lim x->0 1/x^2 = inf, because 1/x^2 is huge and positive on both sides of 0.",
                    P(Q.Num("lim x->inf (4x^3 - x)/(2x^3 + 7)", "2",
                            "Same highest power, so the limit is the ratio of the leading coefficients: 4/2 = 2.")
                        .WithHint("Compare the highest powers on top and bottom.")
                        .Verify(() => LimInf(x => (4 * x * x * x - x) / (2 * x * x * x + 7)))),
                    Q.Num("lim x->inf (6x + 1)/(x^2 + 3)", "0", "The bottom's power is higher, so the quotient heads to 0.")
                        .Verify(() => LimInf(x => (6 * x + 1) / (x * x + 3))),
                    Q.Word("lim x->0 1/x^2 (type a number, inf, -inf or DNE)", AnswerWord.Infinity,
                        "1/x^2 is positive and grows without bound from both sides, so the limit is infinity."),
                    Q.Num("lim x->inf sqrt(9x^2 + 1)/(x + 2)", "3",
                        "For big x, sqrt(9x^2 + 1) behaves like 3x, so the quotient behaves like 3x/x = 3.")
                        .Verify(() => LimInf(x => Math.Sqrt(9 * x * x + 1) / (x + 2))),
                    Q.Choose("What is lim x->inf sin(x)/x?",
                        "-1/x <= sin(x)/x <= 1/x, and both sides head to 0, so by the squeeze theorem the limit is 0.",
                        "0", "1", "It does not exist", "Infinity")),

                S("The intermediate value theorem",
                    new[] { "Using the intermediate value theorem", "Justification with the intermediate value theorem" },
                    "If f is continuous on [a, b], then f takes every value between f(a) and f(b) somewhere in [a, b]. " +
                    "It's how you prove a solution exists: if f(a) and f(b) have opposite signs, f has a zero in between.\n" +
                    "Always check continuity first. Without it, the theorem says nothing.",
                    "f(x) = x^3 + x - 1 is continuous, f(0) = -1 < 0 and f(1) = 1 > 0. So f(c) = 0 for some c between 0 and 1.",
                    P(Q.Choose("f is continuous, f(1) = -2 and f(4) = 6. Which statement must be true?",
                            "0 is between -2 and 6, and f is continuous on [1, 4], so f hits 0 somewhere in between. Nothing says where.",
                            "f(c) = 0 for some c between 1 and 4", "f(2) = 0", "f(c) = 7 for some c between 1 and 4", "f is increasing")
                        .WithHint("The theorem promises values between f(1) and f(4), but not where they happen.")),
                    Q.Choose("g(x) = 1/x has g(-1) = -1 and g(1) = 1. Why doesn't the IVT promise a c in [-1, 1] with g(c) = 0?",
                        "g is not continuous at x = 0, which is inside the interval, so the theorem doesn't apply. (In fact 1/x is never 0.)",
                        "g is not continuous on [-1, 1]", "g(-1) and g(1) have the same sign", "The IVT only works for polynomials", "It does promise it"),
                    Q.Choose("f is continuous with f(0) = 3, f(1) = -1, f(2) = 2, f(3) = 5. At least how many zeros does f have on [0, 3]?",
                        "The sign changes between 0 and 1 and again between 1 and 2, so there are at least 2 zeros.",
                        "2", "1", "3", "0")),
            },
            examPool: new[]
            {
                Q.Num("lim x->5 (x^2 - 25)/(x - 5)", "10", "Factor: (x - 5)(x + 5)/(x - 5) = x + 5, which heads to 10.")
                    .Verify(() => Lim(x => (x * x - 25) / (x - 5), 5)),
                Q.Num("lim x->0 sin(6x)/(2x)", "3", "sin(6x)/(2x) = 3 * sin(6x)/(6x), which heads to 3.")
                    .Verify(() => Lim(x => Math.Sin(6 * x) / (2 * x), 0)),
                Q.Num("lim x->inf (5x^2 - 2)/(3 - 2x^2)", "-5/2", "Equal highest powers: the ratio of the leading coefficients is 5/(-2).")
                    .Verify(() => LimInf(x => (5 * x * x - 2) / (3 - 2 * x * x))),
                Q.Num("lim x->9 (x - 9)/(sqrt(x) - 3)", "6", "x - 9 = (sqrt(x) - 3)(sqrt(x) + 3), so the quotient is sqrt(x) + 3, which heads to 6.")
                    .Verify(() => Lim(x => (x - 9) / (Math.Sqrt(x) - 3), 9)),
                Q.Num("f(x) = x + a for x < 1 and f(x) = 3x - 1 for x >= 1. Find a so that f is continuous at x = 1.", "1",
                    "The pieces must meet: 1 + a = 3 - 1 = 2, so a = 1."),
                Q.Word("lim x->2- 1/(x - 2) (type a number, inf, -inf or DNE)", AnswerWord.NegativeInfinity,
                    "Just left of 2, x - 2 is a tiny negative number, so 1/(x - 2) heads to negative infinity."),
            });
    }
}
