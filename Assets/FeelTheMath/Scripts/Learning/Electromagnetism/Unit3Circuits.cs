using static FeelTheMath.Learning.CourseChecks;
using static FeelTheMath.Learning.CourseParts;

namespace FeelTheMath.Learning.Electromagnetism
{
    public static partial class ElectromagnetismCourse
    {
        private static Unit Unit3() => new Unit(3, "Circuits", "Circuits",
            "Batteries, lamps and fuses: where the current goes, how hot it gets, and how long a capacitor takes to fill.",
            quizAfter: new[] { 1, 3 },
            sections: new[]
            {
                S("Current and resistance",
                    new[] { "Charge per second", "Ohm's law", "Long and thin wires" },
                    "Current is charge per second: I = Q/t, in amperes. We draw it from plus to minus, although the electrons run the other way.\n" +
                    "Ohm's law: V = IR. More voltage pushes more current, and more resistance R, in ohms, lets less through.\n" +
                    "A long, thin wire has a large resistance, and a short, thick one a small one.",
                    "12 V across 4 ohms: I = 12/4 = 3 A. So 3 coulombs pass every second.",
                    P(Q.Num("9 V across 3 ohms. What is the current, in amperes?", "3",
                            "I = V/R = 9/3.")
                        .WithHint("Voltage divided by resistance.")
                        .Verify(() => 9 / 3.0)),
                    Q.Num("A current of 2 A flows for 60 seconds. How many coulombs pass?", "120",
                        "2 coulombs per second, for 60 seconds.")
                        .Verify(() => Integral(t => 2, 0, 60)),
                    Q.Num("A lamp draws 0.5 A at 230 V. What is its resistance, in ohms?", "460",
                        "230/0.5 = 460.")
                        .Verify(() => 230 / 0.5),
                    Q.Num("A wire has 6 ohms. Another one of the same metal is twice as long, and its cross-section is 3 times as large. How many ohms does it have?", "4",
                        "6 * 2/3 = 4.")
                        .Verify(() => 6 * 2 / 3.0),
                    Q.Choose("What is a current of 1 ampere?",
                        "Current is charge per time.",
                        "1 coulomb per second", "1 joule per second", "1 volt per meter", "1 electron per second"),
                    Q.Choose("You double the voltage across a resistor. What happens to the current?",
                        "I = V/R.",
                        "It doubles", "It halves", "It stays the same", "It grows four times")),

                S("Power and energy",
                    new[] { "P = VI", "Heat in a wire", "Why power lines use high voltage" },
                    "Power is energy per second: P = VI, in watts. With Ohm's law that is also I^2 R, or V^2/R.\n" +
                    "A wire is heated by I^2 R, so twice the current means four times the heat. That is what a fuse protects you from.\n" +
                    "Power lines use a high voltage: the same power needs less current, so much less is lost.",
                    "A kettle with 2300 W at 230 V draws 10 A. In 3 minutes it uses 2300 * 180 = 414 000 joules.",
                    P(Q.Num("A phone charger gives 5 V and 2 A. What is its power, in watts?", "10",
                            "5 * 2 = 10.")
                        .WithHint("Voltage times current.")
                        .Verify(() => 5 * 2.0)),
                    Q.Num("3 A flow through 4 ohms. How much heat is made per second, in watts?", "36",
                        "I^2 R = 9 * 4.")
                        .Verify(() => 3 * (3 * 4.0)),
                    Q.Num("A 100 W lamp burns for 10 hours. How many kilowatt-hours is that?", "1",
                        "0.1 kW * 10 h = 1 kWh.")
                        .Verify(() => 0.1 * 10),
                    Q.Num("The same power is sent with 10 times the voltage, so with a tenth of the current. Which part of the heat loss I^2 R is left?", "1/100",
                        "(1/10)^2 = 1/100.")
                        .Verify(() => 0.1 * 0.1),
                    Q.Choose("Why do power lines use such high voltages?",
                        "The loss is I^2 R.",
                        "The current is smaller, so less is lost as heat", "The electrons fly faster", "It keeps birds away", "High voltage is safer"),
                    Q.Choose("What does a fuse do?",
                        "Otherwise the wires in the wall would get too hot.",
                        "It cuts the circuit if the current gets too large", "It makes the voltage higher", "It stores energy", "It saves power")),

                S("Series and parallel",
                    new[] { "One path", "Several paths", "Sharing the voltage" },
                    "In series there is one path: the same current runs through everything, and the resistances add up.\n" +
                    "In parallel there are several paths. All have the same voltage, and their currents add up: 1/R = 1/R1 + 1/R2. The total is smaller than each one.\n" +
                    "Your home is wired in parallel, so one lamp can go out without the others.",
                    "6 and 3 ohms: in series 9 ohms, and in parallel 1/(1/6 + 1/3) = 2 ohms.",
                    P(Q.Num("4 and 8 ohms are in series. What is the total, in ohms?", "12",
                            "One path: 4 + 8.")
                        .WithHint("The current has to go through both.")
                        .Verify(() => 4 + 8.0)),
                    Q.Num("12 and 4 ohms are in parallel. What is the total, in ohms?", "3",
                        "1/12 + 1/4 = 4/12.")
                        .Verify(() => Reciprocal(12, 4)),
                    Q.Num("2 and 4 ohms are in series at 12 V. What is the voltage across the 4 ohms?", "8",
                        "I = 12/6 = 2 A, and 2 * 4 = 8.")
                        .Verify(() => 12 / (2 + 4.0) * 4),
                    Q.Num("6 and 12 ohms are in parallel at 12 V. What is the total current, in amperes?", "3",
                        "2 A + 1 A.")
                        .Verify(() => 12 / 6.0 + 12 / 12.0),
                    Q.Choose("One lamp in an old chain of lights breaks, and all of them go out. How are they wired?",
                        "There is only one path, and it is broken.",
                        "In series", "In parallel", "With two batteries", "Without any resistance"),
                    Q.Choose("You plug one more lamp into the same power strip. What happens to the total resistance?",
                        "There is one more path for the current.",
                        "It gets smaller", "It gets larger", "It stays the same", "It becomes 0")),

                S("Kirchhoff's laws",
                    new[] { "What goes in comes out", "Around a loop", "Every circuit is a system" },
                    "Junction rule: as much current flows into a point as out of it, because charge doesn't pile up.\n" +
                    "Loop rule: go around any loop, and all voltages add up to 0. What the battery gives, the resistors use up.\n" +
                    "Together they give a system of linear equations. That solves every circuit of batteries and resistors, however large it is.",
                    "A 10 V battery with 2 and 3 ohms in one loop: 10 - 2I - 3I = 0, so I = 2 A.",
                    P(Q.Num("5 A flow into a junction, and 2 A leave through one wire. How many amperes leave through the other one?", "3",
                            "5 = 2 + 3.")
                        .WithHint("What goes in must come out.")
                        .Verify(() => 5 - 2.0)),
                    Q.Num("A 12 V battery drives a current through 1, 2 and 3 ohms in one loop. What is the current, in amperes?", "2",
                        "12 - 6I = 0.")
                        .Verify(() => 12 / (1 + 2 + 3.0)),
                    Q.Num("Batteries with 9 V and 3 V work against each other in a loop with 2 ohms. What is the current, in amperes?", "3",
                        "9 - 3 - 2I = 0.")
                        .Verify(() => (9 - 3) / 2.0),
                    Q.Num("I1 = I2 + I3, I2 = 2 I3 and I1 = 6 A. What is I3, in amperes?", "2",
                        "6 = 2 I3 + I3.")
                        .Verify(() => Solve(Rows(V(1, -1, -1), V(0, 1, -2), V(1, 0, 0)), V(0, 0, 6))[2]),
                    Q.Choose("Where does the junction rule come from?",
                        "Charge can't be made, lost or piled up in a wire.",
                        "Charge is never lost", "Energy is never lost", "All wires are equally long", "The battery is full"),
                    Q.Choose("Where does the loop rule come from?",
                        "Once around, a charge has the same energy as before.",
                        "Energy is never lost", "Charge is never lost", "All loops are round", "Wires have no length")),

                S("Filling a capacitor",
                    new[] { "The time constant RC", "Fast, then slower", "Timers and filters" },
                    "Charge a capacitor C through a resistor R. It starts fast and gets slower and slower, because the capacitor pushes back: V(t) = V0 (1 - e^(-t/RC)).\n" +
                    "RC is the time constant, in seconds. After one RC it is at 63%, and after five it is practically full.\n" +
                    "Emptying works the same way, with V0 e^(-t/RC). Timers, blinking lights and sound filters use it.",
                    "R = 1000 ohms and C = 0.001 F: RC = 1 second. A capacitor with 10 V has 10/e = 3.7 V left after one second of emptying.",
                    P(Q.Num("R = 2000 ohms and C = 0.003 F. What is the time constant, in seconds?", "6",
                            "2000 * 0.003 = 6.")
                        .WithHint("Multiply R and C.")
                        .Verify(() => 2000 * 0.003)),
                    Q.Num("A capacitor with 8 V is emptied through a resistor. What is its voltage after one time constant? Give the exact answer, in volts.", "8/e",
                        "8 * e^(-1), about 2.9 V.")
                        .Verify(() => Follow((t, v) => -v, 8, 0, 1)),
                    Q.Num("A 12 V battery charges a capacitor through a resistor. What is its voltage after a very long time, in volts?", "12",
                        "Then no current flows anymore, and the capacitor has the full voltage.")
                        .Verify(() => Follow((t, v) => 12 - v, 0, 0, 20)),
                    Q.Num("A 10 V battery charges an empty capacitor through 5 ohms. What is the current at the very start, in amperes?", "2",
                        "The capacitor has 0 V, so all 10 V are across the resistor.")
                        .Verify(() => (10 - 0) / 5.0),
                    Q.Choose("You make R twice as large. What happens to the charging?",
                        "The time constant is RC.",
                        "It takes twice as long", "It takes half as long", "The final voltage doubles", "Nothing changes"),
                    Q.Choose("Why does the current fall while a capacitor is charging?",
                        "Less and less voltage is left for the resistor.",
                        "The capacitor's voltage works against the battery", "The battery is running out", "The resistor gets thicker", "The charge leaks into the air")),
            },
            examPool: new[]
            {
                Q.Num("24 V across 8 ohms. What is the current, in amperes?", "3",
                    "24/8 = 3.")
                    .Verify(() => 24 / 8.0),
                Q.Num("A motor draws 5 A at 12 V. What is its power, in watts?", "60",
                    "5 * 12 = 60.")
                    .Verify(() => 5 * 12.0),
                Q.Num("10 and 15 ohms are in parallel. What is the total, in ohms?", "6",
                    "1/10 + 1/15 = 5/30.")
                    .Verify(() => Reciprocal(10, 15)),
                Q.Num("5 and 10 ohms are in series at 30 V. What is the voltage across the 10 ohms?", "20",
                    "I = 30/15 = 2 A, and 2 * 10 = 20.")
                    .Verify(() => 30 / 15.0 * 10),
                Q.Num("R = 500 ohms and C = 0.004 F. What is the time constant, in seconds?", "2",
                    "500 * 0.004 = 2.")
                    .Verify(() => 500 * 0.004),
                Q.Num("7 A flow into a junction. 1 A and 2 A leave through two wires. How many amperes leave through the third one?", "4",
                    "7 - 1 - 2 = 4.")
                    .Verify(() => 7 - 1 - 2.0),
            });
    }
}
