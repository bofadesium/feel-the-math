using System;
using static FeelTheMath.Learning.CourseChecks;
using static FeelTheMath.Learning.CourseParts;

namespace FeelTheMath.Learning.Calc3
{
    public static partial class Calc3Course
    {
        private static Unit Unit4() => new Unit(4, "Highs, lows and constraints", "Highs and lows",
            "Find the best spot: on an open landscape, inside a fence, along a path, and step by step the way computers learn.",
            quizAfter: new[] { 1, 3 },
            sections: new[]
            {
                S("Critical points",
                    new[] { "Level ground", "Solving f_x = 0 and f_y = 0", "Peaks, valleys and saddles" },
                    "At a peak, and at the bottom of a valley, the ground is level in every direction: f_x = 0 and f_y = 0. Points like that are critical points.\n" +
                    "Set both partial derivatives to 0, and solve the two equations together.\n" +
                    "Not every critical point is a peak or a valley. On a saddle it goes up one way and down the other.",
                    "f(x, y) = x^2 + y^2 - 4x: f_x = 2x - 4 = 0 and f_y = 2y = 0. So the only critical point is (2, 0).",
                    P(Q.Num("f(x, y) = x^2 - 6x + y^2. What is the x of its critical point?", "3",
                            "f_x = 2x - 6 = 0 gives x = 3.")
                        .WithHint("Set f_x = 2x - 6 to 0.")
                        .Verify(() => WhereHighest(x => -(x * x - 6 * x), -10, 10))),
                    Q.Num("f(x, y) = x^2 + xy + y^2 - 3x. Solve 2x + y = 3 and x + 2y = 0. What is x?", "2",
                        "x = -2y, so -4y + y = 3, y = -1 and x = 2.")
                        .Verify(() => Solve(Rows(V(2, 1), V(1, 2)), V(3, 0))[0]),
                    Q.Num("f(x, y) = 10y - y^2 - x^2. What is the y of its critical point?", "5",
                        "f_y = 10 - 2y = 0 gives y = 5.")
                        .Verify(() => WhereHighest(y => 10 * y - y * y, -10, 10)),
                    Q.Num("What is the smallest value of f(x, y) = x^2 + y^2 - 2x - 8y?", "-17",
                        "The critical point is (1, 4), and f(1, 4) = 1 + 16 - 2 - 32 = -17.")
                        .Verify(() => Lowest(x => x * x - 2 * x, -10, 10) + Lowest(y => y * y - 8 * y, -10, 10)),
                    Q.Choose("What is true at a peak of a smooth surface?",
                        "If one of the slopes weren't 0, you could still go up.",
                        "Both partial derivatives are 0", "The height is 0", "Both partial derivatives are positive", "The gradient is as long as possible"),
                    Q.Choose("At (0, 0), z = x^2 - y^2 has f_x = 0 and f_y = 0. What is there?",
                        "It goes up along x, and down along y.",
                        "A saddle", "A peak", "The bottom of a valley", "An edge")),

                S("The second derivative test",
                    new[] { "The number D", "Minimum, maximum or saddle", "When it can't tell" },
                    "At a critical point work out D = f_xx * f_yy - (f_xy)^2.\n" +
                    "D > 0 and f_xx > 0: a minimum. D > 0 and f_xx < 0: a maximum. D < 0: a saddle. D = 0: the test can't tell.\n" +
                    "D > 0 means that the surface bends the same way in every direction.",
                    "f = x^3 - 3x + y^2 at (1, 0): f_xx = 6, f_yy = 2 and f_xy = 0. D = 12 > 0 and f_xx > 0: a minimum. At (-1, 0) D = -12: a saddle.",
                    P(Q.Num("f_xx = 2, f_yy = 5 and f_xy = 3. What is D?", "1",
                            "2 * 5 - 3^2 = 1.")
                        .WithHint("f_xx times f_yy, minus f_xy squared.")
                        .Verify(() => Det(V(2, 3), V(3, 5)))),
                    Q.Num("f(x, y) = x^2 + 4xy + y^2. What is D at (0, 0)?", "-12",
                        "2 * 2 - 4^2 = -12, so it is a saddle.")
                        .Verify(() => Det(V(2, 4), V(4, 2))),
                    Q.Num("f(x, y) = 3x^2 + y^2. What is D?", "12",
                        "6 * 2 - 0 = 12.")
                        .Verify(() => Det(V(6, 0), V(0, 2))),
                    Q.Num("f_xx = 4, f_yy = 9 and D = 0. What is f_xy, if it is positive?", "6",
                        "36 - (f_xy)^2 = 0 gives 6.")
                        .Verify(() => Math.Sqrt(4 * 9)),
                    Q.Choose("D = 8 and f_xx = -2 at a critical point. What is there?",
                        "D > 0, and it bends down along x, so it bends down everywhere.",
                        "A maximum", "A minimum", "A saddle", "The test can't tell"),
                    Q.Choose("D = -5 at a critical point. What is there?",
                        "It bends up one way, and down another.",
                        "A saddle", "A maximum", "A minimum", "The test can't tell")),

                S("Highest and lowest on a region",
                    new[] { "Inside and on the edge", "Corners", "Compare the values" },
                    "On a closed region, a continuous function always has a highest and a lowest value. Each is at a critical point inside, or on the edge.\n" +
                    "So find the critical points inside, look at the edge as a problem with one variable, and don't forget the corners.\n" +
                    "Then compare all the values. The largest number wins, and no second derivative test is needed.",
                    "f = x^2 + y^2 on the square with x and y from 0 to 2: the lowest value is 0 at the corner (0, 0), and the highest is 8 at the corner (2, 2).",
                    P(Q.Num("f(x, y) = x + 2y on the square with x and y from 0 to 3. What is the highest value?", "9",
                            "Both help, so go to the corner (3, 3): 3 + 6 = 9.")
                        .WithHint("f grows with x and with y. Which corner is the best?")
                        .Verify(() => Highest(x => x, 0, 3) + Highest(y => 2 * y, 0, 3))),
                    Q.Num("f(x, y) = x^2 + y^2 on the disk x^2 + y^2 <= 25. What is the highest value?", "25",
                        "On the edge it is 25 everywhere.")
                        .Verify(() => Highest(r => r * r, 0, 5)),
                    Q.Num("f(x, y) = xy on the square with x and y from 0 to 4. What is the highest value?", "16",
                        "At the corner (4, 4).")
                        .Verify(() => Highest(x => x * 4, 0, 4)),
                    Q.Num("f(x, y) = 5 - x^2 - y^2 on the square with x and y from -1 to 1. What is the lowest value?", "3",
                        "At the corners: 5 - 1 - 1 = 3.")
                        .Verify(() => 5 + 2 * Lowest(x => -x * x, -1, 1)),
                    Q.Choose("Where can the highest value on a closed region be?",
                        "A slope can end at a fence, so check the edge, too.",
                        "At a critical point inside, or on the edge", "Only at a critical point", "Only at a corner", "Only in the middle"),
                    Q.Choose("A function is continuous on a closed disk. Has it a highest value there?",
                        "That is the extreme value theorem.",
                        "Yes, always", "Only if it has a critical point", "Only if it is positive", "No, never")),

                S("Lagrange multipliers",
                    new[] { "Best point on a curve", "Parallel gradients", "What lambda means" },
                    "Find the best point on a curve g(x, y) = c. Walk along it until it only just touches a level curve of f: from there you can't get any higher.\n" +
                    "Touching means that the two gradients are parallel: grad f = lambda * grad g. Solve that together with g = c.\n" +
                    "The number lambda says by how much the best value grows when c grows by 1.",
                    "The largest xy with x + y = 10: (y, x) = lambda * (1, 1) gives x = y. So x = y = 5, and xy = 25.",
                    P(Q.Num("What is the largest value of xy with x + y = 12?", "36",
                            "The gradients (y, x) and (1, 1) are parallel when x = y = 6, and 6 * 6 = 36.")
                        .WithHint("(y, x) is parallel to (1, 1). What does that say about x and y?")
                        .Verify(() => Highest(x => x * (12 - x), 0, 12))),
                    Q.Num("What is the largest value of x + y on the circle x^2 + y^2 = 8?", "4",
                        "x = y = 2, so x + y = 4.")
                        .Verify(() => Highest(a => Math.Sqrt(8) * (Math.Cos(a) + Math.Sin(a)), 0, 2 * Math.PI)),
                    Q.Num("What is the smallest value of x^2 + y^2 on the line x + y = 6?", "18",
                        "x = y = 3, so 9 + 9 = 18.")
                        .Verify(() => Lowest(x => x * x + (6 - x) * (6 - x), -10, 10)),
                    Q.Num("A rectangle has the perimeter 20. What is the largest area it can have?", "25",
                        "The best one is a square with the side 5.")
                        .Verify(() => Highest(x => x * (10 - x), 0, 10)),
                    Q.Choose("What does the Lagrange condition say about the gradients of f and g at the best point?",
                        "The curve g = c just touches a level curve of f there.",
                        "They are parallel", "They are perpendicular", "They are both 0", "They have the same length"),
                    Q.Choose("A budget limits f, and at the best point lambda = 3. What does that mean?",
                        "lambda is the rate at which the best value grows with the limit.",
                        "One more unit of budget raises the best f by about 3", "The best value of f is 3", "There are 3 best points", "The budget is 3")),

                S("Walking downhill",
                    new[] { "Gradient descent", "Step size", "How computers learn" },
                    "Often nobody can solve f_x = 0 and f_y = 0 by hand. Then walk downhill: take a small step against the gradient, look again, and repeat.\n" +
                    "New point = old point - step size * gradient. That is gradient descent.\n" +
                    "Computers learn this way: f is how wrong they are, and it has millions of variables.",
                    "f = x^2 with the step size 0.1, from x = 5: the slope is 10, so the next x is 5 - 1 = 4. Then 4 - 0.8 = 3.2, and so on toward 0.",
                    P(Q.Num("You are at x = 3, the slope is 4, and the step size is 0.5. What is the next x?", "1",
                            "3 - 0.5 * 4 = 1.")
                        .WithHint("Old x, minus step size times slope.")
                        .Verify(() => 3 - 0.5 * 4)),
                    Q.Num("f(x) = x^2, from x = 10 with the step size 0.1. What is the next x?", "8",
                        "The slope is 20, and 10 - 2 = 8.")
                        .Verify(() => 10 - 0.1 * D(x => x * x, 10)),
                    Q.Num("f(x, y) = x^2 + 3y^2, from (1, 2) with the step size 0.1. What is the next y?", "0.8",
                        "f_y = 6y = 12, and 2 - 1.2 = 0.8.")
                        .Verify(() => 2 - 0.1 * Dy((x, y) => x * x + 3 * y * y, 1, 2)),
                    Q.Num("f(x) = (x - 4)^2, from x = 0 with the step size 0.25. What is the next x?", "2",
                        "The slope is 2 * (0 - 4) = -8, and 0 + 2 = 2.")
                        .Verify(() => 0 - 0.25 * D(x => (x - 4) * (x - 4), 0)),
                    Q.Choose("Why does gradient descent step against the gradient?",
                        "The gradient points to where f grows fastest.",
                        "The gradient points uphill, and we want to go down", "The gradient is always negative", "The gradient points to the lowest point", "It makes the steps shorter"),
                    Q.Choose("What can go wrong with a step size that is far too large?",
                        "The slope is only right nearby.",
                        "You jump over the valley and end up higher", "You go too slowly", "The gradient becomes 0 at once", "Nothing, larger steps are always better")),
            },
            examPool: new[]
            {
                Q.Num("f(x, y) = x^2 + y^2 - 10x + 4y. What is the y of its critical point?", "-2",
                    "f_y = 2y + 4 = 0.")
                    .Verify(() => WhereHighest(y => -(y * y + 4 * y), -10, 10)),
                Q.Num("f_xx = 6, f_yy = 1 and f_xy = 2. What is D?", "2",
                    "6 - 4 = 2.")
                    .Verify(() => Det(V(6, 2), V(2, 1))),
                Q.Num("What is the largest value of xy with x + y = 20?", "100",
                    "x = y = 10.")
                    .Verify(() => Highest(x => x * (20 - x), 0, 20)),
                Q.Num("f(x, y) = 2x + y on the square with x and y from 0 to 5. What is the highest value?", "15",
                    "At the corner (5, 5): 10 + 5 = 15.")
                    .Verify(() => Highest(x => 2 * x, 0, 5) + Highest(y => y, 0, 5)),
                Q.Num("f(x) = x^2, from x = 6 with the step size 0.25. What is the next x in gradient descent?", "3",
                    "The slope is 12, and 6 - 3 = 3.")
                    .Verify(() => 6 - 0.25 * D(x => x * x, 6)),
                Q.Num("What is the smallest value of f(x, y) = x^2 + y^2 - 6x + 5?", "-4",
                    "The critical point is (3, 0), and 9 - 18 + 5 = -4.")
                    .Verify(() => Lowest(x => x * x - 6 * x + 5, -10, 10)),
            });
    }
}
