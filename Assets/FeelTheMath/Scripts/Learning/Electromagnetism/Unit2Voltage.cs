using static FeelTheMath.Learning.CourseChecks;
using static FeelTheMath.Learning.CourseParts;

namespace FeelTheMath.Learning.Electromagnetism
{
    public static partial class ElectromagnetismCourse
    {
        private static Unit Unit2() => new Unit(2, "Gauss, potential and capacitors", "Gauss and voltage",
            "Count field lines, stay safe in a thunderstorm, and store energy for a flash.",
            quizAfter: new[] { 1, 3 },
            sections: new[]
            {
                S("Gauss's law",
                    new[] { "Electric flux", "Only the charge inside counts", "Clever surfaces" },
                    "Flux counts how many field lines pass through a surface: E times the area, if they cross it at a right angle.\n" +
                    "Gauss's law: the total flux out of a closed surface is the charge inside, divided by eps0 = 8.85 * 10^-12. Charges outside don't count, because their lines go in and come out again.\n" +
                    "With a clever surface, you get E at once.",
                    "Take a sphere around a charge Q. The field is the same everywhere on it, so E * 4pi r^2 = Q/eps0. That is Coulomb's law again.",
                    P(Q.Num("A field of 50 N/C crosses an area of 2 m^2 at a right angle. What is the flux?", "100",
                            "50 * 2 = 100.")
                        .WithHint("Field times area.")
                        .Verify(() => Integral((x, y) => 50, 0, 1, 0, 2))),
                    Q.Num("A closed box contains charges of +7, -3 and +1 microcoulombs. Which total charge counts in Gauss's law, in microcoulombs?", "5",
                        "7 - 3 + 1 = 5.")
                        .Verify(() => 7 - 3 + 1.0),
                    Q.Num("The flux out of a sphere around a charge is 600. You take a sphere with twice the radius. What is the flux now?", "600",
                        "The same charge is inside. The field is a quarter, and the area is four times as large.")
                        .Verify(() => 600 * (1 / 4.0) * 4),
                    Q.Num("The flux out of a closed surface is 900. You double the charge inside. What is it now?", "1800",
                        "Twice the charge, twice the flux.")
                        .Verify(() => 900 * 2.0),
                    Q.Choose("A charge sits outside a closed box. What is its total flux through the box?",
                        "Every line that goes in comes out again.",
                        "0", "Q/eps0", "Half of Q/eps0", "That depends on the distance"),
                    Q.Choose("Why doesn't the field of a very large flat sheet get weaker with distance?",
                        "The same number of lines crosses the same area everywhere.",
                        "Its field lines run parallel and don't spread out", "It holds infinitely many electrons at one point", "The air holds the field together", "It does get weaker, like 1/r^2")),

                S("Inside a conductor",
                    new[] { "No field inside", "Charge on the surface", "Safe in a car" },
                    "In a conductor at rest, the field inside is 0. If it weren't, the free electrons would move until it is.\n" +
                    "So all extra charge sits on the outer surface, and most densely at sharp points.\n" +
                    "A closed metal shell keeps outside fields out. That is a Faraday cage, and it makes a car a safe place in a thunderstorm.",
                    "A hollow metal ball carries 5 microcoulombs. Outside, it acts like a point charge in its center. Inside, the field is 0.",
                    P(Q.Num("How strong is the field inside a solid piece of copper at rest?", "0",
                            "Otherwise its electrons would move.")
                        .WithHint("Nothing moves, so nothing pushes.")
                        .Verify(() => 0)),
                    Q.Num("The field right outside a charged metal ball with the radius 1 m is 90 N/C. How strong is it 3 m from its center, in N/C?", "10",
                        "Outside, it acts like a point charge: a ninth at 3 times the distance.")
                        .Verify(() => 90 / 9.0),
                    Q.Num("A charge of +4 microcoulombs hangs inside a neutral metal shell. How many microcoulombs gather on the inner surface of the shell?", "-4",
                        "Then the field in the metal is 0: the charge inside it adds up to 0.")
                        .Verify(() => 0 - 4.0),
                    Q.Num("A metal shell carries +10 microcoulombs, and a charge of +4 hangs inside it. How many microcoulombs are on its outer surface?", "14",
                        "-4 sits on the inner surface, so 14 are left for the outer one.")
                        .Verify(() => 10 - -4.0),
                    Q.Choose("Why is a car a good place in a thunderstorm?",
                        "The rubber tires don't matter for a spark that jumped kilometers.",
                        "Its metal shell keeps the field outside", "Its tires are made of rubber", "It is close to the ground", "Lightning never strikes metal"),
                    Q.Choose("Where does the extra charge of a metal object sit?",
                        "Equal charges push each other as far apart as they can.",
                        "On its outer surface", "In its center", "Evenly in the whole metal", "It leaves at once")),

                S("Voltage",
                    new[] { "Energy per charge", "Field as a slope", "Around a point charge" },
                    "The potential V says how much energy each coulomb has at a point. Voltage is the difference between two points, in volts: joules per coulomb.\n" +
                    "Moving a charge q through the voltage V takes or gives the energy qV.\n" +
                    "The field points downhill in V. Between two plates E = V/d, and around a point charge V = kQ/r.",
                    "A 9 V battery gives 9 joules to each coulomb. On plates 3 mm apart, 9 V make a field of 9/0.003 = 3000 V/m.",
                    P(Q.Num("A charge of 2 C passes through a 12 V battery. How much energy does it get, in joules?", "24",
                            "2 * 12 = 24.")
                        .WithHint("12 joules for each coulomb.")
                        .Verify(() => 2 * 12.0)),
                    Q.Num("Two plates are 0.01 m apart, with a voltage of 50 V. How strong is the field, in V/m?", "5000",
                        "50/0.01 = 5000.")
                        .Verify(() => 50 / 0.01),
                    Q.Num("The potential of a point charge is 60 V at 2 m. What is it at 6 m, in volts?", "20",
                        "V = kQ/r: 3 times as far, a third.")
                        .Verify(() => { double kq = 60 * 2; return Integral(r => kq / (r * r), 6, 60000, 400000); }),
                    Q.Num("V(x) = 40 - 5x, in volts. How strong is the field E = -V'(x), in V/m?", "5",
                        "The slope is -5, so the field points along x with 5.")
                        .Verify(() => -D(x => 40 - 5 * x, 2)),
                    Q.Choose("You move along a path, and the potential never changes. How does the path lie?",
                        "Like a contour line on a map.",
                        "Perpendicular to the field lines", "Along a field line", "There can't be any field", "Always in a straight line"),
                    Q.Choose("A bird sits on a high-voltage wire, and nothing happens. Why?",
                        "No difference, no current.",
                        "Both of its feet have almost the same potential", "Birds don't conduct", "The wire has no voltage", "The bird is too light")),

                S("Capacitors",
                    new[] { "C = Q/V", "Area and distance", "Side by side, or in a row" },
                    "A capacitor stores charge on two plates. C = Q/V says how much per volt, in farads.\n" +
                    "Large plates close together hold more: C = eps0 * area/distance. A good insulator between them helps, too.\n" +
                    "In parallel, capacitors add up. In series, the reciprocals add up: 1/C = 1/C1 + 1/C2.",
                    "6 and 3 microfarads: in parallel 9, and in series 1/(1/6 + 1/3) = 2 microfarads.",
                    P(Q.Num("A capacitor of 5 microfarads is charged to 12 V. How many microcoulombs does it hold?", "60",
                            "Q = CV = 5 * 12.")
                        .WithHint("5 microcoulombs for each volt.")
                        .Verify(() => 5 * 12.0)),
                    Q.Num("A capacitor holds 30 microcoulombs at 6 V. What is its capacitance, in microfarads?", "5",
                        "30/6 = 5.")
                        .Verify(() => 30 / 6.0),
                    Q.Num("4 and 12 microfarads are in series. What is the total, in microfarads?", "3",
                        "1/4 + 1/12 = 4/12, and 12/4 = 3.")
                        .Verify(() => Reciprocal(4, 12)),
                    Q.Num("The plates of a capacitor move to half their distance. By which factor does its capacitance grow?", "2",
                        "C = eps0 * area/distance.")
                        .Verify(() => 1 / 0.5),
                    Q.Choose("Two capacitors are in parallel. What do they have in common?",
                        "Both are connected to the same two points.",
                        "The same voltage", "The same charge, always", "The same size", "Nothing"),
                    Q.Choose("How do you build a capacitor that holds more charge per volt?",
                        "C = eps0 * area/distance.",
                        "With larger plates, closer together", "With smaller plates", "With plates farther apart", "With a higher voltage")),

                S("Energy in a field",
                    new[] { "1/2 C V^2", "All at once", "Flashes and heart shocks" },
                    "Charging a capacitor takes work, because each new bit of charge is pushed against the charge already there. The energy is 1/2 C V^2.\n" +
                    "It sits in the field between the plates.\n" +
                    "A battery gives its energy slowly, and a capacitor all at once. Camera flashes use that, and so do defibrillators, which give a heart an electric shock.",
                    "100 microfarads at 300 V: 1/2 * 0.0001 * 90 000 = 4.5 joules. Released in a thousandth of a second, that is a bright flash.",
                    P(Q.Num("C = 2 F and V = 3 V. How much energy is stored, in joules?", "9",
                            "1/2 * 2 * 9 = 9.")
                        .WithHint("Half of C times V squared.")
                        .Verify(() => Integral(v => 2 * v, 0, 3))),
                    Q.Num("You double the voltage of a capacitor. By which factor does its energy grow?", "4",
                        "The voltage is squared.")
                        .Verify(() => Integral(v => v, 0, 2) / Integral(v => v, 0, 1)),
                    Q.Num("C = 50 microfarads and V = 2000 V. How much energy is stored, in joules?", "100",
                        "1/2 * 0.00005 * 4 000 000 = 100.")
                        .Verify(() => Integral(v => 50e-6 * v, 0, 2000)),
                    Q.Num("A flash uses 6 joules in 0.002 seconds. What is its power, in watts?", "3000",
                        "6/0.002 = 3000.")
                        .Verify(() => 6 / 0.002),
                    Q.Choose("Why is the energy 1/2 C V^2, and not C V^2?",
                        "The voltage only grows while you charge it, and on average it is half.",
                        "The first charges are moved against almost no voltage", "Half of the charge gets lost", "Because there are two plates", "Because half of the field is outside"),
                    Q.Choose("Where is the energy of a charged capacitor?",
                        "Pull the plates apart, and you feel it.",
                        "In the electric field between its plates", "In the wires", "In the battery", "It is gone")),
            },
            examPool: new[]
            {
                Q.Num("A charge of 3 C passes through a 5 V battery. How much energy does it get, in joules?", "15",
                    "3 * 5 = 15.")
                    .Verify(() => 3 * 5.0),
                Q.Num("A closed surface contains charges of +6, -4 and -5 microcoulombs. Which total charge counts in Gauss's law, in microcoulombs?", "-3",
                    "6 - 4 - 5 = -3.")
                    .Verify(() => 6 - 4 - 5.0),
                Q.Num("Two plates are 0.05 m apart, with a voltage of 100 V. How strong is the field, in V/m?", "2000",
                    "100/0.05 = 2000.")
                    .Verify(() => 100 / 0.05),
                Q.Num("3 and 6 microfarads are in parallel. What is the total, in microfarads?", "9",
                    "In parallel, they add up.")
                    .Verify(() => 3 + 6.0),
                Q.Num("10 and 10 microfarads are in series. What is the total, in microfarads?", "5",
                    "1/10 + 1/10 = 1/5.")
                    .Verify(() => Reciprocal(10, 10)),
                Q.Num("C = 4 F and V = 5 V. How much energy is stored, in joules?", "50",
                    "1/2 * 4 * 25 = 50.")
                    .Verify(() => Integral(v => 4 * v, 0, 5)),
            });
    }
}
