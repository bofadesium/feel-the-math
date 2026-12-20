using System;

namespace FeelTheMath.Learning.Calc2
{
    public static partial class Calc2Course
    {
        private static Unit Unit5() => new Unit(5, "Parametric equations, polar coordinates, and vector-valued functions", "Parametric & polar",
            "Curves that aren't graphs of y = f(x): a thrown ball's path in time, vectors for position and velocity, and curves drawn by angle in polar coordinates.",
            quizAfter: new[] { 2, 4 },
            sections: new[]
            {
                S("Parametric equations and dy/dx",
                    new[] { "Parametric equations intro" },
                    "A parametric curve gives x and y each as a function of time t. A thrown ball: x = v cos(a) t, y = v sin(a) t - 4.9t^2.\n" +
                    "The slope of the path is dy/dx = (dy/dt)/(dx/dt): how fast y changes over how fast x changes.\n" +
                    "The path is level where dy/dt = 0 (the top of a throw) and vertical where dx/dt = 0.",
                    "x = t^2, y = t^3: dy/dx = 3t^2/(2t) = 3t/2. At t = 2 the path climbs with slope 3.",
                    P(Q.Expr("x = t^2 + 1 and y = t^3. Find dy/dx in terms of t.", "3t/2", "dy/dt = 3t^2 and dx/dt = 2t, so dy/dx = 3t^2/(2t) = 3t/2.")
                        .WithHint("Differentiate x and y with respect to t, then divide dy/dt by dx/dt.")),
                    Q.Num("x = 2t + 1 and y = t^2. Find dy/dx at t = 3.", "3", "dy/dx = 2t/2 = t, which is 3 at t = 3."),
                    Q.Expr("x = cos(t) and y = sin(t). Find dy/dx in terms of t.", "-cos(t)/sin(t)", "dy/dt = cos t, dx/dt = -sin t: dy/dx = -cos(t)/sin(t) = -cot(t)."),
                    Q.Choose("What does x = 3cos(t), y = 3sin(t), 0 <= t <= 2pi trace?",
                        "x^2 + y^2 = 9(cos^2 t + sin^2 t) = 9: a circle of radius 3 around the origin.",
                        "A circle of radius 3", "A line through the origin", "A parabola", "An ellipse twice as wide as it is tall"),
                    Q.Num("A ball is thrown along x = 10t, y = 10t - 5t^2 (metres, seconds). At what time t > 0 does it land?", "2", "y = 5t(2 - t) = 0 at t = 0 and t = 2."),
                    Q.Num("A ball follows x = 10t, y = 10t - 5t^2. At what time is it highest?", "1", "The top is where dy/dt = 10 - 10t = 0: t = 1.")),

                S("Second derivatives of parametric equations",
                    new[] { "Second derivatives of parametric equations" },
                    "d^2y/dx^2 is the rate of change of the slope with respect to x, not t. So differentiate dy/dx in t, then divide by dx/dt again:\n" +
                    "d^2y/dx^2 = (d/dt of dy/dx) / (dx/dt).\n" +
                    "Its sign tells concavity: positive means the path bends upward.",
                    "x = t^2, y = t^3: dy/dx = 3t/2, whose t-derivative is 3/2. Divide by dx/dt = 2t: d^2y/dx^2 = 3/(4t).",
                    P(Q.Expr("x = 2t and y = t^3. Find d^2y/dx^2 in terms of t.", "3t/2",
                            "dy/dx = 3t^2/2. Its t-derivative is 3t; divide by dx/dt = 2: d^2y/dx^2 = 3t/2.")
                        .WithHint("First find dy/dx. Differentiate that in t, then divide by dx/dt.")),
                    Q.Num("x = t^2 and y = t^4, t > 0. Find d^2y/dx^2.", "2", "dy/dx = 4t^3/(2t) = 2t^2. d/dt gives 4t; divided by 2t that's 2. (Indeed y = x^2.)"),
                    Q.Num("x = 2t and y = t^2 + t. Find d^2y/dx^2.", "1/2", "dy/dx = (2t + 1)/2; its t-derivative is 1, and 1/(dx/dt) = 1/2."),
                    Q.Expr("x = e^t and y = t. Find d^2y/dx^2 in terms of t.", "-e^(-2t)", "dy/dx = 1/e^t = e^(-t). d/dt gives -e^(-t); divide by e^t: -e^(-2t)."),
                    Q.Choose("At a point of a parametric curve, d^2y/dx^2 > 0. There the curve is...",
                        "A positive second derivative means the slope is increasing as x increases: concave up.",
                        "concave up", "concave down", "at a maximum", "vertical")),

                S("Arc length of parametric curves",
                    new[] { "Arc length: parametric curves" },
                    "In time dt the point moves dx across and dy up, a distance sqrt(dx^2 + dy^2). So the length is\n" +
                    "L = integral from t = a to b of sqrt((dx/dt)^2 + (dy/dt)^2) dt, the integral of the speed.",
                    "x = 3t, y = 4t, 0 <= t <= 2: speed sqrt(9 + 16) = 5, so L = 5 * 2 = 10.",
                    P(Q.Num("x = 5t and y = 12t for 0 <= t <= 1. Find the arc length.", "13", "Speed sqrt(25 + 144) = 13, for 1 second: 13.")
                        .WithHint("Find dx/dt and dy/dt, then the speed sqrt((dx/dt)^2 + (dy/dt)^2).")),
                    Q.Num("x = 2cos(t) and y = 2sin(t) for 0 <= t <= pi. Find the arc length.", "2pi", "Speed sqrt(4sin^2 t + 4cos^2 t) = 2, for pi seconds: half of a circle of radius 2.")
                        .Verify(() => Int(t => Math.Sqrt(4 * Math.Sin(t) * Math.Sin(t) + 4 * Math.Cos(t) * Math.Cos(t)), 0, Math.PI)),
                    Q.Num("x = t^2 and y = (2/3)t^3 for 0 <= t <= 1. Find the arc length.", "(2/3)(2sqrt(2) - 1)",
                        "Speed sqrt(4t^2 + 4t^4) = 2t sqrt(1 + t^2), which integrates to (2/3)(1 + t^2)^(3/2): (2/3)(2sqrt(2) - 1).")
                        .Verify(() => Int(t => Math.Sqrt(4 * t * t + 4 * Math.Pow(t, 4)), 0, 1)),
                    Q.Num("x = e^t cos(t) and y = e^t sin(t) for 0 <= t <= 1. Find the arc length.", "sqrt(2)(e - 1)",
                        "(dx/dt)^2 + (dy/dt)^2 simplifies to 2e^(2t), so the speed is sqrt(2) e^t.")
                        .Verify(() => Int(t =>
                        {
                            double dx = Math.Exp(t) * (Math.Cos(t) - Math.Sin(t)), dy = Math.Exp(t) * (Math.Sin(t) + Math.Cos(t));
                            return Math.Sqrt(dx * dx + dy * dy);
                        }, 0, 1))),

                S("Vector-valued functions and planar motion",
                    new[] { "Vector-valued functions", "Planar motion" },
                    "A position vector r(t) = <x(t), y(t)> points from the origin to the moving object.\n" +
                    "Velocity v(t) = r'(t) = <x'(t), y'(t)>; speed is its length |v| = sqrt(x'^2 + y'^2); acceleration a(t) = v'(t).\n" +
                    "Going back: integrate each component of v and add the starting position.",
                    "r(t) = <3t, 4t^2>: v = <3, 8t>, so at t = 1 the speed is sqrt(9 + 64) = sqrt(73), and a = <0, 8>.",
                    P(Q.Num("r(t) = <t^2, t^3>. Find the speed at t = 1.", "sqrt(13)", "v = <2t, 3t^2> = <2, 3> at t = 1, with length sqrt(4 + 9).")
                        .WithHint("Differentiate each component to get v, then take its length.")),
                    Q.Num("r(t) = <3t, 4t^2>. Find the speed at t = 1.", "sqrt(73)", "v = <3, 8t> = <3, 8>, length sqrt(73)."),
                    Q.Choose("An object moves along r(t) = <cos(t), sin(t)>. Its acceleration vector points...",
                        "a = <-cos t, -sin t> = -r: always toward the centre of the circle.",
                        "toward the origin", "away from the origin", "along the direction of motion", "straight down"),
                    Q.Num("A particle's velocity is v(t) = <2t, 1> and it starts at (0, 0). What is its x-coordinate at t = 3?", "9", "x(3) = 0 + integral from 0 to 3 of 2t dt = 9.")
                        .Verify(() => Int(t => 2 * t, 0, 3)),
                    Q.Num("r(t) = <t^2, 2t>. Find the slope dy/dx of the path at t = 2.", "1/2", "dy/dx = y'/x' = 2/(2t) = 1/2 at t = 2.")),

                S("Polar functions",
                    new[] { "Polar functions" },
                    "A polar point (r, theta) is r units out from the origin at angle theta. To convert: x = r cos(theta), y = r sin(theta), r^2 = x^2 + y^2.\n" +
                    "A polar curve r = f(theta) is drawn by sweeping the angle. Its slope is dy/dx = (dy/dtheta)/(dx/dtheta), with " +
                    "x = f(theta)cos(theta) and y = f(theta)sin(theta).",
                    "r = 2cos(theta): multiply by r to get x^2 + y^2 = 2x, a circle of radius 1 centred at (1, 0).",
                    P(Q.Num("The polar point (r, theta) = (4, pi/3). What is its x-coordinate?", "2", "x = 4cos(pi/3) = 4 * 1/2 = 2.")
                        .WithHint("x = r cos(theta).")),
                    Q.Num("The polar point (r, theta) = (6, pi/6). What is its y-coordinate?", "3", "y = 6sin(pi/6) = 3."),
                    Q.Choose("What curve is r = 2cos(theta)?",
                        "r^2 = 2r cos(theta) means x^2 + y^2 = 2x, or (x - 1)^2 + y^2 = 1.",
                        "A circle of radius 1 centred at (1, 0)", "A circle of radius 2 centred at the origin", "A vertical line", "A cardioid"),
                    Q.Num("Find the slope dy/dx of the polar curve r = theta at theta = pi/2.", "-2/pi",
                        "x = theta cos(theta), y = theta sin(theta). At pi/2: dy/dtheta = sin + theta cos = 1 and dx/dtheta = cos - theta sin = -pi/2. Slope 1/(-pi/2).")
                        .Verify(() =>
                        {
                            double t = Math.PI / 2, h = 1e-5;
                            double dy = ((t + h) * Math.Sin(t + h) - (t - h) * Math.Sin(t - h)) / (2 * h);
                            double dx = ((t + h) * Math.Cos(t + h) - (t - h) * Math.Cos(t - h)) / (2 * h);
                            return dy / dx;
                        }),
                    Q.Num("The point (0, 5) is written in polar form with r = 5. What is theta, between 0 and 2pi?", "pi/2", "(0, 5) is straight up the y-axis: theta = pi/2.")),

                S("Area of polar regions",
                    new[] { "Area: polar regions (single curve)", "Area: polar regions (two curves)" },
                    "Polar regions are cut into thin pie slices, not strips. A slice of angle d(theta) and radius r has area (1/2) r^2 d(theta).\n" +
                    "A = (1/2) * integral of r^2 d(theta) over the angles that trace the region once.\n" +
                    "Between two curves: (1/2) * integral of (R^2 - r^2) d(theta), outer minus inner.",
                    "The circle r = 3: (1/2) * integral from 0 to 2pi of 9 d(theta) = 9pi, as expected for radius 3.",
                    P(Q.Num("Find the area enclosed by the cardioid r = 1 + cos(theta).", "3pi/2",
                            "(1/2) * integral from 0 to 2pi of (1 + 2cos(theta) + cos^2(theta)) d(theta) = (1/2)(2pi + 0 + pi) = 3pi/2.")
                        .WithHint("Square r, integrate from 0 to 2pi, and halve. cos^2 averages 1/2 over a full turn.")
                        .Verify(() => 0.5 * Int(t => (1 + Math.Cos(t)) * (1 + Math.Cos(t)), 0, 2 * Math.PI))),
                    Q.Num("Find the area of one petal of r = sin(2theta), traced for 0 <= theta <= pi/2.", "pi/8", "(1/2) * integral from 0 to pi/2 of sin^2(2theta) d(theta) = (1/2)(pi/4) = pi/8.")
                        .Verify(() => 0.5 * Int(t => Math.Sin(2 * t) * Math.Sin(2 * t), 0, Math.PI / 2)),
                    Q.Num("Find the area inside r = 2 and outside r = 1.", "3pi", "(1/2) * integral from 0 to 2pi of (4 - 1) d(theta) = 3pi. (A ring: 4pi - pi.)"),
                    Q.Num("Find the area swept out by r = theta for 0 <= theta <= pi.", "pi^3/6", "(1/2) * integral from 0 to pi of theta^2 d(theta) = pi^3/6.")
                        .Verify(() => 0.5 * Int(t => t * t, 0, Math.PI))),

                S("Arc length of polar curves",
                    new[] { "Arc length: polar curves" },
                    "Treat theta as the parameter, with x = r cos(theta) and y = r sin(theta). The speed simplifies to\n" +
                    "L = integral of sqrt(r^2 + (dr/dtheta)^2) d(theta).",
                    "r = 5 (a circle) from 0 to pi: sqrt(25 + 0) = 5, so L = 5pi, half the circumference.",
                    P(Q.Num("Find the length of r = 3 from theta = 0 to theta = 2pi.", "6pi", "sqrt(9 + 0) = 3 over 2pi: the circumference of a circle of radius 3.")
                        .WithHint("dr/dtheta = 0, so the integrand is just r.")),
                    Q.Num("Find the length of the cardioid r = 1 + cos(theta), 0 <= theta <= 2pi.", "8",
                        "r^2 + r'^2 = 2 + 2cos(theta) = 4cos^2(theta/2), so L = integral of 2|cos(theta/2)| = 8.")
                        .Verify(() => Int(t => Math.Sqrt((1 + Math.Cos(t)) * (1 + Math.Cos(t)) + Math.Sin(t) * Math.Sin(t)), 0, 2 * Math.PI)),
                    Q.Num("Find the length of r = e^theta from theta = 0 to theta = 1.", "sqrt(2)(e - 1)", "r = r' = e^theta: integral of sqrt(2) e^theta = sqrt(2)(e - 1).")
                        .Verify(() => Int(t => Math.Sqrt(2 * Math.Exp(2 * t)), 0, 1)),
                    Q.Choose("Which integral gives the length of r = 2sin(theta) for 0 <= theta <= pi?",
                        "r = 2sin(theta) and dr/dtheta = 2cos(theta), so the integrand is sqrt(4sin^2 + 4cos^2) = 2. The length is 2pi.",
                        "integral from 0 to pi of sqrt(4sin(theta)^2 + 4cos(theta)^2) d(theta)", "integral from 0 to pi of 2sin(theta) d(theta)",
                        "integral from 0 to pi of (1/2)(2sin(theta))^2 d(theta)", "integral from 0 to pi of sqrt(1 + 4cos(theta)^2) d(theta)")),
            },
            examPool: new[]
            {
                Q.Num("x = t^2 + 1 and y = 2t^3. Find dy/dx at t = 2.", "6", "dy/dx = 6t^2/(2t) = 3t, which is 6 at t = 2."),
                Q.Num("x = 6t and y = 8t for 0 <= t <= 1. Find the arc length.", "10", "Speed sqrt(36 + 64) = 10 for 1 second."),
                Q.Num("r(t) = <2t, t^2>. Find the speed at t = 2.", "2sqrt(5)", "v = <2, 2t> = <2, 4>, length sqrt(20) = 2sqrt(5)."),
                Q.Num("Find the area enclosed by r = 4sin(theta), 0 <= theta <= pi.", "4pi", "(1/2) * integral of 16sin^2(theta) from 0 to pi = 4pi: a circle of radius 2.")
                    .Verify(() => 0.5 * Int(t => 16 * Math.Sin(t) * Math.Sin(t), 0, Math.PI)),
                Q.Num("The polar point (r, theta) = (10, pi/6). What is its y-coordinate?", "5", "y = 10sin(pi/6) = 5."),
                Q.Expr("x = t^3 and y = t^2. Find dy/dx in terms of t.", "2/(3t)", "dy/dx = 2t/(3t^2) = 2/(3t)."),
            });
    }
}
