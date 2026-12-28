using static FeelTheMath.Learning.CourseChecks;
using static FeelTheMath.Learning.CourseParts;

namespace FeelTheMath.Learning.Electromagnetism
{
    public static partial class ElectromagnetismCourse
    {
        private static Unit Unit1() => new Unit(1, "Charge, force and field", "Charge and field",
            "Why a balloon sticks to the wall, how strong charges pull, and the invisible arrows around them.",
            quizAfter: new[] { 1, 3 },
            sections: new[]
            {
                S("Electric charge",
                    new[] { "Plus and minus", "Charge comes in steps", "Conductors and insulators" },
                    "There are two kinds of charge, plus and minus. Equal ones push each other away, and different ones attract.\n" +
                    "Charge is never made or lost, only moved. It comes in tiny steps of e = 1.6 * 10^-19 coulombs: an electron has -e, a proton +e.\n" +
                    "In a conductor such as copper, electrons move freely. In an insulator such as glass, they stay put.",
                    "Rub a balloon on your hair: electrons move to the balloon. Now it is negative, your hair is positive, and they attract each other.",
                    P(Q.Num("An atom has 8 protons and 10 electrons. What is its charge, in units of e?", "-2",
                            "8 - 10 = -2.")
                        .WithHint("Protons count +1, and electrons -1.")
                        .Verify(() => 8 - 10.0)),
                    Q.Num("Two equal metal balls with +6 and -2 microcoulombs touch and share their charge. How many microcoulombs does each one have then?", "2",
                        "Together they have +4, and each gets half.")
                        .Verify(() => (6 - 2) / 2.0),
                    Q.Num("A balloon takes 3 nanocoulombs of negative charge from your hair. How many nanocoulombs is the charge of your hair then?", "3",
                        "Charge is only moved: -3 on the balloon and +3 on your hair.")
                        .Verify(() => 0 - -3.0),
                    Q.Num("An object has a charge of +8 * 10^-19 coulombs. How many electrons is it missing?", "5",
                        "8/1.6 = 5.")
                        .Verify(() => 8e-19 / 1.6e-19),
                    Q.Choose("Two things rub against each other. What happens to their total charge?",
                        "Electrons only change places.",
                        "It stays the same", "It grows", "It becomes 0", "It becomes negative"),
                    Q.Choose("Why are wires made of copper?",
                        "Moving charge is what we need a wire for.",
                        "Its electrons can move freely", "It has no electrons", "It is always charged", "It is an insulator")),

                S("Coulomb's law",
                    new[] { "The force between charges", "Distance squared", "Both feel the same" },
                    "Two charges push or pull each other with F = k q1 q2/r^2, with k = 9 * 10^9 N m^2/C^2.\n" +
                    "Twice the distance: a quarter of the force. Twice one of the charges: twice the force.\n" +
                    "Both feel the same force, in opposite directions.",
                    "1 microcoulomb and 1 microcoulomb, 0.1 m apart: 9 * 10^9 * 10^-12/0.01 = 0.9 N, about the weight of a bar of chocolate.",
                    P(Q.Num("Two charges push each other with 8 N. You double their distance. What is the force now, in newtons?", "2",
                            "A quarter of 8.")
                        .WithHint("Twice the distance means a quarter of the force.")
                        .Verify(() => 8 * Coulomb(1, 1, 2) / Coulomb(1, 1, 1))),
                    Q.Num("2 and 3 microcoulombs are 0.3 m apart. What is the force, in newtons?", "0.6",
                        "9 * 10^9 * 6 * 10^-12/0.09 = 0.6.")
                        .Verify(() => Coulomb(2e-6, 3e-6, 0.3)),
                    Q.Num("Two charges pull each other with 5 N. One of them becomes 4 times as large. What is the force now, in newtons?", "20",
                        "4 times the charge, 4 times the force.")
                        .Verify(() => 5 * Coulomb(4, 1, 1) / Coulomb(1, 1, 1)),
                    Q.Num("The force between two charges is 4 N. You halve their distance. What is it now, in newtons?", "16",
                        "Half the distance, four times the force.")
                        .Verify(() => 4 * Coulomb(1, 1, 0.5) / Coulomb(1, 1, 1)),
                    Q.Choose("A large and a small charge push each other away. Which one feels the larger force?",
                        "The formula has both charges in it, so it is the same for both.",
                        "Both feel the same", "The small one", "The large one", "Neither feels any"),
                    Q.Choose("Which other law looks just like Coulomb's law?",
                        "Masses instead of charges, and also 1/r^2.",
                        "Newton's law of gravity", "Hooke's law for springs", "Ohm's law", "The law of cosines")),

                S("The electric field",
                    new[] { "Force per charge", "Arrows in space", "Around a point charge" },
                    "A charge changes the space around it: that is its field. E = F/q says how much force each coulomb would feel, in newtons per coulomb.\n" +
                    "It points the way a positive charge would be pushed: away from plus, and toward minus.\n" +
                    "A point charge Q has the field kQ/r^2. A charge q in any field E feels the force qE.",
                    "E = 500 N/C pushes a charge of 0.002 C with 1 N. A charge of -0.002 C is pushed just as hard the other way.",
                    P(Q.Num("E = 200 N/C. What is the force on a charge of 0.01 C, in newtons?", "2",
                            "200 * 0.01 = 2.")
                        .WithHint("Charge times field.")
                        .Verify(() => 200 * 0.01)),
                    Q.Num("A charge of 0.02 C feels a force of 6 N. How strong is the field, in N/C?", "300",
                        "6/0.02 = 300.")
                        .Verify(() => 6 / 0.02),
                    Q.Num("The field of a point charge is 90 N/C at 1 m. How strong is it at 3 m, in N/C?", "10",
                        "3 times as far, a ninth of the field.")
                        .Verify(() => 90 * Coulomb(1, 1, 3) / Coulomb(1, 1, 1)),
                    Q.Num("A point charge has 2 * 10^-9 C. How strong is its field at 0.3 m, in N/C?", "200",
                        "9 * 10^9 * 2 * 10^-9/0.09 = 18/0.09.")
                        .Verify(() => Coulomb(2e-9, 1, 0.3)),
                    Q.Choose("Which way does the field of a negative charge point?",
                        "A positive charge would be pulled in.",
                        "Toward the charge", "Away from the charge", "In circles around it", "It has no field"),
                    Q.Choose("There is a field at a point where no charge sits. What does that mean?",
                        "The field is there before you put anything in.",
                        "A charge placed there would feel a force", "There must be a hidden charge", "The field is really 0", "Nothing can be placed there")),

                S("Adding fields",
                    new[] { "One by one, then add", "Canceling", "Symmetry" },
                    "With several charges, work out the field of each one by itself, and add the arrows. That is superposition.\n" +
                    "Add them as vectors, number by number. In the middle between two equal charges they cancel.\n" +
                    "Symmetry saves work: what one half does to the left, the other half does to the right.",
                    "Two charges give the fields (3, 0) and (0, 4) at a point. Together that is (3, 4), with the strength 5.",
                    P(Q.Num("Two charges give fields of 30 N/C to the right and 12 N/C to the left. How strong is the total field to the right, in N/C?", "18",
                            "30 - 12 = 18.")
                        .WithHint("They work against each other.")
                        .Verify(() => 30 - 12.0)),
                    Q.Num("Two charges give the fields (6, 2) and (0, 6) at a point. How strong is the total field?", "10",
                        "(6, 8) has the length 10.")
                        .Verify(() => Length(6 + 0, 2 + 6)),
                    Q.Num("Two equal positive charges are 2 m apart. How strong is the total field exactly in the middle?", "0",
                        "Both push equally hard, in opposite directions.")
                        .Verify(() => Coulomb(1e-9, 1, 1) - Coulomb(1e-9, 1, 1)),
                    Q.Num("Charges of +5 and -5 nanocoulombs are 2 m apart. Each gives a field of 45 N/C in the middle. How strong is the total field there, in N/C?", "90",
                        "One pushes and the other pulls, so both point the same way.")
                        .Verify(() => 2 * Coulomb(5e-9, 1, 1)),
                    Q.Choose("Charge is spread evenly over a ring. How strong is the field in its center?",
                        "Opposite parts of the ring cancel.",
                        "0", "Very strong", "It points along the ring", "It points upward"),
                    Q.Choose("How do you add the fields of two charges?",
                        "A field has a direction.",
                        "As vectors", "By adding only their lengths", "By multiplying them", "By taking the larger one")),

                S("Charges on the move",
                    new[] { "Acceleration in a field", "Field lines", "Steering tiny drops" },
                    "In a field E, a charge q with the mass m has the acceleration a = qE/m. Between two charged plates the field is the same everywhere, so its path is a parabola, like that of a thrown ball.\n" +
                    "Field lines show the direction. They start on plus, end on minus, and are dense where the field is strong.\n" +
                    "Some printers steer tiny drops of ink like that.",
                    "q = 0.001 C, E = 4000 N/C and m = 0.002 kg: the force is 4 N, and the acceleration is 2000 m/s^2.",
                    P(Q.Num("q = 0.01 C, E = 300 N/C and m = 0.5 kg. What is the acceleration, in m/s^2?", "6",
                            "The force is 3 N, and 3/0.5 = 6.")
                        .WithHint("First the force qE, then divide by the mass.")
                        .Verify(() => 0.01 * 300 / 0.5)),
                    Q.Num("A charge starts from rest with the acceleration 8 m/s^2. How far does it get in 3 seconds, in meters?", "36",
                        "1/2 * 8 * 9 = 36.")
                        .Verify(() => Integral(t => 8 * t, 0, 3)),
                    Q.Num("A dust grain weighs 6 * 10^-5 N and floats in a field of 3000 N/C. What is its charge, in nanocoulombs?", "20",
                        "q = 6 * 10^-5/3000 = 2 * 10^-8 C.")
                        .Verify(() => 6e-5 / 3000 * 1e9),
                    Q.Num("The field between two plates becomes 5 times as strong. By which factor does the acceleration of a charge grow?", "5",
                        "a = qE/m.")
                        .Verify(() => 5 / 1.0),
                    Q.Choose("An electron flies into a field that points down. Which way is it pushed?",
                        "The field shows the push on a positive charge.",
                        "Up, because its charge is negative", "Down", "It isn't pushed at all", "To the side"),
                    Q.Choose("What does it mean if field lines lie close together?",
                        "The same as contour lines on a map: close together means steep.",
                        "The field is strong there", "The field is weak there", "There is no charge nearby", "The lines will cross")),
            },
            examPool: new[]
            {
                Q.Num("Two charges push each other with 18 N. Their distance becomes 3 times as large. What is the force now, in newtons?", "2",
                    "A ninth of 18.")
                    .Verify(() => 18 * Coulomb(1, 1, 3) / Coulomb(1, 1, 1)),
                Q.Num("E = 400 N/C. What is the force on a charge of 0.05 C, in newtons?", "20",
                    "400 * 0.05 = 20.")
                    .Verify(() => 400 * 0.05),
                Q.Num("Two equal metal balls with +9 and -3 microcoulombs touch and share their charge. How many microcoulombs does each one have then?", "3",
                    "Together +6, and half of it for each.")
                    .Verify(() => (9 - 3) / 2.0),
                Q.Num("The field of a point charge is 160 N/C at 1 m. How strong is it at 4 m, in N/C?", "10",
                    "A sixteenth of 160.")
                    .Verify(() => 160 * Coulomb(1, 1, 4) / Coulomb(1, 1, 1)),
                Q.Num("Two charges give the fields (5, 0) and (0, 12) at a point. How strong is the total field?", "13",
                    "sqrt(25 + 144) = 13.")
                    .Verify(() => Length(5, 12)),
                Q.Num("q = 0.002 C, E = 1000 N/C and m = 0.1 kg. What is the acceleration, in m/s^2?", "20",
                    "The force is 2 N, and 2/0.1 = 20.")
                    .Verify(() => 0.002 * 1000 / 0.1),
            });
    }
}
