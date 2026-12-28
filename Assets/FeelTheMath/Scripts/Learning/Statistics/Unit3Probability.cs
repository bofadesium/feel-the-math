using System;
using static FeelTheMath.Learning.CourseParts;

namespace FeelTheMath.Learning.Statistics
{
    public static partial class StatisticsCourse
    {
        private static Unit Unit3() => new Unit(3, "Probability", "Probability",
            "How likely is it, what if you already know something, and why a positive test is often a false alarm.",
            quizAfter: new[] { 1, 3 },
            sections: new[]
            {
                S("Chances",
                    new[] { "Counting outcomes", "The complement", "The long run" },
                    "A probability is a number from 0 (never) to 1 (always). If all outcomes are equally likely, it is the outcomes you want divided by all outcomes.\n" +
                    "The complement is everything else: P(not A) = 1 - P(A). \"At least one\" is easiest that way.\n" +
                    "Over very many tries, the share of times it happens comes close to its probability.",
                    "Two coins have the outcomes HH, HT, TH and TT. P(at least one head) = 1 - P(TT) = 1 - 1/4 = 3/4.",
                    P(Q.Num("You roll a die. What is the probability of a 5 or a 6?", "1/3",
                            "2 of the 6 numbers: 2/6 = 1/3.")
                        .WithHint("How many of the six numbers do you want?")
                        .Verify(() => 2 / 6.0)),
                    Q.Num("A bag has 3 red, 5 blue and 2 green balls. What is the probability of a ball that isn't blue?", "1/2",
                        "5 of the 10 balls aren't blue.")
                        .Verify(() => (3 + 2) / 10.0),
                    Q.Num("The chance of rain is 0.35. What is the chance of no rain?", "0.65",
                        "The complement: 1 - 0.35 = 0.65.")
                        .Verify(() => 1 - 0.35),
                    Q.Num("You roll two dice. What is the probability that they add up to 7?", "1/6",
                        "6 of the 36 pairs do: 1+6, 2+5, 3+4, 4+3, 5+2, 6+1.")
                        .Verify(() => 6 / 36.0),
                    Q.Choose("A fair coin came up heads five times in a row. What is the chance of heads next time?",
                        "The coin has no memory.",
                        "1/2", "Less than 1/2", "More than 1/2", "0"),
                    Q.Choose("What does a probability of 0.9 mean?",
                        "A probability is about the long run, not about the next try.",
                        "In very many tries, it happens about 9 times out of 10", "It will happen the next time",
                        "It happens exactly 9 times in every 10 tries", "It has happened 9 times so far")),

                S("This or that",
                    new[] { "The addition rule", "Mutually exclusive events", "Venn diagrams" },
                    "P(A or B) = P(A) + P(B) - P(A and B). The overlap was counted twice, so take it away once.\n" +
                    "If A and B can't happen together, they are mutually exclusive, and the overlap is 0.\n" +
                    "Two circles that cross show it all: only A, only B, both, and neither.",
                    "A card is a king or a heart: 4/52 + 13/52 - 1/52 = 16/52 = 4/13. The king of hearts was in both.",
                    P(Q.Num("P(A) = 0.5, P(B) = 0.3 and P(A and B) = 0.1. What is P(A or B)?", "0.7",
                            "0.5 + 0.3 - 0.1 = 0.7.")
                        .WithHint("Add the two, and take the overlap away once.")
                        .Verify(() => 0.5 + 0.3 - 0.1)),
                    Q.Num("A and B can't happen together. P(A) = 0.25 and P(B) = 0.4. What is P(A or B)?", "0.65",
                        "There is no overlap: 0.25 + 0.4 = 0.65.")
                        .Verify(() => 0.25 + 0.4),
                    Q.Num("Of 100 students 60 do a sport, 30 make music, and 15 do both. How many do at least one of the two?", "75",
                        "60 + 30 - 15 = 75.")
                        .Verify(() => 60 + 30 - 15.0),
                    Q.Num("P(A) = 0.6, P(B) = 0.5 and P(A or B) = 0.8. What is P(A and B)?", "0.3",
                        "0.6 + 0.5 - 0.8 = 0.3.")
                        .Verify(() => 0.6 + 0.5 - 0.8),
                    Q.Choose("Why does the addition rule take away P(A and B)?",
                        "It is inside P(A), and it is inside P(B).",
                        "It was counted twice", "It can't happen", "It is always 0", "It is the largest of the three"),
                    Q.Choose("You roll one die. Which two events are mutually exclusive?",
                        "3 is odd, so both can't happen in one roll.",
                        "An even number, and a 3", "An even number, and a 4", "A number under 5, and a 2", "An odd number, and a 5")),

                S("If you already know",
                    new[] { "Conditional probability", "Given", "Turning it around is different" },
                    "P(A | B) is the probability of A when you already know that B happened. Read the bar as \"given\".\n" +
                    "Knowing B shrinks the world to B: P(A | B) = P(A and B)/P(B).\n" +
                    "P(A | B) and P(B | A) are different things. Nearly every storm has clouds, but most clouds bring no storm.",
                    "P(clear and windy) = 0.2 and P(windy) = 0.5. If it is windy, the chance of a clear sky is 0.2/0.5 = 0.4.",
                    P(Q.Num("P(A and B) = 0.12 and P(B) = 0.4. What is P(A | B)?", "0.3",
                            "0.12/0.4 = 0.3.")
                        .WithHint("Divide by the probability of what you already know.")
                        .Verify(() => 0.12 / 0.4)),
                    Q.Num("You roll a die and hear that the number is even. What is the probability that it is a 6?", "1/3",
                        "Only 2, 4 and 6 are left.")
                        .Verify(() => 1 / 6.0 / (3 / 6.0)),
                    Q.Num("P(B) = 0.5 and P(A | B) = 0.6. What is P(A and B)?", "0.3",
                        "P(A and B) = P(A | B) * P(B) = 0.6 * 0.5.")
                        .Verify(() => 0.5 * 0.6),
                    Q.Num("You draw an ace from 52 cards and keep it. What is the probability that the next card is an ace, too?", "1/17",
                        "3 aces are left among 51 cards: 3/51 = 1/17.")
                        .Verify(() => 3 / 51.0),
                    Q.Choose("What does P(rain | clouds) mean?",
                        "What stands after the bar is what you already know.",
                        "The chance of rain when there are clouds", "The chance of clouds when it rains", "The chance of rain and clouds together", "The chance of rain or clouds"),
                    Q.Choose("Which formula gives P(A | B)?",
                        "Of all the cases where B happens, count those where A happens, too.",
                        "P(A and B)/P(B)", "P(A) + P(B)", "P(A) * P(B)", "P(B)/P(A)")),

                S("Independent events",
                    new[] { "Independence", "The multiplication rule", "At least one" },
                    "A and B are independent if knowing one doesn't change the chance of the other: P(A | B) = P(A).\n" +
                    "Then you can simply multiply: P(A and B) = P(A) * P(B). In general it is P(A) * P(B | A).\n" +
                    "At least one in several independent tries: 1 - P(none).",
                    "A lamp works with probability 0.9. Three lamps, each on its own, all work with 0.9^3 = 0.729. So at least one fails with 1 - 0.729 = 0.271.",
                    P(Q.Num("A and B are independent, with P(A) = 0.5 and P(B) = 0.2. What is P(A and B)?", "0.1",
                            "0.5 * 0.2 = 0.1.")
                        .WithHint("For independent events, multiply.")
                        .Verify(() => 0.5 * 0.2)),
                    Q.Num("You roll a die twice. What is the probability of two sixes?", "1/36",
                        "1/6 * 1/6 = 1/36.")
                        .Verify(() => 1 / 6.0 / 6),
                    Q.Num("Each night is clear with probability 0.4, whatever the others are like. What is the probability of at least one clear night in two?", "0.64",
                        "1 - 0.6 * 0.6 = 0.64.")
                        .Verify(() => 1 - 0.6 * 0.6),
                    Q.Num("P(A) = 0.3, P(B) = 0.5 and P(A and B) = 0.15. What is P(A | B)?", "0.3",
                        "0.15/0.5 = 0.3. That is P(A) again, so the two are independent.")
                        .Verify(() => 0.15 / 0.5),
                    Q.Choose("Which two events are independent?",
                        "One coin can't know what the other one shows.",
                        "Heads on one coin, and heads on another", "Clouds today, and rain today", "An ace, and then another ace from the cards that are left", "Being tall, and having large feet"),
                    Q.Choose("P(A) = 0.5, P(B) = 0.5 and P(A and B) = 0.4. Are A and B independent?",
                        "Independent events would have P(A and B) = 0.25.",
                        "No, because 0.5 * 0.5 is not 0.4", "Yes, because both are 0.5", "Yes, because 0.4 is below 0.5", "Nobody can tell")),

                S("Trees and Bayes",
                    new[] { "Tree diagrams", "Total probability", "Bayes' rule" },
                    "A tree splits the chances step by step. Multiply along a branch, and add up all branches that lead to what you want.\n" +
                    "Bayes' rule turns a condition around: P(B | A) = P(A | B) * P(B)/P(A).\n" +
                    "It shows why a positive test for something rare is often a false alarm.",
                    "1% are ill. A test finds 90% of them, and wrongly alarms 5% of the healthy. Positive in all: 0.009 + 0.0495 = 0.0585. Ill if positive: 0.009/0.0585, about 15%.",
                    P(Q.Num("It rains with probability 0.3, and then a train is late with probability 0.2. What is the probability of rain and a late train?", "0.06",
                            "Multiply along the branch: 0.3 * 0.2 = 0.06.")
                        .WithHint("Multiply along the branch.")
                        .Verify(() => 0.3 * 0.2)),
                    Q.Num("It rains with probability 0.3. The bus is late with probability 0.5 if it rains, and 0.1 if not. What is the probability that the bus is late?", "0.22",
                        "Add both branches: 0.3 * 0.5 + 0.7 * 0.1 = 0.15 + 0.07.")
                        .Verify(() => 0.3 * 0.5 + 0.7 * 0.1),
                    Q.Num("P(A | B) = 0.8, P(B) = 0.1 and P(A) = 0.2. What is P(B | A)?", "0.4",
                        "0.8 * 0.1/0.2 = 0.4.")
                        .Verify(() => 0.8 * 0.1 / 0.2),
                    Q.Num("Machine A makes 60% of all screws, and 2% of them are bad. Machine B makes the rest, and 5% of them are bad. What percentage of all screws is bad?", "3.2",
                        "0.6 * 2 + 0.4 * 5 = 1.2 + 2 = 3.2.")
                        .Verify(() => (0.6 * 0.02 + 0.4 * 0.05) * 100),
                    Q.Choose("How do you get the probability of one whole branch of a tree?",
                        "Each step takes its share of what the step before left.",
                        "Multiply the numbers along it", "Add the numbers along it", "Take the largest number on it", "Take the last number on it"),
                    Q.Choose("A test for a very rare illness is positive. Why is it often a false alarm?",
                        "A few percent of very many healthy people are more than most of the very few ill ones.",
                        "There are far more healthy people, so even a few percent of them are many", "The test is always wrong", "Rare illnesses don't exist", "Ill people never take the test")),
            },
            examPool: new[]
            {
                Q.Num("P(A) = 0.7, P(B) = 0.4 and P(A and B) = 0.25. What is P(A or B)?", "0.85",
                    "0.7 + 0.4 - 0.25 = 0.85.")
                    .Verify(() => 0.7 + 0.4 - 0.25),
                Q.Num("A bag has 4 white and 6 black balls. You draw two without putting the first one back. What is the probability that both are white?", "2/15",
                    "4/10 * 3/9 = 12/90 = 2/15.")
                    .Verify(() => 4 / 10.0 * 3 / 9),
                Q.Num("An alarm works with probability 0.8. What is the probability that at least one of two independent alarms works?", "0.96",
                    "1 - 0.2 * 0.2 = 0.96.")
                    .Verify(() => 1 - 0.2 * 0.2),
                Q.Num("P(A and B) = 0.18 and P(A) = 0.6. What is P(B | A)?", "0.3",
                    "0.18/0.6 = 0.3.")
                    .Verify(() => 0.18 / 0.6),
                Q.Num("You roll a die. What is the probability that it isn't a 1?", "5/6",
                    "1 - 1/6 = 5/6.")
                    .Verify(() => 5 / 6.0),
                Q.Num("20% of all mails are spam. A filter stops 90% of the spam, and by mistake 10% of the rest. What percentage of all mails does it stop?", "26",
                    "0.2 * 90 + 0.8 * 10 = 18 + 8 = 26.")
                    .Verify(() => (0.2 * 0.9 + 0.8 * 0.1) * 100),
            });
    }
}
