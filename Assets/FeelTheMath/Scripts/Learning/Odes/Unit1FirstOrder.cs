using System;
using static FeelTheMath.Learning.CourseChecks;
using static FeelTheMath.Learning.CourseParts;

namespace FeelTheMath.Learning.Odes
{
    public static partial class OdeCourse
    {
        private static Unit Unit1() => new Unit(1, "First-order equations", "First-order equations",
            "An equation that says how something changes, and four ways to find out what it does.",
            quizAfter: new[] { 1, 3 },
            sections: new[]
            {
                S("Equations for functions",
                    new[] { "What solves it", "Order", "Starting values" },
                    "A differential equation says how a function changes, for example y' = 2y: the slope is always twice the value. Its solution is a function, not a number.\n" +
                    "To check one, put it in and see if both sides agree. The order is the highest derivative in the equation.\n" +
                    "There are many solutions. A starting value like y(0) = 3 picks one.",
                    "y = 3e^(2t): y' = 6e^(2t), and 2y = 6e^(2t), too. Both sides agree, and y(0) = 3.",
                    P(Q.Num("y = e^(kt) solves y' = 5y. What is k?", "5",
                            "y' = k e^(kt), and that must be 5e^(kt).")
                        .WithHint("The derivative of e^(kt) is k e^(kt).")
                        .Verify(() => D(t => Math.Exp(5 * t), 0.3) / Math.Exp(1.5))),
                    Q.Num("y = 4 + C e^(-t), and y(0) = 10. What is C?", "6",
                        "At t = 0 it says 4 + C = 10.")
                        .Verify(() => 10 - 4.0),
                    Q.Num("What is the order of y'' + 3y' = t?", "2",
                        "The highest derivative is the second.")
                        .Verify(() => 2),
                    Q.Num("y = t^3 solves t y' = k y. What is k?", "3",
                        "t * 3t^2 = 3t^3 = 3y.")
                        .Verify(() => 2 * D(t => t * t * t, 2) / 8),
                    Q.Choose("What is the solution of a differential equation?",
                        "The equation is about how y changes with t.",
                        "A function", "A number", "A slope", "A point"),
                    Q.Choose("Why does y' = 2y need a starting value?",
                        "Every C e^(2t) solves it.",
                        "Infinitely many functions solve it, and the start picks one", "Without it, nothing solves it", "To find its order", "To make y positive")),

                S("Slope fields and balance",
                    new[] { "A slope at every point", "Equilibrium", "Stable or unstable" },
                    "y' = f(t, y) gives a slope at every point. Draw a short line at each, and the solutions follow them like leaves on a river.\n" +
                    "If a constant y makes y' = 0, nothing changes there: that is an equilibrium.\n" +
                    "It is stable if nearby solutions come back to it, and unstable if they run away.",
                    "y' = 6 - 2y has the equilibrium y = 3. Above it y' is negative, and below it positive. So everything flows to 3: it is stable.",
                    P(Q.Num("What is the slope of y' = t + 2y at t = 1 and y = 3?", "7",
                            "1 + 6 = 7.")
                        .WithHint("Put t = 1 and y = 3 into the right side.")
                        .Verify(() => 1 + 2 * 3.0)),
                    Q.Num("What is the equilibrium of y' = 10 - 5y?", "2",
                        "10 - 5y = 0.")
                        .Verify(() => Follow((t, y) => 10 - 5 * y, 7, 0, 10)),
                    Q.List("What are the equilibria of y' = y(4 - y)?",
                        "y' = 0 for y = 0 and for y = 4.",
                        "0", "4"),
                    Q.Num("y' = 3(y - 1). What is the slope at y = 5?", "12",
                        "3 * 4 = 12.")
                        .Verify(() => 3 * (5 - 1.0)),
                    Q.Choose("y' = y - 3. What kind of equilibrium is y = 3?",
                        "Above 3 the slope is positive, and below 3 it is negative.",
                        "Unstable, because nearby solutions run away", "Stable, because nearby solutions come back", "It is no equilibrium", "That depends on t"),
                    Q.Choose("In a slope field, all lines at the height y = 2 are flat. What does that mean?",
                        "Start there, and you stay there.",
                        "y = 2 is a constant solution", "No solution ever comes near y = 2", "All solutions cross y = 2", "y grows the fastest there")),

                S("Separating variables",
                    new[] { "y on one side, t on the other", "Integrate both sides", "Find C at once" },
                    "If y' is something with t times something with y, sort them: all y to the left, all t to the right.\n" +
                    "Integrate both sides, and add one constant C.\n" +
                    "Use the starting value right away. Then solve for y.",
                    "y' = 2ty and y(0) = 3: dy/y = 2t dt, so ln y = t^2 + C. The start says C = ln 3, so y = 3e^(t^2).",
                    P(Q.Num("y' = 3t^2 and y(0) = 2. What is y(2)?", "10",
                            "y = t^3 + 2, and 8 + 2 = 10.")
                        .WithHint("Integrate 3t^2, and use y(0) = 2.")
                        .Verify(() => Follow((t, y) => 3 * t * t, 2, 0, 2))),
                    Q.Num("y' = t/y and y(0) = 3. What is y(4)?", "5",
                        "y dy = t dt gives y^2 = t^2 + 9.")
                        .Verify(() => Follow((t, y) => t / y, 3, 0, 4)),
                    Q.Num("y' = y^2 and y(0) = 1. What is y(1/2)?", "2",
                        "-1/y = t - 1, so y = 1/(1 - t).")
                        .Verify(() => Follow((t, y) => y * y, 1, 0, 0.5)),
                    Q.Num("y' = 2ty and y(0) = 5. What is y(1)? Give the exact answer.", "5e",
                        "y = 5e^(t^2).")
                        .Verify(() => Follow((t, y) => 2 * t * y, 5, 0, 1)),
                    Q.Choose("Which equation can be separated?",
                        "Only a product of a t part and a y part can be sorted.",
                        "y' = ty", "y' = t + y", "y' = t - y^2", "y' = 1 + ty"),
                    Q.Choose("You separate y' = 2ty. What is on the left side?",
                        "Divide by y, and move dt to the right.",
                        "dy/y", "y dy", "dy", "2y dy")),

                S("Linear equations",
                    new[] { "y' + p y = q", "The integrating factor", "A part that fades" },
                    "y' + p(t) y = q(t) is linear. Multiply it by m = e^(integral of p dt). Then the left side is exactly the derivative of m * y.\n" +
                    "Integrate, and divide by m.\n" +
                    "For a constant p > 0 the solution has two parts: one fades like e^(-pt), and the other is kept up by the right side.",
                    "y' + 2y = 6: with m = e^(2t) it says (e^(2t) y)' = 6e^(2t). So y = 3 + C e^(-2t), and everything goes to 3.",
                    P(Q.Num("y' + 3y = 12. To which value does y go in the long run?", "4",
                            "In the end y' = 0, so 3y = 12.")
                        .WithHint("In the long run nothing changes anymore: y' = 0.")
                        .Verify(() => Follow((t, y) => 12 - 3 * y, 0, 0, 12))),
                    Q.Num("y' + 2y = 6 and y(0) = 5. The solution is y = 3 + C e^(-2t). What is C?", "2",
                        "3 + C = 5.")
                        .Verify(() => (Follow((t, y) => 6 - 2 * y, 5, 0, 1) - 3) * Math.Exp(2)),
                    Q.Num("The integrating factor of y' + 5y = t is e^(kt). What is k?", "5",
                        "The integral of 5 is 5t.")
                        .Verify(() => Integral(t => 5, 0, 1)),
                    Q.Num("y' + y/t = 4 and y(1) = 2. The integrating factor is t, so (ty)' = 4t. What is y(3)?", "6",
                        "ty = 2t^2 + C with C = 0, so y = 2t.")
                        .Verify(() => Follow((t, y) => 4 - y / t, 2, 1, 3)),
                    Q.Choose("What does the integrating factor do?",
                        "Then you only have to integrate.",
                        "It turns the left side into a single derivative", "It removes y from the equation", "It makes the right side 0", "It turns y into a number"),
                    Q.Choose("Which equation is linear?",
                        "y and y' stand alone, only multiplied by functions of t.",
                        "y' + t^2 y = sin t", "y' + y^2 = t", "y y' = t", "y' = sin y")),

                S("Euler's method",
                    new[] { "Step = slope times h", "Smaller steps", "How computers do it" },
                    "Most equations have no formula as a solution. Then walk: take the slope where you are, follow it for a short time h, and look again. y(next) = y + h * f(t, y).\n" +
                    "Half the step size makes the error about half as large.\n" +
                    "Better methods look at the slope several times per step. Weather and rockets are computed like that.",
                    "y' = y and y(0) = 1 with h = 0.5: 1 + 0.5 = 1.5, then 1.5 + 0.75 = 2.25. The exact y(1) is e = 2.718, so the steps are still too large.",
                    P(Q.Num("y' = 2t, y(1) = 3 and h = 0.5. What is y after one step?", "4",
                            "The slope at t = 1 is 2, and 3 + 0.5 * 2 = 4.")
                        .WithHint("Slope at t = 1, times 0.5, added to 3.")
                        .Verify(() => 3 + 0.5 * (2 * 1))),
                    Q.Num("y' = y, y(0) = 4 and h = 0.25. What is y after one step?", "5",
                        "4 + 0.25 * 4 = 5.")
                        .Verify(() => 4 + 0.25 * 4),
                    Q.Num("y' = y + t, y(0) = 2 and h = 1. What is y after two steps?", "9",
                        "2 + (2 + 0) = 4, then 4 + (4 + 1) = 9.")
                        .Verify(() => { double y = 2; for (int t = 0; t < 2; t++) y += y + t; return y; }),
                    Q.Num("With h = 0.1 the error is 0.08. About how large is it with h = 0.05?", "0.04",
                        "Half the step, about half the error.")
                        .Verify(() => 0.08 / 2),
                    Q.Choose("y' = y, and the solution bends upward. Is the result of Euler's method too small or too large?",
                        "It keeps the slope from the beginning of the step.",
                        "Too small, because the slope grows during each step", "Too large, because the slope falls during each step", "It is exact", "Sometimes this, sometimes that"),
                    Q.Choose("Why use Euler's method at all?",
                        "It always works, as long as you know the slope.",
                        "Most equations can't be solved with a formula", "It is always exact", "It needs no starting value", "It needs no slope")),
            },
            examPool: new[]
            {
                Q.Num("What is the equilibrium of y' = 12 - 4y?", "3",
                    "12 - 4y = 0.")
                    .Verify(() => Follow((t, y) => 12 - 4 * y, 0, 0, 10)),
                Q.Num("y' = 4t^3 and y(0) = 1. What is y(2)?", "17",
                    "y = t^4 + 1.")
                    .Verify(() => Follow((t, y) => 4 * t * t * t, 1, 0, 2)),
                Q.Num("y' + 4y = 20. To which value does y go in the long run?", "5",
                    "In the end 4y = 20.")
                    .Verify(() => Follow((t, y) => 20 - 4 * y, 0, 0, 10)),
                Q.Num("y' = 2y, y(0) = 3 and h = 0.5. What is y after one step of Euler's method?", "6",
                    "3 + 0.5 * 6 = 6.")
                    .Verify(() => 3 + 0.5 * 2 * 3),
                Q.Num("y' = 3t/y and y(0) = 2. What is y(2)?", "4",
                    "y^2 = 3t^2 + 4 = 16.")
                    .Verify(() => Follow((t, y) => 3 * t / y, 2, 0, 2)),
                Q.Num("y = 5 + C e^(-3t), and y(0) = 3. What is C?", "-2",
                    "5 + C = 3.")
                    .Verify(() => 3 - 5.0),
            });
    }
}
