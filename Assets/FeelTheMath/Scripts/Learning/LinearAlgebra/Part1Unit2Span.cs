using static FeelTheMath.Learning.CourseChecks;
using static FeelTheMath.Learning.CourseParts;

namespace FeelTheMath.Learning.LinearAlgebra
{
    public static partial class LinearAlgebra1Course
    {
        private static Unit Unit2() => new Unit(2, "Vectors, span and independence", "Span and independence",
            "What can you mix from a few arrows, and which of them could you leave out?",
            quizAfter: new[] { 1, 3 },
            sections: new[]
            {
                S("Mixing vectors",
                    new[] { "Linear combinations", "Weights", "Finding the weights" },
                    "A linear combination stretches some vectors and adds them up: c v + d w. The numbers c and d are the weights.\n" +
                    "Think of a recipe: c scoops of v, and d scoops of w.\n" +
                    "To find the weights for a goal b, solve c v + d w = b. That is a linear system.",
                    "2 * (1, 3) + 1 * (4, 0) = (2, 6) + (4, 0) = (6, 6).",
                    P(Q.Num("What is the first number of 3 * (2, 1) + 2 * (1, 5)?", "8",
                            "3 * 2 + 2 * 1 = 8.")
                        .WithHint("Only the first numbers count: 2 and 1.")
                        .Verify(() => Times(Rows(V(2, 1), V(1, 5)), V(3, 2))[0])),
                    Q.Num("What is the second number of 4 * (1, 2) - 1 * (3, 5)?", "3",
                        "4 * 2 - 5 = 3.")
                        .Verify(() => Times(Rows(V(1, 3), V(2, 5)), V(4, -1))[1]),
                    Q.Num("c * (1, 1) + d * (1, -1) = (8, 2). What is c?", "5",
                        "c + d = 8 and c - d = 2. Adding gives 2c = 10.")
                        .Verify(() => Solve(Rows(V(1, 1), V(1, -1)), V(8, 2))[0]),
                    Q.Num("c * (1, 0) + d * (3, 1) = (7, 2). What is c?", "1",
                        "d = 2 from the second numbers, and c = 7 - 6 = 1.")
                        .Verify(() => Solve(Rows(V(1, 3), V(0, 1)), V(7, 2))[0]),
                    Q.Choose("Which of these is a linear combination of v and w?",
                        "Stretch each one, and add.",
                        "3v - 2w", "v times w", "v + 1", "The angle between v and w"),
                    Q.Choose("How do you find the weights that mix v and w into b?",
                        "Each number of b gives one equation for the weights.",
                        "Solve a linear system", "Take the dot product of v and w", "Divide b by v", "Compare the lengths")),

                S("Span",
                    new[] { "Everything you can mix", "Line, plane or space", "Is b inside?" },
                    "The span of some vectors is everything you can mix from them.\n" +
                    "One vector spans a line through 0. Two vectors with different directions span a plane. Three can fill the whole space, but only if none lies in the plane of the others.\n" +
                    "b is in the span exactly if the system for its weights has a solution.",
                    "(1, 0, 0) and (0, 1, 0) span the floor z = 0. (2, 5, 0) is in it, but (2, 5, 1) isn't: no mix has a 1 at the end.",
                    P(Q.Num("(3, k) is in the span of (1, 2). What is k?", "6",
                            "3 * (1, 2) = (3, 6).")
                        .WithHint("Which multiple of (1, 2) starts with 3?")
                        .Verify(() => 3 * 2.0)),
                    Q.Num("(1, 0, 1) and (0, 1, 1) span a plane, and (2, 3, k) is in it. What is k?", "5",
                        "The weights are 2 and 3, so the third number is 2 + 3 = 5.")
                        .Verify(() => Times(Rows(V(1, 0), V(0, 1), V(1, 1)), V(2, 3))[2]),
                    Q.Num("What is the smallest number of vectors that can span the whole 3D space?", "3",
                        "Each vector adds at most one new direction.")
                        .Verify(() => Rank(V(1, 0, 0), V(0, 1, 0), V(0, 0, 1))),
                    Q.Num("(6, k) is in the span of (2, -5). What is k?", "-15",
                        "3 * (2, -5) = (6, -15).")
                        .Verify(() => 6 / 2.0 * -5),
                    Q.Choose("What do (1, 2) and (2, 4) span?",
                        "The second is just twice the first.",
                        "A line, because both point the same way", "The whole plane", "Only these two points", "A triangle"),
                    Q.Choose("In which spans is the zero vector?",
                        "Take all weights 0.",
                        "In every one", "In none", "Only in planes", "Only if one of the vectors is 0")),

                S("A matrix times a vector",
                    new[] { "Mixing columns", "Rows and dot products", "Ax = b" },
                    "A times x mixes the columns of A, and the numbers in x are the weights.\n" +
                    "Faster to compute: each number of the result is a row of A dot x.\n" +
                    "So a whole system can be written as Ax = b: which mix of the columns gives b?",
                    "A has the rows (1, 2) and (3, 4), and x = (5, 1). The columns give 5 * (1, 3) + 1 * (2, 4) = (7, 19). The rows give 5 + 2 = 7 and 15 + 4 = 19.",
                    P(Q.Num("A has the rows (2, 1) and (0, 3). What is the first number of A times (4, 5)?", "13",
                            "2 * 4 + 1 * 5 = 13.")
                        .WithHint("Take the first row dot (4, 5).")
                        .Verify(() => Times(Rows(V(2, 1), V(0, 3)), V(4, 5))[0])),
                    Q.Num("A has the rows (1, -1) and (2, 5). What is the second number of A times (3, 2)?", "16",
                        "2 * 3 + 5 * 2 = 16.")
                        .Verify(() => Times(Rows(V(1, -1), V(2, 5)), V(3, 2))[1]),
                    Q.Num("A has the columns (1, 4) and (2, 0). What is the first number of A times (3, 2)?", "7",
                        "3 * 1 + 2 * 2 = 7.")
                        .Verify(() => Times(Rows(V(1, 2), V(4, 0)), V(3, 2))[0]),
                    Q.Num("A has the rows (1, 2) and (3, 1), and Ax = (5, 5). What is the first number of x?", "1",
                        "x + 2y = 5 and 3x + y = 5 give x = 1 and y = 2.")
                        .Verify(() => Solve(Rows(V(1, 2), V(3, 1)), V(5, 5))[0]),
                    Q.Choose("What is A times (0, 1)?",
                        "None of the first column, and one of the second.",
                        "The second column of A", "The second row of A", "The first column of A", "The zero vector"),
                    Q.Choose("When does Ax = b have a solution?",
                        "Ax is always a mix of the columns.",
                        "When b is in the span of the columns of A", "When b is longer than the columns of A", "When A has more rows than columns", "Always")),

                S("Linear independence",
                    new[] { "Nothing to spare", "The test", "Too many vectors" },
                    "Vectors are independent if none of them is a mix of the others. Each one opens a new direction.\n" +
                    "Test: mix them to 0. If only the weights 0 do that, they are independent. If other weights do it, too, they are dependent.\n" +
                    "In the plane, three vectors are always dependent. In space, four are.",
                    "(1, 2), (3, 1) and (4, 3): the third is the sum of the first two, so they are dependent. The first two alone are independent.",
                    P(Q.Num("(2, 3) and (6, k) are dependent. What is k?", "9",
                            "3 * (2, 3) = (6, 9).")
                        .WithHint("One must be a multiple of the other.")
                        .Verify(() => 6 / 2.0 * 3)),
                    Q.Num("What is the largest number of independent vectors in the plane?", "2",
                        "A third one is always a mix of the first two.")
                        .Verify(() => Rank(V(1, 0), V(0, 1), V(5, 3))),
                    Q.Num("(1, 0, 2), (0, 1, 1) and (1, 1, k) are dependent. What is k?", "3",
                        "The third must be the sum of the first two.")
                        .Verify(() => -Det(V(1, 0, 2), V(0, 1, 1), V(1, 1, 0))),
                    Q.Num("(k, 2) and (9, 6) are dependent. What is k?", "3",
                        "(9, 6) is 3 times (3, 2).")
                        .Verify(() => 9 * 2 / 6.0),
                    Q.Choose("v and w are independent. Which weights give c v + d w = 0?",
                        "That is what independent means.",
                        "Only c = 0 and d = 0", "Only c = 1 and d = 1", "Any c and d", "None at all"),
                    Q.Choose("One of the vectors in a set is the zero vector. What is the set?",
                        "5 times the zero vector is 0, too, and 5 is not 0.",
                        "Dependent", "Independent", "It depends on the other vectors", "Empty")),

                S("All solutions at once",
                    new[] { "A point plus directions", "Adding solutions of Ax = 0", "The same shape, moved" },
                    "If p is one solution of Ax = b, you get all of them by adding the solutions h of Ah = 0: x = p + h.\n" +
                    "That works because A(p + h) = b + 0.\n" +
                    "So the solutions of Ax = b have the same shape as those of Ax = 0. They are only moved away from the origin by p.",
                    "x + y = 4: one solution is (4, 0), and x + y = 0 has all multiples of (-1, 1). So all solutions are (4, 0) + t * (-1, 1).",
                    P(Q.Num("All solutions are (3, 1) + t * (2, 5). What is the second number at t = 2?", "11",
                            "1 + 2 * 5 = 11.")
                        .WithHint("Start at 1, and add 5 twice.")
                        .Verify(() => 1 + 2 * 5.0)),
                    Q.Num("The solutions of x + 3y = 6 are (6, 0) + t * (k, 1). What is k?", "-3",
                        "The direction must solve x + 3y = 0.")
                        .Verify(() => Solve(Rows(V(1, 3), V(0, 1)), V(0, 1))[0]),
                    Q.Num("The solutions of 2x - y = 5 are (k, 1) + t * (1, 2). What is k?", "3",
                        "2k - 1 = 5.")
                        .Verify(() => Solve(Rows(V(2, -1), V(0, 1)), V(5, 1))[0]),
                    Q.Num("p and q both solve x + 4y = 9. What does x + 4y give for their difference p - q?", "0",
                        "9 - 9 = 0. Two solutions differ by a solution of the system with the right side 0.")
                        .Verify(() => Dot(V(1, 4), V(9 - 1, 0 - 2))),
                    Q.Choose("Ax = 0 has only the solution 0, and Ax = b has a solution. How many does it have?",
                        "There is nothing to add to the one you have.",
                        "Exactly one", "Two", "None", "Infinitely many"),
                    Q.Choose("How do the solutions of Ax = b lie, compared with those of Ax = 0?",
                        "Every solution is moved by the same p.",
                        "Parallel to them, but moved", "At a right angle to them", "They are the same", "Twice as far apart")),
            },
            examPool: new[]
            {
                Q.Num("What is the second number of 2 * (3, 4) - 3 * (1, 2)?", "2",
                    "8 - 6 = 2.")
                    .Verify(() => Times(Rows(V(3, 1), V(4, 2)), V(2, -3))[1]),
                Q.Num("c * (1, 2) + d * (3, 1) = (5, 5). What is c?", "2",
                    "c + 3d = 5 and 2c + d = 5 give c = 2 and d = 1.")
                    .Verify(() => Solve(Rows(V(1, 3), V(2, 1)), V(5, 5))[0]),
                Q.Num("A has the rows (3, 1) and (2, 4). What is the second number of A times (2, 5)?", "24",
                    "2 * 2 + 4 * 5 = 24.")
                    .Verify(() => Times(Rows(V(3, 1), V(2, 4)), V(2, 5))[1]),
                Q.Num("(4, 6) and (k, 9) are dependent. What is k?", "6",
                    "9 is 6 times 3/2, and 4 times 3/2 is 6.")
                    .Verify(() => 4 * 9 / 6.0),
                Q.Num("(1, 1, 0) and (0, 1, 1) span a plane, and (4, k, 3) is in it. What is k?", "7",
                    "The weights are 4 and 3, so k = 4 + 3.")
                    .Verify(() => Times(Rows(V(1, 0), V(1, 1), V(0, 1)), V(4, 3))[1]),
                Q.Num("All solutions are (1, 0, 2) + t * (3, 1, -1). What is the third number at t = 4?", "-2",
                    "2 - 4 = -2.")
                    .Verify(() => 2 - 4.0),
            });
    }
}
