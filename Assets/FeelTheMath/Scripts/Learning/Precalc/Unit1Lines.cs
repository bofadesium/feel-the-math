using System;

namespace FeelTheMath.Learning.Precalc
{
    public static partial class PrecalcCourse
    {
        private static Unit Unit1() => new Unit(1, "Lines and rate of change", "Lines and rate of change",
            "Slope as steepness you can feel, the equation of a line, rates with units, and the average rate of change of a curve, ending where Calculus 1 begins: the slope at a single point.",
            quizAfter: new[] { 2, 5 },
            sections: new[]
            {
                S("Slope: rise over run",
                    new[] { "Slope from a graph", "Slope from two points", "Horizontal and vertical lines" },
                    "Slope measures steepness: how far a line goes up (rise) for each step to the right (run).\n" +
                    "m = rise / run = (y2 - y1) / (x2 - x1).\n" +
                    "Positive slope goes uphill left to right, negative goes downhill, 0 is flat. A vertical line has run 0, so its slope is undefined.",
                    "Through (1, 2) and (4, 8): rise = 8 - 2 = 6, run = 4 - 1 = 3, so m = 6/3 = 2. Every step right, the line climbs 2.",
                    P(Q.Num("Find the slope of the line through (2, 1) and (6, 9).", "2",
                            "rise = 9 - 1 = 8, run = 6 - 2 = 4, so m = 8/4 = 2.")
                        .WithHint("rise = 9 - 1 and run = 6 - 2. Slope is rise divided by run.")
                        .Verify(() => (9 - 1) / (6 - 2.0))),
                    Q.Num("Find the slope of the line through (-1, 4) and (3, 2).", "-1/2",
                        "rise = 2 - 4 = -2, run = 3 - (-1) = 4, so m = -2/4 = -1/2. It goes down 1 for every 2 steps right.")
                        .Verify(() => (2 - 4) / (3 - (-1.0))),
                    Q.Num("Find the slope of the line through (0, 5) and (4, 5).", "0",
                        "rise = 5 - 5 = 0, so m = 0/4 = 0. Same height everywhere: a flat line.")
                        .Verify(() => (5 - 5) / (4 - 0.0)),
                    Q.Choose("A line goes down as you move to the right. Its slope is...",
                        "Going down while moving right means a negative rise for a positive run, so the slope is negative.",
                        "negative", "positive", "zero", "undefined"),
                    Q.Choose("What is the slope of the vertical line x = 3?",
                        "Any two points on it have the same x, so the run is 0, and you can't divide by 0. The slope is undefined.",
                        "Undefined: the run is 0", "0", "3", "1")),

                S("The equation y = mx + b",
                    new[] { "Reading slope and intercept", "Writing y = mx + b", "Evaluating a line" },
                    "Every non-vertical line can be written y = mx + b.\n" +
                    "m is the slope. b is the y-intercept: where the line crosses the y-axis, at the point (0, b).\n" +
                    "Changing b slides the line up or down without tilting it. Changing m tilts it around the point (0, b).",
                    "y = 3x - 2 crosses the y-axis at (0, -2) and climbs 3 for every step right. At x = 2, y = 3*2 - 2 = 4.",
                    P(Q.Expr("Write the equation of the line with slope 3 and y-intercept -1. y = ?", "3x - 1",
                            "y = mx + b with m = 3 and b = -1 gives y = 3x - 1.")
                        .WithHint("Put m = 3 and b = -1 into y = mx + b.")
                        .Verify(x => 3 * x - 1)),
                    Q.Choose("In y = -2x + 5, what does the 5 tell you?",
                        "b = 5 is the y-intercept: at x = 0, y = 5. The slope is the -2.",
                        "The line crosses the y-axis at (0, 5)", "The slope is 5", "The line crosses the x-axis at x = 5", "y goes up 5 for each step right"),
                    Q.Num("For the line y = 4x - 7, find y when x = 3.", "5",
                        "y = 4*3 - 7 = 12 - 7 = 5.")
                        .Verify(() => 4 * 3 - 7.0),
                    Q.Num("What is the slope of the line 2y = 6x + 4?", "3",
                        "Divide everything by 2 to get y = 3x + 2. Now it's in y = mx + b form, so m = 3.")
                        .Verify(() => 6 / 2.0),
                    Q.Expr("A line has slope -1/2 and crosses the y-axis at 4. y = ?", "4 - x/2",
                        "y = mx + b with m = -1/2 and b = 4: y = -x/2 + 4.")
                        .Verify(x => 4 - x / 2)),

                S("The line through two points",
                    new[] { "Point-slope form", "Line through two points", "Parallel and perpendicular lines" },
                    "Point-slope form: y - y1 = m(x - x1) is the line with slope m through (x1, y1).\n" +
                    "For a line through two points, find m from the two points first, then use either point.\n" +
                    "Parallel lines have the same slope. Perpendicular lines have slopes that multiply to -1 (flip the fraction and change the sign).",
                    "Through (1, 3) and (3, 7): m = (7 - 3)/(3 - 1) = 2. Then y - 3 = 2(x - 1), so y = 2x + 1. Check: at x = 3, y = 7.",
                    P(Q.Expr("Find the line through (2, 5) and (4, 11). y = ?", "3x - 1",
                            "m = (11 - 5)/(4 - 2) = 3. Then y - 5 = 3(x - 2), so y = 3x - 6 + 5 = 3x - 1.")
                        .WithHint("Slope first: (11 - 5)/(4 - 2). Then use y - 5 = m(x - 2).")
                        .Verify(x => 3 * x - 1)),
                    Q.Expr("Find the line through (0, -2) with slope 4. y = ?", "4x - 2",
                        "(0, -2) is the y-intercept, so b = -2 and y = 4x - 2.")
                        .Verify(x => 4 * x - 2),
                    Q.Expr("Find the line through (-1, 6) and (2, 0). y = ?", "-2x + 4",
                        "m = (0 - 6)/(2 - (-1)) = -6/3 = -2. Then y - 0 = -2(x - 2), so y = -2x + 4.")
                        .Verify(x => -2 * x + 4),
                    Q.Choose("Which line is parallel to y = 3x + 1?",
                        "Parallel lines have the same slope, 3. Only the intercept changes.",
                        "y = 3x - 4", "y = -3x + 1", "y = (1/3)x + 1", "y = x + 3"),
                    Q.Num("A line is perpendicular to y = 2x + 5. What is its slope?", "-1/2",
                        "Flip 2 to 1/2 and change the sign: -1/2. Check: 2 * (-1/2) = -1.")
                        .Verify(() => -1 / 2.0)),

                S("Rate of change with units",
                    new[] { "Slope as a rate", "Units of a rate", "Reading a linear model" },
                    "Slope is a rate: change in output per change in input. Its units are output units per input unit.\n" +
                    "The slope of a distance-time graph is speed (metres per second). The slope of a cost-hours graph is dollars per hour.\n" +
                    "A constant rate makes a straight line. In y = mx + b, b is the starting amount.",
                    "A taxi charges $3 plus $2 per mile: C = 2m + 3. The slope 2 is dollars per mile; the 3 is the fee before you move.",
                    P(Q.Num("A tank holds 50 L and drains at a steady rate. After 4 minutes it holds 38 L. What is the rate of change, in L per minute?", "-3",
                            "(38 - 50) L / 4 min = -12/4 = -3 L per minute. Negative because the water is going down.")
                        .WithHint("Change in litres divided by change in minutes. Draining means the answer is negative.")
                        .Verify(() => (38 - 50) / 4.0)),
                    Q.Num("You walk 6 m away from the board in 4 s at a steady pace. What is your speed in m/s?", "3/2",
                        "6 m / 4 s = 1.5 m/s. That is the slope of your distance-time graph.")
                        .Verify(() => 6 / 4.0),
                    Q.Choose("A phone plan costs C = 15n + 20 dollars for n months. What does the 15 mean?",
                        "15 is the slope: each extra month adds $15. The 20 is the starting fee.",
                        "Each month adds $15", "The plan starts at $15", "You pay $15 in total", "It costs $20 per month"),
                    Q.Num("A candle is 20 cm tall and burns down 2.5 cm per hour. How tall is it after 6 hours, in cm?", "5",
                        "h = 20 - 2.5t, so at t = 6, h = 20 - 15 = 5 cm.")
                        .Verify(() => 20 - 2.5 * 6),
                    Q.Choose("A distance-time graph is a horizontal line. What is happening?",
                        "A flat graph has slope 0: distance isn't changing, so the speed is 0.",
                        "Standing still: speed 0", "Moving at a constant speed", "Speeding up", "Moving backward")),

                S("Average rate of change of a curve",
                    new[] { "Average rate of change", "Secant lines", "Average velocity" },
                    "A curve's steepness changes from place to place, so we measure it over an interval.\n" +
                    "The average rate of change of f from x = a to x = b is (f(b) - f(a)) / (b - a).\n" +
                    "It is the slope of the secant line: the straight line through (a, f(a)) and (b, f(b)).",
                    "f(x) = x^2 from x = 1 to x = 3: (9 - 1)/(3 - 1) = 8/2 = 4. On average, f climbs 4 for each step right.",
                    P(Q.Num("f(x) = x^2 + 1. Find the average rate of change from x = 0 to x = 2.", "2",
                            "f(2) = 5 and f(0) = 1, so (5 - 1)/(2 - 0) = 2.")
                        .WithHint("Work out (f(2) - f(0)) / (2 - 0).")
                        .Verify(() => AvgRate(x => x * x + 1, 0, 2))),
                    Q.Num("f(x) = x^3. Find the average rate of change on [1, 2].", "7",
                        "(8 - 1)/(2 - 1) = 7.")
                        .Verify(() => AvgRate(x => x * x * x, 1, 2)),
                    Q.Num("A ball's height is h(t) = 20t - 5t^2 metres. Find its average velocity from t = 1 to t = 3 seconds, in m/s.", "0",
                        "h(1) = 15 and h(3) = 15: same height, so (15 - 15)/2 = 0. It went up and came back down.")
                        .Verify(() => AvgRate(t => 20 * t - 5 * t * t, 1, 3)),
                    Q.Choose("The average rate of change of f on [a, b] is the slope of...",
                        "It is (f(b) - f(a))/(b - a): rise over run between the two points, which is the secant line's slope.",
                        "the secant line through (a, f(a)) and (b, f(b))", "the tangent line at x = a", "the x-axis", "the horizontal line y = f(b)"),
                    Q.Num("f(x) = sqrt(x). Find the average rate of change on [1, 9].", "1/4",
                        "(3 - 1)/(9 - 1) = 2/8 = 1/4.")
                        .Verify(() => AvgRate(Math.Sqrt, 1, 9))),

                S("From secant to tangent",
                    new[] { "Shrinking the interval", "Instantaneous rate of change", "Why calculus needs limits" },
                    "Keep one point fixed at x = a and slide the other toward it: the interval [a, a + h] with h getting smaller.\n" +
                    "The average rate (f(a + h) - f(a)) / h changes less and less, and the secant line turns into the tangent line.\n" +
                    "The number it heads to is the instantaneous rate of change at a. Calculus 1 calls it the derivative, and the heading-to is a limit.",
                    "f(x) = x^2 at x = 3: h = 1 gives 7, h = 0.1 gives 6.1, h = 0.01 gives 6.01. The rates head to 6, the slope of the tangent at x = 3.",
                    P(Q.Choose("f(x) = x^2 at x = 1: h = 0.1 gives 2.1, h = 0.01 gives 2.01, h = 0.001 gives 2.001. What is the instantaneous rate of change at x = 1?",
                            "The average rates close in on 2 as h shrinks, so the instantaneous rate (the tangent's slope) is 2.",
                            "2", "2.1", "2.001", "1")
                        .WithHint("Don't pick one row of the table: where are the numbers heading as h shrinks?")),
                    Q.Num("f(x) = x^2. Find the average rate of change on [3, 3.1].", "6.1",
                        "(3.1^2 - 9)/0.1 = (9.61 - 9)/0.1 = 6.1. Shrink the interval further and it heads to 6.")
                        .Verify(() => AvgRate(x => x * x, 3, 3.1)),
                    Q.Num("f(x) = 3x + 1 is a line. What is its average rate of change on [2, 2.001]?", "3",
                        "A line has the same slope everywhere, so any interval gives 3, however small.")
                        .Verify(() => AvgRate(x => 3 * x + 1, 2, 2.001)),
                    Q.Choose("As Q slides toward P along a smooth curve, the secant line through P and Q...",
                        "The secant pivots around P and settles on the line that just touches the curve at P: the tangent line.",
                        "turns into the tangent line at P", "becomes vertical", "disappears", "becomes the x-axis"),
                    Q.Num("f(x) = x^2. The average rate of change on [2, 2 + h] works out to 4 + h. What does it head to as h shrinks to 0?", "4",
                        "As h -> 0, 4 + h -> 4. That is the slope of the tangent to x^2 at x = 2.")
                        .Verify(() => D(x => x * x, 2))),
            },
            examPool: new[]
            {
                Q.Num("Find the slope of the line through (-2, 3) and (4, -9).", "-2",
                    "rise = -9 - 3 = -12, run = 4 - (-2) = 6, so m = -2.")
                    .Verify(() => (-9 - 3) / (4 - (-2.0))),
                Q.Expr("Find the equation of the line through (1, 4) and (3, 10). y = ?", "3x + 1",
                    "m = (10 - 4)/(3 - 1) = 3, then y - 4 = 3(x - 1), so y = 3x + 1.")
                    .Verify(x => 3 * x + 1),
                Q.Expr("Find the line through the origin perpendicular to y = -x/3 + 2. y = ?", "3x",
                    "The given slope is -1/3. Flip and change sign: 3. Through (0, 0), so b = 0 and y = 3x.")
                    .Verify(x => 3 * x),
                Q.Num("A car is 40 km from home at 1 pm and 160 km from home at 3 pm, driving steadily. What is its rate of change in km per hour?", "60",
                    "(160 - 40) km / 2 h = 60 km per hour.")
                    .Verify(() => (160 - 40) / 2.0),
                Q.Num("f(x) = x^2 - 4x. Find the average rate of change on [1, 5].", "2",
                    "f(5) = 5 and f(1) = -3, so (5 - (-3))/(5 - 1) = 8/4 = 2.")
                    .Verify(() => AvgRate(x => x * x - 4 * x, 1, 5)),
                Q.Num("f(x) = 2x^2. Shrink the interval [1, 1 + h] to estimate the instantaneous rate of change at x = 1.", "4",
                    "The average rate is (2(1 + h)^2 - 2)/h = 4 + 2h, which heads to 4 as h shrinks.")
                    .Verify(() => D(x => 2 * x * x, 1)),
                Q.Num("What is the slope of the line 3x + 2y = 12?", "-3/2",
                    "Solve for y: 2y = -3x + 12, so y = -3x/2 + 6 and m = -3/2.")
                    .Verify(() => (0 - 6) / (4 - 0.0)),
                Q.Expr("Find the equation of the line through (-1, 5) with slope 2. y = ?", "2x + 7",
                    "y - 5 = 2(x + 1), so y = 2x + 7.")
                    .Verify(x => 5 + 2 * (x + 1)),
                Q.Expr("Find the line through (2, 1) parallel to y = -4x + 3. y = ?", "-4x + 9",
                    "Parallel lines have the same slope, here -4. y - 1 = -4(x - 2), so y = -4x + 9.")
                    .Verify(x => 1 - 4 * (x - 2)),
                Q.Num("A tank holds 90 L after 5 minutes and 60 L after 20 minutes, draining steadily. What is its rate of change, in L per minute?", "-2",
                    "(60 - 90) L / (20 - 5) min = -30/15 = -2 L per minute. It is negative because the tank gets emptier.")
                    .Verify(() => (60 - 90) / (20 - 5.0)),
                Q.Num("f(x) = x^3 - x. Find the average rate of change on [0, 2].", "3",
                    "f(2) = 6 and f(0) = 0, so (6 - 0)/(2 - 0) = 3.")
                    .Verify(() => AvgRate(x => x * x * x - x, 0, 2)),
                Q.Num("f(x) = x^2 + x. Shrink the interval [2, 2 + h] to estimate the instantaneous rate of change at x = 2.", "5",
                    "The average rate is ((2 + h)^2 + (2 + h) - 6)/h = 5 + h, which heads to 5 as h shrinks.")
                    .Verify(() => D(x => x * x + x, 2)),
            });
    }
}
