using System;
using static FeelTheMath.Learning.CourseChecks;
using static FeelTheMath.Learning.CourseParts;

namespace FeelTheMath.Learning.LinearAlgebra
{
    public static partial class LinearAlgebra1Course
    {
        private static Unit Unit4() => new Unit(4, "Determinants", "Determinants",
            "One number that says how much a matrix stretches areas, and whether you can undo it.",
            quizAfter: new[] { 1, 3 },
            sections: new[]
            {
                S("How much areas grow",
                    new[] { "The 2 by 2 determinant", "The area factor", "Flipping" },
                    "The determinant says by which factor a matrix stretches areas. For the rows (a, b), (c, d) it is ad - bc.\n" +
                    "Determinant 3: every area becomes 3 times as large. Determinant 0: everything is squashed onto a line.\n" +
                    "A minus sign means that the plane is flipped over, like a mirror image.",
                    "The rows (3, 1), (0, 2): 3 * 2 - 1 * 0 = 6. A square with the area 1 becomes a parallelogram with the area 6.",
                    P(Q.Num("What is the determinant of the matrix with the rows (4, 1) and (2, 3)?", "10",
                            "4 * 3 - 1 * 2 = 10.")
                        .WithHint("One diagonal product minus the other: ad - bc.")
                        .Verify(() => Det(V(4, 1), V(2, 3)))),
                    Q.Num("What is the determinant of the matrix with the rows (2, 5) and (1, 2)?", "-1",
                        "4 - 5 = -1.")
                        .Verify(() => Det(V(2, 5), V(1, 2))),
                    Q.Num("A matrix has the determinant 5. What does an area of 3 become?", "15",
                        "5 * 3 = 15.")
                        .Verify(() => 5 * 3.0),
                    Q.Num("What is the area of the parallelogram spanned by (4, 0) and (1, 3)?", "12",
                        "4 * 3 - 0 * 1 = 12.")
                        .Verify(() => Length(Cross(V(4, 0, 0), V(1, 3, 0)))),
                    Q.Choose("det A = 0. What does A do to the plane?",
                        "Areas become 0.",
                        "It squashes it onto a line or a point", "It leaves it as it is", "It only turns it", "It makes everything larger"),
                    Q.Choose("det A = -1. What does that say?",
                        "The size of the number is 1, and the minus stands for the flip.",
                        "Areas keep their size, but the plane is flipped", "Everything shrinks", "A can't be undone", "A does nothing")),

                S("3 by 3 determinants",
                    new[] { "Expanding along a row", "The signs", "Zeros save work" },
                    "Go along one row. For each number, cross out its row and its column, and multiply it by the 2 by 2 determinant that is left.\n" +
                    "Add the three products. For the first row the signs are +, -, +.\n" +
                    "Pick the row or column with the most zeros: each zero saves you one determinant.",
                    "The rows (2, 0, 1), (1, 3, 0), (0, 1, 4): 2 * (12 - 0) - 0 + 1 * (1 - 0) = 25.",
                    P(Q.Num("What is the determinant of the matrix with the rows (1, 0, 0), (0, 2, 3), (0, 1, 4)?", "5",
                            "1 * (2 * 4 - 3 * 1) = 5.")
                        .WithHint("Only the 1 in the first row counts. Which 2 by 2 matrix is left?")
                        .Verify(() => Det(V(1, 0, 0), V(0, 2, 3), V(0, 1, 4)))),
                    Q.Num("The rows are (3, 0, 0), (5, 2, 0), (1, 7, 4). What is the determinant?", "24",
                        "3 * (2 * 4 - 0) = 24, the product of the diagonal.")
                        .Verify(() => Det(V(3, 0, 0), V(5, 2, 0), V(1, 7, 4))),
                    Q.Num("The rows are (1, 2, 0), (0, 1, 3), (2, 0, 1). What is the determinant?", "13",
                        "1 * (1 - 0) - 2 * (0 - 6) = 13.")
                        .Verify(() => Det(V(1, 2, 0), V(0, 1, 3), V(2, 0, 1))),
                    Q.Num("The rows are (0, 2, 0), (3, 5, 1), (4, 6, 2). What is the determinant?", "-4",
                        "Only the 2 counts, with a minus: -2 * (3 * 2 - 1 * 4) = -4.")
                        .Verify(() => Det(V(0, 2, 0), V(3, 5, 1), V(4, 6, 2))),
                    Q.Choose("All numbers below the diagonal are 0. How do you get the determinant?",
                        "Expand along the first column again and again: only the diagonal is left.",
                        "Multiply the numbers on the diagonal", "Add the numbers on the diagonal", "It is always 1", "It is always 0"),
                    Q.Choose("Which signs belong to the first row when you expand a 3 by 3 determinant?",
                        "They change like the squares of a chessboard.",
                        "+, -, +", "+, +, +", "-, +, -", "+, -, -")),

                S("Row moves and the determinant",
                    new[] { "Swapping", "Multiplying a row", "Adding a multiple" },
                    "Adding a multiple of one row to another leaves the determinant as it is. Swapping two rows changes its sign. Multiplying a row by k multiplies it by k.\n" +
                    "So clear the matrix to a staircase, multiply the pivots, and correct for swaps.\n" +
                    "For large matrices that is much faster than expanding.",
                    "The rows (1, 2), (3, 10): row 2 minus 3 times row 1 gives (0, 4), so the determinant is 1 * 4 = 4. Check: 10 - 6 = 4.",
                    P(Q.Num("det A = 7, and you swap two rows. What is the determinant now?", "-7",
                            "A swap changes the sign.")
                        .WithHint("Swapping flips the shape over.")
                        .Verify(() => Det(V(0, 1), V(7, 0)))),
                    Q.Num("det A = 7, and you multiply one row by 3. What is the determinant now?", "21",
                        "One side of the shape is 3 times as long.")
                        .Verify(() => Det(V(7 * 3, 0), V(0, 1))),
                    Q.Num("det A = 7, and you add 5 times row 1 to row 2. What is the determinant now?", "7",
                        "The shape is only sheared, and its area stays the same.")
                        .Verify(() => Det(V(7, 2), V(0 + 5 * 7, 1 + 5 * 2))),
                    Q.Num("After clearing without any swap, the pivots are 2, 3 and 5. What is the determinant?", "30",
                        "2 * 3 * 5 = 30.")
                        .Verify(() => Det(V(2, 8, 1), V(0, 3, 9), V(0, 0, 5))),
                    Q.Choose("A matrix has two equal rows. What is its determinant?",
                        "Swap them: the sign must change, but the matrix is the same. Only 0 can do that.",
                        "0", "1", "-1", "It can be any number"),
                    Q.Choose("Which row move leaves the determinant as it is?",
                        "It is a shear.",
                        "Adding a multiple of one row to another", "Swapping two rows", "Doubling a row", "None of them")),

                S("Can you undo it?",
                    new[] { "Zero or not", "Many names for one thing", "When there is one solution" },
                    "A square matrix has an inverse exactly if its determinant isn't 0.\n" +
                    "Then all of this is true, too: Ax = b has exactly one solution for every b, the columns are independent, and every column has a pivot.\n" +
                    "If the determinant is 0, all of it fails together.",
                    "The rows (1, 2), (2, 4): 4 - 4 = 0. There is no inverse, the columns lie on one line, and Ax = b has no solution or infinitely many.",
                    P(Q.Num("The rows are (k, 2) and (8, 4). For which k is there no inverse?", "4",
                            "4k - 16 = 0.")
                        .WithHint("Set 4k - 16 to 0.")
                        .Verify(() => 2 * 8 / 4.0)),
                    Q.Num("The rows are (2, k) and (3, 9). For which k are the columns dependent?", "6",
                        "18 - 3k = 0.")
                        .Verify(() => 2 * 9 / 3.0),
                    Q.Num("The rows are (1, 0, 2), (0, 1, 1), (1, 1, k). For which k is the determinant 0?", "3",
                        "1 * (k - 1) + 2 * (0 - 1) = k - 3.")
                        .Verify(() => -Det(V(1, 0, 2), V(0, 1, 1), V(1, 1, 0))),
                    Q.List("The rows are (k, 1) and (4, k). For which two k is the determinant 0?",
                        "k^2 - 4 = 0 gives k = 2 and k = -2.",
                        "-2", "2"),
                    Q.Choose("det A = 5. How many solutions does Ax = b have?",
                        "The determinant isn't 0, so x = A^-1 b is the only one.",
                        "Exactly one", "Five", "None", "Infinitely many"),
                    Q.Choose("Which of these says that A has no inverse?",
                        "Then two different vectors land on 0, and nobody can undo that.",
                        "Ax = 0 has a solution other than 0", "det A = -2", "Its columns are independent", "Every column has a pivot")),

                S("Rules for determinants",
                    new[] { "Products", "Inverse and multiples", "Volumes" },
                    "det(AB) = det A * det B: stretching by 3 and then by 2 stretches by 6.\n" +
                    "So det(A^-1) = 1/det A. Careful with multiples: for an n by n matrix det(kA) = k^n * det A, because every row gets the factor k.\n" +
                    "In space, the determinant is the factor for volumes.",
                    "A is 2 by 2 with det A = 3. Then det(A^2) = 9, det(A^-1) = 1/3, and det(2A) = 4 * 3 = 12.",
                    P(Q.Num("det A = 4 and det B = 5. What is det(AB)?", "20",
                            "4 * 5 = 20.")
                        .WithHint("First one factor, then the other.")
                        .Verify(() => { var p = Times(Rows(V(4, 1), V(0, 1)), Rows(V(5, 0), V(2, 1))); return Det(p[0], p[1]); })),
                    Q.Num("det A = 8. What is det(A^-1)?", "1/8",
                        "Undoing times 8 is times 1/8.")
                        .Verify(() => 1 / Det(V(8, 3), V(0, 1))),
                    Q.Num("A is 3 by 3, and det A = 2. What is det(2A)?", "16",
                        "2^3 * 2 = 16, because every side is twice as long.")
                        .Verify(() => Det(V(2 * 2, 0, 0), V(0, 2, 0), V(0, 0, 2))),
                    Q.Num("What is the volume of the slanted box spanned by (2, 0, 0), (1, 3, 0) and (4, 5, 1)?", "6",
                        "The determinant is 2 * 3 * 1 = 6.")
                        .Verify(() => Det(V(2, 0, 0), V(1, 3, 0), V(4, 5, 1))),
                    Q.Choose("det A = 3 and det B = -3. What is det(A + B)?",
                        "There is a rule for products, but none for sums.",
                        "You can't tell from that", "0", "6", "-9"),
                    Q.Choose("det A = 1/2. What does A do to areas?",
                        "Each one is multiplied by the determinant.",
                        "It halves them", "It doubles them", "It turns them into 0", "It flips them over")),
            },
            examPool: new[]
            {
                Q.Num("What is the determinant of the matrix with the rows (3, 7) and (1, 4)?", "5",
                    "12 - 7 = 5.")
                    .Verify(() => Det(V(3, 7), V(1, 4))),
                Q.Num("The rows are (2, 0, 0), (1, 3, 1), (4, 1, 2). What is the determinant?", "10",
                    "2 * (6 - 1) = 10.")
                    .Verify(() => Det(V(2, 0, 0), V(1, 3, 1), V(4, 1, 2))),
                Q.Num("The rows are (3, k) and (6, 8). For which k is there no inverse?", "4",
                    "24 - 6k = 0.")
                    .Verify(() => 3 * 8 / 6.0),
                Q.Num("det A = 6 and det B = 1/2. What is det(AB)?", "3",
                    "6 * 1/2 = 3.")
                    .Verify(() => 6 * 0.5),
                Q.Num("det A = 5. You swap two rows, and then you double one row. What is the determinant now?", "-10",
                    "The swap gives -5, and doubling gives -10.")
                    .Verify(() => Det(V(0, 2), V(5, 0))),
                Q.Num("What is the area of the parallelogram spanned by (3, 1) and (1, 4)?", "11",
                    "12 - 1 = 11.")
                    .Verify(() => Length(Cross(V(3, 1, 0), V(1, 4, 0)))),
            });
    }
}
