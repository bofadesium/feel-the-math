using System;

namespace FeelTheMath.Learning.Calc2
{
    public static partial class Calc2Course
    {
        private static Unit Unit6() => new Unit(6, "Series", "Series",
            "Adding infinitely many numbers: when a sum settles down, the tests that tell you, and how polynomials (Taylor series) rebuild e^x, sin x and cos x.",
            quizAfter: new[] { 2, 4, 6 },
            sections: new[]
            {
                S("Convergent and divergent series",
                    new[] { "Convergent and divergent infinite series", "Telescoping series" },
                    "An infinite series a_1 + a_2 + a_3 + ... is the limit of its partial sums S_n = a_1 + ... + a_n. If S_n settles on a number, the series converges to it; if not, it diverges.\n" +
                    "nth-term test: if a_n doesn't go to 0, the series diverges. (If a_n -> 0, the test tells you nothing.)\n" +
                    "Telescoping series cancel: in a sum of (b_n - b_(n+1)), almost every term cancels its neighbour.",
                    "sum from n = 1 to inf of (1/n - 1/(n + 1)): S_n = 1 - 1/(n + 1), which goes to 1. So the series converges to 1.",
                    P(Q.Num("The partial sums of a series are S_n = 3 - 1/n. What does the series converge to?", "3", "lim n->inf of (3 - 1/n) = 3.")
                        .WithHint("The sum of a series is the limit of its partial sums.")),
                    Q.Num("Find the sum from n = 1 to inf of (1/(n + 1) - 1/(n + 2)).", "1/2", "It telescopes: S_n = 1/2 - 1/(n + 2), which goes to 1/2.")
                        .Verify(() => Sum(n => 1.0 / (n + 1) - 1.0 / (n + 2), 1, 2000000)),
                    Q.Choose("lim n->inf of a_n = 1/2. What can you say about the sum of a_n?",
                        "The terms don't go to 0, so the partial sums keep growing by about 1/2 each time: it diverges by the nth-term test.",
                        "It diverges", "It converges to 1/2", "It converges to 2", "It might converge"),
                    Q.Choose("lim n->inf of a_n = 0. What can you say about the sum of a_n?",
                        "Terms going to 0 are needed but not enough: the harmonic series 1/n has a_n -> 0 and diverges, while 1/n^2 converges.",
                        "Nothing yet: it may converge or diverge", "It converges", "It diverges", "It converges to 0"),
                    Q.Num("The partial sums of a series are S_n = n/(2n + 1). What is the sum of the series?", "1/2", "Divide top and bottom by n: 1/(2 + 1/n) -> 1/2.")),

                S("Geometric series",
                    new[] { "Infinite geometric series" },
                    "Each term is the last one times the same ratio r: a + ar + ar^2 + ...\n" +
                    "If |r| < 1 it converges to a/(1 - r), where a is the first term. If |r| >= 1 it diverges.\n" +
                    "Repeating decimals are geometric series: 0.333... = 3/10 + 3/100 + ...",
                    "1/2 + 1/4 + 1/8 + ...: a = 1/2, r = 1/2, sum = (1/2)/(1/2) = 1. Each step fills half of what's left of a unit square.",
                    P(Q.Num("Find the sum from n = 0 to inf of (1/3)^n.", "3/2", "a = 1, r = 1/3: 1/(1 - 1/3) = 3/2.")
                        .WithHint("Find the first term a and the ratio r, then use a/(1 - r).")
                        .Verify(() => Sum(n => Math.Pow(1.0 / 3, n), 0, 200))),
                    Q.Num("Find the sum 6 + 3 + 3/2 + 3/4 + ...", "12", "a = 6, r = 1/2: 6/(1/2) = 12.")
                        .Verify(() => Sum(n => 6 * Math.Pow(0.5, n), 0, 200)),
                    Q.Num("Find the sum from n = 1 to inf of 5(2/5)^n.", "10/3", "The first term (n = 1) is 2 and r = 2/5: 2/(3/5) = 10/3.")
                        .Verify(() => Sum(n => 5 * Math.Pow(0.4, n), 1, 200)),
                    Q.Word("Find the sum from n = 0 to inf of (3/2)^n. Type the value, or inf if it grows without bound.", AnswerWord.Infinity,
                        "r = 3/2 is more than 1: the terms grow, so the partial sums grow without bound."),
                    Q.Num("Write the repeating decimal 0.777... as a fraction.", "7/9", "7/10 + 7/100 + ...: a = 7/10, r = 1/10, sum (7/10)/(9/10) = 7/9.")),

                S("The integral test and p-series",
                    new[] { "Integral test", "Harmonic series and p-series" },
                    "If f is positive and decreasing with f(n) = a_n, then the sum of a_n and the integral from 1 to inf of f(x) dx either both converge or both diverge.\n" +
                    "That gives the p-series rule: the sum of 1/n^p converges exactly when p > 1.\n" +
                    "The harmonic series 1 + 1/2 + 1/3 + ... (p = 1) diverges, even though its terms shrink to 0. It grows like ln(n).",
                    "sum of 1/n^2 converges (p = 2; its sum is pi^2/6). sum of 1/sqrt(n) diverges (p = 1/2).",
                    P(Q.Choose("Does the sum from n = 1 to inf of 1/n^1.1 converge?",
                            "It's a p-series with p = 1.1 > 1, so it converges, though slowly.",
                            "Yes, because p = 1.1 > 1", "No, because it is like the harmonic series", "No, because the terms go to 0", "Yes, to 1.1")
                        .WithHint("Compare p with 1.")),
                    Q.Choose("Does the sum from n = 1 to inf of 1/sqrt(n) converge?",
                        "1/sqrt(n) = 1/n^(1/2): p = 1/2 is not more than 1, so it diverges.",
                        "No, it diverges", "Yes, to 2", "Yes, because the terms go to 0", "Yes, because p = 1/2 < 1"),
                    Q.Choose("Apply the integral test to the sum from n = 2 to inf of 1/(n ln(n)).",
                        "integral of 1/(x ln x) dx = ln(ln x), which grows without bound, so the series diverges.",
                        "It diverges", "It converges", "The test doesn't apply", "It converges to ln(2)"),
                    Q.Num("The sum of 1/n^p is the harmonic series for which p?", "1", "The harmonic series is 1 + 1/2 + 1/3 + ..., the sum of 1/n^1."),
                    Q.Choose("The harmonic series 1 + 1/2 + 1/3 + 1/4 + ...",
                        "Its partial sums grow like ln(n): past 3 after 11 terms, past 10 after about 12,367 terms, and never stop growing.",
                        "diverges, but very slowly", "converges to 2", "converges to e", "converges to ln(2)")),

                S("Comparison tests",
                    new[] { "Comparison tests" },
                    "Direct comparison: if 0 <= a_n <= b_n and the sum of b_n converges, so does the sum of a_n. If a_n >= b_n >= 0 and b_n diverges, so does a_n.\n" +
                    "Limit comparison: if lim a_n/b_n is a positive number, both series do the same thing.\n" +
                    "Compare with a geometric series or a p-series that looks like yours for large n: keep the biggest powers.",
                    "sum of 1/(n^2 + 5): 1/(n^2 + 5) < 1/n^2, and 1/n^2 converges, so it converges too.",
                    P(Q.Choose("Which series is the best comparison for the sum of 1/(n^2 + 5)?",
                            "For large n, 1/(n^2 + 5) behaves like 1/n^2, a convergent p-series, and it's smaller, so it converges.",
                            "The sum of 1/n^2", "The sum of 1/n", "The sum of 1/5", "The sum of n^2")
                        .WithHint("Keep only the biggest power of n in the bottom.")),
                    Q.Choose("Does the sum from n = 1 to inf of 1/(2n + 3) converge?",
                        "lim of (1/(2n + 3))/(1/n) = 1/2 > 0, and the harmonic series diverges, so this diverges too.",
                        "No, by limit comparison with 1/n", "Yes, by comparison with 1/n^2", "Yes, because the terms go to 0", "No, by the nth-term test"),
                    Q.Num("To limit-compare a_n = (3n + 1)/(n^3 + 2) with b_n = 1/n^2, find lim n->inf of a_n/b_n.", "3",
                        "a_n/b_n = (3n^3 + n^2)/(n^3 + 2) -> 3. It's positive and finite, so a_n converges like 1/n^2."),
                    Q.Choose("Does the sum of sin(n)^2/n^2 converge?",
                        "0 <= sin^2(n)/n^2 <= 1/n^2, and the sum of 1/n^2 converges, so by direct comparison it converges.",
                        "Yes, by direct comparison with 1/n^2", "No, because sin(n) doesn't have a limit", "No, by comparison with 1/n", "It can't be decided"),
                    Q.Choose("Does the sum of 2^n/(3^n + 1) converge?",
                        "2^n/(3^n + 1) < (2/3)^n, a convergent geometric series.",
                        "Yes, compare with (2/3)^n", "No, compare with 2^n", "No, the terms don't go to 0", "Only if n is even")),

                S("Alternating series",
                    new[] { "Alternating series test", "Absolute and conditional convergence", "Alternating series error bound" },
                    "Alternating series test: if the terms alternate in sign, shrink in size, and go to 0, the series converges.\n" +
                    "Absolutely convergent: the series of |a_n| converges too. Conditionally convergent: it converges, but only thanks to the cancelling signs.\n" +
                    "Error bound: stopping after n terms of such a series, the error is at most the first term you left out.",
                    "1 - 1/2 + 1/3 - 1/4 + ... converges (to ln 2), but 1 + 1/2 + 1/3 + ... diverges: conditionally convergent. " +
                    "Using 4 terms, the error is at most 1/5.",
                    P(Q.Choose("The sum of (-1)^(n+1)/n is...",
                            "It converges by the alternating series test, but the sum of 1/n diverges, so the convergence is conditional.",
                            "conditionally convergent", "absolutely convergent", "divergent", "convergent to 1")
                        .WithHint("Check the alternating series test, then check the series of absolute values.")),
                    Q.Choose("The sum of (-1)^n/n^2 is...",
                        "The absolute values 1/n^2 form a convergent p-series, so it converges absolutely.",
                        "absolutely convergent", "conditionally convergent", "divergent", "impossible to judge"),
                    Q.Num("The sum from n = 1 to inf of (-1)^(n+1)/n^2 is estimated with its first 4 terms. By the alternating series error bound, the error is at most...", "1/25",
                        "The first term left out is the 5th: 1/5^2 = 1/25."),
                    Q.Num("e^(-1) = 1 - 1 + 1/2 - 1/6 + 1/24 - ... is estimated with its first 3 terms. Bound the error.", "1/6", "The first term left out is 1/3! = 1/6."),
                    Q.Choose("Does the sum of (-1)^n n/(n + 1) converge?",
                        "n/(n + 1) -> 1, so the terms don't go to 0: it diverges by the nth-term test.",
                        "No, the terms don't go to 0", "Yes, by the alternating series test", "Yes, absolutely", "Yes, conditionally")),

                S("The ratio test",
                    new[] { "Ratio test" },
                    "Find L = lim n->inf of |a_(n+1)/a_n|. If L < 1 the series converges absolutely; if L > 1 (or inf) it diverges; if L = 1 the test can't tell.\n" +
                    "It works best with factorials and powers like 3^n, where most of the ratio cancels.",
                    "sum of n/3^n: a_(n+1)/a_n = ((n + 1)/3^(n+1)) * (3^n/n) = (n + 1)/(3n) -> 1/3 < 1. It converges.",
                    P(Q.Num("For the sum of 2^n/n^2, find L = lim n->inf of |a_(n+1)/a_n|.", "2", "(2^(n+1)/(n + 1)^2) * (n^2/2^n) = 2n^2/(n + 1)^2 -> 2. It diverges.")
                        .WithHint("Write a_(n+1)/a_n and cancel the powers of 2 first.")),
                    Q.Num("For the sum of 5^n/n!, find L.", "0", "a_(n+1)/a_n = 5/(n + 1) -> 0 < 1: it converges (to e^5 - 1, starting at n = 1)."),
                    Q.Word("For the sum of n!/2^n, find L. Type a number, or inf if the ratio grows without bound.", AnswerWord.Infinity,
                        "a_(n+1)/a_n = (n + 1)/2, which grows without bound. It diverges."),
                    Q.Choose("The ratio test gives L = 1 for the sum of 1/n^2. This means...",
                        "L = 1 is the inconclusive case. (It converges anyway, as a p-series with p = 2.)",
                        "the ratio test can't tell", "the series diverges", "the series converges to 1", "the series converges absolutely"),
                    Q.Num("For the sum of n/4^n, find L.", "1/4", "((n + 1)/4^(n+1)) * (4^n/n) = (n + 1)/(4n) -> 1/4.")),

                S("Taylor and Maclaurin polynomials",
                    new[] { "Taylor and Maclaurin polynomials intro", "Lagrange error bound" },
                    "A Taylor polynomial copies a function's value and first n derivatives at x = a:\n" +
                    "P_n(x) = f(a) + f'(a)(x - a) + f''(a)/2! (x - a)^2 + ... + f^(n)(a)/n! (x - a)^n. Centred at a = 0 it's a Maclaurin polynomial.\n" +
                    "Lagrange error bound: if |f^(n+1)| <= M between a and x, then |f(x) - P_n(x)| <= M |x - a|^(n+1)/(n + 1)!.",
                    "e^x near 0: every derivative is 1, so P_3(x) = 1 + x + x^2/2 + x^3/6. At x = 1, P_3 = 2.667, close to e = 2.718.",
                    P(Q.Expr("Write the degree-2 Maclaurin polynomial of e^(2x).", "1 + 2x + 2x^2", "f(0) = 1, f'(0) = 2, f''(0) = 4: 1 + 2x + (4/2)x^2.")
                        .WithHint("Find f(0), f'(0) and f''(0), and divide the last by 2!.")),
                    Q.Num("f'''(0) = 12. What is the coefficient of x^3 in the Maclaurin polynomial of f?", "2", "f'''(0)/3! = 12/6 = 2."),
                    Q.Expr("Write the degree-3 Maclaurin polynomial of sin(x).", "x - x^3/6", "sin 0 = 0, cos 0 = 1, -sin 0 = 0, -cos 0 = -1: x - x^3/3!."),
                    Q.Num("Use the degree-2 Maclaurin polynomial of cos(x) to estimate cos(0.2).", "0.98", "1 - x^2/2 = 1 - 0.04/2 = 0.98. (cos 0.2 = 0.9801...)"),
                    Q.Num("|f'''(x)| <= 3 on [0, 1]. Bound the error of the degree-2 Maclaurin polynomial of f at x = 1.", "1/2", "M |x|^3/3! = 3 * 1/6 = 1/2."),
                    Q.Expr("Write the degree-2 Taylor polynomial of ln(x) centred at x = 1.", "(x - 1) - (x - 1)^2/2",
                        "ln 1 = 0, (1/x) = 1 and (-1/x^2) = -1 at x = 1: (x - 1) - (x - 1)^2/2.")),

                S("Power series",
                    new[] { "Power series intro", "Function as a geometric series", "Maclaurin series of e^x, sin(x), and cos(x)", "Representing functions as power series" },
                    "A power series is an infinite polynomial, sum of c_n (x - a)^n. It converges for |x - a| < R, the radius of convergence, which the ratio test finds.\n" +
                    "Geometric: 1/(1 - x) = 1 + x + x^2 + ... for |x| < 1. Substitute, differentiate or integrate it to make more.\n" +
                    "e^x = sum x^n/n!,  sin x = x - x^3/3! + x^5/5! - ...,  cos x = 1 - x^2/2! + x^4/4! - ..., all for every x.",
                    "Swap x for -x^2 in the geometric series: 1/(1 + x^2) = 1 - x^2 + x^4 - ..., for |x| < 1. Integrate it to get arctan x = x - x^3/3 + x^5/5 - ...",
                    P(Q.Num("Find the radius of convergence of the sum of x^n/3^n.", "3", "It's geometric with ratio x/3, so it converges when |x/3| < 1: R = 3.")
                        .WithHint("Use the ratio test, or notice it's a geometric series with ratio x/3.")),
                    Q.Word("Find the radius of convergence of the sum of x^n/n!. Type a number, or inf if it converges for every x.", AnswerWord.Infinity,
                        "Ratio test: |x|/(n + 1) -> 0 < 1 for every x. (It's e^x.)"),
                    Q.Num("1/(1 + x^2) = sum of (-1)^n x^(2n). What is its radius of convergence?", "1", "It's geometric with ratio -x^2: it needs |x^2| < 1, so R = 1."),
                    Q.Num("Find the sum from n = 0 to inf of 1/n!.", "e", "It's the Maclaurin series of e^x at x = 1.")
                        .Verify(() => Sum(n => 1 / Factorial(n), 0, 30)),
                    Q.Num("Find the sum from n = 0 to inf of (-1)^n pi^(2n)/(2n)!.", "-1", "It's the Maclaurin series of cos(x) at x = pi: cos(pi) = -1.")
                        .Verify(() => Sum(n => Math.Pow(-1, n) * Math.Pow(Math.PI, 2 * n) / Factorial(2 * n), 0, 40)),
                    Q.Expr("Write the first three nonzero terms of the Maclaurin series of x e^x.", "x + x^2 + x^3/2", "Multiply e^x = 1 + x + x^2/2 + ... by x.")),
            },
            examPool: new[]
            {
                Q.Num("Find the sum from n = 0 to inf of 4(1/2)^n.", "8", "Geometric with a = 4 and r = 1/2: 4/(1/2) = 8.")
                    .Verify(() => Sum(n => 4 * Math.Pow(0.5, n), 0, 200)),
                Q.Num("Find the sum from n = 1 to inf of (1/n - 1/(n + 2)).", "3/2", "It telescopes, leaving 1 + 1/2 = 3/2.")
                    .Verify(() => Sum(n => 1.0 / n - 1.0 / (n + 2), 1, 2000000)),
                Q.Num("Find the radius of convergence of the sum of (x - 2)^n/5^n.", "5", "Geometric with ratio (x - 2)/5: it needs |x - 2| < 5."),
                Q.Num("For the ratio test on the sum of n^2/4^n, find L.", "1/4", "((n + 1)^2/4^(n+1)) * (4^n/n^2) -> 1/4."),
                Q.Expr("Write the degree-4 Maclaurin polynomial of cos(x).", "1 - x^2/2 + x^4/24", "1 - x^2/2! + x^4/4!."),
                Q.Num("The sum of (-1)^(n+1)/n^3 is estimated by its first 2 terms. Bound the error.", "1/27", "The first term left out is 1/3^3 = 1/27."),
            });
    }
}
