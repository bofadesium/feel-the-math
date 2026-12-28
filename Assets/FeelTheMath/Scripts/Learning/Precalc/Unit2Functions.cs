using System;

namespace FeelTheMath.Learning.Precalc
{
    public static partial class PrecalcCourse
    {
        private static Unit Unit2() => new Unit(2, "Functions and graphs", "Functions and graphs",
            "What a function does, where it is defined, how its graph moves, and how functions are chained and undone. Limits and the chain rule stand on this.",
            quizAfter: new[] { 2, 4 },
            sections: new[]
            {
                S("What a function does",
                    new[] { "Evaluating f(x)", "One output for each input", "Reading a graph" },
                    "A function is a rule that gives exactly one output for each input. f(3) means: put 3 in.\n" +
                    "On a graph, the input runs along the x-axis, and the height of the graph is the output.\n" +
                    "Vertical line test: if some vertical line meets the graph twice, one input would have two outputs, so it isn't a function.",
                    "f(x) = x^2 - 2x. Then f(4) = 16 - 8 = 8, and f(-1) = 1 + 2 = 3. The input goes in everywhere x stands.",
                    P(Q.Num("f(x) = 2x^2 - 3. Find f(4).", "29",
                            "2 * 4^2 - 3 = 32 - 3 = 29.")
                        .WithHint("Put 4 in for x. Square it first, then double, then take away 3.")
                        .Verify(() => 2 * 4 * 4 - 3.0)),
                    Q.Num("f(x) = x^2 + 5x. Find f(-2).", "-6",
                        "(-2)^2 + 5 * (-2) = 4 - 10 = -6.")
                        .Verify(() => (-2.0) * (-2) + 5 * (-2)),
                    Q.Num("g(x) = (x + 7)/(x - 1). Find g(3).", "5",
                        "(3 + 7)/(3 - 1) = 10/2 = 5.")
                        .Verify(() => (3 + 7) / (3 - 1.0)),
                    Q.Expr("f(x) = x^2 + 1. Write out f(x + 1).", "x^2 + 2x + 2",
                        "(x + 1)^2 + 1 = x^2 + 2x + 1 + 1 = x^2 + 2x + 2.")
                        .Verify(x => (x + 1) * (x + 1) + 1),
                    Q.Choose("A vertical line crosses a graph in two points. What does that tell you?",
                        "One input would have two outputs, and a function allows only one.",
                        "It isn't the graph of a function", "The function has two zeros", "The function is increasing", "The graph is a parabola"),
                    Q.Choose("The point (2, 7) is on the graph of f. Which equation says the same?",
                        "The input comes first, and the height is the output: f(2) = 7.",
                        "f(2) = 7", "f(7) = 2", "f(2) + f(7) = 0", "f(x) = 2x + 7")),

                S("Domain and range",
                    new[] { "Where a function is defined", "Which outputs it reaches", "Division by zero and square roots" },
                    "The domain is all inputs the function accepts. The range is all outputs it can give.\n" +
                    "Two things to look for: you can't divide by 0, and you can't take the square root of a negative number.\n" +
                    "The range shows on the graph as the heights it reaches.",
                    "f(x) = sqrt(x - 3) needs x - 3 >= 0, so its domain is x >= 3. Square roots are never negative, so its range is y >= 0.",
                    P(Q.Num("f(x) = 5/(x - 4). Which number is not in the domain?", "4",
                            "At x = 4 the bottom is 0, and you can't divide by 0.")
                        .WithHint("Which x makes the bottom zero?")
                        .Verify(() => 4)),
                    Q.Num("f(x) = sqrt(2x - 10). What is the smallest number in the domain?", "5",
                        "2x - 10 >= 0 means x >= 5.")
                        .Verify(() => 10 / 2.0),
                    Q.List("f(x) = 1/(x^2 - 9). Which two numbers are not in the domain?",
                        "x^2 - 9 = 0 at x = 3 and x = -3. There the bottom is 0.", "-3", "3"),
                    Q.Num("f(x) = x^2 + 6. What is the smallest number in the range?", "6",
                        "x^2 is never below 0, so x^2 + 6 is never below 6. It is 6 at x = 0.")
                        .Verify(() => 0 * 0 + 6.0),
                    Q.Choose("What is the domain of f(x) = sqrt(x)?",
                        "The square root of a negative number isn't a real number, and sqrt(0) = 0 is fine.",
                        "x >= 0", "x > 0", "all real numbers", "x <= 0"),
                    Q.Choose("The graph of f reaches every height from -1 up to 4, and no others. What is -1 <= y <= 4?",
                        "Heights are outputs, and all the outputs together are the range.",
                        "The range of f", "The domain of f", "The slope of f", "The zeros of f")),

                S("Moving graphs",
                    new[] { "Shifts", "Stretches", "Reflections" },
                    "Changes outside the function move the graph up and down: f(x) + 3 is 3 higher, 2f(x) is twice as tall, -f(x) is flipped upside down.\n" +
                    "Changes inside move it sideways, and the opposite way from what you'd guess: f(x - 3) is shifted 3 to the right, f(2x) is squeezed to half the width.",
                    "y = (x - 2)^2 + 1 is the parabola y = x^2, moved 2 right and 1 up. Its lowest point went from (0, 0) to (2, 1).",
                    P(Q.Num("The lowest point of y = x^2 is at x = 0. At which x is the lowest point of y = (x - 5)^2?", "5",
                            "f(x - 5) is f shifted 5 to the right, so the lowest point moves to x = 5.")
                        .WithHint("For which x is the bracket 0? That is where the square is smallest.")
                        .Verify(() => 5)),
                    Q.Num("The lowest point of y = (x + 3)^2 - 8 is at which height y?", "-8",
                        "At x = -3 the square is 0, and -8 is left. The shift of -8 moves the parabola down 8.")
                        .Verify(() => (-3.0 + 3) * (-3 + 3) - 8),
                    Q.Expr("Shift y = x^2 up by 4 and right by 1. y = ?", "(x - 1)^2 + 4",
                        "Right by 1 is x - 1 inside, up by 4 is + 4 outside.")
                        .Verify(x => (x - 1) * (x - 1) + 4),
                    Q.Num("The point (3, 10) is on y = f(x). What is y at x = 3 on the graph of y = 2f(x) - 1?", "19",
                        "Double the height, then take away 1: 2 * 10 - 1 = 19.")
                        .Verify(() => 2 * 10 - 1.0),
                    Q.Choose("How does the graph of y = f(x + 2) differ from y = f(x)?",
                        "A change inside works the opposite way: every point is reached 2 earlier, so the graph moves left.",
                        "It is shifted 2 to the left", "It is shifted 2 to the right", "It is shifted 2 up", "It is twice as tall"),
                    Q.Choose("How does the graph of y = -f(x) differ from y = f(x)?",
                        "Every height changes its sign, so the graph is mirrored in the x-axis.",
                        "It is flipped upside down", "It is mirrored left to right", "It is shifted down by 1", "It doesn't change")),

                S("Chaining functions",
                    new[] { "Composition f(g(x))", "Inside and outside", "The order matters" },
                    "f(g(x)) means: do g first, then put its output into f. g is the inside, f is the outside.\n" +
                    "The order matters: putting on socks and then shoes is not the same as shoes and then socks.\n" +
                    "To take a chain apart, ask what happens to x first. The chain rule in Calculus 1 needs exactly that.",
                    "f(x) = x^2 and g(x) = x + 3. f(g(2)) = f(5) = 25, but g(f(2)) = g(4) = 7.",
                    P(Q.Num("f(x) = 3x and g(x) = x + 4. Find f(g(2)).", "18",
                            "g(2) = 6, then f(6) = 18.")
                        .WithHint("Start inside: what is g(2)? Then put that into f.")
                        .Verify(() => 3 * (2 + 4.0))),
                    Q.Num("f(x) = 3x and g(x) = x + 4. Find g(f(2)).", "10",
                        "f(2) = 6, then g(6) = 10.")
                        .Verify(() => 3 * 2 + 4.0),
                    Q.Expr("f(x) = x^2 and g(x) = 2x + 1. Write f(g(x)) in terms of x.", "(2x + 1)^2",
                        "Put 2x + 1 in for x in x^2: (2x + 1)^2.")
                        .Verify(x => (2 * x + 1) * (2 * x + 1)),
                    Q.Num("f(x) = sqrt(x) and g(x) = x^2 + 9. Find f(g(4)).", "5",
                        "g(4) = 25, and sqrt(25) = 5.")
                        .Verify(() => Math.Sqrt(4 * 4 + 9)),
                    Q.Choose("h(x) = sin(x^2). Which function is the inside?",
                        "Whatever happens to x first is the inside: it is squared, and then comes the sine.",
                        "x^2", "sin(x)", "sin(x^2)", "x"),
                    Q.Choose("In f(g(x)), which function works first?",
                        "x goes into g, and what comes out goes into f.",
                        "g, the inside one", "f, because it is written first", "Both at the same time", "Whichever is simpler")),

                S("Inverse functions",
                    new[] { "Undoing a function", "Finding an inverse", "Mirror image in y = x" },
                    "The inverse of f undoes f: if f(3) = 10, the inverse takes 10 back to 3.\n" +
                    "To find it, write y = f(x), then solve for x. On a graph, the inverse is the mirror image in the line y = x.\n" +
                    "Only a function that never gives the same output twice has an inverse.",
                    "f(x) = 2x + 6. Solve y = 2x + 6 for x: x = (y - 6)/2. So the inverse of f is (x - 6)/2: first take away 6, then halve.",
                    P(Q.Expr("f(x) = x + 9. What is the inverse function of f?", "x - 9",
                            "Adding 9 is undone by taking 9 away.")
                        .WithHint("What undoes adding 9?")
                        .Verify(x => x - 9)),
                    Q.Expr("f(x) = 5x - 2. What is the inverse function of f?", "(x + 2)/5",
                        "y = 5x - 2 gives x = (y + 2)/5. Undo the last step first: add 2, then divide by 5.")
                        .Verify(x => (x + 2) / 5),
                    Q.Num("f(4) = 11 and f has an inverse. What does the inverse give for the input 11?", "4",
                        "The inverse takes the output back to the input.")
                        .Verify(() => 4),
                    Q.Num("f(x) = x^3 + 1. What does the inverse of f give for the input 28?", "3",
                        "x^3 + 1 = 28 means x^3 = 27, so x = 3.")
                        .Verify(() => Math.Pow(28 - 1, 1 / 3.0)),
                    Q.Choose("How do the graphs of f and its inverse lie to each other?",
                        "Input and output change places, so every point (a, b) becomes (b, a). That mirrors the graph in y = x.",
                        "They are mirror images in the line y = x", "They are mirror images in the x-axis", "They are parallel", "They never meet"),
                    Q.Choose("Why has f(x) = x^2 no inverse on all real numbers?",
                        "3 and -3 both give 9, so nobody can tell which one 9 came from.",
                        "Two inputs can give the same output", "It is never negative", "It isn't a function", "Its graph is not a line")),
            },
            examPool: new[]
            {
                Q.Num("f(x) = x^2 - 3x + 1. Find f(-1).", "5",
                    "1 + 3 + 1 = 5.")
                    .Verify(() => 1 + 3 + 1.0),
                Q.Num("f(x) = 2x - 1 and g(x) = x^2. Find f(g(3)).", "17",
                    "g(3) = 9, and f(9) = 17.")
                    .Verify(() => 2 * 9 - 1.0),
                Q.Expr("f(x) = 4x + 8. What is the inverse function of f?", "(x - 8)/4",
                    "Undo + 8, then undo times 4: (x - 8)/4.")
                    .Verify(x => (x - 8) / 4),
                Q.Num("f(x) = sqrt(12 - 3x). What is the largest number in the domain?", "4",
                    "12 - 3x >= 0 means x <= 4.")
                    .Verify(() => 12 / 3.0),
                Q.Expr("Shift y = x^2 left by 3 and down by 5. y = ?", "(x + 3)^2 - 5",
                    "Left by 3 is x + 3 inside, down by 5 is - 5 outside.")
                    .Verify(x => (x + 3) * (x + 3) - 5),
                Q.Expr("f(x) = 1/x and g(x) = x + 2. Write f(g(x)) in terms of x.", "1/(x + 2)",
                    "Put x + 2 in for x in 1/x.")
                    .Verify(x => 1 / (x + 2)),
            });
    }
}
