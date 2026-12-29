using System;
using static FeelTheMath.Learning.CourseChecks;
using static FeelTheMath.Learning.CourseParts;

namespace FeelTheMath.Learning.Calc3
{
    public static partial class Calc3Course
    {
        private static Unit Unit1() => new Unit(1, "Vectors and space", "Vectors and space",
            "Arrows, angles, planes and surfaces: the tools for everything that happens in three dimensions.",
            quizAfter: new[] { 1, 3 },
            sections: new[]
            {
                S("Vectors",
                    new[] { "Adding and stretching", "Length", "Unit vectors" },
                    "A vector is an arrow: it has a length and a direction, but no fixed place. (3, 4) means 3 to the right and 4 up.\n" +
                    "Add vectors number by number: put one arrow at the tip of the other. Multiplying by a number stretches the arrow.\n" +
                    "The length of (x, y, z) is sqrt(x^2 + y^2 + z^2). Divide a vector by its length, and you get the unit vector in its direction.",
                    "(1, 2, 2) has the length sqrt(1 + 4 + 4) = 3. Its unit vector is (1/3, 2/3, 2/3).",
                    P(Q.Num("What is the length of the vector (3, 4)?", "5",
                            "sqrt(9 + 16) = sqrt(25) = 5.")
                        .WithHint("Pythagoras: square both, add, take the root.")
                        .Verify(() => Length(3, 4))),
                    Q.Num("What is the length of the vector (2, 3, 6)?", "7",
                        "sqrt(4 + 9 + 36) = sqrt(49) = 7.")
                        .Verify(() => Length(2, 3, 6)),
                    Q.Num("a = (1, 4, 2) and b = (3, -1, 5). What is the second number of a + b?", "3",
                        "4 + (-1) = 3.")
                        .Verify(() => 4 - 1.0),
                    Q.Num("How far apart are the points (1, 2, 3) and (4, 6, 3)?", "5",
                        "The arrow between them is (3, 4, 0), and its length is 5.")
                        .Verify(() => Length(4 - 1, 6 - 2, 3 - 3)),
                    Q.Choose("What is -2 times a vector?",
                        "The 2 stretches it, and the minus turns it around.",
                        "An arrow twice as long that points the other way", "An arrow twice as long in the same direction", "The same arrow, moved down by 2", "A number"),
                    Q.Choose("What is a unit vector?",
                        "It only says a direction, because its length is always the same.",
                        "A vector of length 1", "A vector with one number", "A vector that starts at the origin", "The vector (1, 1, 1)")),

                S("The dot product",
                    new[] { "Multiply and add", "Angles", "Perpendicular vectors" },
                    "a dot b multiplies the matching numbers and adds them up. The result is a number, not a vector.\n" +
                    "It is also |a||b| cos(angle), so it says how much two arrows go the same way: positive for a sharp angle, 0 for a right angle, negative if they point against each other.\n" +
                    "Work is a dot product: only the part of the force along the way counts.",
                    "(1, 2, 3) dot (4, 0, -1) = 4 + 0 - 3 = 1. And (2, 1) dot (-1, 2) = -2 + 2 = 0, so these two are perpendicular.",
                    P(Q.Num("What is (2, 3) dot (4, 1)?", "11",
                            "2 * 4 + 3 * 1 = 11.")
                        .WithHint("First times first, plus second times second.")
                        .Verify(() => Dot(V(2, 3), V(4, 1)))),
                    Q.Num("What is (1, -2, 3) dot (5, 1, 2)?", "9",
                        "5 - 2 + 6 = 9.")
                        .Verify(() => Dot(V(1, -2, 3), V(5, 1, 2))),
                    Q.Num("For which k are (3, k) and (4, -6) perpendicular?", "2",
                        "12 - 6k = 0 gives k = 2.")
                        .Verify(() => 12 / 6.0),
                    Q.Num("a has the length 4, b has the length 5, and the angle between them is 60 degrees. What is a dot b?", "10",
                        "4 * 5 * cos(60 degrees) = 20 * 1/2 = 10.")
                        .Verify(() => 4 * 5 * Math.Cos(Math.PI / 3)),
                    Q.Choose("a dot b = 0, and neither is the zero vector. What does that say?",
                        "cos(angle) = 0 means a right angle.",
                        "They are perpendicular", "They are parallel", "They are equal", "They point in opposite directions"),
                    Q.Choose("What kind of thing is a dot b?",
                        "Products are added up, and that gives one number.",
                        "A number", "A vector", "An angle", "A plane")),

                S("The cross product",
                    new[] { "A perpendicular vector", "Area", "The right-hand rule" },
                    "a cross b is a vector perpendicular to both a and b. The right-hand rule says to which side: curl your fingers from a to b, and the thumb shows it.\n" +
                    "Its length |a||b| sin(angle) is the area of the parallelogram that the two arrows span.\n" +
                    "a cross b = (a2 b3 - a3 b2, a3 b1 - a1 b3, a1 b2 - a2 b1), and b cross a is the opposite.",
                    "(1, 0, 0) cross (0, 1, 0) = (0, 0, 1): two arrows on the floor give one that points straight up.",
                    P(Q.Num("a and b are perpendicular, with the lengths 3 and 5. How long is a cross b?", "15",
                            "3 * 5 * sin(90 degrees) = 15, the area of a 3 by 5 rectangle.")
                        .WithHint("It is the area of the rectangle that they span.")
                        .Verify(() => Length(Cross(V(3, 0, 0), V(0, 5, 0))))),
                    Q.Num("(2, 0, 0) cross (0, 3, 0) points straight up. What is its third number?", "6",
                        "2 * 3 - 0 * 0 = 6.")
                        .Verify(() => Cross(V(2, 0, 0), V(0, 3, 0))[2]),
                    Q.Num("What is the area of the parallelogram spanned by (1, 2, 0) and (3, 1, 0)?", "5",
                        "The cross product is (0, 0, 1 - 6) = (0, 0, -5), and its length is 5.")
                        .Verify(() => Length(Cross(V(1, 2, 0), V(3, 1, 0)))),
                    Q.Num("What is the first number of (1, 2, 3) cross (4, 5, 6)?", "-3",
                        "2 * 6 - 3 * 5 = -3.")
                        .Verify(() => Cross(V(1, 2, 3), V(4, 5, 6))[0]),
                    Q.Choose("a cross b is the zero vector, and neither a nor b is. What does that say?",
                        "The parallelogram has no area, so the arrows lie along one line.",
                        "They are parallel", "They are perpendicular", "They have the same length", "Both are unit vectors"),
                    Q.Choose("How is b cross a related to a cross b?",
                        "Curling the fingers the other way turns the thumb around.",
                        "It points the opposite way", "It is the same", "It is twice as long", "It is perpendicular to it")),

                S("Lines and planes",
                    new[] { "A point and a direction", "A point and a normal", "Reading an equation" },
                    "A line needs a point and a direction: (x, y, z) = point + t * direction. As t runs, you walk along the line.\n" +
                    "A plane needs a point and a normal vector, which is perpendicular to it.\n" +
                    "You can read the normal off the equation: 2x - y + 3z = 6 has the normal (2, -1, 3).",
                    "The plane through (1, 1, 1) with the normal (2, 0, 3) is 2x + 3z = d. Put the point in: d = 2 + 3 = 5.",
                    P(Q.Num("A line starts at (1, 2, 3) and runs along (2, 0, 1). What is x at t = 4?", "9",
                            "1 + 4 * 2 = 9.")
                        .WithHint("Start at 1, and add 2 for each step of t.")
                        .Verify(() => 1 + 4 * 2.0)),
                    Q.Num("The plane x + 2y + 3z = d goes through (1, 1, 2). What is d?", "9",
                        "1 + 2 + 6 = 9.")
                        .Verify(() => Dot(V(1, 2, 3), V(1, 1, 2))),
                    Q.Num("At which t does the line (t, 2t, 5 - t) meet the floor z = 0?", "5",
                        "5 - t = 0 gives t = 5.")
                        .Verify(() => 5),
                    Q.Num("How far is the plane 2x + 2y + z = 9 from the origin? Divide 9 by the length of the normal.", "3",
                        "The normal (2, 2, 1) has the length 3, and 9/3 = 3.")
                        .Verify(() => 9 / Length(2, 2, 1)),
                    Q.Choose("Which vector is perpendicular to the plane 4x - y + 2z = 7?",
                        "The normal is made of the numbers in front of x, y and z.",
                        "(4, -1, 2)", "(4, 1, 2)", "(7, 7, 7)", "(1, 4, 0)"),
                    Q.Choose("You know three points of a plane. How do you get its normal vector?",
                        "Both arrows lie in the plane, and the cross product is perpendicular to both.",
                        "Take the cross product of two arrows between the points", "Add the three points", "Take the dot product of two of the points", "Take the middle of the three points")),

                S("Surfaces",
                    new[] { "Graphs of f(x, y)", "Level curves", "Bowls, saddles and spheres" },
                    "z = f(x, y) gives a height for every spot on the floor. Its graph is a surface, like a landscape.\n" +
                    "Cut it at one height, and you get a level curve. Many of them make a contour map. Where they lie close together, it is steep.\n" +
                    "Know these: z = x^2 + y^2 is a bowl, z = x^2 - y^2 is a saddle, and x^2 + y^2 + z^2 = r^2 is a sphere.",
                    "z = x^2 + y^2 at the height 9: x^2 + y^2 = 9 is a circle with radius 3. Higher up, the circles get wider.",
                    P(Q.Num("f(x, y) = x^2 + 3y. What is f(2, 1)?", "7",
                            "4 + 3 = 7.")
                        .WithHint("Put 2 in for x, and 1 for y.")
                        .Verify(() => 2 * 2 + 3 * 1.0)),
                    Q.Num("What is the radius of the level curve of z = x^2 + y^2 at the height 25?", "5",
                        "x^2 + y^2 = 25 is a circle with radius 5.")
                        .Verify(() => Math.Sqrt(25)),
                    Q.Num("What is the radius of the sphere x^2 + y^2 + z^2 = 49?", "7",
                        "The right side is the radius squared.")
                        .Verify(() => Math.Sqrt(49)),
                    Q.Num("A sphere is (x - 1)^2 + (y + 2)^2 + z^2 = 16. What is the y of its center?", "-2",
                        "y + 2 = y - (-2), so the center is (1, -2, 0).")
                        .Verify(() => -2),
                    Q.Choose("On a contour map, the lines lie very close together. What does that mean?",
                        "A small step sideways changes the height a lot.",
                        "The ground is steep there", "The ground is flat there", "There is a peak", "There is a lake"),
                    Q.Choose("Which surface is a saddle?",
                        "It goes up along x and down along y.",
                        "z = x^2 - y^2", "z = x^2 + y^2", "x^2 + y^2 + z^2 = 1", "z = x + y")),
            },
            examPool: new[]
            {
                Q.Num("What is the length of the vector (2, -1, 2)?", "3",
                    "sqrt(4 + 1 + 4) = 3.")
                    .Verify(() => Length(2, -1, 2)),
                Q.Num("What is (3, 1, 2) dot (1, 4, -1)?", "5",
                    "3 + 4 - 2 = 5.")
                    .Verify(() => Dot(V(3, 1, 2), V(1, 4, -1))),
                Q.Num("What is the third number of (1, 2, 0) cross (3, 4, 0)?", "-2",
                    "1 * 4 - 2 * 3 = -2.")
                    .Verify(() => Cross(V(1, 2, 0), V(3, 4, 0))[2]),
                Q.Num("The plane 3x - y + z = d goes through (2, 1, 4). What is d?", "9",
                    "6 - 1 + 4 = 9.")
                    .Verify(() => Dot(V(3, -1, 1), V(2, 1, 4))),
                Q.Num("For which k are (1, 2, k) and (4, 1, -2) perpendicular?", "3",
                    "4 + 2 - 2k = 0 gives k = 3.")
                    .Verify(() => 6 / 2.0),
                Q.Num("How far is the point (4, 4, 7) from the origin?", "9",
                    "sqrt(16 + 16 + 49) = sqrt(81) = 9.")
                    .Verify(() => Length(4, 4, 7)),
            });
    }
}
