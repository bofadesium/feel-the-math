using static FeelTheMath.Learning.CourseChecks;
using static FeelTheMath.Learning.CourseParts;

namespace FeelTheMath.Learning.LinearAlgebra
{
    public static partial class LinearAlgebra2Course
    {
        private static Unit Unit3() => new Unit(3, "Orthogonality", "Orthogonality",
            "Right angles make everything easier: shadows, the closest point, and grids where coordinates come for free.",
            quizAfter: new[] { 1, 3 },
            sections: new[]
            {
                S("Right angles in any dimension",
                    new[] { "Dot product 0", "Length and distance", "Pythagoras" },
                    "Two vectors are orthogonal if their dot product is 0. That works with 2, 3 or 1000 numbers.\n" +
                    "The length of v is sqrt(v dot v), and the distance between v and w is the length of v - w.\n" +
                    "For orthogonal vectors Pythagoras holds: |v + w|^2 = |v|^2 + |w|^2.",
                    "(1, 2, 2, 0) dot (2, -1, 0, 5) = 2 - 2 = 0, so they are orthogonal. The first one has the length sqrt(1 + 4 + 4) = 3.",
                    P(Q.Num("(1, 2, k) and (3, -1, 1) are orthogonal. What is k?", "-1",
                            "3 - 2 + k = 0.")
                        .WithHint("Set the dot product to 0.")
                        .Verify(() => -Dot(V(1, 2), V(3, -1)))),
                    Q.Num("What is the length of (1, 1, 1, 1)?", "2",
                        "sqrt(4) = 2.")
                        .Verify(() => Length(1, 1, 1, 1)),
                    Q.Num("v and w are orthogonal, |v| = 3 and |w| = 4. What is |v + w|?", "5",
                        "sqrt(9 + 16) = 5.")
                        .Verify(() => Length(3, 4)),
                    Q.Num("What is the distance between (1, 0, 2, 5) and (3, 1, 0, 5)?", "3",
                        "The difference is (2, 1, -2, 0), and its length is 3.")
                        .Verify(() => Length(3 - 1, 1 - 0, 0 - 2, 5 - 5)),
                    Q.Choose("How do you check that a vector is orthogonal to a whole plane?",
                        "Everything else in the plane is a mix of the two.",
                        "Test it with two independent vectors of the plane", "Test it with one vector of the plane", "Measure its length", "You have to test every vector"),
                    Q.Choose("Some vectors, none of them 0, are all orthogonal to each other. What follows?",
                        "None of them has a part along another.",
                        "They are independent", "They have the same length", "They are dependent", "They lie on one line")),

                S("Projection",
                    new[] { "The shadow on a line", "The closest point", "What is left over" },
                    "The projection of b onto a is the shadow of b on the line through a: p = (a dot b)/(a dot a) * a. It is the closest point to b on that line.\n" +
                    "What is left over, b - p, is perpendicular to a.\n" +
                    "If a has the length 1, it is just p = (a dot b) a.",
                    "b = (3, 4) onto a = (1, 1): (a dot b)/(a dot a) = 7/2, so p = (7/2, 7/2). The rest (-1/2, 1/2) is perpendicular to a.",
                    P(Q.Num("Project (5, 2) onto (1, 0). What is the first number of the result?", "5",
                            "The shadow on the x axis is (5, 0).")
                        .WithHint("The light comes from straight above the x axis.")
                        .Verify(() => Nearest(Rows(V(1), V(0)), V(5, 2))[0])),
                    Q.Num("Project (3, 1) onto (1, 1). What is the first number of the result?", "2",
                        "(3 + 1)/2 = 2, so the result is (2, 2).")
                        .Verify(() => Nearest(Rows(V(1), V(1)), V(3, 1))[0]),
                    Q.Num("Project (1, 2, 6) onto (1, 1, 1). What is the first number of the result?", "3",
                        "9/3 = 3: the average of the three numbers.")
                        .Verify(() => Nearest(Rows(V(1), V(1), V(1)), V(1, 2, 6))[0]),
                    Q.Num("How far is (3, 4) from the line through (1, 0)?", "4",
                        "The shadow is (3, 0), and (0, 4) is left over.")
                        .Verify(() => Lowest(t => Length(3 - t, 4), -10, 10)),
                    Q.Choose("p is the projection of b onto a line. What is true about b - p?",
                        "The shortest way to a line meets it at a right angle.",
                        "It is perpendicular to the line", "It lies on the line", "It is always 0", "It is as long as b"),
                    Q.Choose("When is the projection of b onto a the zero vector?",
                        "Then a dot b = 0.",
                        "When b is perpendicular to a", "When b is parallel to a", "When b is longer than a", "Never")),

                S("Orthonormal bases",
                    new[] { "Length 1 and perpendicular", "Coordinates for free", "Shadows on a plane" },
                    "In an orthonormal basis all vectors have the length 1 and are perpendicular to each other.\n" +
                    "Then you needn't solve a system: the coordinate of v along q is just v dot q.\n" +
                    "To project onto a plane, add up the shadows on its orthonormal basis: p = (b dot q1) q1 + (b dot q2) q2.",
                    "q1 = (3/5, 4/5) and q2 = (-4/5, 3/5). The coordinates of (5, 10) are 3 + 8 = 11 and -4 + 6 = 2.",
                    P(Q.Num("q = (3/5, 4/5) belongs to an orthonormal basis. What is the coordinate of (10, 5) along q?", "10",
                            "6 + 4 = 10.")
                        .WithHint("Take the dot product.")
                        .Verify(() => Solve(Rows(V(0.6, -0.8), V(0.8, 0.6)), V(10, 5))[0])),
                    Q.Num("q1 = (1, 0, 0) and q2 = (0, 0, 1). Project (4, 7, 9) onto their plane. What is the third number of the result?", "9",
                        "The result is (4, 0, 9).")
                        .Verify(() => Nearest(Rows(V(1, 0), V(0, 0), V(0, 1)), V(4, 7, 9))[1]),
                    Q.Num("In an orthonormal basis, v has the coordinates 2, 3 and 6. What is the length of v?", "7",
                        "Pythagoras: sqrt(4 + 9 + 36) = 7.")
                        .Verify(() => Length(2, 3, 6)),
                    Q.Num("(k, 4/5) has the length 1, and k is positive. What is k?", "3/5",
                        "k^2 = 1 - 16/25 = 9/25.")
                        .Verify(() => System.Math.Sqrt(1 - 0.64)),
                    Q.Choose("Why are orthonormal bases so handy?",
                        "No system to solve.",
                        "Each coordinate is a single dot product", "They have fewer vectors", "All coordinates are 1", "They contain the zero vector"),
                    Q.Choose("Which of these is an orthonormal basis of the plane?",
                        "Both have the length 1, and the dot product is 0.",
                        "(0, 1) and (-1, 0)", "(1, 1) and (1, -1)", "(1, 0) and (1, 1)", "(2, 0) and (0, 2)")),

                S("Gram-Schmidt",
                    new[] { "Take off the shadows", "Then make the length 1", "A = QR" },
                    "Gram-Schmidt turns any basis into an orthonormal one. Keep the first vector. From each next one, take off its shadows on the ones before. What is left is perpendicular to them.\n" +
                    "At the end, divide each vector by its length.\n" +
                    "Written with matrices this is A = QR, and computers use it all the time.",
                    "v1 = (1, 1) and v2 = (3, 1): the shadow of v2 on v1 is (2, 2), and (3, 1) - (2, 2) = (1, -1). Indeed, (1, 1) dot (1, -1) = 0.",
                    P(Q.Num("v1 = (1, 0) and v2 = (4, 3). Take the shadow on v1 off v2. What is the second number of what is left?", "3",
                            "(4, 3) - (4, 0) = (0, 3).")
                        .WithHint("The shadow of (4, 3) on the x axis is (4, 0).")
                        .Verify(() => 3 - 0 * Nearest(Rows(V(1), V(0)), V(4, 3))[0])),
                    Q.Num("v1 = (1, 1) and v2 = (5, 1). Take the shadow on v1 off v2. What is the first number of what is left?", "2",
                        "The shadow is (3, 3), and (5, 1) - (3, 3) = (2, -2).")
                        .Verify(() => 5 - Nearest(Rows(V(1), V(1)), V(5, 1))[0]),
                    Q.Num("v1 = (1, 2) and v2 = (3, 1). Which multiple of v1 must you take off v2?", "1",
                        "(v1 dot v2)/(v1 dot v1) = 5/5 = 1.")
                        .Verify(() => Nearest(Rows(V(1), V(2)), V(3, 1))[0]),
                    Q.Num("Gram-Schmidt leaves (0, 6, 8). By which number do you divide it to get the length 1?", "10",
                        "Its length is sqrt(36 + 64) = 10.")
                        .Verify(() => Length(0, 6, 8)),
                    Q.Choose("What does Gram-Schmidt take off each new vector?",
                        "Then nothing along the old ones is left.",
                        "Its shadows on the vectors before", "Its length", "The first vector", "Its largest number"),
                    Q.Choose("In Gram-Schmidt a vector becomes 0. What does that tell you?",
                        "All of it was shadow.",
                        "It was a mix of the vectors before", "It was perpendicular to the others", "It was the longest one", "Nothing, that can't happen")),

                S("Matrices that keep lengths",
                    new[] { "Q^T Q = I", "Turns and mirrors", "The easiest inverse" },
                    "A square matrix Q with orthonormal columns is called orthogonal. It keeps all lengths and angles: it only turns or flips.\n" +
                    "Its inverse is free: Q^-1 = Q^T, so just swap rows and columns.\n" +
                    "Its determinant is 1 for a turn, and -1 for a flip.",
                    "The rows (3/5, -4/5), (4/5, 3/5): both columns have the length 1, and their dot product is 0. It is a turn, and (5, 0) goes to (3, 4).",
                    P(Q.Num("Q is orthogonal, and v has the length 7. What is the length of Qv?", "7",
                            "Q keeps lengths.")
                        .WithHint("Turning something doesn't make it longer.")
                        .Verify(() => Length(Times(Rows(V(0.6, -0.8), V(0.8, 0.6)), V(7, 0))))),
                    Q.Num("Q is orthogonal, and v dot w = 4. What is (Qv) dot (Qw)?", "4",
                        "Lengths and angles stay, so the dot product stays.")
                        .Verify(() => { var q = Rows(V(0.6, -0.8), V(0.8, 0.6)); return Dot(Times(q, V(1, 1)), Times(q, V(3, 1))); }),
                    Q.Num("Q has the rows (0, -1) and (1, 0). What is the top right number of its inverse?", "1",
                        "The inverse is the transpose: the rows (0, 1) and (-1, 0).")
                        .Verify(() => Solve(Rows(V(0, -1), V(1, 0)), V(0, 1))[0]),
                    Q.Num("A mirror at a line is an orthogonal matrix. What is its determinant?", "-1",
                        "Areas stay, but the plane is flipped.")
                        .Verify(() => Det(V(1, 0), V(0, -1))),
                    Q.Choose("What is the inverse of an orthogonal matrix Q?",
                        "Q^T Q = I.",
                        "Its transpose", "Q itself, always", "-Q", "It has none"),
                    Q.Choose("Why do computers like orthogonal matrices?",
                        "Small rounding errors keep their size, too.",
                        "They don't make errors larger", "They contain only zeros", "They are always small", "They have no inverse")),
            },
            examPool: new[]
            {
                Q.Num("(2, k, 1) and (1, 3, 4) are orthogonal. What is k?", "-2",
                    "2 + 3k + 4 = 0.")
                    .Verify(() => -(2 * 1 + 1 * 4) / 3.0),
                Q.Num("What is the length of (1, 2, 4, 2)?", "5",
                    "sqrt(1 + 4 + 16 + 4) = 5.")
                    .Verify(() => Length(1, 2, 4, 2)),
                Q.Num("Project (7, 1) onto (1, 1). What is the first number of the result?", "4",
                    "(7 + 1)/2 = 4.")
                    .Verify(() => Nearest(Rows(V(1), V(1)), V(7, 1))[0]),
                Q.Num("q = (4/5, 3/5) belongs to an orthonormal basis. What is the coordinate of (10, 5) along q?", "11",
                    "8 + 3 = 11.")
                    .Verify(() => Solve(Rows(V(0.8, -0.6), V(0.6, 0.8)), V(10, 5))[0]),
                Q.Num("v1 = (1, 1) and v2 = (0, 6). Take the shadow on v1 off v2. What is the second number of what is left?", "3",
                    "The shadow is (3, 3), and (0, 6) - (3, 3) = (-3, 3).")
                    .Verify(() => 6 - Nearest(Rows(V(1), V(1)), V(0, 6))[0]),
                Q.Num("Q is orthogonal and sends (3, 4) to (k, 0) with a positive k. What is k?", "5",
                    "The length stays 5.")
                    .Verify(() => Length(3, 4)),
            });
    }
}
