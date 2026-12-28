using static FeelTheMath.Learning.CourseChecks;
using static FeelTheMath.Learning.CourseParts;

namespace FeelTheMath.Learning.LinearAlgebra
{
    public static partial class LinearAlgebra2Course
    {
        private static Unit Unit4() => new Unit(4, "Least squares", "Least squares",
            "Real measurements never fit perfectly. Find the answer that comes closest to all of them.",
            quizAfter: new[] { 1, 3 },
            sections: new[]
            {
                S("When nothing fits",
                    new[] { "Too many equations", "The closest you can get", "Squared errors" },
                    "Measurements never fit perfectly. A hundred points don't lie on one line, so Ax = b has no solution.\n" +
                    "Then look for the x with the smallest error |b - Ax|. Lengths use squares, so this is called least squares.\n" +
                    "The best Ax is the projection of b onto the column space: the closest point that A can reach.",
                    "x = 1, x = 2 and x = 6 can't all be true. The best x makes (1 - x)^2 + (2 - x)^2 + (6 - x)^2 smallest: x = 3, the average.",
                    P(Q.Num("Three measurements of a length give 4, 5 and 9. What is the least squares answer?", "6",
                            "The average: 18/3 = 6.")
                        .WithHint("For one unknown number, the best answer is the average.")
                        .Verify(() => Nearest(Rows(V(1), V(1), V(1)), V(4, 5, 9))[0])),
                    Q.Num("b = (2, 5), and the best you can reach is Ax = (3, 3). What is the squared error |b - Ax|^2?", "5",
                        "(2 - 3)^2 + (5 - 3)^2 = 1 + 4 = 5.")
                        .Verify(() => Dot(V(2 - 3, 5 - 3), V(2 - 3, 5 - 3))),
                    Q.Num("x = 3 and x = 10 can't both be true. What is the least squares answer?", "13/2",
                        "Right in the middle: 6.5.")
                        .Verify(() => Nearest(Rows(V(1), V(1)), V(3, 10))[0]),
                    Q.Num("The error vector is (1, -2, 2). What is its length?", "3",
                        "sqrt(1 + 4 + 4) = 3.")
                        .Verify(() => Length(1, -2, 2)),
                    Q.Choose("Why are the errors squared?",
                        "Without squares, +5 and -5 would look like no error at all.",
                        "So that plus and minus can't cancel", "So that all errors become 0", "Because the points form a square", "To make large errors smaller"),
                    Q.Choose("b can't be reached. What is the best Ax?",
                        "The shortest way from b to that space meets it at a right angle.",
                        "The projection of b onto the column space of A", "The zero vector", "The longest column of A", "b itself")),

                S("The normal equations",
                    new[] { "A^T A x = A^T b", "Why perpendicular", "One best answer" },
                    "The error b - Ax must be perpendicular to every column of A. That says A^T(b - Ax) = 0, or A^T A x = A^T b.\n" +
                    "These normal equations always have a solution, and it is the best x.\n" +
                    "If the columns of A are independent, there is exactly one.",
                    "A has the one column (1, 2, 2), and b = (3, 0, 3). A^T A = 1 + 4 + 4 = 9 and A^T b = 3 + 6 = 9, so x = 1.",
                    P(Q.Num("A has the one column (1, 1, 1, 1), and b = (1, 3, 5, 7). A^T A is 4 and A^T b is 16. What is x?", "4",
                            "4x = 16.")
                        .WithHint("Solve 4x = 16.")
                        .Verify(() => Nearest(Rows(V(1), V(1), V(1), V(1)), V(1, 3, 5, 7))[0])),
                    Q.Num("A has the one column (3, 4). What is A^T A?", "25",
                        "The column dot itself: 9 + 16.")
                        .Verify(() => Dot(V(3, 4), V(3, 4))),
                    Q.Num("A has the one column (2, 1), and b = (4, 7). What is the best x?", "3",
                        "5x = 8 + 7 = 15.")
                        .Verify(() => Nearest(Rows(V(2), V(1)), V(4, 7))[0]),
                    Q.Num("The normal equations are 4a + 2b = 10 and 2a + 3b = 7. What is b?", "1",
                        "Twice the second minus the first: 4b = 4.")
                        .Verify(() => Solve(Rows(V(4, 2), V(2, 3)), V(10, 7))[1]),
                    Q.Choose("What do the normal equations say about the error b - Ax?",
                        "Normal is another word for perpendicular.",
                        "It is perpendicular to every column of A", "It is 0", "It is as long as b", "It is a column of A"),
                    Q.Choose("When is there exactly one best x?",
                        "Otherwise you could add something from the null space.",
                        "When the columns of A are independent", "When A has more columns than rows", "When b is 0", "Never")),

                S("Fitting a line",
                    new[] { "Slope and height", "A column of ones", "Through the middle" },
                    "To fit y = mx + c to points, each point gives one equation. A has a column with the x values, and a column of ones for c.\n" +
                    "The normal equations then give m and c.\n" +
                    "The best line always goes through the middle of all points: (average x, average y).",
                    "(0, 1), (1, 2), (2, 6): the averages are 1 and 3. m = ((-1)(-2) + 0 + 1 * 3)/(1 + 0 + 1) = 5/2, and c = 3 - 5/2 = 1/2.",
                    P(Q.Num("The average x is 4, the average y is 10, and the best slope is 2. What is c in y = 2x + c?", "2",
                            "10 = 2 * 4 + c.")
                        .WithHint("The line goes through (4, 10).")
                        .Verify(() => 10 - 2 * 4.0)),
                    Q.Num("What is the slope of the best line for (0, 1), (1, 1), (2, 4)?", "3/2",
                        "The averages are 1 and 2: (1 + 0 + 2)/2 = 3/2.")
                        .Verify(() => BestLine((0, 1), (1, 1), (2, 4))[0]),
                    Q.Num("The best line for (0, 2), (1, 4), (2, 3) has the slope 1/2. What is its c?", "5/2",
                        "The averages are 1 and 3, so c = 3 - 1/2.")
                        .Verify(() => BestLine((0, 2), (1, 4), (2, 3))[1]),
                    Q.Num("You fit y = mx + c to 50 points. How many columns does A have?", "2",
                        "One for m, and one for c.")
                        .Verify(() => 2),
                    Q.Choose("Through which point does the best line always go?",
                        "Otherwise you could move it up or down and get closer.",
                        "(average x, average y)", "The first point", "The origin", "The highest point"),
                    Q.Choose("Why does A have a column of ones?",
                        "Each equation is x * m + 1 * c = y.",
                        "Because each equation contains 1 times c", "Because all slopes are 1", "Because each point counts once", "To make A square")),

                S("How good is the fit?",
                    new[] { "Residuals", "Comparing fits", "One wild point" },
                    "The residuals b - Ax say what the model can't explain. With a column of ones they add up to 0.\n" +
                    "Compare fits by the sum of the squared residuals: the smaller, the better.\n" +
                    "One wild point can pull the line a lot, because its error is squared. So always look at the picture, too.",
                    "The points (0, 1), (1, 3), (2, 3) and y = x + 1: the residuals are 0, 1, 0, with the sum of squares 1. For y = x + 4/3 they are -1/3, 2/3, -1/3, and the sum is only 2/3.",
                    P(Q.Num("The residuals are 1, -2 and 1. What is the sum of their squares?", "6",
                            "1 + 4 + 1 = 6.")
                        .WithHint("Square each one, then add.")
                        .Verify(() => Dot(V(1, -2, 1), V(1, -2, 1)))),
                    Q.Num("The line is y = 2x + 1, and a point is (3, 9). What is its residual, the real y minus the line?", "2",
                        "The line says 7, and 9 - 7 = 2.")
                        .Verify(() => 9 - (2 * 3 + 1.0)),
                    Q.Num("The best line y = mx + c has the residuals 3, -1 and k. What is k?", "-2",
                        "With a column of ones they add up to 0.")
                        .Verify(() => -(3 - 1.0)),
                    Q.Num("Fit A has the residuals 3, 0, -3, and fit B has 2, 1, -3. What is the sum of squares of the better one?", "14",
                        "A has 18, and B has 4 + 1 + 9 = 14.")
                        .Verify(() => System.Math.Min(Dot(V(3, 0, -3), V(3, 0, -3)), Dot(V(2, 1, -3), V(2, 1, -3)))),
                    Q.Choose("One point lies far away from all the others. What does it do to the least squares line?",
                        "Its large error is squared, so it counts a lot.",
                        "It pulls the line strongly toward itself", "Nothing at all", "It always makes the line steeper", "It is left out automatically"),
                    Q.Choose("The residuals go minus, plus, minus along the x axis. What does that tell you?",
                        "The points follow a curve that the line can't follow.",
                        "A straight line is the wrong model", "The fit is perfect", "The slope must be 0", "There are too many points")),

                S("Beyond lines",
                    new[] { "Parabolas and waves", "Many causes", "Learning too much" },
                    "Least squares also fits y = a + bx + cx^2 or y = a + b sin x. Each unknown number just gets its own column. Only the unknowns themselves must not be squared or stand inside a sine.\n" +
                    "With more columns you can use many causes at once: size, age and place for the price of a house. Machine learning often starts exactly here.\n" +
                    "But too many columns also learn the noise. So test on new data.",
                    "y = a + bx^2 for (0, 1), (1, 3), (2, 9): the columns are (1, 1, 1) and (0, 1, 4). a = 1 and b = 2 fit exactly.",
                    P(Q.Num("You fit y = a + bx + cx^2 to 20 points. How many columns does A have?", "3",
                            "One for a, one for b, and one for c.")
                        .WithHint("Count the unknown numbers.")
                        .Verify(() => 3)),
                    Q.Num("You fit y = a + bx^2. Which number stands in the column for b in the row of the point (3, 7)?", "9",
                        "x^2 = 9.")
                        .Verify(() => 3 * 3.0),
                    Q.Num("The fit says price = 50 + 2 * size - age. What is the price for the size 100 and the age 10?", "240",
                        "50 + 200 - 10 = 240.")
                        .Verify(() => Dot(V(50, 2, -1), V(1, 100, 10))),
                    Q.Num("You fit y = bx^2 to (1, 6) and (2, 7). A has the column (1, 4). What is b?", "2",
                        "17b = 6 + 28 = 34.")
                        .Verify(() => Nearest(Rows(V(1), V(4)), V(6, 7))[0]),
                    Q.Choose("Which model can least squares fit directly?",
                        "a, b and c come in plain: a times 1, b times x, c times sin x.",
                        "y = a + bx + c sin x", "y = sin(ax)", "y = x^a", "y = 1/(a + x)"),
                    Q.Choose("A model with 50 columns fits 50 points perfectly, but fails on new ones. What happened?",
                        "It followed every little accident in the data.",
                        "It learned the noise, too", "It had too few columns", "The new points are wrong", "The points were on a line")),
            },
            examPool: new[]
            {
                Q.Num("Four measurements give 2, 4, 5 and 9. What is the least squares answer?", "5",
                    "20/4 = 5.")
                    .Verify(() => Nearest(Rows(V(1), V(1), V(1), V(1)), V(2, 4, 5, 9))[0]),
                Q.Num("A has the one column (1, 3), and b = (5, 5). What is the best x?", "2",
                    "10x = 5 + 15 = 20.")
                    .Verify(() => Nearest(Rows(V(1), V(3)), V(5, 5))[0]),
                Q.Num("What is the slope of the best line for (0, 3), (1, 4), (2, 8)?", "5/2",
                    "The averages are 1 and 5: (2 + 0 + 3)/2.")
                    .Verify(() => BestLine((0, 3), (1, 4), (2, 8))[0]),
                Q.Num("The average x is 3, the average y is 7, and the best slope is 4. What is c in y = 4x + c?", "-5",
                    "7 = 12 + c.")
                    .Verify(() => 7 - 4 * 3.0),
                Q.Num("The line is y = 3x - 1, and a point is (2, 4). What is its residual, the real y minus the line?", "-1",
                    "The line says 5, and 4 - 5 = -1.")
                    .Verify(() => 4 - (3 * 2 - 1.0)),
                Q.Num("The error vector is (2, 1, -2). What is the squared error?", "9",
                    "4 + 1 + 4 = 9.")
                    .Verify(() => Dot(V(2, 1, -2), V(2, 1, -2))),
            });
    }
}
