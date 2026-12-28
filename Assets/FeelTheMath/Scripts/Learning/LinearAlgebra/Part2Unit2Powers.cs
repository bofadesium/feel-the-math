using System;
using static FeelTheMath.Learning.CourseChecks;
using static FeelTheMath.Learning.CourseParts;

namespace FeelTheMath.Learning.LinearAlgebra
{
    public static partial class LinearAlgebra2Course
    {
        private static Unit Unit2() => new Unit(2, "Diagonalization and powers", "Diagonalization",
            "Do the same step a thousand times: weather, animals and web pages, and where they all end up.",
            quizAfter: new[] { 1, 3 },
            sections: new[]
            {
                S("A better grid",
                    new[] { "A = P D P^-1", "Eigenvectors as a basis", "When it works" },
                    "Use the eigenvectors as your grid, and A only stretches along the grid lines. That is A = P D P^-1: the columns of P are eigenvectors, and D has the eigenvalues on its diagonal.\n" +
                    "Read it from the right: go to the new grid, stretch, and come back.\n" +
                    "It works if there are enough independent eigenvectors. Different eigenvalues always give independent ones.",
                    "The rows (4, 1), (2, 3) have the eigenvalues 5 and 2 with (1, 1) and (1, -2). So P has these two columns, and D has 5 and 2 on its diagonal.",
                    P(Q.Num("A = P D P^-1, and D has 3 and 7 on its diagonal. What is the determinant of A?", "21",
                            "The product of the eigenvalues.")
                        .WithHint("det P and det P^-1 cancel.")
                        .Verify(() => Det(V(3, 0), V(0, 7)))),
                    Q.Num("A has the eigenvectors (1, 0) for 2, and (1, 1) for 5. What is the first number of A times (3, 2)?", "12",
                        "(3, 2) = 1 * (1, 0) + 2 * (1, 1) goes to 2 * (1, 0) + 10 * (1, 1).")
                        .Verify(() => { var c = Solve(Rows(V(1, 1), V(0, 1)), V(3, 2)); return 2 * c[0] * 1 + 5 * c[1] * 1; }),
                    Q.Num("A is 3 by 3 and can be written as P D P^-1. How many independent eigenvectors does it have?", "3",
                        "P has 3 independent columns.")
                        .Verify(() => 3),
                    Q.Num("u and w are eigenvectors for 4 and 1, and v = 2u + 3w. Then Av = ku + 3w. What is k?", "8",
                        "The part along u is multiplied by 4.")
                        .Verify(() => 4 * 2.0),
                    Q.Choose("What are the columns of P in A = P D P^-1?",
                        "They are the new grid.",
                        "The eigenvectors of A", "The eigenvalues of A", "The rows of A", "(1, 0) and (0, 1)"),
                    Q.Choose("The shear with the rows (1, 1) and (0, 1) has eigenvectors along only one line. What follows?",
                        "A grid needs two different directions.",
                        "It can't be written as P D P^-1", "It has no inverse", "It is the identity", "It has two eigenvalues")),

                S("Powers of a matrix",
                    new[] { "A^k = P D^k P^-1", "Each part by itself", "Which part wins" },
                    "A^k = P D^k P^-1: inside, every P^-1 P cancels. So only the eigenvalues get the power.\n" +
                    "Write the start as a mix of eigenvectors. After k steps, each part is multiplied by its lambda^k.\n" +
                    "In the long run, the part with the largest eigenvalue wins.",
                    "The start is 2u + 3w, with the eigenvalues 2 for u and 1 for w. After 10 steps it is 2 * 1024 u + 3w: almost only u is left.",
                    P(Q.Num("D has the rows (2, 0) and (0, 3). What is the bottom right number of D^4?", "81",
                            "3^4 = 81.")
                        .WithHint("A diagonal matrix: each number gets the power by itself.")
                        .Verify(() => { var d = Rows(V(2, 0), V(0, 3)); return Times(Times(d, d), Times(d, d))[1][1]; })),
                    Q.Num("The start is 5u + w, with the eigenvalues 1 for u and 2 for w. Which number stands before w after 5 steps?", "32",
                        "2^5 = 32.")
                        .Verify(() => Math.Pow(2, 5)),
                    Q.Num("The start is 8u, and u has the eigenvalue 1/2. Which number stands before u after 3 steps?", "1",
                        "8, 4, 2, 1.")
                        .Verify(() => 8 * Math.Pow(0.5, 3)),
                    Q.Num("A has the rows (2, 1) and (0, 3). What is the top left number of A^5?", "32",
                        "(1, 0) is an eigenvector with the eigenvalue 2, and 2^5 = 32.")
                        .Verify(() => { var a = Rows(V(2, 1), V(0, 3)); var b = a; for (int i = 0; i < 4; i++) b = Times(b, a); return b[0][0]; }),
                    Q.Choose("The eigenvalues are 0.9 and 0.5. What happens after very many steps?",
                        "0.9^k and 0.5^k both go to 0.",
                        "Everything goes to 0", "Everything grows without limit", "Everything stays the same", "Everything turns in circles"),
                    Q.Choose("The eigenvalues are 1.1 and 0.3. What do you see after many steps?",
                        "The part with 0.3 dies out quickly.",
                        "Growth by 10% per step along one direction", "Everything goes to 0", "A circle", "Growth by 30% per step")),

                S("Chains of chances",
                    new[] { "Markov chains", "Columns add up to 1", "One step ahead" },
                    "A Markov chain jumps between states. Each column of its matrix M belongs to the state you are in now, and says how likely each next state is. So it adds up to 1.\n" +
                    "M times the shares of today gives the shares of tomorrow.\n" +
                    "Weather, games and web pages can be described like this. Only the present counts, not how you got there.",
                    "Sunny stays sunny with 0.9, and rainy becomes sunny with 0.5. M has the rows (0.9, 0.5), (0.1, 0.5). If today is sunny, (1, 0), tomorrow is (0.9, 0.1).",
                    P(Q.Num("A column of a Markov matrix is (0.7, k). What is k?", "0.3",
                            "The column adds up to 1.")
                        .WithHint("From here you must go somewhere: all chances add up to 1.")
                        .Verify(() => 1 - 0.7)),
                    Q.Num("M has the rows (0.8, 0.4) and (0.2, 0.6). Today's shares are (0.5, 0.5). What is the first share tomorrow?", "0.6",
                        "0.4 + 0.2 = 0.6.")
                        .Verify(() => Times(Rows(V(0.8, 0.4), V(0.2, 0.6)), V(0.5, 0.5))[0]),
                    Q.Num("M has the rows (0.9, 0.5) and (0.1, 0.5) for sunny and rainy. Today is sunny. What is the chance of sun in two days?", "0.86",
                        "Tomorrow is (0.9, 0.1), and then 0.81 + 0.05 = 0.86.")
                        .Verify(() => { var m = Rows(V(0.9, 0.5), V(0.1, 0.5)); return Times(m, Times(m, V(1, 0)))[0]; }),
                    Q.Num("Each month shop A keeps 90% of its customers, and 20% of shop B's change to A. A has 600 and B has 400. How many does A have next month?", "620",
                        "540 + 80 = 620.")
                        .Verify(() => Times(Rows(V(0.9, 0.2), V(0.1, 0.8)), V(600, 400))[0]),
                    Q.Choose("Why does each column of a Markov matrix add up to 1?",
                        "The chances of all next states together are 100%.",
                        "From each state you must go somewhere", "All states are equally likely", "Its determinant is 1", "Nothing ever changes"),
                    Q.Choose("What do you need to know to predict tomorrow with a Markov chain?",
                        "The past doesn't matter once you know the present.",
                        "Only the state of today", "The whole past", "The very first day", "Nothing at all")),

                S("The steady state",
                    new[] { "Mv = v", "In equals out", "Forgetting the start" },
                    "After many steps, the shares of most Markov chains settle down. That steady state solves Mv = v, so it is the eigenvector with the eigenvalue 1, scaled to add up to 1.\n" +
                    "All other eigenvalues are smaller in size, so the start is forgotten.\n" +
                    "Google's first way to rank web pages used a steady state like that.",
                    "M has the rows (0.9, 0.5), (0.1, 0.5). What leaves sunny must come back: 0.1 * sunny = 0.5 * rainy. So sunny is 5 times rainy: (5/6, 1/6).",
                    P(Q.Num("In the steady state, sunny is 3 times as likely as rainy, and both add up to 1. What is the chance of sunny?", "3/4",
                            "3 parts of 4.")
                        .WithHint("Rainy is one part, and sunny is three parts.")
                        .Verify(() => 3 / 4.0)),
                    Q.Num("M has the rows (0.8, 0.4) and (0.2, 0.6). What is the first share of the steady state?", "2/3",
                        "0.2a = 0.4b gives a = 2b.")
                        .Verify(() => { var m = Rows(V(0.8, 0.4), V(0.2, 0.6)); var v = V(1, 0); for (int i = 0; i < 200; i++) v = Times(m, v); return v[0]; }),
                    Q.Num("Each step, 10% go from A to B, and 40% go from B to A. Which share is in A in the steady state?", "4/5",
                        "0.1a = 0.4b gives a = 4b.")
                        .Verify(() => { var m = Rows(V(0.9, 0.4), V(0.1, 0.6)); var v = V(0, 1); for (int i = 0; i < 200; i++) v = Times(m, v); return v[0]; }),
                    Q.Num("Which eigenvalue belongs to the steady state?", "1",
                        "Mv = 1 * v: nothing changes anymore.")
                        .Verify(() => LargestEigenvalue(V(0.8, 0.4), V(0.2, 0.6))),
                    Q.Choose("You start such a chain with other shares. What changes in the long run?",
                        "The parts with smaller eigenvalues die out.",
                        "Nothing, it goes to the same steady state", "It goes to another steady state", "It never settles", "All shares become 0"),
                    Q.Choose("What does a steady state mean?",
                        "People still move, but the shares stay.",
                        "As much flows into each state as out of it", "Nobody moves anymore", "All shares are equal", "One state has everything")),

                S("Growing or dying out",
                    new[] { "Populations in steps", "The largest eigenvalue", "The final proportions" },
                    "Many things go in steps: next = A * now. Young and adult animals, several bank accounts, rooms that share their heat.\n" +
                    "The eigenvalue with the largest size decides. Above 1, it grows. Below 1, it dies out. Exactly 1, it settles.\n" +
                    "Its eigenvector says in which proportions things end up.",
                    "Each adult pair has one young pair per year, and young ones are adults after a year: the rows (0, 1), (1, 1). The largest eigenvalue is about 1.618, the golden ratio. So it grows by about 62% per year.",
                    P(Q.Num("The largest eigenvalue is 1.05. By how many percent does the population grow per step in the long run?", "5",
                            "Times 1.05 means 5% more.")
                        .WithHint("Times 1.05 is 100% plus what?")
                        .Verify(() => (1.05 - 1) * 100)),
                    Q.Num("A has the rows (0, 2) and (1, 1). What is its largest eigenvalue?", "2",
                        "lambda^2 - lambda - 2 = 0 gives 2 and -1.")
                        .Verify(() => LargestEigenvalue(V(0, 2), V(1, 1))),
                    Q.Num("A has the rows (0.5, 0) and (0.2, k) with a positive k. From which k on does it no longer die out?", "1",
                        "The eigenvalues are 0.5 and k.")
                        .Verify(() => 1),
                    Q.Num("This year there are 3 young and 5 adult pairs. Next year: young = adult now, and adult = young + adult now. How many adult pairs are there next year?", "8",
                        "3 + 5 = 8. These are the Fibonacci numbers.")
                        .Verify(() => Times(Rows(V(0, 1), V(1, 1)), V(3, 5))[1]),
                    Q.Choose("The largest eigenvalue has the size 0.8. What happens in the long run?",
                        "In the long run, each step leaves only 80%.",
                        "Everything dies out", "Everything grows", "Everything settles at 0.8", "Everything swings forever"),
                    Q.Choose("What does the eigenvector of the largest eigenvalue tell you?",
                        "All other directions are left behind.",
                        "The proportions in which things end up", "How fast things grow", "When the growth stops", "How it all started")),
            },
            examPool: new[]
            {
                Q.Num("The start is 2u + 3w, with the eigenvalues 3 for u and 1 for w. Which number stands before u after 4 steps?", "162",
                    "2 * 3^4 = 162.")
                    .Verify(() => 2 * Math.Pow(3, 4)),
                Q.Num("M has the rows (0.7, 0.2) and (0.3, 0.8). Today's shares are (0.5, 0.5). What is the first share tomorrow?", "0.45",
                    "0.35 + 0.1 = 0.45.")
                    .Verify(() => Times(Rows(V(0.7, 0.2), V(0.3, 0.8)), V(0.5, 0.5))[0]),
                Q.Num("Each step, 20% go from A to B, and 30% go from B to A. Which share is in A in the steady state?", "3/5",
                    "0.2a = 0.3b gives a = 1.5b.")
                    .Verify(() => { var m = Rows(V(0.8, 0.3), V(0.2, 0.7)); var v = V(1, 0); for (int i = 0; i < 200; i++) v = Times(m, v); return v[0]; }),
                Q.Num("A = P D P^-1, and D has 1, 2 and 5 on its diagonal. What is the determinant of A?", "10",
                    "1 * 2 * 5 = 10.")
                    .Verify(() => Det(V(1, 0, 0), V(0, 2, 0), V(0, 0, 5))),
                Q.Num("D has the rows (1/2, 0) and (0, 4). What is the bottom right number of D^3?", "64",
                    "4^3 = 64.")
                    .Verify(() => Math.Pow(4, 3)),
                Q.Num("A has the rows (1, 4) and (1, 1). What is its largest eigenvalue?", "3",
                    "lambda^2 - 2 lambda - 3 = 0 gives 3 and -1.")
                    .Verify(() => LargestEigenvalue(V(1, 4), V(1, 1))),
            });
    }
}
