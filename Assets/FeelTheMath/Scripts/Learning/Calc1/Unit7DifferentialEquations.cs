using System;

namespace FeelTheMath.Learning.Calc1
{
    public static partial class Calc1Course
    {
        private static Unit Unit7() => new Unit(7, "Differential equations", "Differential equations",
            "Equations about rates: what they mean, how to see them in a slope field, and how to solve the separable ones.",
            quizAfter: new[] { 1, 3 },
            sections: new[]
            {
                S("Writing and checking differential equations",
                    new[] { "Write differential equations", "Verify solutions to differential equations" },
                    "A differential equation links a function with its derivatives. \"The rate of change of P is proportional to P\" is dP/dt = kP.\n" +
                    "A solution is a function that makes the equation true. To check one, work out its derivative(s) and substitute.",
                    "Does y = e^(3x) solve dy/dx = 3y? dy/dx = 3e^(3x) = 3y. Yes.",
                    P(Q.Choose("The rate of change of a population P is proportional to P. Which equation says that?",
                            "\"Rate of change of P\" is dP/dt, and \"proportional to P\" means k times P.",
                            "dP/dt = kP", "P = kt", "dP/dt = k", "dP/dt = kt")
                        .WithHint("Rate of change means derivative. Proportional to means a constant times.")),
                    Q.Choose("Which function solves dy/dx = 2y?",
                        "y = 5e^(2x) has dy/dx = 10e^(2x) = 2y.",
                        "y = 5e^(2x)", "y = e^x + 2", "y = 2x^2", "y = e^(x/2)"),
                    Q.Expr("y = x^3 + C solves dy/dx = f(x). What is f(x)?", "3x^2", "Differentiate the solution: dy/dx = 3x^2."),
                    Q.Choose("Does y = cos(x) solve y'' + y = 0?",
                        "y'' = -cos x, so y'' + y = -cos x + cos x = 0. Yes.",
                        "Yes", "No, y'' + y = 2cos(x)", "No, y'' + y = -2cos(x)", "Only at x = 0")),

                S("Slope fields",
                    new[] { "Slope fields and equations", "Reasoning using slope fields" },
                    "A slope field draws, at each point (x, y), a short dash with slope dy/dx given by the equation. " +
                    "Solution curves follow the dashes, like leaves floating on a current.\n" +
                    "Read the equation off the field: if the dashes depend only on y, the equation has no x; horizontal dashes mark where dy/dx = 0.",
                    "For dy/dx = x - y, the dash at (2, 2) is flat (slope 0), at (3, 1) it has slope 2, and at (0, 1) slope -1.",
                    P(Q.Choose("In the slope field for dy/dx = x - y, what slope is drawn at the point (2, 2)?",
                            "Plug in: 2 - 2 = 0, a flat dash.", "0", "4", "1", "-1")
                        .WithHint("Substitute x = 2 and y = 2 into the equation.")),
                    Q.Num("What slope is drawn at the point (3, 1) in the slope field for dy/dx = x y^2?", "3", "3 * 1^2 = 3."),
                    Q.Choose("A slope field has flat dashes everywhere along the line y = 2, and the slopes don't change from left to right. Which equation could it be?",
                        "Slopes that depend only on y, and are 0 when y = 2, fit dy/dx = y - 2.",
                        "dy/dx = y - 2", "dy/dx = x - 2", "dy/dx = 2", "dy/dx = xy")),

                S("Separation of variables",
                    new[] { "Separable differential equations: find the error", "Separable differential equations", "Identify separable equations" },
                    "If dy/dx = f(x) g(y), it's separable: move every y to one side and every x to the other, dy/g(y) = f(x) dx, " +
                    "integrate both sides (one + C is enough), then solve for y if you can.",
                    "dy/dx = xy:  dy/y = x dx, so ln|y| = x^2/2 + C, and y = A e^(x^2/2).",
                    P(Q.Choose("Which equation is separable?",
                            "x^2 y is a function of x times a function of y. The others mix x and y with + or inside another function.",
                            "dy/dx = x^2 y", "dy/dx = x + y", "dy/dx = sin(xy)", "dy/dx = x - y^2")
                        .WithHint("Can the right side be written as (stuff with x) times (stuff with y)?")),
                    Q.Choose("Solving dy/dx = y/x, Lee wrote dy/y = dx/x and then ln|y| = ln|x|. What is missing?",
                        "Integrating needs a constant: ln|y| = ln|x| + C, which gives y = kx, a whole family of lines.",
                        "The constant of integration C", "Nothing, it's right", "A minus sign", "The equation isn't separable"),
                    Q.Choose("After separating dy/dx = 3x^2 y^2, what do you integrate?",
                        "Divide by y^2 and multiply by dx: dy/y^2 = 3x^2 dx.",
                        "dy/y^2 = 3x^2 dx", "y^2 dy = 3x^2 dx", "dy = 3x^2 y^2 dx", "dy/3x^2 = y^2 dx")),

                S("Particular solutions",
                    new[] { "Particular solutions to differential equations", "Particular solutions to separable differential equations" },
                    "The general solution has a constant C. An initial condition such as y(0) = 3 picks out one curve: substitute it and solve for C.",
                    "dy/dx = 2x with y(0) = 3: y = x^2 + C and 3 = 0 + C, so y = x^2 + 3.",
                    P(Q.Expr("Solve dy/dx = 2x with y(0) = 3. y = ...", "x^2 + 3",
                            "y = x^2 + C, and y(0) = 3 gives C = 3.")
                        .WithHint("Integrate, then use y(0) = 3 to find C.")),
                    Q.Expr("Solve dy/dx = y with y(0) = 4. y = ...", "4e^x", "y = A e^x, and y(0) = 4 gives A = 4."),
                    Q.Expr("Solve dy/dx = x/y with y(0) = 2, where y > 0. y = ...", "sqrt(x^2 + 4)",
                        "y dy = x dx, so y^2/2 = x^2/2 + C. y(0) = 2 gives y^2 = x^2 + 4."),
                    Q.Num("dy/dx = 6x^2 and y(1) = 5. Find y(2).", "19", "y = 2x^3 + C, and 5 = 2 + C gives C = 3. y(2) = 16 + 3 = 19.")),

                S("Exponential models",
                    new[] { "Differential equations: exponential model equations", "Differential equations: exponential model word problems" },
                    "dy/dt = ky, where the rate is proportional to the amount, has solution y = y0 e^(kt). y0 is the starting amount.\n" +
                    "k > 0 is growth, k < 0 is decay. Doubling time is ln(2)/k; half-life is ln(2)/|k|.",
                    "dP/dt = 0.02P with P(0) = 1000: P(t) = 1000e^(0.02t), and the population doubles every ln(2)/0.02, about 34.7 years.",
                    P(Q.Num("dP/dt = 0.03P and P(0) = 500. Find P(10), rounded to the nearest whole number.", "500e^(0.3)",
                            "P(t) = 500e^(0.03t), so P(10) = 500e^(0.3), about 675.")
                        .WithHint("The solution is P(0) e^(kt).")),
                    Q.Num("A sample decays by dA/dt = -0.1A, with A(0) = 80 g. Find A(5) in grams, to 2 decimal places.", "80e^(-0.5)",
                        "A(t) = 80e^(-0.1t), so A(5) = 80e^(-0.5), about 48.52 g."),
                    Q.Expr("Write the solution of dy/dt = -2y with y(0) = 7. y = ...", "7e^(-2t)", "y = y0 e^(kt) with y0 = 7 and k = -2."),
                    Q.Num("Bacteria double every 3 hours. Find k in dN/dt = kN, to 3 decimal places.", "ln(2)/3",
                        "e^(3k) = 2, so k = ln(2)/3, about 0.231 per hour.")),
            },
            examPool: new[]
            {
                Q.Expr("Solve dy/dx = 3x^2 with y(0) = -1. y = ...", "x^3 - 1", "y = x^3 + C, and y(0) = -1 gives C = -1."),
                Q.Expr("Solve dy/dx = 2y with y(0) = 5. y = ...", "5e^(2x)", "y = A e^(2x), and y(0) = 5 gives A = 5."),
                Q.Num("What slope is drawn at (1, 2) in the slope field for dy/dx = x^2 - y?", "-1", "1 - 2 = -1."),
                Q.Num("dy/dt = 0.05y and y(0) = 200. Find y(20), to 2 decimal places.", "200e", "y = 200e^(0.05t), so y(20) = 200e, about 543.66."),
                Q.Expr("Solve dy/dx = e^x with y(0) = 3. y = ...", "e^x + 2", "y = e^x + C, and y(0) = 1 + C = 3 gives C = 2."),
                Q.Expr("Solve dy/dx = 4y with y(0) = 2. y = ...", "2e^(4x)", "y = A e^(4x), and y(0) = 2 gives A = 2."),
            });
    }
}
