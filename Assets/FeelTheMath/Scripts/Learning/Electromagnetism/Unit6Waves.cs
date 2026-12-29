using System;
using static FeelTheMath.Learning.CourseChecks;
using static FeelTheMath.Learning.CourseParts;

namespace FeelTheMath.Learning.Electromagnetism
{
    public static partial class ElectromagnetismCourse
    {
        private static Unit Unit6() => new Unit(6, "Maxwell's equations and waves", "Maxwell and waves",
            "Four equations, and out comes light. Then: radio, radar, solar panels and glass fibers.",
            quizAfter: new[] { 1, 3 },
            sections: new[]
            {
                S("Four equations",
                    new[] { "What each one says", "The missing piece", "Fields without charges" },
                    "All of electricity and magnetism fits into four equations. Charges make electric fields. There are no single magnetic poles. A changing magnetic field makes an electric one. Currents make magnetic fields.\n" +
                    "Maxwell saw that one piece was missing: a changing electric field makes a magnetic field, too, as if a current flowed. It is called the displacement current.\n" +
                    "That little piece explains light.",
                    "While a capacitor charges, no charge crosses the gap between its plates. But the field there grows, and it makes the same magnetic field as the current in the wire.",
                    P(Q.Num("What is the total magnetic flux out of any closed surface?", "0",
                            "There are no single poles, so every line that goes in comes out.")
                        .WithHint("Can a magnetic field line begin or end somewhere?")
                        .Verify(() => 0)),
                    Q.Num("A current of 3 A charges a capacitor. How large is the displacement current between its plates, in amperes?", "3",
                        "It takes over exactly where the real current stops.")
                        .Verify(() => 3),
                    Q.Num("A magnetic flux of 7 Wb enters a closed box through one side. How many webers leave through the other sides together?", "7",
                        "What goes in must come out.")
                        .Verify(() => 7),
                    Q.Num("The electric field between two plates grows 10 times as fast as before. By which factor does the magnetic field around it grow?", "10",
                        "The rate of change acts like a current.")
                        .Verify(() => 10 / 1.0),
                    Q.Choose("What did Maxwell add to Ampere's law?",
                        "Only then the four equations fit together.",
                        "A changing electric field makes a magnetic field", "Magnets can have only one pole", "Charge can be lost", "Currents are always 0"),
                    Q.Choose("Which law says that there are no single magnetic poles?",
                        "A single pole would be a source of field lines.",
                        "The magnetic flux out of every closed surface is 0", "The electric flux out is the charge inside, divided by eps0", "Faraday's law", "Ohm's law")),

                S("Waves of light",
                    new[] { "Fields that carry each other", "The speed of light", "Wavelength and frequency" },
                    "A changing electric field makes a magnetic one, and a changing magnetic field makes an electric one. Together they run through empty space: an electromagnetic wave.\n" +
                    "Maxwell's equations give its speed: 1/sqrt(mu0 eps0) = 3 * 10^8 m/s. That is the speed of light, because light is such a wave.\n" +
                    "c = frequency * wavelength. The higher the frequency, the shorter the wave.",
                    "A radio station sends with 100 MHz: the wavelength is 3 * 10^8/10^8 = 3 m.",
                    P(Q.Num("A radio wave has the frequency 150 MHz. What is its wavelength, in meters?", "2",
                            "300/150 = 2.")
                        .WithHint("300 divided by the frequency in MHz.")
                        .Verify(() => C / 150e6)),
                    Q.Num("Wi-Fi can use 2.5 GHz, which is 2.5 * 10^9 Hz. What is the wavelength, in centimeters?", "12",
                        "3 * 10^8/(2.5 * 10^9) = 0.12 m.")
                        .Verify(() => C / 2.5e9 * 100),
                    Q.Num("Light needs 500 seconds from the sun to the Earth. How far is that, in millions of kilometers?", "150",
                        "3 * 10^8 * 500 = 1.5 * 10^11 m.")
                        .Verify(() => C * 500 / 1e9),
                    Q.Num("A wave has the wavelength 6 m. What is its frequency, in MHz?", "50",
                        "300/6 = 50.")
                        .Verify(() => C / 6 / 1e6),
                    Q.Choose("What does an electromagnetic wave need to travel?",
                        "The light of the stars crosses empty space.",
                        "Nothing at all", "Air", "Water", "A wire"),
                    Q.Choose("Which of these has the shortest wavelength?",
                        "Radio, microwaves, visible light, X-rays: from long to short.",
                        "X-rays", "Radio waves", "Visible light", "Microwaves")),

                S("What waves carry",
                    new[] { "E = cB", "Intensity", "Getting weaker" },
                    "In a wave, E and B are perpendicular to each other and to the way it runs. At every moment, E = cB.\n" +
                    "The wave carries energy. Its intensity, in watts per square meter, grows with E^2: twice the field, four times the power.\n" +
                    "From a small source it spreads over a sphere, P/(4pi r^2). So twice as far away, only a quarter is left.",
                    "Sunlight brings about 1000 W to each square meter. A solar panel with 2 m^2 and an efficiency of 20% gives 400 W.",
                    P(Q.Num("A lamp gives 36 W/m^2 at a distance of 1 m. How much is it at 3 m, in W/m^2?", "4",
                            "A ninth of 36.")
                        .WithHint("3 times as far means a ninth.")
                        .Verify(() => 36 / (3 * 3.0))),
                    Q.Num("A wave has E = 600 V/m. How large is B = E/c, in microteslas?", "2",
                        "600/(3 * 10^8) = 2 * 10^-6 T.")
                        .Verify(() => 600 / C * 1e6),
                    Q.Num("The field E of a wave becomes 3 times as large. By which factor does its intensity grow?", "9",
                        "The intensity grows with E^2.")
                        .Verify(() => 3 * 3.0),
                    Q.Num("A solar panel has 3 m^2 and an efficiency of 20%. The sun brings 1000 W/m^2. What is its power, in watts?", "600",
                        "3000 * 0.2 = 600.")
                        .Verify(() => 1000 * 3 * 0.2),
                    Q.Choose("How do E and B lie in an electromagnetic wave?",
                        "All three are at right angles.",
                        "Perpendicular to each other and to the way the wave runs", "Both along the way the wave runs", "Parallel to each other", "In any direction"),
                    Q.Choose("Your phone is ten times as far from the cell tower as before, with nothing in between. How much of the signal is left?",
                        "1/10^2.",
                        "A hundredth", "A tenth", "A thousandth", "All of it")),

                S("Light meets matter",
                    new[] { "Slower in glass", "Bending at a surface", "Glass fibers" },
                    "In glass or water light is slower: v = c/n, and n is the refractive index. For glass it is about 1.5.\n" +
                    "So light bends at a surface: n1 sin(angle 1) = n2 sin(angle 2), with the angles measured from the normal. Lenses use that.\n" +
                    "If light in glass meets the wall at a flat angle, nothing gets out. That is total reflection. It keeps light inside a glass fiber, and the internet runs on it.",
                    "From air into glass with n = 1.5, at an angle with the sine 0.6: inside the sine is 0.6/1.5 = 0.4. The light bends toward the normal.",
                    P(Q.Num("A glass has n = 1.5. How fast is light in it, in units of 10^8 m/s?", "2",
                            "3/1.5 = 2.")
                        .WithHint("c is 3 in these units. Divide by n.")
                        .Verify(() => C / 1.5 / 1e8)),
                    Q.Num("Light comes from air into a material with n = 2, at an angle with the sine 0.8. What is the sine of the angle inside?", "0.4",
                        "0.8/2 = 0.4.")
                        .Verify(() => 1 * 0.8 / 2),
                    Q.Num("Total reflection starts at the angle whose sine is 1/n. What is that sine for n = 1.25?", "0.8",
                        "1/1.25 = 0.8.")
                        .Verify(() => 1 / 1.25),
                    Q.Num("Light needs 10 nanoseconds for a way through air. How many nanoseconds does it need for the same way in glass with n = 1.5?", "15",
                        "It is 1.5 times as slow.")
                        .Verify(() => 10 * 1.5),
                    Q.Choose("Why does light bend when it enters water?",
                        "One side of the wave front arrives first and is held back.",
                        "It becomes slower there", "It becomes faster there", "Water pulls on it", "It loses its color"),
                    Q.Choose("How does a glass fiber keep the light inside?",
                        "The light meets the wall at a flat angle.",
                        "By total reflection at its wall", "With a magnetic field", "It is painted black", "With a mirror at each end")),

                S("Using the waves",
                    new[] { "Antennas", "Radar and ovens", "Shielding" },
                    "In an antenna, charge swings back and forth. It works well if it is about half a wavelength long, so phones get along with tiny ones.\n" +
                    "Radar sends a pulse and times the echo: distance = c * time/2. A microwave oven shakes the water molecules in your food.\n" +
                    "Metal stops waves, because its electrons swing along and cancel them. The holes in the oven door are much smaller than the wave.",
                    "The echo of an airplane comes back after 0.0002 seconds: 3 * 10^8 * 0.0002/2 = 30 000 m, or 30 km.",
                    P(Q.Num("The wavelength is 3 m. How long is an antenna of half a wavelength, in meters?", "3/2",
                            "Half of 3 m.")
                        .WithHint("Half of it.")
                        .Verify(() => 3 / 2.0)),
                    Q.Num("A radar echo comes back after 0.0004 seconds. How far away is the airplane, in kilometers?", "60",
                        "3 * 10^8 * 0.0004/2 = 60 000 m.")
                        .Verify(() => C * 0.0004 / 2 / 1000),
                    Q.Num("A station sends with 75 MHz. How long is half a wavelength, in meters?", "2",
                        "300/75 = 4, and half of it is 2.")
                        .Verify(() => C / 75e6 / 2),
                    Q.Num("A car drives toward a radar, and the echo time falls by 0.2 microseconds. How many meters closer is it now?", "30",
                        "3 * 10^8 * 0.2 * 10^-6/2 = 30.")
                        .Verify(() => C * 0.2e-6 / 2),
                    Q.Choose("You can look into a microwave oven, but the microwaves can't get out. Why?",
                        "Light waves are less than a thousandth of a millimeter long, and microwaves about 12 cm.",
                        "The holes in the door are large for light, but tiny for microwaves", "The door is magnetic", "The glass absorbs all waves", "Microwaves can't travel through air"),
                    Q.Choose("Your phone loses its signal in an elevator. Why?",
                        "The electrons in the metal cancel the wave.",
                        "Its metal walls act as a Faraday cage", "The elevator moves too fast", "There is no air inside", "The battery gets weaker")),
            },
            examPool: new[]
            {
                Q.Num("A radio wave has the frequency 60 MHz. What is its wavelength, in meters?", "5",
                    "300/60 = 5.")
                    .Verify(() => C / 60e6),
                Q.Num("A lamp gives 64 W/m^2 at a distance of 1 m. How much is it at 4 m, in W/m^2?", "4",
                    "A sixteenth of 64.")
                    .Verify(() => 64 / (4 * 4.0)),
                Q.Num("A material has n = 1.2. How fast is light in it, in units of 10^8 m/s?", "2.5",
                    "3/1.2 = 2.5.")
                    .Verify(() => C / 1.2 / 1e8),
                Q.Num("A radar echo comes back after 0.0001 seconds. How far away is the airplane, in kilometers?", "15",
                    "3 * 10^8 * 0.0001/2 = 15 000 m.")
                    .Verify(() => C * 0.0001 / 2 / 1000),
                Q.Num("A wave has E = 900 V/m. How large is B = E/c, in microteslas?", "3",
                    "900/(3 * 10^8) = 3 * 10^-6 T.")
                    .Verify(() => 900 / C * 1e6),
                Q.Num("Light comes from air into glass with n = 1.5, at an angle with the sine 0.9. What is the sine of the angle inside?", "0.6",
                    "0.9/1.5 = 0.6.")
                    .Verify(() => 0.9 / 1.5),
            });
    }
}
