using System;
using static FeelTheMath.Learning.CourseChecks;
using static FeelTheMath.Learning.CourseParts;

namespace FeelTheMath.Learning.Electromagnetism
{
    public static partial class ElectromagnetismCourse
    {
        private static Unit Unit5() => new Unit(5, "Induction", "Induction",
            "Move a magnet and get a voltage: generators, transformers, and brakes that never touch.",
            quizAfter: new[] { 1, 3 },
            sections: new[]
            {
                S("Magnetic flux",
                    new[] { "Field times area", "Tilting the loop", "Three ways to change it" },
                    "Magnetic flux says how much field passes through a loop: flux = BA cos(angle), in webers. The angle is the one between the field and the normal of the loop.\n" +
                    "If the loop faces the field, it gets all of it. Edge-on, it gets none.\n" +
                    "You can change the flux in three ways: change the field, change the area, or turn the loop.",
                    "0.5 T through a loop of 0.2 m^2, head-on: 0.1 Wb. Turned by 60 degrees: 0.1 * cos(60 degrees) = 0.05 Wb.",
                    P(Q.Num("A field of 2 T goes straight through a loop of 3 m^2. What is the flux, in webers?", "6",
                            "2 * 3 = 6.")
                        .WithHint("Field times area.")
                        .Verify(() => Integral((x, y) => 2, 0, 1, 0, 3))),
                    Q.Num("The flux through a loop is 8 Wb when it faces the field. What is it after a turn by 60 degrees, in webers?", "4",
                        "8 * cos(60 degrees) = 4.")
                        .Verify(() => 8 * Math.Cos(Math.PI / 3)),
                    Q.Num("A loop stands edge-on to the field. What is the flux through it, in webers?", "0",
                        "No line passes through it.")
                        .Verify(() => Math.Cos(Math.PI / 2)),
                    Q.Num("A square loop with the side 2 m faces a field of 0.5 T. What is the flux, in webers?", "2",
                        "0.5 * 4 = 2.")
                        .Verify(() => Integral((x, y) => 0.5, 0, 2, 0, 2)),
                    Q.Choose("Which of these does not change the flux through a loop?",
                        "The same number of lines passes through it.",
                        "Sliding it sideways in an even field", "Turning it", "Making the field stronger", "Making the loop smaller"),
                    Q.Choose("When is the flux through a loop the largest?",
                        "cos(0) = 1.",
                        "When it faces the field head-on", "When it stands edge-on", "When it moves fast", "When the loop is open")),

                S("Faraday's law",
                    new[] { "A changing flux makes a voltage", "Faster means more", "More turns" },
                    "If the flux through a loop changes, a voltage appears in it. Faraday's law: its size is the rate of change of the flux, times the number of turns N.\n" +
                    "Only the change counts. A strong magnet that lies still gives nothing.\n" +
                    "Fast changes give high voltages.",
                    "The flux through a coil of 10 turns falls from 0.6 to 0.2 Wb in 0.1 seconds: 10 * 0.4/0.1 = 40 V.",
                    P(Q.Num("The flux through one loop grows from 2 to 8 Wb in 3 seconds. How large is the voltage, in volts?", "2",
                            "6 Wb in 3 seconds.")
                        .WithHint("Change divided by time.")
                        .Verify(() => (8 - 2) / 3.0)),
                    Q.Num("A coil has 50 turns, and the flux changes by 0.2 Wb per second. How large is the voltage, in volts?", "10",
                        "50 * 0.2 = 10.")
                        .Verify(() => 50 * 0.2),
                    Q.Num("The flux through a loop is t^2 webers. How large is the voltage at t = 4, in volts?", "8",
                        "The derivative of t^2 is 2t.")
                        .Verify(() => D(t => t * t, 4)),
                    Q.Num("You push a magnet into a coil 5 times as fast. By which factor does the voltage grow?", "5",
                        "The same change in a fifth of the time.")
                        .Verify(() => 1 / (1 / 5.0)),
                    Q.Choose("A strong magnet lies still inside a coil. How large is the voltage?",
                        "The flux is large, but it doesn't change.",
                        "0", "Very large", "That depends on the magnet", "It falls slowly"),
                    Q.Choose("How can you get more voltage from the same magnet?",
                        "The rate of change, times the number of turns.",
                        "Move it faster, or use more turns", "Hold it still", "Use fewer turns", "Take more time")),

                S("Lenz's law",
                    new[] { "It fights the change", "Energy isn't free", "Brakes without touch" },
                    "Which way does the induced current flow? So that its own magnetic field works against the change. That is Lenz's law, the minus sign in Faraday's law.\n" +
                    "It has to be like that: if it helped the change, you would get energy for nothing.\n" +
                    "Roller coasters and some trains brake like that. A magnet passes metal, and the currents hold it back without any touch.",
                    "You push a north pole toward a ring. The ring makes a north pole on your side, too, and pushes back. Pull away, and it tries to hold you.",
                    P(Q.Num("A loop with 4 ohms gets an induced voltage of 12 V. What is the current, in amperes?", "3",
                            "12/4 = 3.")
                        .WithHint("Ohm's law still holds.")
                        .Verify(() => 12 / 4.0)),
                    Q.Num("A bar of 0.5 m slides with 6 m/s across a field of 2 T. The voltage is BLv. How large is it, in volts?", "6",
                        "Each second it sweeps over 3 m^2, and 2 * 3 = 6.")
                        .Verify(() => D(t => 2 * 0.5 * 6 * t, 1)),
                    Q.Num("You pull a loop out of a field with a force of 5 N, at 2 m/s. How much electric power appears in it, in watts?", "10",
                        "The power you put in: 5 * 2.")
                        .Verify(() => 5 * 2.0),
                    Q.Num("An induced current of 2 A flows through 3 ohms. How much power becomes heat, in watts?", "12",
                        "I^2 R = 4 * 3.")
                        .Verify(() => 2 * 2 * 3.0),
                    Q.Choose("A strong magnet falls through a copper pipe. What happens?",
                        "Copper isn't magnetic, but currents run around in it.",
                        "It falls slowly, because currents in the pipe hold it back", "It falls faster than outside", "It sticks to the copper", "Nothing special"),
                    Q.Choose("Why must an induced current work against the change?",
                        "The change would make the current, and the current more change, without end.",
                        "Otherwise you would get energy for nothing", "Copper is not magnetic", "Currents always flow backward", "It doesn't have to")),

                S("Generators and transformers",
                    new[] { "Turning makes a wave", "The ratio of turns", "From the power plant to your phone" },
                    "Turn a coil in a field: the flux is BA cos(wt), and its rate of change is a wave, V = NBAw sin(wt). That is a generator, and this is where alternating current comes from.\n" +
                    "A transformer has two coils on one iron core, and V2/V1 = N2/N1. It only works with currents that change.\n" +
                    "If the voltage goes up, the current goes down: the power stays about the same.",
                    "230 V on 460 turns, and 10 turns on the other side: V2 = 230 * 10/460 = 5 V, just right for a phone.",
                    P(Q.Num("A transformer has 20 V on 100 turns, and 500 turns on the output side. What is the output voltage, in volts?", "100",
                            "5 times the turns, 5 times the voltage.")
                        .WithHint("How many times more turns are there?")
                        .Verify(() => 20 * 500 / 100.0)),
                    Q.Num("A generator has N = 10, B = 0.5 T, A = 0.1 m^2 and w = 100. What is its highest voltage, in volts?", "50",
                        "10 * 0.5 * 0.1 * 100 = 50.")
                        .Verify(() => Highest(t => D(u => 10 * 0.5 * 0.1 * Math.Cos(100 * u), t), 0, 0.07)),
                    Q.Num("A transformer turns 200 V into 10 V, and 0.5 A flow on the input side. How many amperes can flow on the output side?", "10",
                        "The power stays 100 W, and 100/10 = 10.")
                        .Verify(() => 200 * 0.5 / 10),
                    Q.Num("You turn a generator 3 times as fast. By which factor does its highest voltage grow?", "3",
                        "The w stands in front: NBAw.")
                        .Verify(() => 3 / 1.0),
                    Q.Choose("Why doesn't a transformer work with a battery?",
                        "No change, no voltage on the other side.",
                        "Its current doesn't change, so the flux doesn't either", "Batteries are too weak", "Iron blocks batteries", "It works just as well"),
                    Q.Choose("What does a generator do?",
                        "It is a motor that runs backward.",
                        "It turns motion into electric energy", "It turns electric energy into motion", "It stores energy", "It makes energy from nothing")),

                S("Inductors",
                    new[] { "A coil against change", "Energy 1/2 L I^2", "Swinging circuits" },
                    "A coil fights every change of its own current: V = L dI/dt. L is its inductance, in henrys. So the current through a coil can't jump.\n" +
                    "Its magnetic field stores the energy 1/2 L I^2.\n" +
                    "Together with a capacitor, the energy swings back and forth with w = 1/sqrt(LC). That is how a radio finds its station.",
                    "L = 0.1 H, and 2 A are switched off within 0.001 s: V = 0.1 * 2/0.001 = 200 V. That is where the spark in a switch comes from.",
                    P(Q.Num("L = 3 H, and the current grows by 2 A per second. How large is the voltage, in volts?", "6",
                            "3 * 2 = 6.")
                        .WithHint("L times the rate of change.")
                        .Verify(() => 3 * D(t => 2 * t, 1))),
                    Q.Num("L = 4 H and I = 5 A. How much energy is in the coil, in joules?", "50",
                        "1/2 * 4 * 25 = 50.")
                        .Verify(() => Integral(i => 4 * i, 0, 5)),
                    Q.Num("L = 2 H and R = 10 ohms. What is the time constant L/R, in seconds?", "1/5",
                        "2/10 = 0.2.")
                        .Verify(() => 2 / 10.0),
                    Q.Num("L = 0.01 H and C = 0.0001 F. What is w = 1/sqrt(LC)?", "1000",
                        "LC = 10^-6, and its root is 0.001.")
                        .Verify(() => 1 / Math.Sqrt(0.01 * 0.0001)),
                    Q.Choose("You suddenly switch off the current through a coil. What does the coil do?",
                        "It fights the change.",
                        "It tries to keep the current going, with a high voltage", "It stops the current without any effect", "It turns the current around", "It becomes a permanent magnet"),
                    Q.Choose("Energy swings between a coil and a capacitor. Which other system works just like that?",
                        "Motion and spring instead of magnetic and electric field.",
                        "A mass on a spring", "A cup of tea that cools", "A ball that rolls uphill and stays", "A tank that runs empty")),
            },
            examPool: new[]
            {
                Q.Num("A field of 3 T goes straight through a loop of 0.5 m^2. What is the flux, in webers?", "3/2",
                    "3 * 0.5 = 1.5.")
                    .Verify(() => 3 * 0.5),
                Q.Num("The flux through a coil with 20 turns changes by 0.3 Wb in 2 seconds. How large is the voltage, in volts?", "3",
                    "20 * 0.3/2 = 3.")
                    .Verify(() => 20 * 0.3 / 2),
                Q.Num("A bar of 2 m slides with 4 m/s across a field of 0.5 T. The voltage is BLv. How large is it, in volts?", "4",
                    "0.5 * 2 * 4 = 4.")
                    .Verify(() => D(t => 0.5 * 2 * 4 * t, 1)),
                Q.Num("A transformer has 240 V on 400 turns, and 20 turns on the output side. What is the output voltage, in volts?", "12",
                    "240 * 20/400 = 12.")
                    .Verify(() => 240 * 20 / 400.0),
                Q.Num("L = 2 H and I = 3 A. How much energy is in the coil, in joules?", "9",
                    "1/2 * 2 * 9 = 9.")
                    .Verify(() => Integral(i => 2 * i, 0, 3)),
                Q.Num("The flux through a loop is 5t^2 webers. How large is the voltage at t = 2, in volts?", "20",
                    "The derivative is 10t.")
                    .Verify(() => D(t => 5 * t * t, 2)),
            });
    }
}
