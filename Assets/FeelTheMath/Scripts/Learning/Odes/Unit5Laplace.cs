using System;
using static FeelTheMath.Learning.CourseChecks;
using static FeelTheMath.Learning.CourseParts;

namespace FeelTheMath.Learning.Odes
{
    public static partial class OdeCourse
    {
        private static Unit Unit5() => new Unit(5, "The Laplace transform", "Laplace transform",
            "A machine that turns differential equations into plain algebra, with switches and hammer blows included.",
            quizAfter: new[] { 1, 3 },
            sections: new[]
            {
                S("From t to s",
                    new[] { "The integral", "A small table", "Sums stay sums" },
                    "The Laplace transform turns a function of time f(t) into a function F(s): the integral of e^(-st) f(t) from 0 to infinity.\n" +
                    "Learn a few: 1 becomes 1/s, t becomes 1/s^2, e^(at) becomes 1/(s - a), sin(bt) becomes b/(s^2 + b^2), and cos(bt) becomes s/(s^2 + b^2).\n" +
                    "It is linear: sums stay sums, and numbers in front stay in front.",
                    "f(t) = 3 + 2e^(4t) becomes F(s) = 3/s + 2/(s - 4).",
                    P(Q.Num("F(s) is the transform of f(t) = 1. What is F(4)?", "1/4",
                            "1 becomes 1/s.")
                        .WithHint("The integral of e^(-4t) from 0 to infinity.")
                        .Verify(() => Laplace(t => 1, 4))),
                    Q.Num("F(s) is the transform of e^(3t). What is F(5)?", "1/2",
                        "1/(5 - 3) = 1/2.")
                        .Verify(() => Laplace(t => Math.Exp(3 * t), 5)),
                    Q.Num("F(s) is the transform of sin 2t. What is F(4)?", "1/10",
                        "2/(16 + 4) = 1/10.")
                        .Verify(() => Laplace(t => Math.Sin(2 * t), 4)),
                    Q.Num("F(s) is the transform of 6t. What is F(2)?", "3/2",
                        "6/s^2 = 6/4.")
                        .Verify(() => Laplace(t => 6 * t, 2)),
                    Q.Choose("Which function has the transform 1/(s - 7)?",
                        "e^(at) becomes 1/(s - a).",
                        "e^(7t)", "e^(-7t)", "7t", "sin 7t"),
                    Q.Choose("What do you get when you apply the Laplace transform to a function of t?",
                        "The t is integrated away, and s is left.",
                        "A function of s", "A single number", "Its derivative", "Another function of t")),

                S("Derivatives become algebra",
                    new[] { "y' becomes sY - y(0)", "y'' becomes s^2 Y - s y(0) - y'(0)", "Starting values inside" },
                    "This is why it is useful: differentiating becomes multiplying by s. y' becomes sY - y(0), and y'' becomes s^2 Y - s y(0) - y'(0).\n" +
                    "So a differential equation for y(t) becomes a plain equation for Y(s).\n" +
                    "The starting values are already in it.",
                    "y' + 2y = 0 with y(0) = 5: sY - 5 + 2Y = 0, so Y = 5/(s + 2). That belongs to y = 5e^(-2t).",
                    P(Q.Num("y' + 3y = 0 and y(0) = 8. What is Y(1)?", "2",
                            "sY - 8 + 3Y = 0, so Y = 8/(s + 3), and 8/4 = 2.")
                        .WithHint("Solve sY - 8 + 3Y = 0 for Y, then put in s = 1.")
                        .Verify(() => Laplace(t => 8 * Math.Exp(-3 * t), 1))),
                    Q.Num("y(0) = 7, and y' becomes sY - k. What is k?", "7",
                        "The starting value is taken off.")
                        .Verify(() => 2 * Laplace(t => 7 * Math.Exp(-t), 2) - Laplace(t => -7 * Math.Exp(-t), 2)),
                    Q.Num("y'' + 4y = 0, y(0) = 0 and y'(0) = 6. What is Y(1)?", "6/5",
                        "(s^2 + 4)Y = 6, and 6/5 at s = 1.")
                        .Verify(() => Laplace(t => 3 * Math.Sin(2 * t), 1)),
                    Q.Num("y' - y = 0 and y(0) = 3. What is Y(4)?", "1",
                        "Y = 3/(s - 1), and 3/3 = 1.")
                        .Verify(() => Laplace(t => 3 * Math.Exp(t), 4)),
                    Q.Choose("What does differentiating become under the Laplace transform?",
                        "y' becomes sY - y(0).",
                        "Multiplying by s, minus the starting value", "Dividing by s", "Adding s", "Integrating twice"),
                    Q.Choose("Where do the starting values go when you use the Laplace transform?",
                        "They come in with the rule for y'.",
                        "They are in the equation from the beginning", "You only use them at the very end", "They aren't needed", "They all become 0")),

                S("There and back",
                    new[] { "Solve for Y", "Look it up backward", "Fading waves" },
                    "Three steps: transform the equation, solve it for Y, and look up which y has this transform.\n" +
                    "A constant push like 6 becomes 6/s.\n" +
                    "If you see s + 1 instead of s everywhere, there is a factor e^(-t): b/((s + 1)^2 + b^2) belongs to e^(-t) sin(bt).",
                    "y'' + y = 0 with y(0) = 0 and y'(0) = 2: s^2 Y - 2 + Y = 0, so Y = 2/(s^2 + 1), and y = 2 sin t.",
                    P(Q.Num("Y = 4/(s - 3) belongs to y = 4e^(kt). What is k?", "3",
                            "1/(s - a) belongs to e^(at).")
                        .WithHint("Read the table backward.")
                        .Verify(() => 3)),
                    Q.Num("Y = 5/s + 2/s^2. What is y(3)?", "11",
                        "y = 5 + 2t.")
                        .Verify(() => 5 + 2 * 3.0),
                    Q.Num("Y = 6/(s^2 + 9). What is the amplitude of y(t)?", "2",
                        "6/(s^2 + 9) is 2 times 3/(s^2 + 9), so y = 2 sin 3t.")
                        .Verify(() => 6 / (1 + 9.0) / Laplace(t => Math.Sin(3 * t), 1)),
                    Q.Num("Y = 3/((s + 1)^2 + 9) belongs to y = e^(-t) sin(bt). What is b?", "3",
                        "b^2 = 9.")
                        .Verify(() => Math.Sqrt(3 / Laplace(t => Math.Exp(-t) * Math.Sin(3 * t), 2) - 9)),
                    Q.Choose("Y = 1/(s + 5). What happens to y(t) in the long run?",
                        "y = e^(-5t).",
                        "It goes to 0", "It goes to 5", "It grows without limit", "It swings forever"),
                    Q.Choose("What is the last step of the method?",
                        "You want to know y as a function of time.",
                        "Find the y(t) that belongs to Y(s)", "Differentiate Y(s)", "Put in s = 0", "Choose the starting values")),

                S("Splitting Y",
                    new[] { "Partial fractions", "Cover up", "Poles tell the story" },
                    "Often Y is one large fraction. Split it: (s + 7)/((s + 1)(s + 3)) = A/(s + 1) + B/(s + 3). Each piece is in the table.\n" +
                    "For A, cover up (s + 1) and put in s = -1. For B, cover up (s + 3) and put in s = -3.\n" +
                    "The numbers where Y blows up are called poles. A pole at -3 stands for e^(-3t).",
                    "A = (-1 + 7)/(-1 + 3) = 3 and B = (-3 + 7)/(-3 + 1) = -2. So y = 3e^(-t) - 2e^(-3t).",
                    P(Q.Num("1/(s(s + 2)) = A/s + B/(s + 2). What is A?", "1/2",
                            "Cover up s, and put in 0: 1/2.")
                        .WithHint("Cover up the s below, and put in s = 0.")
                        .Verify(() => { double s = 1e-7; return s * 1 / (s * (s + 2)); })),
                    Q.Num("10/((s - 1)(s + 4)) = A/(s - 1) + B/(s + 4). What is A?", "2",
                        "10/(1 + 4) = 2.")
                        .Verify(() => { double s = 1 + 1e-7; return (s - 1) * 10 / ((s - 1) * (s + 4)); }),
                    Q.Num("(s + 5)/((s + 1)(s + 2)) = A/(s + 1) + B/(s + 2). What is B?", "-3",
                        "(-2 + 5)/(-2 + 1) = -3.")
                        .Verify(() => { double s = -2 + 1e-7; return (s + 2) * (s + 5) / ((s + 1) * (s + 2)); }),
                    Q.Num("Y = 6/(s(s + 3)) belongs to y = 2 - 2e^(-3t). To which value does y go in the long run?", "2",
                        "The second part fades.")
                        .Verify(() => Follow((t, y) => 6 - 3 * y, 0, 0, 10)),
                    Q.Choose("All poles of Y have negative real parts. What does y do in the long run?",
                        "Each pole stands for a part that fades.",
                        "It goes to 0", "It grows without limit", "It swings forever", "It goes to 1"),
                    Q.Choose("Y has only the poles 2i and -2i. What kind of function is y?",
                        "The real part 0 means that nothing fades.",
                        "A wave that doesn't fade", "An exponential that grows", "A straight line", "A constant")),

                S("Switches and hammer blows",
                    new[] { "Step functions", "Starting later", "Impulses" },
                    "The step u(t - c) is 0 before the time c, and 1 after it: a switch. Its transform is e^(-cs)/s.\n" +
                    "In general, starting something c later multiplies its transform by e^(-cs).\n" +
                    "An impulse is a hammer blow: very short, with the total strength 1. At time 0 its transform is just 1.",
                    "A lamp is on from t = 2 to t = 5: f(t) = u(t - 2) - u(t - 5).",
                    P(Q.Num("f(t) = 4u(t - 3). What is f(5)?", "4",
                            "At t = 5 the switch is on.")
                        .WithHint("Is 5 before or after the time 3?")
                        .Verify(() => 4 * (5 >= 3 ? 1 : 0))),
                    Q.Num("f(t) = 2u(t - 1) + 3u(t - 4). What is f(2)?", "2",
                        "Only the first switch is on.")
                        .Verify(() => 2 * (2 >= 1 ? 1 : 0) + 3 * (2 >= 4 ? 1 : 0)),
                    Q.Num("f(t) = u(t - 2) - u(t - 5). What is the integral of f from 0 to 10?", "3",
                        "It is 1 for 3 units of time.")
                        .Verify(() => Integral(t => t >= 2 && t < 5 ? 1 : 0, 0, 10, 10000)),
                    Q.Num("y' is an impulse with the strength 6 at t = 1, and y(0) = 2. What is y(3)?", "8",
                        "The blow makes y jump by 6.")
                        .Verify(() => 2 + Integral(t => t >= 1 && t < 1.01 ? 600 : 0, 0, 3, 30000)),
                    Q.Choose("What does multiplying F(s) by e^(-3s) do to f(t)?",
                        "It is the transform of the same function, delayed.",
                        "It starts 3 later", "It becomes 3 times as large", "It fades 3 times as fast", "It is turned around"),
                    Q.Choose("You hit a bell once with a hammer. What describes the blow best?",
                        "Very short and very strong.",
                        "An impulse", "A step", "A sine wave", "A constant push")),
            },
            examPool: new[]
            {
                Q.Num("F(s) is the transform of e^(-2t). What is F(3)?", "1/5",
                    "1/(3 + 2) = 1/5.")
                    .Verify(() => Laplace(t => Math.Exp(-2 * t), 3)),
                Q.Num("y' + 4y = 0 and y(0) = 10. What is Y(1)?", "2",
                    "Y = 10/(s + 4), and 10/5 = 2.")
                    .Verify(() => Laplace(t => 10 * Math.Exp(-4 * t), 1)),
                Q.Num("F(s) is the transform of cos 3t. What is F(1)?", "1/10",
                    "s/(s^2 + 9) = 1/10.")
                    .Verify(() => Laplace(t => Math.Cos(3 * t), 1)),
                Q.Num("Y = 7/s - 3/s^2. What is y(2)?", "1",
                    "y = 7 - 3t.")
                    .Verify(() => 7 - 3 * 2.0),
                Q.Num("12/((s + 1)(s + 5)) = A/(s + 1) + B/(s + 5). What is A?", "3",
                    "12/(-1 + 5) = 3.")
                    .Verify(() => { double s = -1 + 1e-7; return (s + 1) * 12 / ((s + 1) * (s + 5)); }),
                Q.Num("f(t) = 5u(t - 2) - 5u(t - 6). What is the integral of f from 0 to 10?", "20",
                    "5 for 4 units of time.")
                    .Verify(() => Integral(t => t >= 2 && t < 6 ? 5 : 0, 0, 10, 10000)),
            });
    }
}
