using System;

namespace FeelTheMath.Learning.Calc1
{
    public static partial class Calc1Course
    {
        private static Unit Unit4() => new Unit(4, "Applications of derivatives", "Using derivatives",
            "Rates in the real world: motion, related rates, tangent-line estimates and L'Hopital's rule.",
            quizAfter: new[] { 1, 3 },
            sections: new[]
            {
                S("The derivative in context",
                    new[] { "Interpreting the meaning of the derivative in context", "Rates of change in other applied contexts (non-motion problems)" },
                    "f'(a) is a rate: units of output per unit of input. Read it as \"at input a, the output is changing by about f'(a) per unit\".\n" +
                    "If C(x) is the cost in dollars of making x items, C'(100) = 4 means the 101st item costs about $4 (marginal cost).",
                    "V(t) is litres of water in a tank after t minutes. V'(10) = -3 means that at 10 minutes the tank is losing water at 3 litres per minute.",
                    P(Q.Choose("T(t) is a temperature in degrees C, t minutes after noon. What does T'(5) = 2 mean?",
                            "T' is degrees per minute, measured at the instant t = 5.",
                            "At 12:05 the temperature is rising at 2 degrees C per minute", "At 12:05 the temperature is 2 degrees C",
                            "The temperature rises 2 degrees in the first 5 minutes", "After 2 minutes the temperature is 5 degrees")
                        .WithHint("A derivative is a rate at one instant. What are its units?")),
                    Q.Choose("C(x) is the cost in dollars of making x items, and C'(100) = 4. The best interpretation is...",
                        "C' is dollars per item at x = 100: making one more item, the 101st, costs about $4.",
                        "The 101st item costs about $4 to make", "100 items cost $4", "Making 100 items costs $400", "The cost grows by 4% per item"),
                    Q.Num("P(t) = 200 + 30t - t^2 people are at a fair t hours after it opens. How fast is the crowd changing at t = 5, in people per hour?", "20",
                        "P'(t) = 30 - 2t, so P'(5) = 20 people per hour.")
                        .Verify(() => D(t => 200 + 30 * t - t * t, 5))),

                S("Straight-line motion",
                    new[] { "Interpret motion graphs", "Motion problems (differential calc)" },
                    "For position s(t): velocity v(t) = s'(t) and acceleration a(t) = v'(t) = s''(t).\n" +
                    "v > 0 means moving forward (right); v < 0 means moving back. v = 0 means at rest for an instant.\n" +
                    "Speed is |v|. The object speeds up when v and a have the same sign, and slows down when they differ.",
                    "s(t) = t^2 - 4t: v(t) = 2t - 4 and a(t) = 2. At t = 1, v = -2 and a = 2: moving left and slowing down.",
                    P(Q.Num("s(t) = t^2 - 4t + 1. At what time t is the particle at rest?", "2",
                            "v(t) = 2t - 4 = 0 at t = 2.")
                        .WithHint("At rest means the velocity is 0.")),
                    Q.Choose("At t = 3, v(3) = -2 and a(3) = 4. At that moment the object is...",
                        "v < 0 means moving left (or back). v and a have opposite signs, so it is slowing down.",
                        "moving left and slowing down", "moving left and speeding up", "moving right and speeding up", "moving right and slowing down"),
                    Q.Num("s(t) = t^3 - 3t. Find the acceleration at t = 2.", "12", "v(t) = 3t^2 - 3 and a(t) = 6t, so a(2) = 12.")),

                S("Related rates",
                    new[] { "Analyzing related rates problems: expressions", "Analyzing related rates problems: equations", "Differentiate related functions",
                            "Related rates intro", "Related rates (multiple rates)", "Related rates (Pythagorean theorem)", "Related rates (advanced)" },
                    "When quantities are linked by an equation and they change over time, differentiate the whole equation with respect to t " +
                    "(every variable picks up its own rate by the chain rule). Then plug in the values at the moment asked about and solve for the unknown rate. " +
                    "Plug in numbers only after differentiating.",
                    "A circle's area is A = pi r^2, so dA/dt = 2 pi r dr/dt. If r = 3 cm and dr/dt = 2 cm/s, then dA/dt = 12 pi cm^2/s.",
                    P(Q.Num("A square's side grows at 3 cm/s. How fast is its area growing when the side is 5 cm, in cm^2/s?", "30",
                            "A = s^2, so dA/dt = 2s ds/dt = 2 * 5 * 3 = 30.")
                        .WithHint("Write A in terms of s, then differentiate with respect to t.")),
                    Q.Num("A 10 m ladder leans on a wall. Its foot slides away from the wall at 1 m/s. When the foot is 6 m from the wall, find dy/dt, the rate the top's height changes (m/s).", "-3/4",
                        "x^2 + y^2 = 100 gives 2x dx/dt + 2y dy/dt = 0. With x = 6, y = 8, dx/dt = 1: 12 + 16 dy/dt = 0, so dy/dt = -3/4."),
                    Q.Num("A sphere's radius grows at 0.5 cm/s. How fast is its volume growing when r = 2 cm? (V = (4/3) pi r^3)", "8pi",
                        "dV/dt = 4 pi r^2 dr/dt = 4 pi * 4 * 0.5 = 8 pi cm^3/s.")),

                S("Approximating with a tangent line",
                    new[] { "Approximation with local linearity" },
                    "Near x = a a smooth curve looks like its tangent line, so f(x) is about f(a) + f'(a)(x - a). This is the linear approximation.\n" +
                    "If the graph is concave up there, the tangent sits below it and the estimate is too small; if it's concave down, the estimate is too big.",
                    "sqrt(4.1): use f(x) = sqrt(x) at a = 4. f(4) = 2 and f'(4) = 1/4, so sqrt(4.1) is about 2 + (1/4)(0.1) = 2.025. (True value 2.0248.)",
                    P(Q.Num("Use the tangent line at x = 9 to estimate sqrt(9.2).", "3 + 0.2/6",
                            "f(9) = 3 and f'(9) = 1/(2*3) = 1/6, so sqrt(9.2) is about 3 + 0.2/6, which is about 3.033.")
                        .WithHint("Use f(9) and f'(9) for f(x) = sqrt(x).")),
                    Q.Num("f(2) = 7 and f'(2) = -3. Estimate f(2.1) with the tangent line.", "6.7", "7 + (-3)(0.1) = 6.7."),
                    Q.Choose("f''(x) > 0 near x = a. A tangent-line estimate of f(x) near a is...",
                        "f'' > 0 means concave up, so the tangent line lies below the curve and the estimate is too small.",
                        "an underestimate", "an overestimate", "exactly right", "impossible to judge")),

                S("L'Hopital's rule",
                    new[] { "L'Hopital's rule: 0/0", "L'Hopital's rule: inf/inf", "L'Hopital's rule (composite exponential functions)" },
                    "If a limit of f(x)/g(x) gives 0/0 or inf/inf, then lim f/g = lim f'/g' (when that second limit exists). " +
                    "Differentiate the top and the bottom separately; this is not the quotient rule. Check the form first: the rule only applies to 0/0 and inf/inf.",
                    "lim x->0 (e^x - 1)/x is 0/0, so it equals lim x->0 e^x/1 = 1.",
                    P(Q.Num("lim x->0 (e^(2x) - 1)/x", "2", "0/0, so L'Hopital: lim 2e^(2x)/1 = 2.")
                        .WithHint("Check the form, then differentiate the top and bottom separately.")
                        .Verify(() => Lim(x => (Math.Exp(2 * x) - 1) / x, 0))),
                    Q.Num("lim x->inf x^2/e^x", "0", "inf/inf twice: 2x/e^x, then 2/e^x, which heads to 0.")
                        .Verify(() => 50.0 * 50 / Math.Exp(50)),
                    Q.Num("lim x->0 (1 - cos(x))/x^2", "1/2", "0/0: sin x/(2x), still 0/0: cos x/2, which heads to 1/2.")
                        .Verify(() => (1 - Math.Cos(1e-4)) / 1e-8),
                    Q.Choose("Can you use L'Hopital's rule on lim x->0 (x + 2)/(x + 1)?",
                        "Substitution gives 2/1 = 2, which is not 0/0 or inf/inf. The limit is just 2. L'Hopital would wrongly give 1.",
                        "No: substitution gives 2/1, which isn't an indeterminate form", "Yes, and the limit is 1", "Yes, and the limit is 0", "No: L'Hopital never applies at x = 0")),
            },
            examPool: new[]
            {
                Q.List("s(t) = 2t^3 - 9t^2 + 12t. At what times t > 0 is the velocity 0? (separate with commas)",
                    "v(t) = 6t^2 - 18t + 12 = 6(t - 1)(t - 2), so t = 1 and t = 2.", "1", "2"),
                Q.Num("A cube's edge grows at 2 cm/s. How fast is its volume growing when the edge is 3 cm, in cm^3/s?", "54",
                    "V = x^3, so dV/dt = 3x^2 dx/dt = 3 * 9 * 2 = 54."),
                Q.Num("Estimate (2.01)^3 with the tangent line at x = 2.", "8.12", "f(2) = 8 and f'(2) = 12, so 8 + 12(0.01) = 8.12."),
                Q.Num("lim x->0 sin(x)/(e^x - 1)", "1", "0/0, so L'Hopital: cos x/e^x heads to 1.")
                    .Verify(() => Lim(x => Math.Sin(x) / (Math.Exp(x) - 1), 0)),
                Q.Num("lim x->inf ln(x)/x", "0", "inf/inf, so L'Hopital: (1/x)/1 heads to 0.")
                    .Verify(() => LimInf(x => Math.Log(x) / x)),
                Q.Num("A circle's radius grows at 4 m/s. How fast is its area growing when r = 5 m, in m^2/s?", "40pi",
                    "dA/dt = 2 pi r dr/dt = 2 pi * 5 * 4 = 40 pi."),
            });
    }
}
