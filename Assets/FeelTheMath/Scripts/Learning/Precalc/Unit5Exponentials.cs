using System;

namespace FeelTheMath.Learning.Precalc
{
    public static partial class PrecalcCourse
    {
        private static Unit Unit5() => new Unit(5, "Exponentials and logs", "Exponentials and logs",
            "Growth that multiplies instead of adding, the number e, and logarithms, which undo it. Growth equations and half of all derivatives use them.",
            quizAfter: new[] { 1, 4 },
            sections: new[]
            {
                S("Growth that multiplies",
                    new[] { "Exponential functions", "Growth factor", "Half-life" },
                    "Linear growth adds the same amount each step. Exponential growth multiplies by the same factor each step.\n" +
                    "y = a * b^t starts at a and is multiplied by b in every unit of time. b > 1 grows, b between 0 and 1 shrinks.\n" +
                    "Growing by 5% each year means multiplying by 1.05 each year.",
                    "A colony of 100 bacteria doubles every hour: y = 100 * 2^t. After 5 hours that is 100 * 32 = 3200.",
                    P(Q.Num("y = 50 * 3^t. What is y at t = 2?", "450",
                            "3^2 = 9, and 50 * 9 = 450.")
                        .WithHint("First the power, then the 50.")
                        .Verify(() => 50 * Math.Pow(3, 2))),
                    Q.Num("A town grows by 8% each year. By which factor is it multiplied each year?", "1.08",
                        "100% stay and 8% come on top: 1 + 0.08.")
                        .Verify(() => 1 + 0.08),
                    Q.Num("A car worth 20000 dollars loses 10% of its value each year. What is it worth after 2 years?", "16200",
                        "20000 * 0.9 * 0.9 = 16200.")
                        .Verify(() => 20000 * 0.9 * 0.9),
                    Q.Num("A medicine has a half-life of 6 hours. You start with 80 mg. How many mg are left after 18 hours?", "10",
                        "18 hours are 3 half-lives: 80, 40, 20, 10.")
                        .Verify(() => 80 * Math.Pow(0.5, 18 / 6.0)),
                    Q.Choose("What is special about exponential growth?",
                        "Equal steps in time multiply by equal factors, so it gets faster and faster.",
                        "It multiplies by the same factor in each step", "It adds the same amount in each step", "It grows at a constant speed", "It stops at some height"),
                    Q.Choose("y = 200 * 0.7^t. What happens as t grows?",
                        "The factor 0.7 is below 1, so 30% is lost in each step and y shrinks toward 0.",
                        "It shrinks toward 0", "It grows without end", "It stays at 200", "It becomes negative")),

                S("The number e",
                    new[] { "Continuous growth", "e as a limit", "e^x" },
                    "Put money in a bank at 100% a year. Paid once, 1 dollar becomes 2. Paid in smaller and smaller steps, it becomes at most e = 2.718...\n" +
                    "So e is what steady growth at a rate of 100% makes of 1 in one unit of time.\n" +
                    "y = a * e^(kt) grows at the rate k all the time. In calculus, e^x is the function that is its own rate of change.",
                    "100 dollars at 5% a year, paid continuously, for 10 years: 100 * e^(0.05 * 10) = 100 * e^0.5, about 164.87.",
                    P(Q.Num("What is e^0?", "1",
                            "Any number but 0 to the power 0 is 1.")
                        .WithHint("What is any number to the power 0?")
                        .Verify(() => Math.Exp(0))),
                    Q.Num("e^2 * e^3 = e^n. What is n?", "5",
                        "The exponents add.")
                        .Verify(() => 2 + 3.0),
                    Q.Num("y = 40e^(-0.2t). What is y at t = 0?", "40",
                        "e^0 = 1, so y starts at 40.")
                        .Verify(() => 40 * Math.Exp(0)),
                    Q.Num("500 dollars grow at 4% a year, paid continuously. After t years there are 500e^(kt) dollars. What is k?", "0.04",
                        "k is the rate as a number: 4% = 0.04.")
                        .Verify(() => 4 / 100.0),
                    Q.Choose("Which number is e closest to?",
                        "e = 2.71828..., between 2 and 3 and never ending, like pi.",
                        "2.7", "3.1", "1.6", "10"),
                    Q.Choose("(1 + 1/n)^n is worked out for larger and larger n. What does it head to?",
                        "It is growth of 100% cut into n steps. The steps get smaller, and the result closes in on e.",
                        "e", "1", "infinity", "2")),

                S("What a logarithm is",
                    new[] { "Logs ask for the exponent", "Common and natural log", "Domain of a log" },
                    "A logarithm asks: which exponent? log_2(8) = 3, because 2^3 = 8.\n" +
                    "log means base 10, ln means base e. A log undoes its exponential: ln(e^x) = x, and e^(ln x) = x.\n" +
                    "Powers of a positive number are always positive, so only positive numbers have a log. And log(1) = 0 in every base.",
                    "log(1000) = 3, because 10^3 = 1000. And ln(1/e) = -1, because e^(-1) = 1/e.",
                    P(Q.Num("What is log_2(32)?", "5",
                            "2^5 = 32.")
                        .WithHint("2 to which power is 32? Count: 2, 4, 8, 16, 32.")
                        .Verify(() => Math.Log(32) / Math.Log(2))),
                    Q.Num("What is log_3(1/9)?", "-2",
                        "3^(-2) = 1/9.")
                        .Verify(() => Math.Log(1 / 9.0) / Math.Log(3)),
                    Q.Num("What is ln(e^7)?", "7",
                        "The natural log undoes e^x: which exponent of e gives e^7? 7.")
                        .Verify(() => Math.Log(Math.Exp(7))),
                    Q.Num("log_5(x) = 2. What is x?", "25",
                        "It says 5^2 = x.")
                        .Verify(() => Math.Pow(5, 2)),
                    Q.Choose("What does log_b(x) ask?",
                        "A logarithm is an exponent: the one that turns b into x.",
                        "Which power of b gives x?", "What is b times x?", "What is x divided by b?", "What is the b-th root of x?"),
                    Q.Choose("Why has log(-4) no real value?",
                        "10 to any power is positive, so no exponent can give -4.",
                        "No power of 10 is negative", "Because -4 is even", "Because logs are always positive", "Because -4 is below 10")),

                S("Rules for logs",
                    new[] { "Log of a product", "Log of a quotient", "Log of a power" },
                    "Logs are exponents, so they follow the rules of exponents. Multiplying becomes adding: ln(ab) = ln(a) + ln(b).\n" +
                    "Dividing becomes subtracting: ln(a/b) = ln(a) - ln(b). A power comes down in front: ln(a^n) = n ln(a).\n" +
                    "There is no rule for ln(a + b).",
                    "ln(x^2 / 5) = 2 ln(x) - ln(5). And log(4) + log(25) = log(100) = 2.",
                    P(Q.Num("What is log(20) + log(5)? (base 10)", "2",
                            "Adding logs multiplies: log(100) = 2.")
                        .WithHint("Adding logs multiplies what is inside.")
                        .Verify(() => Math.Log10(20) + Math.Log10(5))),
                    Q.Num("What is log_2(48) - log_2(3)?", "4",
                        "log_2(48/3) = log_2(16) = 4.")
                        .Verify(() => (Math.Log(48) - Math.Log(3)) / Math.Log(2)),
                    Q.Num("ln(x^6) = n * ln(x) for x > 0. What is n?", "6",
                        "The power comes down in front.")
                        .Verify(() => Math.Log(Math.Pow(1.7, 6)) / Math.Log(1.7)),
                    Q.Num("ln(2) is about 0.693. What is ln(8), to two decimals?", "2.08",
                        "ln(8) = ln(2^3) = 3 * 0.693 = 2.079.")
                        .Verify(() => 2.0794),
                    Q.Choose("Which one is ln(3x)?",
                        "The log of a product is the sum of the logs.",
                        "ln(3) + ln(x)", "3 ln(x)", "ln(3) * ln(x)", "ln(3 + x)"),
                    Q.Choose("Why do logs turn multiplying into adding?",
                        "Logs are exponents, and multiplying powers of the same base adds their exponents.",
                        "They are exponents, and exponents add when you multiply", "They make numbers smaller", "They are always positive", "Because of rounding")),

                S("Solving with logs",
                    new[] { "Equations with x in the exponent", "Equations with logs", "Doubling time" },
                    "When x is in the exponent, get the power alone and take the log of both sides. The log brings x down.\n" +
                    "When x is inside a log, get the log alone and raise the base to both sides.\n" +
                    "Doubling time: 2 = e^(kt) gives t = ln(2)/k. Always check that you don't take the log of a negative number.",
                    "5 * 2^x = 80: first 2^x = 16, so x = 4. And 3e^(2x) = 12: e^(2x) = 4, so 2x = ln(4) and x = ln(4)/2, about 0.69.",
                    P(Q.Num("Solve e^x = 10. Give the exact answer or two decimals.", "ln(10)",
                            "Take the natural log on both sides: x = ln(10), about 2.30.")
                        .WithHint("What undoes e^x?")
                        .Verify(() => Math.Log(10))),
                    Q.Num("Solve 3 * 2^x = 24.", "3",
                        "2^x = 8, so x = 3.")
                        .Verify(() => Math.Log(24 / 3.0) / Math.Log(2)),
                    Q.Num("Solve ln(x) = 0.", "1",
                        "x = e^0 = 1.")
                        .Verify(() => Math.Exp(0)),
                    Q.Num("Money grows as e^(0.07t). After how many years has it doubled? Give two decimals.", "ln(2)/0.07",
                        "e^(0.07t) = 2 means t = ln(2)/0.07, about 9.90 years.")
                        .Verify(() => Math.Log(2) / 0.07),
                    Q.Choose("What is a good first step to solve 4 * e^(3x) = 20?",
                        "Get the power alone, and then the log brings the exponent down.",
                        "Divide both sides by 4", "Divide both sides by 3", "Take away 4 on both sides", "Raise e to both sides"),
                    Q.Choose("Why does taking the log help when x is in an exponent?",
                        "ln(b^x) = x ln(b): the exponent comes down in front, and then you can divide.",
                        "It brings the exponent down in front", "It makes x positive", "It removes the base", "It rounds both sides")),
            },
            examPool: new[]
            {
                Q.Num("What is log_4(64)?", "3",
                    "4^3 = 64.")
                    .Verify(() => Math.Log(64) / Math.Log(4)),
                Q.Num("Solve 2 * 5^x = 250.", "3",
                    "5^x = 125, so x = 3.")
                    .Verify(() => Math.Log(125) / Math.Log(5)),
                Q.Num("A sample of 160 g has a half-life of 5 years. How many g are left after 20 years?", "10",
                    "20 years are 4 half-lives: 160, 80, 40, 20, 10.")
                    .Verify(() => 160 * Math.Pow(0.5, 4)),
                Q.Num("Solve e^(2x) = 9. Give the exact answer or two decimals.", "ln(3)",
                    "2x = ln(9) = 2 ln(3), so x = ln(3), about 1.10.")
                    .Verify(() => Math.Log(9) / 2),
                Q.Num("What is log(5) + log(2)? (base 10)", "1",
                    "log(10) = 1.")
                    .Verify(() => Math.Log10(5) + Math.Log10(2)),
                Q.Num("300 bacteria grow by 20% each hour. How many are there after 2 hours?", "432",
                    "300 * 1.2 * 1.2 = 432.")
                    .Verify(() => 300 * 1.2 * 1.2),
            });
    }
}
