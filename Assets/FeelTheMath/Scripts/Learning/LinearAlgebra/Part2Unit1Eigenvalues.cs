using System;
using static FeelTheMath.Learning.CourseChecks;
using static FeelTheMath.Learning.CourseParts;

namespace FeelTheMath.Learning.LinearAlgebra
{
    public static partial class LinearAlgebra2Course
    {
        private static Unit Unit1() => new Unit(1, "Eigenvalues and eigenvectors", "Eigenvalues",
            "Some directions stay put when a matrix moves everything. They are the key to all that follows.",
            quizAfter: new[] { 1, 3 },
            sections: new[]
            {
                S("Directions that stay",
                    new[] { "Av = lambda v", "Stretch factors", "Testing a vector" },
                    "Most vectors change their direction when a matrix moves them. An eigenvector doesn't: Av = lambda v. It is only stretched, and the factor lambda is its eigenvalue.\n" +
                    "lambda = 2: twice as long. lambda = -1: turned around. lambda = 0: squashed to nothing.\n" +
                    "Every multiple of an eigenvector is an eigenvector, too. The zero vector doesn't count.",
                    "A has the rows (2, 1) and (1, 2). A times (1, 1) is (3, 3), so (1, 1) is an eigenvector with the eigenvalue 3. A times (1, -1) is (1, -1): eigenvalue 1.",
                    P(Q.Num("A sends v = (2, 3) to (10, 15). What is the eigenvalue?", "5",
                            "(10, 15) = 5 * (2, 3).")
                        .WithHint("By which factor did v become longer?")
                        .Verify(() => 15 / 3.0)),
                    Q.Num("A has the rows (1, 5) and (2, 4). What is the eigenvalue for the eigenvector (1, 1)?", "6",
                        "A times (1, 1) is (6, 6).")
                        .Verify(() => LargestEigenvalue(V(1, 5), V(2, 4))),
                    Q.Num("A has the rows (1, 2) and (2, 1). What is the eigenvalue for the eigenvector (1, -1)?", "-1",
                        "A times (1, -1) is (-1, 1), the opposite.")
                        .Verify(() => Times(Rows(V(1, 2), V(2, 1)), V(1, -1))[0]),
                    Q.Num("v = (2, 5) is an eigenvector of A with the eigenvalue 3. What is the second number of Av?", "15",
                        "3 * 5 = 15.")
                        .Verify(() => 3 * 5.0),
                    Q.Choose("What happens to an eigenvector when its matrix moves it?",
                        "Av is a multiple of v.",
                        "It stays on its line and is only stretched", "It turns by 90 degrees", "It always stays exactly the same", "It always goes to 0"),
                    Q.Choose("0 is an eigenvalue of A. What does that say?",
                        "Av = 0 * v = 0 for some v that isn't 0.",
                        "A sends a vector other than 0 to 0, so it has no inverse", "A is full of zeros", "A changes nothing", "A has no eigenvectors")),

                S("Finding eigenvalues",
                    new[] { "det(A - lambda I) = 0", "A quadratic equation", "Sum and product" },
                    "Av = lambda v means (A - lambda I)v = 0 for a v other than 0. That needs det(A - lambda I) = 0.\n" +
                    "For a 2 by 2 matrix this is a quadratic equation: lambda^2 - trace * lambda + det A = 0. The trace is the sum of the diagonal.\n" +
                    "So the eigenvalues add up to the trace, and their product is the determinant.",
                    "The rows (4, 1), (2, 3): lambda^2 - 7 lambda + 10 = 0, or (lambda - 5)(lambda - 2) = 0. The eigenvalues are 5 and 2.",
                    P(Q.Num("The eigenvalues of a 2 by 2 matrix are 3 and 4. What is its trace?", "7",
                            "The trace is the sum of the eigenvalues.")
                        .WithHint("Add them.")
                        .Verify(() => 3 + 4.0)),
                    Q.List("The equation is lambda^2 - 5 lambda + 6 = 0. What are the eigenvalues?",
                        "(lambda - 2)(lambda - 3) = 0.",
                        "2", "3"),
                    Q.List("A has the rows (1, 2) and (2, 1). What are its eigenvalues?",
                        "lambda^2 - 2 lambda - 3 = 0 gives 3 and -1.",
                        "3", "-1"),
                    Q.Num("A has the rows (6, 2) and (1, 5). One eigenvalue is 4. What is the other?", "7",
                        "The trace is 11, and 11 - 4 = 7. Check: 4 * 7 = 28 = det A.")
                        .Verify(() => LargestEigenvalue(V(6, 2), V(1, 5))),
                    Q.Choose("Why must det(A - lambda I) be 0 for an eigenvalue?",
                        "A matrix with another determinant sends only 0 to 0.",
                        "Only then it sends a vector other than 0 to 0", "Every determinant is 0", "Otherwise lambda would be 0", "So that A has an inverse"),
                    Q.Choose("What is the product of all eigenvalues of a matrix?",
                        "All stretch factors together give the factor for areas or volumes.",
                        "Its determinant", "Its trace", "Its rank", "Always 1")),

                S("Finding eigenvectors",
                    new[] { "Solving (A - lambda I)v = 0", "A free variable", "Eigenspaces" },
                    "For each eigenvalue, take lambda off the diagonal of A, and solve (A - lambda I)v = 0.\n" +
                    "There is always a free variable, because you only look for a direction. Pick a simple number for it.\n" +
                    "All solutions together form the eigenspace: a line, or sometimes a plane.",
                    "The rows (4, 1), (2, 3) with lambda = 5 become (-1, 1), (2, -2). So x = y, and v = (1, 1). With lambda = 2 you get y = -2x, and v = (1, -2).",
                    P(Q.Num("For lambda = 3 the equations say x - 2y = 0, and (k, 1) is an eigenvector. What is k?", "2",
                            "x = 2y, so k = 2.")
                        .WithHint("Put y = 1 into x - 2y = 0.")
                        .Verify(() => Solve(Rows(V(1, -2), V(0, 1)), V(0, 1))[0])),
                    Q.Num("A has the rows (5, 0) and (1, 2), and lambda = 2. What is the top left number of A - lambda I?", "3",
                        "5 - 2 = 3.")
                        .Verify(() => 5 - 2.0),
                    Q.Num("A has the rows (3, 1) and (0, 2). For lambda = 2, (1, k) is an eigenvector. What is k?", "-1",
                        "The first row becomes (1, 1), so 1 + k = 0.")
                        .Verify(() => Solve(Rows(V(3 - 2, 1), V(1, 0)), V(0, 1))[1]),
                    Q.Num("A has the rows (2, 6) and (1, 3). For lambda = 5, (k, 1) is an eigenvector. What is k?", "2",
                        "The first row becomes (-3, 6), so -3k + 6 = 0.")
                        .Verify(() => Solve(Rows(V(2 - 5, 6), V(0, 1)), V(0, 1))[0]),
                    Q.Choose("Why does the system for an eigenvector always have a free variable?",
                        "Only the direction is fixed, not the length.",
                        "If v works, every multiple of v works, too", "Its equations contradict each other", "The eigenvalue is never 0", "The matrix is always symmetric"),
                    Q.Choose("A has the rows (7, 0) and (0, 2). Which vector is an eigenvector for 7?",
                        "(1, 0) goes to (7, 0).",
                        "(1, 0)", "(0, 1)", "(7, 2)", "(1, 1)")),

                S("Shortcuts",
                    new[] { "Triangular matrices", "Powers and the inverse", "Adding to the diagonal" },
                    "If all numbers below the diagonal are 0, the eigenvalues stand on the diagonal.\n" +
                    "If Av = lambda v, then A^2 v = lambda^2 v, and A^-1 v = (1/lambda)v. The eigenvectors stay the same.\n" +
                    "Adding 3 to every number on the diagonal adds 3 to every eigenvalue.",
                    "The rows (2, 5), (0, 3) have the eigenvalues 2 and 3. So A^2 has 4 and 9, and A^-1 has 1/2 and 1/3.",
                    P(Q.Num("A has the eigenvalue 3. Which eigenvalue does A^2 have for the same vector?", "9",
                            "Stretched by 3, and by 3 again.")
                        .WithHint("Stretch by 3 twice.")
                        .Verify(() => 3 * 3.0)),
                    Q.Num("A has the eigenvalues 2 and 5. What is the smaller eigenvalue of A^-1?", "1/5",
                        "The inverse has 1/2 and 1/5.")
                        .Verify(() => Math.Min(1 / 2.0, 1 / 5.0)),
                    Q.Num("The rows are (1, 7, 2), (0, 4, 9), (0, 0, 6). What is the largest eigenvalue?", "6",
                        "The eigenvalues stand on the diagonal: 1, 4 and 6.")
                        .Verify(() => LargestEigenvalue(V(1, 7, 2), V(0, 4, 9), V(0, 0, 6))),
                    Q.Num("A has the eigenvalue 4. You add 10 to every number on its diagonal. Which eigenvalue belongs to the same vector now?", "14",
                        "(A + 10 I)v = 4v + 10v.")
                        .Verify(() => 4 + 10.0),
                    Q.Choose("v is an eigenvector of A with the eigenvalue 2. What happens to v if you apply A ten times?",
                        "Each time it becomes twice as long.",
                        "It becomes 2^10 times as long", "It becomes 20 times as long", "It stays the same", "It becomes 10 times as long"),
                    Q.Choose("A has the eigenvalues 3 and 0. Does A have an inverse?",
                        "The determinant is 3 * 0 = 0.",
                        "No, because 0 is an eigenvalue", "Yes, with the eigenvalues 1/3 and 0", "Yes, because there are two eigenvalues", "Only if A is symmetric")),

                S("When nothing stays",
                    new[] { "Rotations", "Complex eigenvalues", "Spirals" },
                    "A quarter turn leaves no direction alone. Its equation is lambda^2 + 1 = 0, and that has no real solution: lambda = i or -i.\n" +
                    "Complex eigenvalues of a real matrix come in pairs, a + bi and a - bi. They mean turning.\n" +
                    "Their size sqrt(a^2 + b^2) says how much each step grows. Below 1, a spiral runs inward.",
                    "The rows (1, -1), (1, 1): lambda^2 - 2 lambda + 2 = 0, so lambda = 1 + i or 1 - i. The size is sqrt(2): each step turns by 45 degrees and grows by sqrt(2).",
                    P(Q.Num("The eigenvalues are 3 + 4i and 3 - 4i. What is their size?", "5",
                            "sqrt(9 + 16) = 5.")
                        .WithHint("Pythagoras with 3 and 4.")
                        .Verify(() => Length(3, 4))),
                    Q.Num("One eigenvalue of a real matrix is 2 + 5i. Another is 2 + ki with a different k. What is k?", "-5",
                        "They come in pairs: 2 + 5i and 2 - 5i.")
                        .Verify(() => -5),
                    Q.Num("lambda^2 - 6 lambda + 25 = 0. What is the real part of the eigenvalues?", "3",
                        "The two add up to 6, so each has the real part 3. They are 3 + 4i and 3 - 4i.")
                        .Verify(() => 6 / 2.0),
                    Q.Num("The eigenvalues are 2 + 3i and 2 - 3i. What is the determinant of the matrix?", "13",
                        "Their product is 2^2 + 3^2 = 13.")
                        .Verify(() => Det(V(2, -3), V(3, 2))),
                    Q.Choose("The eigenvalues of a real 2 by 2 matrix are not real. What does the matrix do?",
                        "No direction stays on its line.",
                        "It turns every vector", "It flattens the plane", "It does nothing", "It flips the plane over"),
                    Q.Choose("You apply a matrix again and again, and see a spiral that runs inward. What do you know about its eigenvalues?",
                        "Each step makes the vector shorter and turns it.",
                        "They are complex, with a size below 1", "They are complex, with a size above 1", "They are 0", "They are real and positive")),
            },
            examPool: new[]
            {
                Q.Num("A has the rows (2, 3) and (4, 1). What is the eigenvalue for the eigenvector (1, 1)?", "5",
                    "A times (1, 1) is (5, 5).")
                    .Verify(() => LargestEigenvalue(V(2, 3), V(4, 1))),
                Q.List("What are the eigenvalues of the matrix with the rows (5, 1) and (0, 2)?",
                    "They stand on the diagonal.",
                    "5", "2"),
                Q.Num("A 2 by 2 matrix has the trace 9, and one eigenvalue is 2. What is its determinant?", "14",
                    "The other one is 7, and 2 * 7 = 14.")
                    .Verify(() => 2 * (9 - 2.0)),
                Q.Num("A has the eigenvalue 1/2. Which eigenvalue does A^-1 have for the same vector?", "2",
                    "1/(1/2) = 2.")
                    .Verify(() => 1 / 0.5),
                Q.Num("A has the rows (1, 2) and (0, 3). For lambda = 3, (1, k) is an eigenvector. What is k?", "1",
                    "The first row becomes (-2, 2), so -2 + 2k = 0.")
                    .Verify(() => Solve(Rows(V(1 - 3, 2), V(1, 0)), V(0, 1))[1]),
                Q.Num("The eigenvalues are 6 + 8i and 6 - 8i. What is their size?", "10",
                    "sqrt(36 + 64) = 10.")
                    .Verify(() => Length(6, 8)),
            });
    }
}
