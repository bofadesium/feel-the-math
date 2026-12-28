using System;

namespace FeelTheMath.Learning.Precalc
{
    public static partial class PrecalcCourse
    {
        private static Unit Unit6() => new Unit(6, "Trig and the unit circle", "Trig and the unit circle",
            "Angles in radians, sine and cosine as coordinates on a circle, triangles, waves, and the few identities that calculus keeps using.",
            quizAfter: new[] { 2, 4 },
            sections: new[]
            {
                S("Radians",
                    new[] { "Radians and degrees", "Arc length", "Full turn" },
                    "One radian is the angle whose arc is as long as the radius. A full turn is 2pi radians, because the whole circle is 2pi radii long.\n" +
                    "So 180 degrees = pi. From degrees to radians: times pi/180.\n" +
                    "In radians, arc length = radius times angle. That is why calculus uses them.",
                    "60 degrees = 60 * pi/180 = pi/3. On a circle with radius 6, that angle cuts off an arc of 6 * pi/3 = 2pi.",
                    P(Q.Num("How many radians are 90 degrees?", "pi/2",
                            "A quarter of a full turn: 2pi/4 = pi/2.")
                        .WithHint("180 degrees are pi. 90 degrees are half of that.")
                        .Verify(() => 90 * Math.PI / 180)),
                    Q.Num("How many degrees are 2pi/3 radians?", "120",
                        "2/3 of 180 degrees.")
                        .Verify(() => 2 * Math.PI / 3 * 180 / Math.PI),
                    Q.Num("A wheel with radius 3 m turns by 2 radians. How far does it roll, in m?", "6",
                        "Arc length = radius times angle = 3 * 2.")
                        .Verify(() => 3 * 2.0),
                    Q.Num("An arc of 10 cm lies on a circle with radius 4 cm. How large is the angle, in radians?", "5/2",
                        "Angle = arc/radius = 10/4 = 2.5.")
                        .Verify(() => 10 / 4.0),
                    Q.Choose("What is an angle of 1 radian?",
                        "Lay the radius along the circle: the angle that opens up is 1 radian, about 57 degrees.",
                        "One whose arc is as long as the radius", "One degree", "A quarter turn", "One full turn"),
                    Q.Choose("How many radians is a full turn?",
                        "The circle is 2pi radii long, so a full turn is 2pi radians.",
                        "2pi", "pi", "360", "1")),

                S("Sine and cosine on the circle",
                    new[] { "Coordinates on the unit circle", "Signs in the quadrants", "Values to know" },
                    "Take a circle with radius 1 and walk along it by an angle t, starting at (1, 0), counterclockwise. You are at (cos t, sin t).\n" +
                    "So cosine is how far right you are, and sine is how high. Both stay between -1 and 1.\n" +
                    "Worth knowing: sin(pi/6) = 1/2, sin(pi/4) = sqrt(2)/2, sin(pi/3) = sqrt(3)/2, sin(pi/2) = 1.",
                    "At t = pi you are at (-1, 0), so cos(pi) = -1 and sin(pi) = 0.",
                    P(Q.Num("What is cos(0)?", "1",
                            "At angle 0 you stand at (1, 0). The cosine is the first number.")
                        .WithHint("Where on the circle do you start? How far to the right is that?")
                        .Verify(() => Math.Cos(0))),
                    Q.Num("What is sin(3pi/2)?", "-1",
                        "Three quarters of the way round you are at the bottom: (0, -1).")
                        .Verify(() => Math.Sin(3 * Math.PI / 2)),
                    Q.Num("What is cos(pi/3)?", "1/2",
                        "At 60 degrees you are halfway to the right.")
                        .Verify(() => Math.Cos(Math.PI / 3)),
                    Q.Num("What is sin(5pi/6)?", "1/2",
                        "It is as high as pi/6, on the other side of the circle.")
                        .Verify(() => Math.Sin(5 * Math.PI / 6)),
                    Q.Choose("What is the sine of an angle on the unit circle?",
                        "The point is (cos t, sin t), and the second number is the height.",
                        "The height of the point", "How far right the point is", "The length of the arc", "The slope of the circle"),
                    Q.Choose("Where on the unit circle are sine and cosine both negative?",
                        "Left of the middle the cosine is negative, below the middle the sine is.",
                        "At the lower left", "At the upper right", "At the upper left", "At the lower right")),

                S("Triangles and tangent",
                    new[] { "Sine, cosine and tangent in a triangle", "Finding a side", "Tangent as a slope" },
                    "In a right triangle: sine = opposite/hypotenuse, cosine = adjacent/hypotenuse, tangent = opposite/adjacent.\n" +
                    "So tan = sin/cos. It is the slope of a line that rises at that angle.\n" +
                    "To find a height you can't reach, measure a distance and an angle. The Pythagorean theorem gives a third side from two.",
                    "You stand 40 m from a tower and look up at 45 degrees to its top. Its height above your eyes is 40 * tan(45) = 40 m.",
                    P(Q.Num("A right triangle has the hypotenuse 10, and the side opposite the angle is 6. What is the sine of the angle?", "3/5",
                            "Opposite over hypotenuse: 6/10 = 3/5.")
                        .WithHint("Sine is opposite over hypotenuse.")
                        .Verify(() => 6 / 10.0)),
                    Q.Num("A right triangle has the two short sides 5 and 12. How long is the hypotenuse?", "13",
                        "sqrt(25 + 144) = sqrt(169) = 13.")
                        .Verify(() => Math.Sqrt(5 * 5 + 12 * 12)),
                    Q.Num("sin(t) = 3/5 and cos(t) = 4/5. What is tan(t)?", "3/4",
                        "Sine over cosine: (3/5)/(4/5) = 3/4.")
                        .Verify(() => 3 / 5.0 / (4 / 5.0)),
                    Q.Num("You stand 30 m from a tower and see its top at an angle of 60 degrees. How high is it above your eyes, in m? Give the exact answer or two decimals.", "30sqrt(3)",
                        "30 * tan(60 degrees) = 30 * sqrt(3), about 51.96 m.")
                        .Verify(() => 30 * Math.Tan(Math.PI / 3)),
                    Q.Choose("What is the tangent of an angle, seen as a line?",
                        "Tangent is opposite over adjacent, which is rise over run.",
                        "The slope of a line at that angle", "The length of the line", "The height of the line", "The angle in degrees"),
                    Q.Choose("Why has tan(pi/2) no value?",
                        "tan = sin/cos, and cos(pi/2) = 0. A line that goes straight up has no slope.",
                        "The cosine is 0 there", "The sine is 0 there", "The angle is too large", "It is 1")),

                S("Waves",
                    new[] { "Amplitude", "Period", "Shift and midline" },
                    "y = A sin(Bt) + D goes up and down around the height D. The amplitude A is how far it goes from the middle.\n" +
                    "The period is how long one full wave takes: 2pi/B. A large B squeezes the waves together.\n" +
                    "Tides, sounds, swings and seasons all look like this.",
                    "y = 3 sin(2t) + 5 swings between 2 and 8 around the middle 5. One wave takes 2pi/2 = pi.",
                    P(Q.Num("What is the amplitude of y = 7 cos(4t)?", "7",
                            "The number in front: it swings from -7 to 7.")
                        .WithHint("The cosine goes from -1 to 1. How far does 7 times that go?")
                        .Verify(() => 7)),
                    Q.Num("What is the period of y = sin(4t)?", "pi/2",
                        "2pi/4 = pi/2.")
                        .Verify(() => 2 * Math.PI / 4),
                    Q.Num("What is the largest value of y = 5 sin(t) + 2?", "7",
                        "The sine is at most 1: 5 + 2 = 7.")
                        .Verify(() => 5 * 1 + 2.0),
                    Q.Num("A wave y = sin(Bt) has the period 1. What is B?", "2pi",
                        "2pi/B = 1 gives B = 2pi.")
                        .Verify(() => 2 * Math.PI),
                    Q.Choose("y = sin(Bt). What happens to the graph when B gets larger?",
                        "The period 2pi/B gets shorter, so more waves fit into the same time.",
                        "The waves get closer together", "The waves get taller", "The waves move up", "The waves get slower"),
                    Q.Choose("The water in a harbor is between 1 m and 5 m deep over the day. What is the amplitude of that wave?",
                        "Half the difference between highest and lowest: (5 - 1)/2 = 2 m, around a middle of 3 m.",
                        "2 m", "4 m", "5 m", "3 m")),

                S("Identities and equations",
                    new[] { "sin^2 + cos^2 = 1", "Double angles", "Solving trig equations" },
                    "On the unit circle, Pythagoras says sin(t)^2 + cos(t)^2 = 1, for every angle. That is the identity you'll need most.\n" +
                    "Also useful: sin(2t) = 2 sin(t) cos(t), and cos(2t) = cos(t)^2 - sin(t)^2.\n" +
                    "Trig equations usually have two solutions in each turn: look on the circle for all points with that height, or that far right.",
                    "sin(t) = 1/2 between 0 and 2pi: the points at height 1/2 are at t = pi/6 and t = 5pi/6.",
                    P(Q.Num("sin(t) = 0.6 and t is between 0 and pi/2. What is cos(t)?", "0.8",
                            "cos(t)^2 = 1 - 0.36 = 0.64, so cos(t) = 0.8.")
                        .WithHint("Put 0.6 into sin^2 + cos^2 = 1.")
                        .Verify(() => Math.Sqrt(1 - 0.36))),
                    Q.Num("What is sin(1.3)^2 + cos(1.3)^2?", "1",
                        "It is 1 for every angle.")
                        .Verify(() => Math.Pow(Math.Sin(1.3), 2) + Math.Pow(Math.Cos(1.3), 2)),
                    Q.Num("sin(t) = 3/5 and cos(t) = 4/5. What is sin(2t)?", "24/25",
                        "2 * (3/5) * (4/5) = 24/25.")
                        .Verify(() => Math.Sin(2 * Math.Asin(0.6))),
                    Q.List("Solve cos(t) = 0 for t between 0 and 2pi.",
                        "The points straight above and straight below the middle.", "pi/2", "3pi/2"),
                    Q.Choose("Where does sin^2 + cos^2 = 1 come from?",
                        "Cosine and sine are the sides of a right triangle whose hypotenuse is the radius 1.",
                        "From the Pythagorean theorem in a circle of radius 1", "From the area of a circle", "From the slope of a line", "From adding two angles"),
                    Q.Choose("How many solutions has sin(t) = 0.3 in one full turn?",
                        "Two points of the circle are at height 0.3: one on the right and one on the left.",
                        "Two", "One", "None", "Infinitely many")),
            },
            examPool: new[]
            {
                Q.Num("How many radians are 150 degrees?", "5pi/6",
                    "150 * pi/180 = 5pi/6.")
                    .Verify(() => 150 * Math.PI / 180),
                Q.Num("What is cos(2pi/3)?", "-1/2",
                    "At 120 degrees you are halfway to the left.")
                    .Verify(() => Math.Cos(2 * Math.PI / 3)),
                Q.Num("What is tan(pi/4)?", "1",
                    "Sine and cosine are equal at 45 degrees, and a line at 45 degrees has slope 1.")
                    .Verify(() => Math.Tan(Math.PI / 4)),
                Q.Num("What is the period of y = 3 sin(6t) + 1?", "pi/3",
                    "2pi/6 = pi/3.")
                    .Verify(() => 2 * Math.PI / 6),
                Q.List("Solve sin(t) = 0 for t from 0 up to, but not including, 2pi.",
                    "The points at height 0 are at the far right and at the far left.", "0", "pi"),
                Q.Num("cos(t) = 5/13 and t is between 0 and pi/2. What is sin(t)?", "12/13",
                    "1 - 25/169 = 144/169, and its root is 12/13.")
                    .Verify(() => Math.Sqrt(1 - 25 / 169.0)),
            });
    }
}
