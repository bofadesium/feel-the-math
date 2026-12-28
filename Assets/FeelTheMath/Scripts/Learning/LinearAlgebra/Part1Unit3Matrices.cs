using System;
using static FeelTheMath.Learning.CourseChecks;
using static FeelTheMath.Learning.CourseParts;

namespace FeelTheMath.Learning.LinearAlgebra
{
    public static partial class LinearAlgebra1Course
    {
        private static Unit Unit3() => new Unit(3, "Matrices as transformations", "Matrices at work",
            "A matrix is a machine that turns, stretches or flips the whole plane. Run two in a row, or run one backward.",
            quizAfter: new[] { 1, 3 },
            sections: new[]
            {
                S("Matrices move things",
                    new[] { "Where the unit vectors go", "Reading the columns", "The whole grid" },
                    "A matrix is a machine: a vector goes in, and a moved vector comes out. It turns, stretches or flips the whole grid.\n" +
                    "Its columns say where (1, 0) and (0, 1) land. Everything else follows from that.\n" +
                    "Grid lines stay straight and evenly spaced, and the origin stays where it is.",
                    "The columns (2, 0) and (0, 3) make everything twice as wide and three times as high. (1, 1) lands on (2, 3).",
                    P(Q.Num("A sends (1, 0) to (3, 1), and (0, 1) to (2, 5). Where does (1, 1) land? Give its first number.", "5",
                            "(1, 1) is one of each, so it lands on (3, 1) + (2, 5) = (5, 6).")
                        .WithHint("(1, 1) = (1, 0) + (0, 1).")
                        .Verify(() => Times(Rows(V(3, 2), V(1, 5)), V(1, 1))[0])),
                    Q.Num("A sends (1, 0) to (2, 1), and (0, 1) to (-1, 4). So (3, 2) lands on (4, k). What is k?", "11",
                        "3 * 1 + 2 * 4 = 11.")
                        .Verify(() => Times(Rows(V(2, -1), V(1, 4)), V(3, 2))[1]),
                    Q.Num("A matrix makes everything 4 times as wide, and leaves all heights alone. What is the top left number of the matrix?", "4",
                        "(1, 0) lands on (4, 0), and that is the first column.")
                        .Verify(() => 4),
                    Q.Num("A has the rows (0, -1) and (1, 0). Where does (5, 2) land? Give its first number.", "-2",
                        "0 * 5 - 1 * 2 = -2.")
                        .Verify(() => Times(Rows(V(0, -1), V(1, 0)), V(5, 2))[0]),
                    Q.Choose("What does the second column of a 2 by 2 matrix say?",
                        "A times (0, 1) is the second column.",
                        "Where (0, 1) lands", "Where (1, 0) lands", "Where the origin lands", "How long every vector becomes"),
                    Q.Choose("Where does every matrix send the zero vector?",
                        "0 of each column is 0.",
                        "To the zero vector", "To its first column", "To (1, 1)", "That depends on the matrix")),

                S("Turns, flips and shears",
                    new[] { "Rotation", "Reflection", "Shear and projection" },
                    "Rotation by an angle a has the rows (cos a, -sin a) and (sin a, cos a).\n" +
                    "A mirror at the x axis sends (x, y) to (x, -y). A shear sends (x, y) to (x + ky, y), like pushing a deck of cards sideways.\n" +
                    "A projection onto the x axis sends (x, y) to (x, 0). It flattens the plane, and there is no way back.",
                    "A quarter turn to the left: cos a = 0 and sin a = 1, so the rows are (0, -1) and (1, 0). It sends (1, 0) to (0, 1).",
                    P(Q.Num("Turn (3, 0) to the left by 90 degrees. What is the second number of the result?", "3",
                            "It points straight up now: (0, 3).")
                        .WithHint("From the right to straight up.")
                        .Verify(() => 3 * Math.Sin(Math.PI / 2))),
                    Q.Num("Mirror (4, 7) at the x axis. What is its second number now?", "-7",
                        "(x, y) goes to (x, -y).")
                        .Verify(() => Times(Rows(V(1, 0), V(0, -1)), V(4, 7))[1]),
                    Q.Num("A shear sends (x, y) to (x + 2y, y). What is the first number of the image of (1, 3)?", "7",
                        "1 + 2 * 3 = 7.")
                        .Verify(() => Times(Rows(V(1, 2), V(0, 1)), V(1, 3))[0]),
                    Q.Num("Turn (2, 0) to the left by 60 degrees. What is the first number of the result?", "1",
                        "2 * cos(60 degrees) = 1.")
                        .Verify(() => 2 * Math.Cos(Math.PI / 3)),
                    Q.Choose("Which of these can't be undone?",
                        "Many points land on the same spot, and nobody can tell them apart afterwards.",
                        "Projecting everything onto a line", "Turning by 30 degrees", "Mirroring", "Making everything twice as large"),
                    Q.Choose("What does the matrix with the rows (-1, 0) and (0, -1) do?",
                        "Every vector goes to its opposite.",
                        "It turns everything by 180 degrees", "It mirrors at the x axis", "It leaves everything as it is", "It flattens the plane")),

                S("One after another",
                    new[] { "Multiplying matrices", "Rows times columns", "Order matters" },
                    "AB means: first B, then A. The product is the one matrix that does both.\n" +
                    "Each number of AB is a row of A dot a column of B.\n" +
                    "Order matters: turning and then mirroring is not the same as mirroring and then turning. In general, AB is not BA.",
                    "A has the rows (1, 2), (0, 1), and B has the rows (3, 0), (1, 1). First row of AB: 1 * 3 + 2 * 1 = 5 and 1 * 0 + 2 * 1 = 2.",
                    P(Q.Num("A's first row is (2, 3), and B's first column is (4, 1). What is the top left number of AB?", "11",
                            "2 * 4 + 3 * 1 = 11.")
                        .WithHint("Take the row dot the column.")
                        .Verify(() => Dot(V(2, 3), V(4, 1)))),
                    Q.Num("A has the rows (1, 2) and (3, 4). What is the bottom right number of A times A?", "22",
                        "(3, 4) dot (2, 4) = 6 + 16 = 22.")
                        .Verify(() => Times(Rows(V(1, 2), V(3, 4)), Rows(V(1, 2), V(3, 4)))[1][1]),
                    Q.Num("A has 2 rows and 3 columns, and B has 3 rows and 4 columns. How many columns does AB have?", "4",
                        "AB has the rows of A and the columns of B: 2 by 4.")
                        .Verify(() => Times(Rows(V(1, 2, 3), V(4, 5, 6)), Rows(V(1, 2, 3, 4), V(1, 2, 3, 4), V(1, 2, 3, 4)))[0].Length),
                    Q.Num("A turns by 30 degrees, and B turns by 50 degrees. By how many degrees does AB turn?", "80",
                        "First 50, then 30 more.")
                        .Verify(() => 30 + 50.0),
                    Q.Choose("What does ABx mean?",
                        "The matrix next to x acts first.",
                        "First B moves x, then A moves the result", "First A moves x, then B moves the result", "A and B are added, then x is moved", "x is moved twice by A"),
                    Q.Choose("When can you multiply A times B?",
                        "A row of A must have as many numbers as a column of B.",
                        "When A has as many columns as B has rows", "Always", "Only when both are square", "When A and B have the same number of rows")),

                S("The inverse",
                    new[] { "Undoing a matrix", "The 2 by 2 formula", "Solving with it" },
                    "The inverse A^-1 undoes A: A^-1 A = I. Here I is the identity, the matrix that changes nothing.\n" +
                    "For the rows (a, b), (c, d): swap a and d, change the signs of b and c, and divide everything by ad - bc. If ad - bc = 0, there is no inverse.\n" +
                    "With it, Ax = b has the solution x = A^-1 b.",
                    "The rows (2, 1), (5, 3): ad - bc = 6 - 5 = 1, so the inverse has the rows (3, -1) and (-5, 2).",
                    P(Q.Num("A makes everything 4 times as large. Its inverse has the rows (k, 0) and (0, k). What is k?", "1/4",
                            "Shrinking to a quarter undoes it.")
                        .WithHint("How do you undo times 4?")
                        .Verify(() => Solve(Rows(V(4, 0), V(0, 4)), V(1, 0))[0])),
                    Q.Num("A has the rows (3, 2) and (4, 3). What is the top right number of its inverse?", "-2",
                        "ad - bc = 1, and b changes its sign.")
                        .Verify(() => Solve(Rows(V(3, 2), V(4, 3)), V(0, 1))[0]),
                    Q.Num("A has the rows (1, 2) and (3, k). For which k is there no inverse?", "6",
                        "k - 6 = 0.")
                        .Verify(() => 2 * 3.0),
                    Q.Num("A has the rows (4, 2) and (1, 1). What is the top left number of its inverse?", "1/2",
                        "ad - bc = 2, so it is 1/2.")
                        .Verify(() => Solve(Rows(V(4, 2), V(1, 1)), V(1, 0))[0]),
                    Q.Choose("How do you undo AB, which does first B and then A?",
                        "Like socks and shoes: what you put on last comes off first.",
                        "First A^-1, then B^-1", "First B^-1, then A^-1", "Do AB once more", "It can't be undone"),
                    Q.Choose("What does the identity matrix do to a vector?",
                        "Its columns are (1, 0) and (0, 1): both stay where they are.",
                        "Nothing", "It turns it around", "It gives it the length 1", "It sends it to 0")),

                S("What linear means",
                    new[] { "Two rules", "What isn't linear", "The transpose" },
                    "T is linear if T(u + v) = T(u) + T(v) and T(cu) = cT(u). You may mix first and move then, or the other way around.\n" +
                    "Every linear T from vectors to vectors is a matrix. Moving everything one step to the right isn't linear, because 0 doesn't stay put.\n" +
                    "The transpose A^T turns the rows of A into columns.",
                    "T is linear, T(u) = (1, 2) and T(v) = (3, 0). Then T(2u + v) = 2 * (1, 2) + (3, 0) = (5, 4).",
                    P(Q.Num("T is linear, and T(u) = (2, 3). What is the second number of T(4u)?", "12",
                            "T(4u) = 4T(u) = (8, 12).")
                        .WithHint("T(4u) is 4 times T(u).")
                        .Verify(() => 4 * 3.0)),
                    Q.Num("T is linear, T(1, 0) = (1, 5) and T(0, 1) = (2, -1). What is the second number of T(2, 3)?", "7",
                        "2 * 5 + 3 * (-1) = 7.")
                        .Verify(() => Times(Rows(V(1, 2), V(5, -1)), V(2, 3))[1]),
                    Q.Num("A has the rows (1, 2, 3) and (4, 5, 6). What is the second number in the first row of A^T?", "4",
                        "The first row of A^T is the first column of A: (1, 4).")
                        .Verify(() => 4),
                    Q.Num("T is linear, T(u) = (6, 1) and T(v) = (2, 9). What is the first number of T(u - v)?", "4",
                        "6 - 2 = 4.")
                        .Verify(() => 6 - 2.0),
                    Q.Choose("Which of these is linear?",
                        "Only multiples of x and y, added up. No squares, no products, and nothing added.",
                        "(x, y) goes to (2x, x + y)", "(x, y) goes to (x + 1, y)", "(x, y) goes to (x^2, y)", "(x, y) goes to (xy, 0)"),
                    Q.Choose("A matrix equals its own transpose. What is it called?",
                        "It looks the same when you mirror it at its diagonal.",
                        "Symmetric", "Invertible", "Triangular", "Empty")),
            },
            examPool: new[]
            {
                Q.Num("A sends (1, 0) to (1, 3), and (0, 1) to (4, 2). What is the second number of A times (2, 1)?", "8",
                    "2 * 3 + 1 * 2 = 8.")
                    .Verify(() => Times(Rows(V(1, 4), V(3, 2)), V(2, 1))[1]),
                Q.Num("A has the rows (2, 0) and (1, 3), and B has the rows (1, 4) and (2, 5). What is the bottom left number of AB?", "7",
                    "(1, 3) dot (1, 2) = 7.")
                    .Verify(() => Times(Rows(V(2, 0), V(1, 3)), Rows(V(1, 4), V(2, 5)))[1][0]),
                Q.Num("A has the rows (5, 2) and (2, 1). What is the bottom right number of its inverse?", "5",
                    "ad - bc = 1, and a and d swap places.")
                    .Verify(() => Solve(Rows(V(5, 2), V(2, 1)), V(0, 1))[1]),
                Q.Num("Turn (0, 4) to the left by 90 degrees. What is the first number of the result?", "-4",
                    "Straight up turns to the left: (-4, 0).")
                    .Verify(() => Times(Rows(V(0, -1), V(1, 0)), V(0, 4))[0]),
                Q.Num("A has the rows (2, 3) and (k, 6). For which k is there no inverse?", "4",
                    "12 - 3k = 0.")
                    .Verify(() => 2 * 6 / 3.0),
                Q.Num("T is linear, T(u) = (1, 1) and T(v) = (0, 5). What is the second number of T(3u - v)?", "-2",
                    "3 * 1 - 5 = -2.")
                    .Verify(() => 3 * 1 - 5.0),
            });
    }
}
