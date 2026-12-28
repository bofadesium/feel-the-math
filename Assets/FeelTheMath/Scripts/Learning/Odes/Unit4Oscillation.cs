using System;
using static FeelTheMath.Learning.CourseChecks;
using static FeelTheMath.Learning.CourseParts;

namespace FeelTheMath.Learning.Odes
{
    public static partial class OdeCourse
    {
        private static Unit Unit4() => new Unit(4, "Oscillation and resonance", "Oscillation",
            "Springs, swings, shock absorbers and radios: one equation, and what friction and pushing do to it.",
            quizAfter: new[] { 1, 3 },
            sections: new[]
            {
                S("A mass on a spring",
                    new[] { "my'' = -ky", "Angular frequency w", "Time for one swing" },
                    "A spring pulls back with the force -ky, so my'' + ky = 0. The solution is a wave: A cos(wt) + B sin(wt), with w = sqrt(k/m).\n" +
                    "w is the angular frequency. One full swing takes 2pi/w: that is the period.\n" +
                    "A stiff spring swings faster, and a heavy mass slower. How far you pull it doesn't matter.",
                    "k = 36 N/m and m = 4 kg: w = sqrt(9) = 3, and one full swing takes 2pi/3, about 2.1 seconds.",
                    P(Q.Num("k = 50 N/m and m = 2 kg. What is w?", "5",
                            "sqrt(50/2) = 5.")
                        .WithHint("w is the square root of k/m.")
                        .Verify(() => Math.Sqrt(-Second(t => Math.Cos(5 * t), 0)))),
                    Q.Num("y'' + 16y = 0. How long does one full swing take? Give the exact answer.", "pi/2",
                        "w = 4, and 2pi/4 = pi/2.")
                        .Verify(() => 2 * Math.PI / Math.Sqrt(16)),
                    Q.Num("You want a mass to swing twice as fast. By which factor must k grow?", "4",
                        "w = sqrt(k/m), so four times k gives twice w.")
                        .Verify(() => 2 * 2.0),
                    Q.Num("A swing has w = sqrt(g/L), with g = 10 and L = 2.5. What is w?", "2",
                        "sqrt(10/2.5) = 2.")
                        .Verify(() => Math.Sqrt(10 / 2.5)),
                    Q.Choose("You pull the spring twice as far before you let go. What happens to the time for one swing?",
                        "It goes farther, but also faster.",
                        "It stays the same", "It doubles", "It halves", "It grows four times"),
                    Q.Choose("You hang a heavier mass on the spring. What happens?",
                        "The same force moves more mass.",
                        "It swings more slowly", "It swings faster", "It swings exactly as fast", "It stops at once")),

                S("Amplitude and energy",
                    new[] { "How far it swings", "Phase", "Energy back and forth" },
                    "A cos(wt) + B sin(wt) is one single wave with the amplitude sqrt(A^2 + B^2). Its phase says where in the swing it starts.\n" +
                    "The energy goes back and forth: 1/2 k y^2 in the spring, and 1/2 m v^2 in the motion. Without friction the sum stays the same.\n" +
                    "So the mass is the fastest in the middle, and it stands still at the ends.",
                    "y = 3 cos 2t + 4 sin 2t swings between -5 and 5, because sqrt(9 + 16) = 5. Its top speed is 5 * 2 = 10.",
                    P(Q.Num("y = 6 cos t + 8 sin t. What is the amplitude?", "10",
                            "sqrt(36 + 64) = 10.")
                        .WithHint("Pythagoras with 6 and 8.")
                        .Verify(() => Highest(t => 6 * Math.Cos(t) + 8 * Math.Sin(t), 0, 2 * Math.PI))),
                    Q.Num("y = 5 cos 3t. What is the largest speed?", "15",
                        "y' = -15 sin 3t.")
                        .Verify(() => Highest(t => D(u => 5 * Math.Cos(3 * u), t), 0, 2.2)),
                    Q.Num("k = 200 N/m, and you pull the spring 0.1 m. How much energy is in it, in joules?", "1",
                        "1/2 * 200 * 0.01 = 1.")
                        .Verify(() => Integral(y => 200 * y, 0, 0.1)),
                    Q.Num("A mass of 2 kg passes the middle at 3 m/s. How much energy is in the whole swing, in joules?", "9",
                        "In the middle all of it is motion: 1/2 * 2 * 9.")
                        .Verify(() => 0.5 * 2 * 3 * 3),
                    Q.Choose("Where is the mass the fastest?",
                        "There the spring holds no energy.",
                        "In the middle", "At the two ends", "Halfway to the ends", "Everywhere equally fast"),
                    Q.Choose("There is no friction. What happens to the total energy of the swing?",
                        "It only changes its form.",
                        "It stays the same", "It goes to 0", "It grows", "It is 0 in the middle")),

                S("Damping",
                    new[] { "Friction", "Three cases", "Shock absorbers" },
                    "Friction adds a term: my'' + by' + ky = 0. Compare b^2 with 4mk.\n" +
                    "Smaller: it still swings, but less and less. Larger: it creeps back without swinging. Equal is critical damping, the border between the two.\n" +
                    "Critical damping brings it back the fastest without swinging. Shock absorbers in cars are built close to it.",
                    "m = 1 and k = 25: critical damping is b = 10. With b = 6 the roots are -3 + 4i and -3 - 4i: a wave that fades like e^(-3t).",
                    P(Q.Num("m = 1 kg and k = 9 N/m. Which b gives critical damping?", "6",
                            "b^2 = 4 * 1 * 9 = 36.")
                        .WithHint("b^2 = 4mk.")
                        .Verify(() => Math.Sqrt(4 * 1 * 9))),
                    Q.Num("y'' + 6y' + 25y = 0. The swings fade like e^(-at). What is a?", "3",
                        "The roots are -3 + 4i and -3 - 4i.")
                        .Verify(() => 6 / 2.0),
                    Q.Num("y'' + 6y' + 25y = 0. Without friction it would have w = 5. What is w with friction?", "4",
                        "The roots are -3 + 4i and -3 - 4i, so it is a bit slower.")
                        .Verify(() => Math.Sqrt(25 - 3 * 3)),
                    Q.Num("m = 2 kg, and b = 8 kg/s is critical damping. What is k, in N/m?", "8",
                        "64 = 4 * 2 * k.")
                        .Verify(() => 8 * 8 / (4 * 2.0)),
                    Q.Choose("b^2 is larger than 4mk. What does the mass do after you let go?",
                        "Both roots are real and negative.",
                        "It creeps back without swinging", "It swings forever", "It swings less and less", "It never comes back"),
                    Q.Choose("Why should the shock absorbers of a car be close to critical damping?",
                        "With less damping the car would keep bouncing.",
                        "The car comes to rest quickly and doesn't bounce", "The car bounces longer", "The car becomes lighter", "The springs last forever")),

                S("Pushed again and again",
                    new[] { "The start fades", "It follows the push", "How far it swings" },
                    "Push with F cos(wt): my'' + by' + ky = F cos(wt). At first there are two waves. The one from the start fades, and the steady one stays.\n" +
                    "In the end it swings as fast as you push, not as fast as it would by itself.\n" +
                    "Without friction, y'' + c^2 y = F cos(wt) has the steady amplitude F/|c^2 - w^2|. The closer the two are, the larger it gets.",
                    "y'' + 25y = 18 cos 4t has the steady amplitude 18/(25 - 16) = 2. Push with 4.9 instead of 4, and it is about 18.",
                    P(Q.Num("y'' + 16y = 14 cos 3t. What is the amplitude of the steady wave?", "2",
                            "14/(16 - 9) = 2.")
                        .WithHint("Try K cos 3t: -9K + 16K = 14.")
                        .Verify(() => 14 / (Second(t => Math.Cos(3 * t), 0) + 16))),
                    Q.Num("y'' + 4y = 15 cos 3t. What is the amplitude of the steady wave?", "3",
                        "15/|4 - 9| = 3.")
                        .Verify(() => Math.Abs(15 / (Second(t => Math.Cos(3 * t), 0) + 4))),
                    Q.Num("y'' + 2y' + 10y = cos(5t). With which w does it swing in the long run?", "5",
                        "It follows the push.")
                        .Verify(() => { int turns = 0; double before = Follow2((t, y, v) => Math.Cos(5 * t) - 2 * v - 10 * y, 1, 0, 20); for (int i = 1; i <= 100; i++) { double now = Follow2((t, y, v) => Math.Cos(5 * t) - 2 * v - 10 * y, 1, 0, 20 + i * 2 * Math.PI / 50); if (now * before < 0) turns++; before = now; } return turns / 4.0; }),
                    Q.Num("k = 100 N/m, and you pull with a constant force of 20 N. How far does the spring stretch, in meters?", "0.2",
                        "At rest ky = F, so y = 20/100.")
                        .Verify(() => 20 / 100.0),
                    Q.Choose("There is friction, and you keep pushing. What is left after a long time?",
                        "The wave from the start fades like e^(-at).",
                        "Only the wave that the push keeps going", "Only the wave from the start", "Both waves", "Nothing"),
                    Q.Choose("You push a swing very slowly, much slower than it would swing by itself. What does it do?",
                        "It has plenty of time to follow.",
                        "It follows your hand", "It swings as fast as it would by itself", "It swings higher and higher", "It doesn't move at all")),

                S("Resonance",
                    new[] { "Pushing at the right moment", "Growing like t", "Bridges, radios and circuits" },
                    "Push as fast as the system swings by itself, and each push adds to the last. That is resonance. Without friction the swings grow like t. With friction they get large, but stay limited.\n" +
                    "It can break a glass. It also lets a radio pick out one station.\n" +
                    "A circuit with a coil L and a capacitor C swings, too: w = 1/sqrt(LC).",
                    "y'' + 4y = 8 cos 2t: by itself it swings with w = 2, the same as the push. The solution is 2t sin 2t, so after 10 seconds the swings are about 20 high.",
                    P(Q.Num("y'' + 49y = cos(wt). At which w is there resonance?", "7",
                            "By itself it swings with sqrt(49) = 7.")
                        .WithHint("How fast does it swing without the push?")
                        .Verify(() => Math.Sqrt(49))),
                    Q.Num("m = 3 kg and k = 75 N/m. At which w is there resonance?", "5",
                        "sqrt(75/3) = 5.")
                        .Verify(() => Math.Sqrt(75 / 3.0)),
                    Q.Num("A circuit has L = 1 and C = 1/64. What is w = 1/sqrt(LC)?", "8",
                        "1/sqrt(1/64) = 8.")
                        .Verify(() => 1 / Math.Sqrt(1 / 64.0)),
                    Q.Num("y'' + y = 6 cos t has the solution K t sin t. What is K?", "3",
                        "Put it in: 2K cos t = 6 cos t.")
                        .Verify(() => 6 / (Second(t => t * Math.Sin(t), 0))),
                    Q.Choose("Soldiers stop marching in step on a bridge. Why?",
                        "Many equal pushes at the right moment could add up.",
                        "So that they don't push as fast as the bridge swings by itself", "To make the bridge lighter", "To push harder", "To get across faster"),
                    Q.Choose("What limits the swings at resonance in the real world?",
                        "Friction takes away more energy the faster it moves.",
                        "Damping", "Gravity", "The color of the light", "Nothing, they always grow without limit")),
            },
            examPool: new[]
            {
                Q.Num("k = 48 N/m and m = 3 kg. What is w?", "4",
                    "sqrt(48/3) = 4.")
                    .Verify(() => Math.Sqrt(48 / 3.0)),
                Q.Num("y = 5 cos t + 12 sin t. What is the amplitude?", "13",
                    "sqrt(25 + 144) = 13.")
                    .Verify(() => Highest(t => 5 * Math.Cos(t) + 12 * Math.Sin(t), 0, 2 * Math.PI)),
                Q.Num("m = 1 kg and k = 16 N/m. Which b gives critical damping?", "8",
                    "b^2 = 4 * 16 = 64.")
                    .Verify(() => Math.Sqrt(4 * 16)),
                Q.Num("y'' + 25y = 32 cos 3t. What is the amplitude of the steady wave?", "2",
                    "32/(25 - 9) = 2.")
                    .Verify(() => 32 / (Second(t => Math.Cos(3 * t), 0) + 25)),
                Q.Num("y'' + 100y = cos(wt). At which w is there resonance?", "10",
                    "sqrt(100) = 10.")
                    .Verify(() => Math.Sqrt(100)),
                Q.Num("w is 2pi. How long does one full swing take?", "1",
                    "2pi/w = 1.")
                    .Verify(() => 2 * Math.PI / (2 * Math.PI)),
            });
    }
}
