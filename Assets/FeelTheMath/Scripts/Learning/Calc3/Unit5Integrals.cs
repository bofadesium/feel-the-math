using System;
using static FeelTheMath.Learning.CourseChecks;
using static FeelTheMath.Learning.CourseParts;

namespace FeelTheMath.Learning.Calc3
{
    public static partial class Calc3Course
    {
        private static Unit Unit5() => new Unit(5, "Multiple integrals", "Multiple integrals",
            "Adding up over areas and solids: volumes, masses, averages, and the point where a thing balances.",
            quizAfter: new[] { 1, 3 },
            sections: new[]
            {
                S("Double integrals",
                    new[] { "Volume under a surface", "From the inside out", "Order on a rectangle" },
                    "A double integral adds up f over a region: tiny areas times the height f. For a positive f that is the volume under the surface.\n" +
                    "Do it one variable at a time, from the inside out. While you integrate over y, x is just a number.\n" +
                    "Over a rectangle the order doesn't matter.",
                    "f = xy for x from 0 to 2 and y from 0 to 3. Inside, over y: x * 9/2. Outside, over x: 9/2 * 2 = 9.",
                    P(Q.Num("Integrate the constant 5 over a rectangle of 2 by 3. What do you get?", "30",
                            "It is a box: 2 * 3 * 5 = 30.")
                        .WithHint("Think of a box with the height 5.")
                        .Verify(() => Integral((x, y) => 5, 0, 2, 0, 3))),
                    Q.Num("Integrate x + y for x from 0 to 2 and y from 0 to 2.", "8",
                        "Each of the two terms gives 4.")
                        .Verify(() => Integral((x, y) => x + y, 0, 2, 0, 2)),
                    Q.Num("Integrate 6x^2 y for x from 0 to 1 and y from 0 to 2.", "4",
                        "The integral of 6x^2 is 2, and that of y is 2.")
                        .Verify(() => Integral((x, y) => 6 * x * x * y, 0, 1, 0, 2)),
                    Q.Num("Integrate xy for x from 0 to 2 and y from 0 to 4.", "16",
                        "The integral of x is 2, and that of y is 8.")
                        .Verify(() => Integral((x, y) => x * y, 0, 2, 0, 4)),
                    Q.Choose("What does the double integral of 1 over a region give?",
                        "A slab with the height 1 has as much volume as its floor has area.",
                        "The area of the region", "Always 1", "The length of its edge", "The height of the region"),
                    Q.Choose("In the inner integral over y, what do you do with x?",
                        "x stands still while y runs.",
                        "Treat it as a number", "Integrate it at the same time", "Set it to 0", "Replace it with y")),

                S("Regions with slanted edges",
                    new[] { "Limits that depend on x", "Drawing the region", "Swapping the order" },
                    "If the region has slanted or curved edges, the inner limits depend on the outer variable.\n" +
                    "Draw it. Take a slice at one x: from which y to which y does it go? Those are the inner limits. Then let x run.\n" +
                    "Sometimes the other order is much easier. The picture tells you the new limits.",
                    "The triangle under y = x, for x from 0 to 1: y goes from 0 to x. The integral of 1 is the integral of x dx = 1/2, the area of the triangle.",
                    P(Q.Num("Integrate 1 over the triangle with x from 0 to 4 and y from 0 to x.", "8",
                            "The integral of x from 0 to 4 is 8, the area of the triangle.")
                        .WithHint("The integral of 1 gives the area of the triangle.")
                        .Verify(() => Integral((x, y) => 1, 0, 4, x => 0, x => x))),
                    Q.Num("Integrate y for x from 0 to 3 and y from 0 to x.", "9/2",
                        "Inside: x^2/2. Outside: 27/6 = 9/2.")
                        .Verify(() => Integral((x, y) => y, 0, 3, x => 0, x => x)),
                    Q.Num("Integrate 2x for x from 0 to 1 and y from x^2 to 1.", "1/2",
                        "Inside: 2x(1 - x^2). Outside: 1 - 1/2 = 1/2.")
                        .Verify(() => Integral((x, y) => 2 * x, 0, 1, x => x * x, x => 1)),
                    Q.Num("A region lies between y = x^2 and y = 3x. How long is its slice at x = 1?", "2",
                        "From y = 1 to y = 3.")
                        .Verify(() => 3 * 1 - 1.0),
                    Q.Choose("A triangle has x from 0 to 1 and y from 0 to x. You swap the order. From where to where does x go, for a fixed y?",
                        "At the height y the triangle starts at the line x = y and ends at x = 1.",
                        "From y to 1", "From 0 to y", "From 0 to 1", "From 1 to 2"),
                    Q.Choose("Which limits of a double integral may contain a variable?",
                        "In the end a number has to come out, so the outer limits are numbers.",
                        "The inner ones", "The outer ones", "Both", "None")),

                S("Polar coordinates",
                    new[] { "Disks and rings", "dA = r dr d(angle)", "When to use them" },
                    "For disks and rings, use the distance r from the center and the angle. x = r cos(angle), y = r sin(angle), and x^2 + y^2 = r^2.\n" +
                    "A tiny piece has the area r dr d(angle), not just dr d(angle): farther out, the same angle covers more ground.\n" +
                    "Forgetting this r is the most common mistake.",
                    "The area of a disk with radius 3: the integral of r dr from 0 to 3 is 9/2, times 2pi gives 9pi.",
                    P(Q.Num("What is x^2 + y^2 at the distance r = 5 from the center?", "25",
                            "x^2 + y^2 = r^2 = 25.")
                        .WithHint("Pythagoras: x^2 + y^2 is the distance squared.")
                        .Verify(() => 5 * 5.0)),
                    Q.Num("Integrate 1 over a disk with radius 2. Give the exact answer.", "4pi",
                        "The integral of r dr is 2, times 2pi.")
                        .Verify(() => 2 * Math.PI * Integral(r => r, 0, 2)),
                    Q.Num("Integrate x^2 + y^2 over the disk with radius 1. Give the exact answer.", "pi/2",
                        "The integral of r^2 * r dr is 1/4, times 2pi gives pi/2.")
                        .Verify(() => 2 * Math.PI * Integral(r => r * r * r, 0, 1)),
                    Q.Num("A ring goes from r = 1 to r = 3. What is its area? Give the exact answer.", "8pi",
                        "9pi - pi = 8pi.")
                        .Verify(() => 2 * Math.PI * Integral(r => r, 1, 3)),
                    Q.Choose("What is a tiny piece of area dA in polar coordinates?",
                        "It is about a rectangle with the sides dr and r d(angle).",
                        "r dr d(angle)", "dr d(angle)", "r^2 dr d(angle)", "2pi dr"),
                    Q.Choose("When are polar coordinates a good idea?",
                        "Then the limits are plain numbers.",
                        "When the region or the function is round", "When the region is a rectangle", "Always", "When the function is negative")),

                S("Triple integrals",
                    new[] { "Mass from density", "Cylinders", "Balls" },
                    "A triple integral adds up over a solid: density times tiny volumes gives the mass. With the density 1 you get the volume.\n" +
                    "For cylinders use r, the angle and z, with dV = r dz dr d(angle). For balls use the distance R from the center: a thin shell has the volume 4pi R^2 dR.",
                    "The volume of a ball with radius a: add up its shells, the integral of 4pi R^2 dR from 0 to a. That is 4/3 pi a^3.",
                    P(Q.Num("A box of 2 by 3 by 4 has the density 5 everywhere. What is its mass?", "120",
                            "The volume is 24, times 5 gives 120.")
                        .WithHint("Density times volume.")
                        .Verify(() => 5 * Integral((x, y) => 4, 0, 2, 0, 3))),
                    Q.Num("Integrate xyz over the cube with x, y and z from 0 to 2.", "8",
                        "Each of the three integrals gives 2, and 2 * 2 * 2 = 8.")
                        .Verify(() => Math.Pow(Integral(x => x, 0, 2), 3)),
                    Q.Num("What is the volume of a cylinder with radius 2 and height 5? Give the exact answer.", "20pi",
                        "The disk has the area 4pi, times 5.")
                        .Verify(() => 2 * Math.PI * Integral(r => 5 * r, 0, 2)),
                    Q.Num("What is the volume of a ball with radius 3? Give the exact answer.", "36pi",
                        "4/3 * pi * 27 = 36pi.")
                        .Verify(() => Integral(r => 4 * Math.PI * r * r, 0, 3)),
                    Q.Choose("You integrate the density over a solid. What do you get?",
                        "Density times a tiny volume is a tiny mass.",
                        "Its mass", "Its surface", "Its center", "Its height"),
                    Q.Choose("Which coordinates suit a ball best?",
                        "There the ball is simply all distances from 0 to its radius.",
                        "The distance from the center, and two angles", "x, y and z", "r, one angle and the height z", "Only one angle")),

                S("Averages and balance",
                    new[] { "Average of a function", "Center of mass", "Symmetry" },
                    "The average of f over a region is its integral, divided by the area.\n" +
                    "The center of mass is the average position, weighted by mass: its x is (integral of x * density)/mass. There you could balance the thing on a fingertip.\n" +
                    "Symmetry saves work: if both halves are alike, the center lies on the line between them.",
                    "The triangle with the corners (0, 0), (3, 0) and (0, 3): the integral of x is 9/2, and the area is 9/2, so the center has x = 1.",
                    P(Q.Num("The integral of f over a region is 24, and its area is 8. What is the average of f?", "3",
                            "24/8 = 3.")
                        .WithHint("Divide the total by the area.")
                        .Verify(() => 24 / 8.0)),
                    Q.Num("What is the average of x over the square with x and y from 0 to 6?", "3",
                        "108/36 = 3, just the middle.")
                        .Verify(() => Integral((x, y) => x, 0, 6, 0, 6) / 36),
                    Q.Num("A plate has the mass 5, and the integral of x times density is 20. What is the x of its center of mass?", "4",
                        "20/5 = 4.")
                        .Verify(() => 20 / 5.0),
                    Q.Num("Two small weights: 1 kg at x = 0 and 3 kg at x = 8. What is the x of the center of mass?", "6",
                        "(1 * 0 + 3 * 8)/4 = 6.")
                        .Verify(() => (1 * 0 + 3 * 8) / 4.0),
                    Q.Choose("A plate looks the same left and right of the line x = 2. What do you know?",
                        "Both halves balance each other.",
                        "Its center of mass has x = 2", "Its mass is 2", "Its center of mass is on the edge", "Its area is 4"),
                    Q.Choose("What is the center of mass of a thing?",
                        "All turning forces cancel there.",
                        "The point where it balances", "Its heaviest spot", "The middle of its edge", "Its highest point")),
            },
            examPool: new[]
            {
                Q.Num("Integrate 4xy for x from 0 to 1 and y from 0 to 3.", "9",
                    "4 * 1/2 * 9/2 = 9.")
                    .Verify(() => Integral((x, y) => 4 * x * y, 0, 1, 0, 3)),
                Q.Num("Integrate 1 for x from 0 to 2 and y from 0 to x^2.", "8/3",
                    "The integral of x^2 from 0 to 2 is 8/3.")
                    .Verify(() => Integral((x, y) => 1, 0, 2, x => 0, x => x * x)),
                Q.Num("Integrate 1 over a quarter of a disk with radius 4. Give the exact answer.", "4pi",
                    "16pi/4 = 4pi.")
                    .Verify(() => Math.PI / 2 * Integral(r => r, 0, 4)),
                Q.Num("Integrate x + y + z over the cube with x, y and z from 0 to 1.", "3/2",
                    "Each of the three terms gives 1/2.")
                    .Verify(() => 3 * Integral(x => x, 0, 1)),
                Q.Num("What is the average of xy over the square with x and y from 0 to 4?", "4",
                    "The integral is 8 * 8 = 64, and 64/16 = 4.")
                    .Verify(() => Integral((x, y) => x * y, 0, 4, 0, 4) / 16),
                Q.Num("Integrate x^2 + y^2 over the disk with radius 2. Give the exact answer.", "8pi",
                    "The integral of r^3 from 0 to 2 is 4, times 2pi.")
                    .Verify(() => 2 * Math.PI * Integral(r => r * r * r, 0, 2)),
            });
    }
}
