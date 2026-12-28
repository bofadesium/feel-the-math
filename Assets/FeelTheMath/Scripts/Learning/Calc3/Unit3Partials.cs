using System;
using static FeelTheMath.Learning.CourseChecks;
using static FeelTheMath.Learning.CourseParts;

namespace FeelTheMath.Learning.Calc3
{
    public static partial class Calc3Course
    {
        private static Unit Unit3() => new Unit(3, "Partial derivatives and the gradient", "Partial derivatives",
            "Slopes on a landscape: to the east, to the north, along any path, and the steepest way up.",
            quizAfter: new[] { 1, 3 },
            sections: new[]
            {
                S("Partial derivatives",
                    new[] { "One variable moves", "Computing f_x and f_y", "What they mean" },
                    "f(x, y) can change in two ways. The partial derivative f_x is the slope when only x moves and y stays put.\n" +
                    "To find it, treat y like a number and differentiate as always. For f_y, treat x like a number.\n" +
                    "On a landscape, f_x is the slope you feel walking east, and f_y the slope walking north.",
                    "f(x, y) = x^2 y + 3y: f_x = 2xy, because y is just a number there. And f_y = x^2 + 3.",
                    P(Q.Expr("f(x, y) = x^3 + 5y. What is f_x?", "3x^2",
                            "5y is just a number here, so its derivative is 0.")
                        .WithHint("Treat y like a number. What is the derivative of x^3?")
                        .Verify((x, y) => Dx((a, b) => a * a * a + 5 * b, x, y))),
                    Q.Expr("f(x, y) = x^2 y^3. What is f_y?", "3x^2 y^2",
                        "x^2 is a number in front, and the derivative of y^3 is 3y^2.")
                        .Verify((x, y) => Dy((a, b) => a * a * b * b * b, x, y)),
                    Q.Num("f(x, y) = 4xy + y^2. What is f_x at the point (1, 2)?", "8",
                        "f_x = 4y, which is 8 at y = 2.")
                        .Verify(() => Dx((x, y) => 4 * x * y + y * y, 1, 2)),
                    Q.Expr("f(x, y) = sin(xy). What is f_x?", "y cos(xy)",
                        "The chain rule: cosine of the inside, times y, the inside's derivative.")
                        .Verify((x, y) => Dx((a, b) => Math.Sin(a * b), x, y)),
                    Q.Choose("What does f_x(2, 5) = 3 mean?",
                        "It is the slope in the x direction at that point.",
                        "Near (2, 5), f grows by about 3 for each step of 1 in x", "f has the value 3 at (2, 5)", "Near (2, 5), f grows by about 3 for each step of 1 in y", "f is 3 times as large as x"),
                    Q.Choose("You differentiate x^2 y with respect to y. What do you do with x^2?",
                        "Only y moves, so x^2 is just a number in front.",
                        "Treat it as a number in front", "Turn it into 2x", "Leave it out", "Set it to 0")),

                S("Second partials and tangent planes",
                    new[] { "Mixed partials", "The tangent plane", "Best straight guess" },
                    "Differentiate twice, and you get f_xx, f_yy and the mixed f_xy. For smooth functions the order doesn't matter: f_xy = f_yx.\n" +
                    "Up close, a smooth surface looks like a plane: z = f(a, b) + f_x * (x - a) + f_y * (y - b).\n" +
                    "That is the best straight guess nearby: small steps times slopes.",
                    "f(x, y) = x^2 + y^2 at (1, 2): the height is 5, f_x = 2 and f_y = 4. So f(1.1, 2.1) is about 5 + 0.2 + 0.4 = 5.6. Exact: 5.62.",
                    P(Q.Expr("f(x, y) = x^2 y^2. What is f_xy?", "4xy",
                            "f_x = 2x y^2, and its derivative with respect to y is 4xy.")
                        .WithHint("First f_x, then differentiate that with respect to y.")
                        .Verify((x, y) => D(b => 2 * x * b * b, y))),
                    Q.Num("f(3, 1) = 10, and there f_x = 2 and f_y = -1. What is f(3.1, 1.3) about?", "9.9",
                        "10 + 2 * 0.1 - 1 * 0.3 = 9.9.")
                        .Verify(() => 10 + 2 * 0.1 - 0.3),
                    Q.Expr("f(x, y) = x^3 y. What is f_xx?", "6xy",
                        "f_x = 3x^2 y, then f_xx = 6xy.")
                        .Verify((x, y) => D(a => 3 * a * a * y, x)),
                    Q.Num("f(x, y) = xy. Its tangent plane at (2, 3) is z = 6 + 3(x - 2) + c(y - 3). What is c?", "2",
                        "c is f_y = x, which is 2 there.")
                        .Verify(() => Dy((x, y) => x * y, 2, 3)),
                    Q.Choose("f_xy = 7x for a smooth function. What is f_yx?",
                        "For smooth functions the order doesn't matter.",
                        "7x", "-7x", "7y", "7"),
                    Q.Choose("What does the tangent plane do near its point?",
                        "It has the same height and the same slopes there.",
                        "It nearly matches the surface", "It cuts the surface in half", "It lies above the whole surface", "It is always level")),

                S("The chain rule",
                    new[] { "Along a path", "One product for each variable", "Adding them up" },
                    "If x and y both depend on t, then f changes through both: df/dt = f_x * dx/dt + f_y * dy/dt.\n" +
                    "Each way from f down to t gives one product, and the products add up.\n" +
                    "In words: slope to the east times speed to the east, plus slope to the north times speed to the north.",
                    "f = xy with x = t^2 and y = 3t: df/dt = y * 2t + x * 3 = 6t^2 + 3t^2 = 9t^2. Check: f = 3t^3.",
                    P(Q.Num("f_x = 2, f_y = 5, dx/dt = 3 and dy/dt = 1. What is df/dt?", "11",
                            "2 * 3 + 5 * 1 = 11.")
                        .WithHint("Slope times speed for x, plus slope times speed for y.")
                        .Verify(() => D(t => 2 * (3 * t) + 5 * t, 0))),
                    Q.Num("f = x^2 + y^2. At some moment x = 3, y = 4, dx/dt = 1 and dy/dt = 2. What is df/dt?", "22",
                        "2x * 1 + 2y * 2 = 6 + 16 = 22.")
                        .Verify(() => D(t => Math.Pow(3 + t, 2) + Math.Pow(4 + 2 * t, 2), 0)),
                    Q.Expr("f = xy with x = t and y = t^2. What is df/dt, in terms of t?", "3t^2",
                        "y * 1 + x * 2t = t^2 + 2t^2 = 3t^2.")
                        .Verify(t => D(u => u * u * u, t)),
                    Q.Num("It gets warmer by 4 degrees per km to the east, and colder by 1 degree per km to the north. You move 10 km/h east and 20 km/h north. By how many degrees per hour does it get warmer for you?", "20",
                        "4 * 10 - 1 * 20 = 20.")
                        .Verify(() => Dot(V(4, -1), V(10, 20))),
                    Q.Choose("f depends on x, y and z, and all three depend on t. How many products has df/dt?",
                        "One for each variable between f and t.",
                        "3", "1", "2", "9"),
                    Q.Choose("Why do the products in the chain rule add up?",
                        "Moving a little changes x and y, and each change moves f.",
                        "f changes through x and through y at the same time", "The two slopes are equal", "One of them is always 0", "t is always positive")),

                S("The gradient",
                    new[] { "The vector of partials", "Steepest way up", "Perpendicular to level curves" },
                    "The gradient puts the partial derivatives into a vector: (f_x, f_y). It points to where f grows fastest, and its length is that steepest slope.\n" +
                    "It is perpendicular to the level curves. So on a map, the steepest way up crosses the contour lines at right angles.\n" +
                    "Go against it, and you go downhill the fastest.",
                    "f(x, y) = x^2 + y^2 at (3, 4): the gradient is (6, 8). It points straight away from the bottom of the bowl, and the slope there is 10.",
                    P(Q.Num("f(x, y) = x^2 + 5y. What is the first number of the gradient at (3, 1)?", "6",
                            "f_x = 2x, which is 6 at x = 3.")
                        .WithHint("The first number is f_x.")
                        .Verify(() => Dx((x, y) => x * x + 5 * y, 3, 1))),
                    Q.Num("The gradient at a point is (3, 4). What is the steepest slope there?", "5",
                        "The length of the gradient: 5.")
                        .Verify(() => Highest(a => 3 * Math.Cos(a) + 4 * Math.Sin(a), 0, 2 * Math.PI)),
                    Q.Num("f(x, y) = x y^2. What is the second number of the gradient at (2, 3)?", "12",
                        "f_y = 2xy = 12.")
                        .Verify(() => Dy((x, y) => x * y * y, 2, 3)),
                    Q.Num("f(x, y) = 5x + 12y. How steep is the steepest way up?", "13",
                        "The gradient is (5, 12) everywhere, and its length is 13.")
                        .Verify(() => Highest(a => 5 * Math.Cos(a) + 12 * Math.Sin(a), 0, 2 * Math.PI)),
                    Q.Choose("Where does the gradient of f point?",
                        "In that direction the slope is the largest.",
                        "To where f grows fastest", "Along the level curve", "To the highest point of the whole surface", "To where f is 0"),
                    Q.Choose("You walk along a contour line. Which angle does the gradient have with your path?",
                        "Along the line f doesn't change at all, and the steepest way is straight across.",
                        "A right angle", "None, it points along the path", "45 degrees", "It depends on the height")),

                S("Slopes in any direction",
                    new[] { "Directional derivatives", "Unit vectors for directions", "Where the slope is 0" },
                    "How steep is it in just any direction? Take a unit vector u that way: the slope is gradient dot u.\n" +
                    "It is largest along the gradient, 0 at a right angle to it, and most negative straight against it.\n" +
                    "Don't forget to make the direction a unit vector first.",
                    "The gradient is (6, 8). Along (1, 0) the slope is 6. Along (3/5, 4/5) it is 3.6 + 6.4 = 10, the steepest.",
                    P(Q.Num("The gradient is (2, 7). What is the slope in the direction (0, 1)?", "7",
                            "2 * 0 + 7 * 1 = 7.")
                        .WithHint("Take the dot product of the two.")
                        .Verify(() => Dot(V(2, 7), V(0, 1)))),
                    Q.Num("The gradient is (5, 10). What is the slope in the direction (3/5, 4/5)?", "11",
                        "3 + 8 = 11.")
                        .Verify(() => Dot(V(5, 10), V(0.6, 0.8))),
                    Q.Num("The gradient is (10, 0). You walk along (3, 4), which isn't a unit vector yet. What is the slope?", "6",
                        "The unit vector is (3/5, 4/5), and 10 * 3/5 = 6.")
                        .Verify(() => Dot(V(10, 0), V(3, 4)) / Length(3, 4)),
                    Q.Num("The steepest slope at a point is 8. What is the slope at 60 degrees to the gradient?", "4",
                        "8 * cos(60 degrees) = 4.")
                        .Verify(() => 8 * Math.Cos(Math.PI / 3)),
                    Q.Choose("In which direction is the slope 0?",
                        "The dot product is 0 at a right angle. That is the way along the contour line.",
                        "At a right angle to the gradient", "Along the gradient", "Against the gradient", "In no direction"),
                    Q.Choose("Why must the direction be a unit vector?",
                        "A slope is the change for one step. A longer arrow would mean a longer step.",
                        "Otherwise its length would change the slope", "Otherwise it would have no direction", "Otherwise the gradient would be 0", "So that it points up")),
            },
            examPool: new[]
            {
                Q.Expr("f(x, y) = x^2 y + y^3. What is f_y?", "x^2 + 3y^2",
                    "x^2 is a number in front of y.")
                    .Verify((x, y) => Dy((a, b) => a * a * b + b * b * b, x, y)),
                Q.Num("f(x, y) = x^2 y. What is f_x at (3, 2)?", "12",
                    "f_x = 2xy = 12.")
                    .Verify(() => Dx((x, y) => x * x * y, 3, 2)),
                Q.Num("The gradient at a point is (6, -8). What is the steepest slope there?", "10",
                    "sqrt(36 + 64) = 10.")
                    .Verify(() => Length(6, -8)),
                Q.Num("The gradient is (4, 3). What is the slope in the direction (4/5, 3/5)?", "5",
                    "16/5 + 9/5 = 5.")
                    .Verify(() => Dot(V(4, 3), V(0.8, 0.6))),
                Q.Num("f_x = 3, f_y = -2, dx/dt = 4 and dy/dt = 5. What is df/dt?", "2",
                    "12 - 10 = 2.")
                    .Verify(() => 3 * 4 - 2 * 5.0),
                Q.Num("f(1, 1) = 4, and there f_x = 3 and f_y = 2. What is f(1.1, 0.9) about?", "4.1",
                    "4 + 0.3 - 0.2 = 4.1.")
                    .Verify(() => 4 + 3 * 0.1 - 2 * 0.1),
            });
    }
}
