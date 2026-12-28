using System;
using static FeelTheMath.Learning.CourseChecks;
using static FeelTheMath.Learning.CourseParts;

namespace FeelTheMath.Learning.Electromagnetism
{
    public static partial class ElectromagnetismCourse
    {
        private static Unit Unit4() => new Unit(4, "Magnetism", "Magnetism",
            "A force that only pushes sideways: circles, motors, the northern lights, and magnets you can switch off.",
            quizAfter: new[] { 1, 3 },
            sections: new[]
            {
                S("Force on a moving charge",
                    new[] { "F = qvB", "Always sideways", "The right hand" },
                    "A magnetic field B, in teslas, only pushes charges that move: F = qvB sin(angle). A charge that flies along the field feels nothing.\n" +
                    "The force is perpendicular to the motion and to the field: F = q v cross B. Point the fingers of your right hand along v, curl them to B, and your thumb shows the push on a positive charge.\n" +
                    "So it never does any work. It only bends the path.",
                    "q = 0.001 C flies with 200 m/s straight across 0.5 T: F = 0.001 * 200 * 0.5 = 0.1 N.",
                    P(Q.Num("q = 0.02 C flies with 100 m/s straight across a field of 3 T. How large is the force, in newtons?", "6",
                            "0.02 * 100 * 3 = 6.")
                        .WithHint("Multiply q, v and B.")
                        .Verify(() => 0.02 * Length(Cross(V(100, 0, 0), V(0, 3, 0))))),
                    Q.Num("A charge flies exactly along the magnetic field lines. How large is the magnetic force, in newtons?", "0",
                        "sin(0) = 0.")
                        .Verify(() => Length(Cross(V(100, 0, 0), V(3, 0, 0)))),
                    Q.Num("A charge that flies straight across a field feels 8 N. How many newtons does it feel if it flies at 30 degrees to the field?", "4",
                        "8 * sin(30 degrees) = 4.")
                        .Verify(() => 8 * Math.Sin(Math.PI / 6)),
                    Q.Num("q = 2, v = (3, 0, 0) and B = (0, 4, 0). What is the third number of the force q v cross B?", "24",
                        "2 * 3 * 4 = 24.")
                        .Verify(() => 2 * Cross(V(3, 0, 0), V(0, 4, 0))[2]),
                    Q.Choose("How much work does a magnetic field do on a flying charge?",
                        "The force is always at a right angle to the motion.",
                        "None", "Force times distance", "That depends on the sign of the charge", "As much as an electric field"),
                    Q.Choose("A charge lies still in a strong magnetic field. What happens?",
                        "Only moving charges feel a magnetic force.",
                        "Nothing", "It flies along the field", "It starts to fly in a circle", "It is pulled to the north pole")),

                S("Circles in a field",
                    new[] { "Radius mv/(qB)", "Sorting atoms", "Northern lights" },
                    "A force that always pushes sideways makes a circle. A circle needs the force mv^2/r, and qvB gives it. So r = mv/(qB).\n" +
                    "Fast and heavy charges fly in large circles, and a strong field makes them small.\n" +
                    "A mass spectrometer sorts atoms like that. And the field of the Earth guides charges from the sun to the poles: they make the northern lights.",
                    "m = 0.02 kg, v = 60 m/s, q = 0.1 C and B = 3 T: r = 0.02 * 60/(0.1 * 3) = 4 m.",
                    P(Q.Num("m = 0.01 kg, v = 50 m/s, q = 0.1 C and B = 5 T. What is the radius, in meters?", "1",
                            "0.5/0.5 = 1.")
                        .WithHint("First m times v, then divide by q times B.")
                        .Verify(() => 0.01 * 50 / (0.1 * 5))),
                    Q.Num("A charge flies in a circle with the radius 4 m. You double the field. What is the radius now, in meters?", "2",
                        "B is below in mv/(qB).")
                        .Verify(() => 4 / 2.0),
                    Q.Num("A charge flies 3 times as fast in the same field. By which factor does the radius grow?", "3",
                        "v is above in mv/(qB).")
                        .Verify(() => 3 / 1.0),
                    Q.Num("Two atoms have the same charge and speed, but one is 1.5 times as heavy. The light one flies with a radius of 10 cm. What is the radius of the heavy one, in cm?", "15",
                        "10 * 1.5 = 15.")
                        .Verify(() => 10 * 1.5),
                    Q.Choose("Does a charge that circles in a magnetic field get faster?",
                        "A sideways push does no work.",
                        "No, only its direction changes", "Yes, all the time", "Yes, if the field is strong enough", "No, it slows down and stops"),
                    Q.Choose("How does a mass spectrometer tell atoms apart?",
                        "r = mv/(qB).",
                        "Heavier ones fly in larger circles", "Heavier ones are darker", "Lighter ones fall faster", "It weighs them one by one")),

                S("Wires and motors",
                    new[] { "F = ILB", "Turning a loop", "How a motor runs" },
                    "A current is made of many moving charges, so a wire in a field feels a force: F = ILB, if it runs straight across.\n" +
                    "The two sides of a loop are pushed in opposite directions, and that turns the loop. The torque is at most NIAB, for N turns with the area A.\n" +
                    "A simple motor switches the current at the right moment, so that the loop keeps turning.",
                    "5 A in 0.2 m of wire, straight across 0.4 T: F = 5 * 0.2 * 0.4 = 0.4 N.",
                    P(Q.Num("10 A flow through 0.5 m of wire, straight across a field of 0.2 T. How large is the force, in newtons?", "1",
                            "10 * 0.5 * 0.2 = 1.")
                        .WithHint("Current times length times field.")
                        .Verify(() => Length(Cross(V(10 * 0.5, 0, 0), V(0, 0.2, 0))))),
                    Q.Num("A coil has 100 turns with an area of 0.02 m^2, and 2 A flow in a field of 0.5 T. What is the largest torque, in newton meters?", "2",
                        "100 * 2 * 0.02 * 0.5 = 2.")
                        .Verify(() => 100 * 2 * 0.02 * 0.5),
                    Q.Num("A wire feels a force of 3 N. You double the current and halve the field. What is the force now, in newtons?", "3",
                        "3 * 2 * 1/2 = 3.")
                        .Verify(() => 3 * 2 * 0.5),
                    Q.Num("A wire feels 12 N when it runs straight across the field. How many newtons does it feel when it runs along the field?", "0",
                        "Its charges move along the field, and then nothing pushes them.")
                        .Verify(() => 12 * Math.Sin(0)),
                    Q.Choose("Why does a simple motor have to switch the direction of its current?",
                        "Half a turn later, each side would be pushed back.",
                        "Otherwise the loop would stop and swing back", "Otherwise the battery would run out", "To make the voltage higher", "To cool the wire"),
                    Q.Choose("What does an electric motor do?",
                        "Current in a field makes a force, and the force turns the axle.",
                        "It turns electric energy into motion", "It turns motion into electric energy", "It stores charge", "It makes the voltage higher")),

                S("Currents make fields",
                    new[] { "Circles around a wire", "Ampere's law", "Two wires" },
                    "Every current has a magnetic field around it, in circles. Point your right thumb along the current, and your fingers show the field.\n" +
                    "Ampere's law: B added up along a closed loop is mu0 times the current through the loop, with mu0 = 4pi * 10^-7. Around a straight wire that gives B = 2 * 10^-7 * I/r.\n" +
                    "Two wires with currents in the same direction attract each other.",
                    "10 A at a distance of 0.1 m: B = 2 * 10^-7 * 10/0.1 = 20 microteslas, a bit less than the field of the Earth.",
                    P(Q.Num("The field of a wire is 12 microteslas at a distance of 1 cm. How strong is it at 3 cm, in microteslas?", "4",
                            "It falls like 1/r.")
                        .WithHint("3 times as far means a third.")
                        .Verify(() => 12 * (1 / 3.0) / (1 / 1.0))),
                    Q.Num("50 A flow through a wire. B = 2 * 10^-7 * I/r. How strong is the field at 0.1 m, in microteslas?", "100",
                        "2 * 10^-7 * 500 = 10^-4 T.")
                        .Verify(() => Mu0 * 50 / (2 * Math.PI * 0.1) * 1e6),
                    Q.Num("A loop goes around three wires: 5 A and 4 A run up, and 3 A run down. Which current counts in Ampere's law, in amperes?", "6",
                        "5 + 4 - 3 = 6.")
                        .Verify(() => 5 + 4 - 3.0),
                    Q.Num("A wire has a field of 30 microteslas at your place. Now the current doubles, and you go twice as far away. How strong is the field, in microteslas?", "30",
                        "I/r stays the same.")
                        .Verify(() => 30 * 2 / 2.0),
                    Q.Choose("What do the magnetic field lines around a straight wire look like?",
                        "They close on themselves.",
                        "Circles around the wire", "Lines along the wire", "Lines straight away from it", "Spirals into the wire"),
                    Q.Choose("Two parallel wires carry currents in opposite directions. What do they do?",
                        "With the same direction they would attract each other.",
                        "They push each other away", "They attract each other", "Nothing", "They switch each other off")),

                S("Coils and magnets",
                    new[] { "The field in a coil", "Iron helps", "No single poles" },
                    "Wind a wire into a long coil, and the fields of all turns add up. Inside it is even: B = mu0 n I, where n is the number of turns per meter. From outside it looks like a bar magnet.\n" +
                    "An iron core makes it hundreds of times stronger, because the tiny magnets in the iron line up.\n" +
                    "Cut a magnet in half, and you get two magnets. Nobody has ever found a single pole.",
                    "1000 turns per meter with 2 A: B = 4pi * 10^-7 * 2000 = 0.0025 T. With an iron core that can become more than 1 T.",
                    P(Q.Num("A coil has 300 turns on 0.5 m. What is n, the number of turns per meter?", "600",
                            "300/0.5 = 600.")
                        .WithHint("Turns divided by length.")
                        .Verify(() => 300 / 0.5)),
                    Q.Num("The field in a coil is 4 mT. You double the current and also the turns per meter. How strong is it now, in mT?", "16",
                        "Twice, and twice again.")
                        .Verify(() => 4 * 2 * 2.0),
                    Q.Num("A coil gives 0.002 T, and an iron core makes it 500 times as strong. How many teslas is that?", "1",
                        "0.002 * 500 = 1.")
                        .Verify(() => 0.002 * 500),
                    Q.Num("A coil gives 3 mT with 2 A. How strong is the field with 6 A, in mT?", "9",
                        "3 times the current, 3 times the field.")
                        .Verify(() => 3 * 6 / 2.0),
                    Q.Choose("You cut a bar magnet in half. What do you get?",
                        "There are no single poles.",
                        "Two magnets, each with two poles", "A north pole and a south pole, apart", "Two pieces without any field", "One magnet and one piece of plain iron"),
                    Q.Choose("Why does an iron core make an electromagnet so much stronger?",
                        "Each iron atom is a tiny magnet itself.",
                        "The tiny magnets in the iron line up with the field", "Iron conducts better than copper", "Iron is heavier", "Iron stops the current")),
            },
            examPool: new[]
            {
                Q.Num("q = 0.01 C flies with 300 m/s straight across a field of 2 T. How large is the force, in newtons?", "6",
                    "0.01 * 300 * 2 = 6.")
                    .Verify(() => 0.01 * Length(Cross(V(300, 0, 0), V(0, 2, 0)))),
                Q.Num("m = 0.02 kg, v = 30 m/s, q = 0.1 C and B = 2 T. What is the radius of the circle, in meters?", "3",
                    "0.6/0.2 = 3.")
                    .Verify(() => 0.02 * 30 / (0.1 * 2)),
                Q.Num("4 A flow through 2 m of wire, straight across a field of 0.5 T. How large is the force, in newtons?", "4",
                    "4 * 2 * 0.5 = 4.")
                    .Verify(() => Length(Cross(V(4 * 2, 0, 0), V(0, 0.5, 0)))),
                Q.Num("The field of a wire is 24 microteslas at a distance of 2 cm. How strong is it at 8 cm, in microteslas?", "6",
                    "4 times as far, a quarter.")
                    .Verify(() => 24 * 2 / 8.0),
                Q.Num("A coil has 800 turns on 0.4 m. What is n, the number of turns per meter?", "2000",
                    "800/0.4 = 2000.")
                    .Verify(() => 800 / 0.4),
                Q.Num("30 A flow through a wire. B = 2 * 10^-7 * I/r. How strong is the field at 0.02 m, in microteslas?", "300",
                    "2 * 10^-7 * 1500 = 3 * 10^-4 T.")
                    .Verify(() => Mu0 * 30 / (2 * Math.PI * 0.02) * 1e6),
            });
    }
}
