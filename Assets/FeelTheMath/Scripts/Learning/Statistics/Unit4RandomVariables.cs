using System;
using static FeelTheMath.Learning.CourseParts;

namespace FeelTheMath.Learning.Statistics
{
    public static partial class StatisticsCourse
    {
        private static Unit Unit4() => new Unit(4, "Random variables and distributions", "Random variables",
            "Numbers that chance decides: what to expect of them, how much they jump around, and three patterns that turn up all the time.",
            quizAfter: new[] { 1, 3 },
            sections: new[]
            {
                S("Expected value",
                    new[] { "Random variables", "Distributions", "Expected value" },
                    "A random variable is a number that chance decides. Its distribution lists its values with their probabilities, which add up to 1.\n" +
                    "The expected value is the average in the long run: each value times its probability, all added up.\n" +
                    "It needn't be a value that can really happen.",
                    "A game pays 10 dollars with probability 0.2, else nothing. Its expected value is 10 * 0.2 + 0 * 0.8 = 2 dollars. If a game costs 3, you lose 1 on average.",
                    P(Q.Num("X is 0 with probability 0.5, and 8 with probability 0.5. What is the expected value?", "4",
                            "0 * 0.5 + 8 * 0.5 = 4.")
                        .WithHint("Each value times its probability, then add.")
                        .Verify(() => 0 * 0.5 + 8 * 0.5)),
                    Q.Num("X is 1, 2 or 3, with the probabilities 0.2, 0.5 and p. What is p?", "0.3",
                        "All probabilities add up to 1.")
                        .Verify(() => 1 - 0.2 - 0.5),
                    Q.Num("X is 1 with probability 0.6, and 5 with probability 0.4. What is the expected value?", "2.6",
                        "0.6 + 2 = 2.6.")
                        .Verify(() => 1 * 0.6 + 5 * 0.4),
                    Q.Num("What is the expected value of one roll of a die?", "7/2",
                        "(1 + 2 + 3 + 4 + 5 + 6)/6 = 21/6 = 3.5, which no single roll can show.")
                        .Verify(() => 21 / 6.0),
                    Q.Choose("A lottery ticket costs 2 dollars, and its expected win is 0.80 dollars. What happens if you buy 1000 tickets?",
                        "You lose 1.20 dollars per ticket on average, and with many tickets the average comes true.",
                        "You will probably lose about 1200 dollars", "You will probably win about 800 dollars", "You will surely win once", "You can't lose more than 2 dollars"),
                    Q.Choose("What is an expected value?",
                        "Any single try can be far off. The average over many isn't.",
                        "The average over very many tries", "The most likely value", "The largest possible value", "The result of the next try")),

                S("Variance, and adding things up",
                    new[] { "Variance and standard deviation", "Scaling and shifting", "Sums of independent variables" },
                    "The variance is the expected squared distance from the mean, and the standard deviation is its root.\n" +
                    "Multiplying X by a number multiplies its mean and its standard deviation. Adding a number only moves the mean.\n" +
                    "For independent variables the variances add up, even if you subtract the variables. The standard deviations don't.",
                    "Two parts have lengths with the standard deviations 3 mm and 4 mm. Put together: the variance is 9 + 16 = 25, so the standard deviation is 5 mm, not 7.",
                    P(Q.Num("X has the standard deviation 3. What is its variance?", "9",
                            "The variance is the square: 3^2 = 9.")
                        .WithHint("The standard deviation is the root of the variance.")
                        .Verify(() => 3 * 3.0)),
                    Q.Num("X has the mean 10. What is the mean of 2X + 5?", "25",
                        "2 * 10 + 5 = 25.")
                        .Verify(() => 2 * 10 + 5.0),
                    Q.Num("X has the standard deviation 4. What is the standard deviation of 3X + 100?", "12",
                        "The 3 stretches it, and the 100 only moves it: 3 * 4 = 12.")
                        .Verify(() => 3 * 4.0),
                    Q.Num("X and Y are independent, with the standard deviations 6 and 8. What is the standard deviation of X + Y?", "10",
                        "The variances add: 36 + 64 = 100, and the root is 10.")
                        .Verify(() => Math.Sqrt(36 + 64)),
                    Q.Choose("You add 5 to every value of X. What happens to the standard deviation?",
                        "Everything moves together, so the distances from the mean stay the same.",
                        "It stays the same", "It grows by 5", "It grows five times", "It shrinks"),
                    Q.Choose("X and Y are independent. What is the variance of X - Y?",
                        "Both bring their own uncertainty, and it adds up, whether you add or subtract.",
                        "Var(X) + Var(Y)", "Var(X) - Var(Y)", "0", "Var(X) * Var(Y)")),

                S("Counting successes",
                    new[] { "Binomial distribution", "Number of ways", "Mean np" },
                    "Count the successes in n independent tries with the same chance p: that count is binomial.\n" +
                    "P(k successes) = (number of ways) * p^k * (1 - p)^(n - k). The number of ways to place them is n!/(k!(n - k)!).\n" +
                    "Its mean is np, and its standard deviation is sqrt(np(1 - p)).",
                    "Three coins, two heads: there are 3 ways (HHT, HTH, THH), and each has the probability 1/8. Together that is 3/8.",
                    P(Q.Num("You make 20 tries with p = 0.3. How many successes do you expect?", "6",
                            "np = 20 * 0.3 = 6.")
                        .WithHint("The mean of a binomial count is n times p.")
                        .Verify(() => 20 * 0.3)),
                    Q.Num("In how many ways can 2 successes fall into 4 tries?", "6",
                        "4!/(2! * 2!) = 24/4 = 6.")
                        .Verify(() => Ways(4, 2)),
                    Q.Num("You toss 4 fair coins. What is the probability of exactly 2 heads?", "3/8",
                        "6 ways out of 16: 6/16 = 3/8.")
                        .Verify(() => Binomial(4, 2, 0.5)),
                    Q.Num("n = 100 and p = 0.5. What is the standard deviation of the number of successes?", "5",
                        "sqrt(100 * 0.5 * 0.5) = sqrt(25) = 5.")
                        .Verify(() => Math.Sqrt(100 * 0.5 * 0.5)),
                    Q.Choose("Which count is binomial?",
                        "A fixed number of tries, each with the same chance, and you count how many succeed.",
                        "The sixes in 10 rolls of a die", "The rolls until the first six", "The sum of 10 rolls", "The largest of 10 rolls"),
                    Q.Choose("Why does the formula multiply by the number of ways?",
                        "Two heads in three tosses can be HHT, HTH or THH.",
                        "The successes can come in different orders", "The tries depend on each other", "The result has to be above 1", "p changes from try to try")),

                S("Waiting for a success",
                    new[] { "Geometric distribution", "Mean 1/p", "No memory" },
                    "How many tries does the first success take? That number is geometric.\n" +
                    "P(first success on try k) = (1 - p)^(k - 1) * p: fail k - 1 times, then succeed.\n" +
                    "On average it takes 1/p tries. And however often you have failed, the next try has the same chance p.",
                    "A six has p = 1/6. The first six on the third roll: 5/6 * 5/6 * 1/6 = 25/216. On average it takes 6 rolls.",
                    P(Q.Num("A try succeeds with probability 0.25. How many tries does the first success take on average?", "4",
                            "1/p = 1/0.25 = 4.")
                        .WithHint("If one in four tries succeeds, how long do you wait?")
                        .Verify(() => 1 / 0.25)),
                    Q.Num("p = 0.5. What is the probability that the first success comes on try 3?", "1/8",
                        "0.5 * 0.5 * 0.5 = 1/8.")
                        .Verify(() => Math.Pow(0.5, 3)),
                    Q.Num("p = 0.2. What is the probability that the first two tries both fail?", "0.64",
                        "0.8 * 0.8 = 0.64.")
                        .Verify(() => 0.8 * 0.8),
                    Q.Num("p = 0.4. What is the probability that the first success comes on try 2?", "0.24",
                        "Fail, then succeed: 0.6 * 0.4 = 0.24.")
                        .Verify(() => 0.6 * 0.4),
                    Q.Choose("You rolled a die ten times without a six. What now?",
                        "The die doesn't remember. The chance is the same every time.",
                        "The chance of a six is still 1/6", "A six has to come now", "The chance of a six is smaller now", "The chance of a six is larger now"),
                    Q.Choose("What does a geometric random variable count?",
                        "It asks how long you wait. A binomial one has a fixed number of tries.",
                        "The tries until the first success", "The successes in a fixed number of tries", "The sum of all tries", "The number of possible results")),

                S("The normal distribution",
                    new[] { "Area is probability", "z and areas", "Values to know" },
                    "For things that are measured, probability is the area under a curve, and the whole area is 1. A single exact value has no area; only ranges count.\n" +
                    "The normal curve is set by its mean and its standard deviation. Turn a value into z = (x - mean)/sd, and look up the area.\n" +
                    "Worth knowing: 95% lie within z = 1.96, and 99% within z = 2.576.",
                    "Sleep has a mean of 7 h and a standard deviation of 1 h. More than 8 h means z > 1. Outside the middle 68% there are 32%, and half of that, 16%, is above.",
                    P(Q.Num("X is normal with mean 40 and standard deviation 5. What percentage is below 40?", "50",
                            "The curve is symmetric around its mean.")
                        .WithHint("40 is the mean, and the curve is symmetric.")
                        .Verify(() => Below(0) * 100)),
                    Q.Num("The area left of z = 1 is 0.841. What is the area right of it?", "0.159",
                        "The whole area is 1: 1 - 0.841 = 0.159.")
                        .Verify(() => 1 - Below(1)),
                    Q.Num("The area left of z = 0.5 is 0.691. What is the area between z = -0.5 and z = 0.5?", "0.382",
                        "Outside on each side is 1 - 0.691 = 0.309, so 1 - 2 * 0.309 = 0.382.")
                        .Verify(() => Below(0.5) - Below(-0.5)),
                    Q.Num("X is normal with mean 60 and standard deviation 10. Which value has z = 1.5?", "75",
                        "60 + 1.5 * 10 = 75.")
                        .Verify(() => 60 + 1.5 * 10),
                    Q.Choose("The height of a person is measured on a scale without gaps. What is the probability of exactly 170 cm, with endless zeros behind it?",
                        "A single value has no width, so there is no area above it. Ask for a range instead.",
                        "0", "1/2", "1", "0.95"),
                    Q.Choose("A normal curve gets a larger standard deviation. What happens to it?",
                        "It spreads out, and because the area stays 1, it gets lower.",
                        "It gets wider and lower", "It gets narrower and higher", "It moves to the right", "The area under it grows")),
            },
            examPool: new[]
            {
                Q.Num("X is 2 with probability 0.3, and 12 with probability 0.7. What is the expected value?", "9",
                    "0.6 + 8.4 = 9.")
                    .Verify(() => 2 * 0.3 + 12 * 0.7),
                Q.Num("You toss 5 fair coins. What is the probability of exactly 1 head?", "5/32",
                    "5 ways out of 32.")
                    .Verify(() => Binomial(5, 1, 0.5)),
                Q.Num("n = 400 and p = 0.2. What is the standard deviation of the number of successes?", "8",
                    "sqrt(400 * 0.2 * 0.8) = sqrt(64) = 8.")
                    .Verify(() => Math.Sqrt(400 * 0.2 * 0.8)),
                Q.Num("X and Y are independent, with the standard deviations 5 and 12. What is the standard deviation of X - Y?", "13",
                    "The variances add: 25 + 144 = 169, and the root is 13.")
                    .Verify(() => Math.Sqrt(25 + 144)),
                Q.Num("A try succeeds with probability 0.1. How many tries does the first success take on average?", "10",
                    "1/0.1 = 10.")
                    .Verify(() => 1 / 0.1),
                Q.Num("The area left of z = 2 is 0.977. What percentage lies right of it?", "2.3",
                    "1 - 0.977 = 0.023, which is 2.3%.")
                    .Verify(() => (1 - 0.977) * 100),
            });
    }
}
