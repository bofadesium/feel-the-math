using System;
using static FeelTheMath.Learning.CourseChecks;
using static FeelTheMath.Learning.CourseParts;

namespace FeelTheMath.Learning.Odes
{
    public static partial class OdeCourse
    {
        private static Unit Unit2() => new Unit(2, "Modelling with equations", "Modelling",
            "Bacteria, hot tea, salty tanks, skydivers and fish: say how each one changes, and the equation tells you the rest.",
            quizAfter: new[] { 1, 3 },
            sections: new[]
            {
                S("Growth and decay",
                    new[] { "y' = ky", "Doubling time and half-life", "Same factor in the same time" },
                    "If something changes in proportion to how much there is, then y' = ky, and y = y(0) e^(kt). It grows for k > 0 and decays for k < 0.\n" +
                    "In equal times, it is always multiplied by the same factor.\n" +
                    "The doubling time is ln 2/k. For decay, the same formula with the size of k gives the half-life.",
                    "A medicine has a half-life of 5 hours. Of 200 mg, 100 mg are left after 5 hours, and 50 mg after 10.",
                    P(Q.Num("Bacteria double every 3 hours. There are 100 now. How many are there after 9 hours?", "800",
                            "Three times doubled: 200, 400, 800.")
                        .WithHint("How many times do they double in 9 hours?")
                        .Verify(() => Follow((t, y) => Math.Log(2) / 3 * y, 100, 0, 9))),
                    Q.Num("A substance has a half-life of 8 days. You have 160 grams. How many grams are left after 24 days?", "20",
                        "Three times halved: 80, 40, 20.")
                        .Verify(() => Follow((t, y) => -Math.Log(2) / 8 * y, 160, 0, 24)),
                    Q.Num("y' = 0.1y, and y is 50 now. How fast does y grow now?", "5",
                        "0.1 * 50 = 5.")
                        .Verify(() => 0.1 * 50),
                    Q.Num("y' = ky, y(0) = 2 and y(1) = 6. What is y(3)?", "54",
                        "Each unit of time multiplies by 3: 2, 6, 18, 54.")
                        .Verify(() => Follow((t, y) => Math.Log(3) * y, 2, 0, 3)),
                    Q.Choose("y' = -0.2y. What happens in the long run?",
                        "The smaller y gets, the slower it falls.",
                        "y goes to 0", "y goes to -0.2", "y grows without limit", "y swings up and down"),
                    Q.Choose("Why does money with interest grow exponentially?",
                        "More money earns more interest.",
                        "The interest is proportional to the money you have", "The same amount is added every year", "The rate falls every year", "It always doubles in a year")),

                S("Cooling",
                    new[] { "Newton's law of cooling", "The difference fades", "The room wins" },
                    "A hot cup cools faster the hotter it is compared with the room: T' = -k(T - room).\n" +
                    "So the difference to the room decays: T = room + (start - room) e^(-kt).\n" +
                    "In the long run, everything has the temperature of the room. That is the equilibrium.",
                    "Tea with 80 degrees in a room with 20: the difference is 60. If it halves every 10 minutes, the tea has 50 degrees after 10 minutes, and 35 after 20.",
                    P(Q.Num("Tea with 90 degrees stands in a room with 20. The difference halves every 10 minutes. How warm is the tea after 10 minutes?", "55",
                            "The difference falls from 70 to 35, and 20 + 35 = 55.")
                        .WithHint("The difference is 70. What is half of it?")
                        .Verify(() => Follow((t, y) => -Math.Log(2) / 10 * (y - 20), 90, 0, 10))),
                    Q.Num("T' = -0.1(T - 20), and T is 70 now. By how many degrees per minute does it change now?", "-5",
                        "-0.1 * 50 = -5.")
                        .Verify(() => -0.1 * (70 - 20)),
                    Q.Num("T' = -0.3(T - 22). To which temperature does T go in the long run?", "22",
                        "There T' = 0.")
                        .Verify(() => Follow((t, y) => -0.3 * (y - 22), 90, 0, 60)),
                    Q.Num("Juice with 4 degrees stands in a room with 20. The difference halves every 15 minutes. How warm is it after 30 minutes?", "16",
                        "The difference goes 16, 8, 4, and 20 - 4 = 16.")
                        .Verify(() => Follow((t, y) => -Math.Log(2) / 15 * (y - 20), 4, 0, 30)),
                    Q.Choose("When does a cup of tea cool the fastest?",
                        "The rate is proportional to the difference.",
                        "At the start, when the difference to the room is the largest", "At the end, close to room temperature", "Always equally fast", "Only when you blow on it"),
                    Q.Choose("T' = -k(T - 20). What does a larger k mean?",
                        "A thin cup has a larger k than a thermos bottle.",
                        "The cup gets to room temperature sooner", "The cup stays hot longer", "The room is warmer", "The tea was hotter at the start")),

                S("Mixing tanks",
                    new[] { "Rate in minus rate out", "Concentration", "What is left in the end" },
                    "Salt water flows into a tank, is stirred, and flows out again. The rule is: change = rate in - rate out.\n" +
                    "Rate in = flow * concentration of what comes in. Rate out = flow * salt in the tank/volume.\n" +
                    "That gives a linear equation. The same idea works for medicine in the blood, or for dirt in a lake.",
                    "100 liters, 5 liters per minute in with 2 g per liter, and 5 out: S' = 10 - 5S/100. The equilibrium is S = 200 g, again 2 g per liter.",
                    P(Q.Num("5 liters per minute flow in, with 3 grams of salt per liter. How many grams per minute come in?", "15",
                            "5 * 3 = 15.")
                        .WithHint("Flow times concentration.")
                        .Verify(() => 5 * 3.0)),
                    Q.Num("A tank holds 50 liters with 100 grams of salt. 4 liters per minute flow out. How many grams per minute leave?", "8",
                        "Each liter holds 2 grams, and 4 * 2 = 8.")
                        .Verify(() => 4 * 100 / 50.0),
                    Q.Num("S' = 12 - S/10. How many grams are in the tank in the long run?", "120",
                        "12 = S/10.")
                        .Verify(() => Follow((t, y) => 12 - y / 10, 0, 0, 200)),
                    Q.Num("A tank with 200 liters is fed with 3 g of salt per liter, and just as much flows out. How many grams are in it in the long run?", "600",
                        "In the end the tank is as salty as what comes in: 200 * 3.")
                        .Verify(() => Follow((t, y) => 10 * 3 - 10 * y / 200, 0, 0, 400)),
                    Q.Choose("What is the rule behind every mixing problem?",
                        "Count what comes in and what goes out.",
                        "Change = rate in - rate out", "Rate in = rate out at all times", "Change = volume times time", "The concentration never changes"),
                    Q.Choose("From now on only clean water flows into a salty tank, and just as much flows out. What happens to the salt?",
                        "The rate out is proportional to what is left.",
                        "It decays toward 0", "It stays the same", "It grows", "It falls to half and stops")),

                S("Falling through the air",
                    new[] { "Gravity and drag", "Terminal speed", "Getting there" },
                    "Gravity pulls with mg, and the air pushes back more, the faster you fall: mv' = mg - bv.\n" +
                    "The speed grows until both are equal. Then v' = 0, and you fall with the terminal speed v = mg/b.\n" +
                    "The difference to it fades like e^(-bt/m).",
                    "m = 80 kg, g = 10 m/s^2 and b = 16 kg/s: v' = 10 - v/5. The terminal speed is 800/16 = 50 m/s.",
                    P(Q.Num("m = 2 kg, g = 10 m/s^2 and b = 4 kg/s. What is the terminal speed in m/s?", "5",
                            "mg/b = 20/4 = 5.")
                        .WithHint("Gravity 2 * 10 must equal drag 4v.")
                        .Verify(() => Follow((t, v) => 10 - 4 * v / 2, 0, 0, 10))),
                    Q.Num("v' = 10 - v/3. What is the terminal speed?", "30",
                        "10 = v/3.")
                        .Verify(() => Follow((t, v) => 10 - v / 3, 0, 0, 60)),
                    Q.Num("v' = 10 - 0.5v. What is the acceleration at v = 8?", "6",
                        "10 - 4 = 6.")
                        .Verify(() => 10 - 0.5 * 8),
                    Q.Num("v' = 10 - v/2, and you start from rest. What is your acceleration at the very start?", "10",
                        "At v = 0 there is no drag yet.")
                        .Verify(() => D(s => Follow((t, v) => 10 - v / 2, 0, 0, s), 1e-4)),
                    Q.Choose("A skydiver falls with the terminal speed. What is the acceleration?",
                        "The speed doesn't change anymore.",
                        "0, because drag balances gravity", "10 m/s^2, as always", "It keeps growing", "It points upward"),
                    Q.Choose("The parachute opens, and b becomes much larger. What happens to the terminal speed?",
                        "It is mg/b.",
                        "It becomes much smaller", "It becomes much larger", "It stays the same", "It becomes 0")),

                S("Limits to growth",
                    new[] { "The logistic equation", "Carrying capacity", "Fastest in the middle" },
                    "Nothing grows forever, because food and space run out. The logistic equation is y' = ky(1 - y/K), and K is the carrying capacity.\n" +
                    "A small y grows like e^(kt). Close to K the bracket goes to 0, and the growth stops.\n" +
                    "y = 0 is an unstable equilibrium, and y = K is a stable one. The growth is the fastest at y = K/2.",
                    "y' = 0.5y(1 - y/1000) for fish in a lake: 10 fish become about 5 more per year. They grow the fastest at 500, and level off at 1000.",
                    P(Q.Num("y' = 0.4y(1 - y/500). What is the carrying capacity?", "500",
                            "At y = 500 the bracket is 0.")
                        .WithHint("At which y does the bracket become 0?")
                        .Verify(() => Follow((t, y) => 0.4 * y * (1 - y / 500), 10, 0, 60))),
                    Q.Num("y' = 0.4y(1 - y/600). At which y is the growth the fastest?", "300",
                        "At half of the carrying capacity.")
                        .Verify(() => WhereHighest(y => 0.4 * y * (1 - y / 600), 0, 600)),
                    Q.Num("y' = 0.2y(1 - y/100). What is y' at y = 50?", "5",
                        "0.2 * 50 * 1/2 = 5.")
                        .Verify(() => 0.2 * 50 * (1 - 50 / 100.0)),
                    Q.Num("y' = 0.3y(1 - y/80), and y starts at 120. To which value does y go?", "80",
                        "Above 80 the bracket is negative, so y falls to 80.")
                        .Verify(() => Follow((t, y) => 0.3 * y * (1 - y / 80), 120, 0, 60)),
                    Q.Choose("A population starts above the carrying capacity. What happens?",
                        "There isn't enough food for all.",
                        "It shrinks toward the carrying capacity", "It grows without limit", "It dies out completely", "It stays where it is"),
                    Q.Choose("Which curve does logistic growth draw, if it starts small?",
                        "Few at first, then many, then too many for the space.",
                        "An S: slow, fast, slow", "A straight line", "A parabola", "A wave")),
            },
            examPool: new[]
            {
                Q.Num("A sample halves every 6 hours. It starts with 400 atoms. How many are left after 18 hours?", "50",
                    "Three times halved: 200, 100, 50.")
                    .Verify(() => Follow((t, y) => -Math.Log(2) / 6 * y, 400, 0, 18)),
                Q.Num("Soup with 100 degrees stands in a room with 20. The difference halves every 12 minutes. How warm is it after 24 minutes?", "40",
                    "The difference goes 80, 40, 20.")
                    .Verify(() => Follow((t, y) => -Math.Log(2) / 12 * (y - 20), 100, 0, 24)),
                Q.Num("S' = 30 - S/5. How many grams are in the tank in the long run?", "150",
                    "30 = S/5.")
                    .Verify(() => Follow((t, y) => 30 - y / 5, 0, 0, 100)),
                Q.Num("m = 3 kg, g = 10 m/s^2 and b = 2 kg/s. What is the terminal speed in m/s?", "15",
                    "30/2 = 15.")
                    .Verify(() => Follow((t, v) => 10 - 2 * v / 3, 0, 0, 30)),
                Q.Num("y' = 0.6y(1 - y/900). At which y is the growth the fastest?", "450",
                    "At half of 900.")
                    .Verify(() => WhereHighest(y => 0.6 * y * (1 - y / 900), 0, 900)),
                Q.Num("T' = -0.2(T - 25), and T is 75 now. By how many degrees per minute does it change now?", "-10",
                    "-0.2 * 50 = -10.")
                    .Verify(() => -0.2 * (75 - 25)),
            });
    }
}
