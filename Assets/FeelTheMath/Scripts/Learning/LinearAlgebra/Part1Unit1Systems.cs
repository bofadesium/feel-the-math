using static FeelTheMath.Learning.CourseChecks;
using static FeelTheMath.Learning.CourseParts;

namespace FeelTheMath.Learning.LinearAlgebra
{
    public static partial class LinearAlgebra1Course
    {
        private static Unit Unit1() => new Unit(1, "Systems of linear equations", "Linear systems",
            "Many unknowns at once: write only the numbers, clear them row by row, and see at a glance how many solutions there are.",
            quizAfter: new[] { 1, 3 },
            sections: new[]
            {
                S("Where lines meet",
                    new[] { "Two equations, two unknowns", "One, none or infinitely many", "Adding equations" },
                    "Each equation like x + y = 5 is a line. A solution of two equations is a point on both lines.\n" +
                    "Two lines meet in one point, never (parallel), or everywhere (the same line). So a system has one solution, none, or infinitely many.\n" +
                    "To solve one, add or subtract the equations so that one unknown drops out.",
                    "x + y = 5 and x - y = 1. Add them: 2x = 6, so x = 3, and then y = 2.",
                    P(Q.Num("x + y = 7 and x - y = 3. What is x?", "5",
                            "Adding gives 2x = 10.")
                        .WithHint("Add the two equations. What happens to y?")
                        .Verify(() => Solve(Rows(V(1, 1), V(1, -1)), V(7, 3))[0])),
                    Q.Num("2x + y = 8 and x + y = 5. What is y?", "2",
                        "Subtracting gives x = 3, so y = 2.")
                        .Verify(() => Solve(Rows(V(2, 1), V(1, 1)), V(8, 5))[1]),
                    Q.Num("x + 2y = 10 and x - y = 1. What is y?", "3",
                        "Subtracting gives 3y = 9.")
                        .Verify(() => Solve(Rows(V(1, 2), V(1, -1)), V(10, 1))[1]),
                    Q.Num("At which x do the lines y = 2x + 1 and y = 5x - 8 meet?", "3",
                        "2x + 1 = 5x - 8 gives 3x = 9.")
                        .Verify(() => Solve(Rows(V(2, -1), V(5, -1)), V(-1, 8))[0]),
                    Q.Choose("Two lines are parallel, but not the same. How many solutions does the system have?",
                        "They never meet, so no point is on both.",
                        "None", "One", "Two", "Infinitely many"),
                    Q.Choose("Which picture belongs to a system with infinitely many solutions?",
                        "Every point of the line solves both equations.",
                        "Two equations for the same line", "Two parallel lines", "Two lines that cross", "Two lines at a right angle")),

                S("Row operations",
                    new[] { "Writing only the numbers", "Three safe moves", "Clearing a column" },
                    "The letters never change, so write only the numbers. x + 2y = 5 and 3x + 4y = 11 become the rows (1, 2 | 5) and (3, 4 | 11).\n" +
                    "Three moves keep the solutions the same: swap two rows, multiply a row by a number other than 0, and add a multiple of one row to another.\n" +
                    "Use them to make zeros below the first number.",
                    "Row 2 minus 3 times row 1: (3, 4 | 11) - 3 * (1, 2 | 5) = (0, -2 | -4). So -2y = -4, y = 2, and x = 1.",
                    P(Q.Num("Take row 2 = (2, 5 | 9) minus 2 times row 1 = (1, 2 | 4). What is the new second number of row 2?", "1",
                            "5 - 2 * 2 = 1. The whole new row is (0, 1 | 1).")
                        .WithHint("Work out 5 minus 2 times 2.")
                        .Verify(() => 5 - 2 * 2.0)),
                    Q.Num("Row 1 is (1, 3 | 2) and row 2 is (4, 1 | 6). How many times row 1 must you subtract, so that row 2 starts with 0?", "4",
                        "4 - 4 * 1 = 0.")
                        .Verify(() => 4 / 1.0),
                    Q.Num("Take row 2 = (3, 1 | 7) minus 3 times row 1 = (1, 2 | 4). What is its new right side?", "-5",
                        "7 - 3 * 4 = -5.")
                        .Verify(() => 7 - 3 * 4.0),
                    Q.Num("The rows are (1, 2 | 5) and (0, 3 | 6). What is x?", "1",
                        "3y = 6 gives y = 2, and x = 5 - 4 = 1.")
                        .Verify(() => Solve(Rows(V(1, 2), V(0, 3)), V(5, 6))[0]),
                    Q.Choose("Which move can change the solutions?",
                        "0 = 0 says nothing, so an equation would be lost.",
                        "Multiplying a row by 0", "Swapping two rows", "Multiplying a row by 5", "Adding one row to another"),
                    Q.Choose("Why may you add one equation to another?",
                        "You add equal things to both sides, and subtracting them again brings you back.",
                        "Both sides stay equal, and you can undo it", "The numbers always get smaller", "All unknowns are equal", "The right sides are always 0")),

                S("Staircase form",
                    new[] { "Pivots", "Solving from the bottom up", "Three unknowns" },
                    "Keep clearing until the rows look like a staircase: each row starts farther to the right than the one above. Its first number that isn't 0 is a pivot.\n" +
                    "Then solve from the bottom up: the last row gives one unknown, the row above gives the next, and so on.\n" +
                    "This way a computer solves systems with thousands of unknowns.",
                    "(1, 1, 1 | 6), (0, 1, 2 | 8), (0, 0, 3 | 9): z = 3, then y = 8 - 6 = 2, then x = 6 - 2 - 3 = 1.",
                    P(Q.Num("The last row is (0, 0, 2 | 10). What is z?", "5",
                            "2z = 10.")
                        .WithHint("The row says 0x + 0y + 2z = 10.")
                        .Verify(() => 10 / 2.0)),
                    Q.Num("The rows are (1, 2, 1 | 8), (0, 1, 1 | 5), (0, 0, 1 | 2). What is y?", "3",
                        "z = 2, so y = 5 - 2 = 3.")
                        .Verify(() => Solve(Rows(V(1, 2, 1), V(0, 1, 1), V(0, 0, 1)), V(8, 5, 2))[1]),
                    Q.Num("The rows are (1, 1, 2 | 9), (0, 1, 1 | 4), (0, 0, 1 | 1). What is x?", "4",
                        "z = 1, y = 3, and x = 9 - 3 - 2 = 4.")
                        .Verify(() => Solve(Rows(V(1, 1, 2), V(0, 1, 1), V(0, 0, 1)), V(9, 4, 1))[0]),
                    Q.Num("x + y + z = 6, y + z = 5 and z = 3. What is y?", "2",
                        "y = 5 - 3 = 2.")
                        .Verify(() => Solve(Rows(V(1, 1, 1), V(0, 1, 1), V(0, 0, 1)), V(6, 5, 3))[1]),
                    Q.Choose("What is a pivot?",
                        "Pivots are the edges of the staircase.",
                        "The first number that isn't 0 in a row of the staircase", "The largest number in the matrix", "The last number in a row", "The number of unknowns"),
                    Q.Choose("In which order do you solve a staircase system?",
                        "The last row has the fewest unknowns.",
                        "From the last row up", "From the first row down", "The longest row first", "Each row by itself, in any order")),

                S("Free variables",
                    new[] { "Columns without a pivot", "Counting them", "Writing all solutions" },
                    "If a column has no pivot, its unknown is free: you may pick it as you like, and the others follow.\n" +
                    "Number of free variables = unknowns - pivots. One free variable gives a whole line of solutions, two give a plane.\n" +
                    "Name the free one t, and write the others with it.",
                    "x + 2y = 4 alone: y is free. Set y = t, then x = 4 - 2t. So (4, 0), (2, 1) and (0, 2) are all solutions.",
                    P(Q.Num("A system has 5 unknowns, 3 pivots and no impossible row. How many free variables are there?", "2",
                            "5 - 3 = 2.")
                        .WithHint("Unknowns minus pivots.")
                        .Verify(() => 5 - 3.0)),
                    Q.Num("x + 3y = 10 with y = t. What is x at t = 2?", "4",
                        "x = 10 - 3t = 4.")
                        .Verify(() => Solve(Rows(V(1, 3), V(0, 1)), V(10, 2))[0]),
                    Q.Num("x + y + z = 1 is the only equation. How many free variables are there?", "2",
                        "3 unknowns and 1 pivot. The solutions form a plane.")
                        .Verify(() => 3 - Rank(V(1, 1, 1))),
                    Q.Expr("x - 2y = 3 with y = t. What is x, in terms of t?", "3 + 2t",
                        "x = 3 + 2y, and y is t.")
                        .Verify(t => Solve(Rows(V(1, -2), V(0, 1)), V(3, t))[0]),
                    Q.Choose("A system has solutions and exactly one free variable. What do all its solutions form?",
                        "One number t moves you along one direction.",
                        "A line", "A single point", "A plane", "Two points"),
                    Q.Choose("Can a system with more unknowns than equations have exactly one solution?",
                        "There are fewer pivots than unknowns.",
                        "No, because at least one unknown is free", "Yes, always", "Yes, if all its numbers are positive", "Only if all right sides are 0")),

                S("None, one or many",
                    new[] { "An impossible row", "Right sides that are 0", "Where systems come from" },
                    "A row like (0, 0 | 5) says 0 = 5. That is impossible, so there is no solution.\n" +
                    "Without such a row there is one: exactly one if every unknown has a pivot, and infinitely many if some unknown is free.\n" +
                    "If all right sides are 0, then all unknowns 0 is always a solution. Traffic, circuits and recipes all lead to systems like these.",
                    "x + y = 2 and 2x + 2y = 5: row 2 minus 2 times row 1 is (0, 0 | 1). 0 = 1 is impossible, so the lines are parallel.",
                    P(Q.Num("The last row is (0, 0 | k - 4). For which k does the system have a solution?", "4",
                            "0 = k - 4 must be true.")
                        .WithHint("The row says 0 = k - 4.")
                        .Verify(() => 4)),
                    Q.Num("x + 2y = 3 and 2x + 4y = k. For which k are there solutions?", "6",
                        "The second equation must be twice the first.")
                        .Verify(() => 2 * 3.0),
                    Q.Num("x + 2y = 1 and 3x + ky = 5. For which k is there no solution?", "6",
                        "Then the left side is 3 times the first one, but 5 isn't 3 times 1: the lines are parallel.")
                        .Verify(() => 3 * 2.0),
                    Q.Num("30 cars per minute reach a corner. 12 turn left, x turn right, and x drive straight on. What is x?", "9",
                        "12 + 2x = 30 gives x = 9. What comes in must go out.")
                        .Verify(() => (30 - 12) / 2.0),
                    Q.Choose("The last row is (0, 0, 0 | 7). What does that mean?",
                        "0 = 7 is impossible.",
                        "There is no solution", "z = 7", "There are infinitely many solutions", "There is exactly one solution"),
                    Q.Choose("All right sides are 0. What do you know at once?",
                        "0 = 0 is true in every row. There may be more solutions.",
                        "All unknowns 0 is a solution", "There is no solution", "There are infinitely many solutions", "Every number is a solution")),
            },
            examPool: new[]
            {
                Q.Num("3x + y = 11 and x + y = 5. What is x?", "3",
                    "Subtracting gives 2x = 6.")
                    .Verify(() => Solve(Rows(V(3, 1), V(1, 1)), V(11, 5))[0]),
                Q.Num("2x + 3y = 13 and x - y = -1. What is y?", "3",
                    "x = y - 1, so 2y - 2 + 3y = 13 and y = 3.")
                    .Verify(() => Solve(Rows(V(2, 3), V(1, -1)), V(13, -1))[1]),
                Q.Num("The rows are (1, 1, 1 | 10), (0, 1, 2 | 8), (0, 0, 1 | 3). What is x?", "5",
                    "z = 3, y = 2, and x = 10 - 2 - 3 = 5.")
                    .Verify(() => Solve(Rows(V(1, 1, 1), V(0, 1, 2), V(0, 0, 1)), V(10, 8, 3))[0]),
                Q.Num("A system has 6 unknowns, 4 pivots and no impossible row. How many free variables are there?", "2",
                    "6 - 4 = 2.")
                    .Verify(() => 6 - 4.0),
                Q.Num("x + y = 3 and 4x + 4y = k. For which k are there solutions?", "12",
                    "The second equation must be 4 times the first.")
                    .Verify(() => 4 * 3.0),
                Q.Num("Adults pay 5 dollars, and children pay 3. Ten people pay 42 dollars. How many adults are there?", "6",
                    "a + c = 10 and 5a + 3c = 42. Subtract 3 times the first: 2a = 12.")
                    .Verify(() => Solve(Rows(V(1, 1), V(5, 3)), V(10, 42))[0]),
            });
    }
}
