using System;
using static FeelTheMath.Learning.CourseChecks;
using static FeelTheMath.Learning.CourseParts;

namespace FeelTheMath.Learning.LinearAlgebra
{
    public static partial class LinearAlgebra2Course
    {
        private static Unit Unit5() => new Unit(5, "Symmetric matrices and the SVD", "Symmetry and the SVD",
            "Every matrix is a turn, a stretch and another turn. Keep only the large stretches, and you can shrink a picture.",
            quizAfter: new[] { 1, 3 },
            sections: new[]
            {
                S("Symmetric matrices",
                    new[] { "Real eigenvalues", "Perpendicular eigenvectors", "A = Q D Q^T" },
                    "A symmetric matrix equals its transpose. All its eigenvalues are real, and its eigenvectors can be chosen perpendicular to each other. That is the spectral theorem.\n" +
                    "So A = Q D Q^T: turn, stretch along the axes, and turn back.\n" +
                    "Symmetric matrices show up whenever two things act on each other equally: springs, distances, correlations.",
                    "The rows (3, 1), (1, 3) have the eigenvalues 4 and 2, with (1, 1) and (1, -1). Indeed, (1, 1) dot (1, -1) = 0.",
                    P(Q.Num("A is symmetric. (2, 1) and (k, 4) are eigenvectors for different eigenvalues. What is k?", "-2",
                            "They must be perpendicular: 2k + 4 = 0.")
                        .WithHint("Set the dot product to 0.")
                        .Verify(() => -4 / 2.0)),
                    Q.Num("The rows (5, 2) and (k, 1) form a symmetric matrix. What is k?", "2",
                        "It must look the same when you mirror it at the diagonal.")
                        .Verify(() => 2),
                    Q.List("What are the eigenvalues of the matrix with the rows (2, 3) and (3, 2)?",
                        "(1, 1) gives 5, and (1, -1) gives -1.",
                        "5", "-1"),
                    Q.Num("A has the rows (1, 2) and (2, 4). One eigenvalue is 0. What is the other?", "5",
                        "The trace is 5.")
                        .Verify(() => LargestEigenvalue(V(1, 2), V(2, 4))),
                    Q.Choose("What is special about the eigenvectors of a symmetric matrix?",
                        "That is part of the spectral theorem.",
                        "Those for different eigenvalues are perpendicular", "They all have the same eigenvalue", "They are all parallel", "There are none"),
                    Q.Choose("Can a real symmetric 2 by 2 matrix be a quarter turn?",
                        "A quarter turn has the eigenvalues i and -i.",
                        "No, because all its eigenvalues are real", "Yes, always", "Yes, if its determinant is 1", "Yes, if its trace is 0")),

                S("Quadratic forms",
                    new[] { "x^T A x", "Bowls and saddles", "Positive definite" },
                    "x^T A x turns a symmetric matrix into a function: the rows (a, b), (b, c) give ax^2 + 2bxy + cy^2.\n" +
                    "The eigenvalues say how it bends along its axes. All positive: a bowl with its lowest point at 0, and A is called positive definite. Mixed signs: a saddle.\n" +
                    "This is how you test for a minimum with many variables.",
                    "x^2 + 4xy + y^2 has the rows (1, 2), (2, 1). The eigenvalues are 3 and -1, so it is a saddle.",
                    P(Q.Num("x^2 + 6xy + 2y^2 has the rows (1, k) and (k, 2). What is k?", "3",
                            "2k = 6.")
                        .WithHint("The 6xy is shared by two places.")
                        .Verify(() => 6 / 2.0)),
                    Q.Num("A has the rows (2, 1) and (1, 3). What is x^T A x for x = (1, 2)?", "18",
                        "2 * 1 + 2 * 1 * 2 + 3 * 4 = 18.")
                        .Verify(() => Dot(V(1, 2), Times(Rows(V(2, 1), V(1, 3)), V(1, 2)))),
                    Q.Num("A has the rows (3, 1) and (1, 3). What is the largest value of x^T A x for vectors with the length 1?", "4",
                        "The largest eigenvalue is 4.")
                        .Verify(() => Highest(a => Dot(V(Math.Cos(a), Math.Sin(a)), Times(Rows(V(3, 1), V(1, 3)), V(Math.Cos(a), Math.Sin(a)))), 0, Math.PI)),
                    Q.Num("A has the rows (1, 2) and (2, k). From which k on is it no longer a saddle?", "4",
                        "det A = k - 4. Below 4 it is negative, so the eigenvalues have mixed signs.")
                        .Verify(() => 2 * 2 / 1.0),
                    Q.Choose("The eigenvalues of A are 2 and 5. What does the graph of x^T A x look like?",
                        "It goes up in every direction.",
                        "A bowl that opens upward", "A saddle", "A bowl that opens downward", "A flat plane"),
                    Q.Choose("What does positive definite mean?",
                        "The numbers inside A may be negative.",
                        "x^T A x > 0 for every x other than 0", "All numbers in A are positive", "The determinant is 1", "A has no eigenvalues")),

                S("Singular values",
                    new[] { "For every matrix", "Roots of eigenvalues of A^T A", "From a circle to an ellipse" },
                    "Every matrix, even one that isn't square, stretches some direction the most. That factor is its largest singular value.\n" +
                    "The singular values are the roots of the eigenvalues of A^T A. They are never negative.\n" +
                    "A 2 by 2 matrix turns the unit circle into an ellipse, and the singular values are its half axes.",
                    "The rows (3, 0), (0, -2) have the singular values 3 and 2. The unit circle becomes an ellipse that reaches 3 to the side and 2 up.",
                    P(Q.Num("A^T A has the eigenvalues 25 and 4. What is the largest singular value of A?", "5",
                            "sqrt(25) = 5.")
                        .WithHint("Take the root of the largest eigenvalue.")
                        .Verify(() => LargestStretch(V(5, 0), V(0, 2)))),
                    Q.Num("A has the rows (0, 6) and (1, 0). What is its largest singular value?", "6",
                        "(0, 1) becomes (6, 0), and nothing is stretched more.")
                        .Verify(() => LargestStretch(V(0, 6), V(1, 0))),
                    Q.Num("A has the rows (3, 0) and (4, 0). What is its largest singular value?", "5",
                        "(1, 0) goes to (3, 4), with the length 5.")
                        .Verify(() => LargestStretch(V(3, 0), V(4, 0))),
                    Q.Num("The singular values of a 2 by 2 matrix are 4 and 3. By which factor does it stretch areas?", "12",
                        "The unit circle becomes an ellipse with the half axes 4 and 3.")
                        .Verify(() => Det(V(4, 0), V(0, 3))),
                    Q.Choose("What does a 2 by 2 matrix with an inverse turn the unit circle into?",
                        "It is stretched along two perpendicular directions.",
                        "An ellipse", "A square", "A parabola", "Always another circle"),
                    Q.Choose("One singular value of a square matrix is 0. What does that say?",
                        "Then there is no way back.",
                        "It squashes some direction to nothing", "It is a rotation", "It changes nothing", "It is symmetric")),

                S("The SVD",
                    new[] { "Turn, stretch, turn", "A = U S V^T", "Reading the rank" },
                    "Every matrix is A = U S V^T: first a turn V^T, then a stretch S along the axes by the singular values, then another turn U.\n" +
                    "The columns of V are the input directions, and the columns of U say where they point afterwards.\n" +
                    "The number of singular values above 0 is the rank.",
                    "The rows (0, -2), (3, 0): (1, 0) goes to (0, 3), and (0, 1) goes to (-2, 0). So the singular values are 3 and 2, and the rest is a quarter turn.",
                    P(Q.Num("The singular values of A are 7, 2, 0 and 0. What is the rank of A?", "2",
                            "Two of them are above 0.")
                        .WithHint("Count those that aren't 0.")
                        .Verify(() => Rank(V(7, 0, 0, 0), V(0, 2, 0, 0), V(0, 0, 0, 0), V(0, 0, 0, 0)))),
                    Q.Num("A stretches the unit vector v by the singular value 6. How long is Av?", "6",
                        "1 * 6 = 6. The turns don't change the length.")
                        .Verify(() => 6 * 1.0),
                    Q.Num("A = U S V^T with the singular values 5 and 2, and U and V are turns. What is det A?", "10",
                        "Turns have the determinant 1, so det A = 5 * 2.")
                        .Verify(() => { var a = Times(Rows(V(0.6, -0.8), V(0.8, 0.6)), Rows(V(5, 0), V(0, 2))); return Det(a[0], a[1]); }),
                    Q.Num("A is a turn. What is its largest singular value?", "1",
                        "A turn stretches nothing.")
                        .Verify(() => LargestStretch(V(0.6, -0.8), V(0.8, 0.6))),
                    Q.Choose("What can the SVD do that eigenvalues can't?",
                        "Input and output may even have different sizes.",
                        "It works for every matrix, square or not", "It only needs whole numbers", "It works without any turns", "It solves every equation"),
                    Q.Choose("In A = U S V^T, what do U and V do?",
                        "All the stretching is in S.",
                        "They turn or flip, and keep all lengths", "They stretch", "They send everything to 0", "They add a constant")),

                S("Keep what matters",
                    new[] { "Pieces, sorted by weight", "Shrinking a picture", "Main directions in data" },
                    "The SVD cuts a matrix into simple pieces, sorted by their singular values. Keep the first few and drop the rest: that is the best small copy there is.\n" +
                    "A picture is a matrix of brightness. A few dozen pieces are often enough to make it look right.\n" +
                    "For a cloud of data, the first direction is the one along which the points vary the most.",
                    "A picture of 1000 by 1000 has 1 000 000 numbers. One piece needs 1000 + 1000 + 1 = 2001. So 50 pieces need about 100 000, only a tenth.",
                    P(Q.Num("The squares of the singular values are 90, 9 and 1. Which percentage of their sum does the first piece hold?", "90",
                            "90 of 100.")
                        .WithHint("The sum is 100.")
                        .Verify(() => 90 / (90 + 9 + 1.0) * 100)),
                    Q.Num("A picture has 100 by 100 numbers. One piece needs 100 + 100 + 1 numbers. How many do 10 pieces need?", "2010",
                        "10 * 201 = 2010, about a fifth of 10 000.")
                        .Verify(() => 10 * (100 + 100 + 1.0)),
                    Q.Num("The singular values are 4, 2 and 1. You keep only the first piece. What is the largest singular value of what you dropped?", "2",
                        "The largest one that is left.")
                        .Verify(() => LargestStretch(V(2, 0), V(0, 1))),
                    Q.Num("Data varies with the variances 12 and 4 along its two main directions. Which share of the sum does the first one have?", "3/4",
                        "12/16 = 3/4.")
                        .Verify(() => 12 / 16.0),
                    Q.Choose("Why does a picture made of only the largest pieces still look right?",
                        "The pieces are sorted by how much they add.",
                        "They carry most of what is in the picture", "The eye can't see matrices", "All pieces are equally large", "The other pieces are exactly 0"),
                    Q.Choose("A cloud of points is long and thin. What is its first main direction?",
                        "Along it the points vary the most.",
                        "The long one", "The thin one", "Always the x axis", "It has none")),
            },
            examPool: new[]
            {
                Q.List("What are the eigenvalues of the matrix with the rows (4, 2) and (2, 4)?",
                    "(1, 1) gives 6, and (1, -1) gives 2.",
                    "6", "2"),
                Q.Num("x^2 + 8xy + 5y^2 has the rows (1, k) and (k, 5). What is k?", "4",
                    "2k = 8.")
                    .Verify(() => 8 / 2.0),
                Q.Num("A^T A has the eigenvalues 49 and 9. What is the largest singular value of A?", "7",
                    "sqrt(49) = 7.")
                    .Verify(() => LargestStretch(V(7, 0), V(0, 3))),
                Q.Num("The singular values of A are 9, 4, 1 and 0. What is the rank of A?", "3",
                    "Three of them are above 0.")
                    .Verify(() => Rank(V(9, 0, 0, 0), V(0, 4, 0, 0), V(0, 0, 1, 0), V(0, 0, 0, 0))),
                Q.Num("A is symmetric. (3, 1) and (1, k) are eigenvectors for different eigenvalues. What is k?", "-3",
                    "3 + k = 0.")
                    .Verify(() => -3 * 1.0),
                Q.Num("A has the rows (1, 3) and (3, 1). What is x^T A x for x = (1, 1)?", "8",
                    "1 + 3 + 3 + 1 = 8.")
                    .Verify(() => Dot(V(1, 1), Times(Rows(V(1, 3), V(3, 1)), V(1, 1)))),
            });
    }
}
