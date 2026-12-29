using static FeelTheMath.Learning.CourseChecks;
using static FeelTheMath.Learning.CourseParts;

namespace FeelTheMath.Learning.LinearAlgebra
{
    public static partial class LinearAlgebra1Course
    {
        private static Unit Unit5() => new Unit(5, "Subspaces, basis and rank", "Basis and rank",
            "Worlds inside worlds: how many directions a space has, what a matrix can reach, and what it loses.",
            quizAfter: new[] { 1, 3 },
            sections: new[]
            {
                S("Subspaces",
                    new[] { "You can't leave by mixing", "Through the origin", "Lines and planes" },
                    "A subspace is a set of vectors that you can't leave by mixing: add two of them or stretch one, and you are still inside.\n" +
                    "So it always contains 0. In 3D space the subspaces are: only 0, lines through 0, planes through 0, and the whole space.\n" +
                    "Every span is a subspace.",
                    "The plane x + y + z = 0 is a subspace. The plane x + y + z = 1 isn't, because (0, 0, 0) isn't on it.",
                    P(Q.Num("The line y = 2x + c is a subspace only for one c. For which one?", "0",
                            "Only then it goes through the origin.")
                        .WithHint("A subspace must contain (0, 0).")
                        .Verify(() => 0 - 2 * 0.0)),
                    Q.Num("(2, 1, k) is in the subspace x + y - z = 0. What is k?", "3",
                        "2 + 1 - k = 0.")
                        .Verify(() => Dot(V(1, 1), V(2, 1))),
                    Q.Num("A subspace contains u = (1, 2, 0) and v = (0, 1, 1), so it contains 2u + 3v. What is the second number of that vector?", "7",
                        "2 * 2 + 3 * 1 = 7.")
                        .Verify(() => Times(Rows(V(1, 0), V(2, 1), V(0, 1)), V(2, 3))[1]),
                    Q.Num("A subspace is a line and contains (4, 6). It also contains (2, k). What is k?", "3",
                        "(2, 3) is half of (4, 6).")
                        .Verify(() => 6 * 2 / 4.0),
                    Q.Choose("Which of these is a subspace of the plane?",
                        "It goes through the origin, and mixing two of its points keeps you on it.",
                        "The line y = 5x", "The line y = x + 1", "The circle with radius 1", "All points with x > 0"),
                    Q.Choose("Which vector is in every subspace?",
                        "Stretch any vector by 0.",
                        "The zero vector", "(1, 0, 0)", "Every vector with the length 1", "There is none")),

                S("Basis and dimension",
                    new[] { "Enough, and none to spare", "Counting directions", "Many bases, one number" },
                    "A basis of a space is a set of independent vectors that span it: enough to reach everything, and none to spare.\n" +
                    "A space has many bases, but all of them have the same number of vectors. That number is the dimension.\n" +
                    "A line has the dimension 1, a plane 2, and space 3.",
                    "The plane x + y + z = 0 has the basis (1, -1, 0), (0, 1, -1). Two vectors, so its dimension is 2.",
                    P(Q.Num("What is the dimension of the span of (1, 0, 0) and (0, 0, 1)?", "2",
                            "Two independent vectors span a plane.")
                        .WithHint("How many different directions are these?")
                        .Verify(() => Rank(V(1, 0, 0), V(0, 0, 1)))),
                    Q.Num("What is the dimension of the span of (1, 2), (2, 4) and (3, 6)?", "1",
                        "All three point the same way, so it is a line.")
                        .Verify(() => Rank(V(1, 2), V(2, 4), V(3, 6))),
                    Q.Num("How many vectors are in every basis of a 5-dimensional space?", "5",
                        "That is what dimension means.")
                        .Verify(() => 5),
                    Q.Num("The solutions of x + y + z + w = 0 form a space. What is its dimension?", "3",
                        "4 unknowns and 1 pivot leave 3 free variables.")
                        .Verify(() => 4 - Rank(V(1, 1, 1, 1))),
                    Q.Choose("(1, 0), (0, 1) and (1, 1) span the plane. Why aren't they a basis?",
                        "The third is the sum of the other two.",
                        "They are dependent", "They don't reach every point", "They are too short", "They are a basis"),
                    Q.Choose("What must be true for a basis of a space?",
                        "Enough vectors, and none to spare.",
                        "Its vectors are independent and span the space", "Its vectors have the length 1", "Its vectors are perpendicular", "It contains the zero vector")),

                S("Column space and rank",
                    new[] { "What Ax can reach", "Counting pivots", "Columns that say nothing new" },
                    "The column space of A is the span of its columns: everything that Ax can reach.\n" +
                    "Its dimension is the rank of A, the number of pivots. Rows and columns always have the same rank.\n" +
                    "If the rank is smaller than the number of columns, some columns only repeat what others say.",
                    "The rows (1, 2, 3) and (2, 4, 7) have pivots in columns 1 and 3, so the rank is 2. Column 2 is just twice column 1.",
                    P(Q.Num("After clearing, a matrix has 3 pivots. What is its rank?", "3",
                            "The rank is the number of pivots.")
                        .WithHint("Count the pivots.")
                        .Verify(() => 3)),
                    Q.Num("What is the rank of the matrix with the rows (1, 2) and (3, 6)?", "1",
                        "The second row is 3 times the first.")
                        .Verify(() => Rank(V(1, 2), V(3, 6))),
                    Q.Num("What is the rank of the matrix with the rows (1, 0, 1), (0, 1, 1) and (1, 1, 2)?", "2",
                        "The third row is the sum of the first two.")
                        .Verify(() => Rank(V(1, 0, 1), V(0, 1, 1), V(1, 1, 2))),
                    Q.Num("What is the largest rank that a matrix with 4 rows and 6 columns can have?", "4",
                        "There is at most one pivot in each row.")
                        .Verify(() => Rank(V(1, 0, 0, 0, 5, 6), V(0, 1, 0, 0, 7, 8), V(0, 0, 1, 0, 9, 1), V(0, 0, 0, 1, 2, 3))),
                    Q.Choose("Every column of A is a multiple of its first column, which isn't 0. What is the rank?",
                        "All columns lie on one line.",
                        "1", "0", "The number of columns", "The number of rows"),
                    Q.Choose("What is the column space of A?",
                        "Ax mixes the columns.",
                        "Everything that Ax can give", "All x with Ax = 0", "The number of columns", "The longest column")),

                S("Null space",
                    new[] { "What A sends to 0", "Rank plus null space", "What gets lost" },
                    "The null space of A is all x with Ax = 0: everything that A squashes to nothing.\n" +
                    "Its dimension is the number of free variables. So rank + dimension of the null space = number of columns.\n" +
                    "Each column either adds a new direction, or it opens a new way to cancel.",
                    "The rows (1, 2, 3) and (2, 4, 7) have the rank 2 and 3 columns. So the null space is a line: all multiples of (-2, 1, 0).",
                    P(Q.Num("A has 5 columns and the rank 3. What is the dimension of its null space?", "2",
                            "5 - 3 = 2.")
                        .WithHint("Rank plus null space is the number of columns.")
                        .Verify(() => 5 - 3.0)),
                    Q.Num("A has the rows (1, 3) and (2, 6), and (k, 1) is in its null space. What is k?", "-3",
                        "k + 3 = 0.")
                        .Verify(() => Solve(Rows(V(1, 3), V(0, 1)), V(0, 1))[0]),
                    Q.Num("A has 7 columns, and its null space has the dimension 4. What is its rank?", "3",
                        "7 - 4 = 3.")
                        .Verify(() => 7 - 4.0),
                    Q.Num("A is 3 by 3, and det A = 2. What is the dimension of its null space?", "0",
                        "A can be undone, so only 0 goes to 0.")
                        .Verify(() => 3 - Rank(V(2, 0, 0), V(0, 1, 0), V(0, 0, 1))),
                    Q.Choose("Only the zero vector is in the null space of A. What do you know about its columns?",
                        "Only the weights 0 mix them to 0.",
                        "They are independent", "They are all 0", "They are dependent", "There is only one"),
                    Q.Choose("Ap = b, and x is in the null space of A. What is A(p + x)?",
                        "Ap + Ax = b + 0.",
                        "b", "0", "2b", "x")),

                S("Another grid",
                    new[] { "Coordinates", "Finding them", "The matrix P" },
                    "A basis is a grid. The coordinates of a vector say how many steps to take along each basis vector.\n" +
                    "Another basis is another grid: the arrow stays the same, but its numbers change.\n" +
                    "Put the new basis vectors into the columns of P. Then v = Pc, and the new coordinates are c = P^-1 v.",
                    "In the basis (1, 1), (1, -1) the vector (5, 1) has the coordinates (3, 2), because 3 * (1, 1) + 2 * (1, -1) = (5, 1).",
                    P(Q.Num("The basis is (2, 0), (0, 5). What is the first coordinate of (6, 10)?", "3",
                            "3 * (2, 0) + 2 * (0, 5) = (6, 10).")
                        .WithHint("How many steps of (2, 0) do you need to get to 6?")
                        .Verify(() => Solve(Rows(V(2, 0), V(0, 5)), V(6, 10))[0])),
                    Q.Num("The basis is (1, 1), (0, 1). What is the second coordinate of (4, 7)?", "3",
                        "4 * (1, 1) + 3 * (0, 1) = (4, 7).")
                        .Verify(() => Solve(Rows(V(1, 0), V(1, 1)), V(4, 7))[1]),
                    Q.Num("The basis is (1, 2), (3, 0), and v has the coordinates (2, 1). What is the first number of v?", "5",
                        "2 * 1 + 1 * 3 = 5.")
                        .Verify(() => Times(Rows(V(1, 3), V(2, 0)), V(2, 1))[0]),
                    Q.Num("The basis is (1, 1), (1, -1). What is the first coordinate of (6, 2)?", "4",
                        "c + d = 6 and c - d = 2 give c = 4.")
                        .Verify(() => Solve(Rows(V(1, 1), V(1, -1)), V(6, 2))[0]),
                    Q.Choose("You change to another basis. What happens to the vector itself?",
                        "The grid is only a way to describe it.",
                        "Nothing, only its numbers change", "It gets longer", "It turns", "It moves to the origin"),
                    Q.Choose("The matrix P turns new coordinates into the usual ones. What are its columns?",
                        "P times (1, 0) must be the first new basis vector.",
                        "The new basis vectors", "The new coordinates", "(1, 0) and (0, 1)", "All vectors of the space")),
            },
            examPool: new[]
            {
                Q.Num("(3, k, 1) is in the subspace x - y + 2z = 0. What is k?", "5",
                    "3 - k + 2 = 0.")
                    .Verify(() => 3 + 2 * 1.0),
                Q.Num("What is the rank of the matrix with the rows (1, 2, 3), (0, 1, 4) and (0, 0, 0)?", "2",
                    "There are 2 pivots.")
                    .Verify(() => Rank(V(1, 2, 3), V(0, 1, 4), V(0, 0, 0))),
                Q.Num("A has 8 columns and the rank 5. What is the dimension of its null space?", "3",
                    "8 - 5 = 3.")
                    .Verify(() => 8 - 5.0),
                Q.Num("What is the dimension of the span of (1, 0, 0), (0, 1, 0) and (1, 1, 0)?", "2",
                    "The third is the sum of the first two.")
                    .Verify(() => Rank(V(1, 0, 0), V(0, 1, 0), V(1, 1, 0))),
                Q.Num("The basis is (1, 0), (1, 1). What is the first coordinate of (5, 2)?", "3",
                    "3 * (1, 0) + 2 * (1, 1) = (5, 2).")
                    .Verify(() => Solve(Rows(V(1, 1), V(0, 1)), V(5, 2))[0]),
                Q.Num("A has the rows (2, -4) and (1, -2), and (k, 3) is in its null space. What is k?", "6",
                    "2k - 12 = 0.")
                    .Verify(() => Solve(Rows(V(2, -4), V(0, 1)), V(0, 3))[0]),
            });
    }
}
