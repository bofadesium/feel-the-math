using System;
using static FeelTheMath.Learning.CourseParts;

namespace FeelTheMath.Learning.Statistics
{
    public static partial class StatisticsCourse
    {
        private static Unit Unit6() => new Unit(6, "Hypothesis tests", "Hypothesis tests",
            "Is it real, or just luck? How to put a claim on trial, what a p-value says, and what it doesn't say.",
            quizAfter: new[] { 1, 3 },
            sections: new[]
            {
                S("A claim on trial",
                    new[] { "The null hypothesis", "The alternative", "Reject, or fail to reject" },
                    "The null hypothesis H0 says: nothing special, just chance. The alternative Ha is what you suspect.\n" +
                    "H0 has the equals sign, and both talk about the population, not about the sample.\n" +
                    "As in court, H0 counts as true until the evidence is strong. A test never proves H0: it rejects it, or it fails to.",
                    "Is a coin fair? H0: p = 0.5. Ha: p isn't 0.5. With 52 heads in 100 tosses there is no reason to doubt H0. With 80 heads there is.",
                    P(Q.Num("A factory says that its bags hold 500 g on average, and you doubt it. H0: mean = ?", "500",
                            "H0 is the claim as it stands, with an equals sign.")
                        .WithHint("H0 is what the factory says.")
                        .Verify(() => 500)),
                    Q.Num("A friend claims to taste which of two drinks is which. H0 says it is just guessing: p = ?", "1/2",
                        "Guessing between two is right half of the time.")
                        .Verify(() => 1 / 2.0),
                    Q.Num("You suspect that a die shows too many sixes. H0: the probability of a six is p = ?", "1/6",
                        "H0 says that the die is fair.")
                        .Verify(() => 1 / 6.0),
                    Q.Num("One of 4 answers is right, and a student claims to do better than guessing. H0: p = ?", "1/4",
                        "Guessing is right one time in four.")
                        .Verify(() => 1 / 4.0),
                    Q.Choose("What does the null hypothesis say?",
                        "It is the dull explanation: whatever you see is only luck.",
                        "There is nothing special, only chance", "What the researcher hopes for", "The sample is biased", "The mean is always 0"),
                    Q.Choose("You suspect that a battery lasts less than the promised 10 hours on average. What is Ha?",
                        "Ha is what you suspect, about the true mean.",
                        "mean < 10", "mean = 10", "mean > 10", "The sample mean is 10")),

                S("The p-value",
                    new[] { "What a p-value is", "The significance level", "What it isn't" },
                    "The p-value answers one question: if H0 were true, how likely is a result at least as extreme as mine?\n" +
                    "A small p-value means: hard to explain by chance. If it is below the significance level alpha, often 0.05, reject H0.\n" +
                    "It is not the probability that H0 is true.",
                    "You suspect that a coin favors heads: 9 heads in 10 tosses. A fair coin gives 9 or more heads with probability 11/1024, about 0.011. That is below 0.05: reject H0.",
                    P(Q.Num("You suspect that a coin favors heads, and toss it 5 times: 5 heads. What is the p-value?", "1/32",
                            "A fair coin does that with probability (1/2)^5 = 1/32.")
                        .WithHint("How likely are 5 heads in a row with a fair coin?")
                        .Verify(() => Binomial(5, 5, 0.5))),
                    Q.Num("z = 2, and the area right of it is 0.023. What is the p-value of a test in both directions?", "0.046",
                        "Both tails count: 2 * 0.023 = 0.046.")
                        .Verify(() => 2 * 0.023),
                    Q.Num("Below which number must the p-value be to reject H0 at the 5% level?", "0.05",
                        "The level alpha is 5% = 0.05.")
                        .Verify(() => 5 / 100.0),
                    Q.Num("Somebody names the right one of two cups 4 times in a row. How likely is that by guessing?", "1/16",
                        "(1/2)^4 = 1/16, about 0.06. That isn't below 0.05.")
                        .Verify(() => Binomial(4, 4, 0.5)),
                    Q.Choose("The p-value is 0.02 and alpha is 0.05. What do you do?",
                        "0.02 is below 0.05: such a result would be rare if H0 were true.",
                        "Reject H0", "Fail to reject H0", "Say that H0 is proven", "Say that Ha is true with 98%"),
                    Q.Choose("What is a p-value?",
                        "It starts from H0 being true, so it can't be the chance that H0 is true.",
                        "The chance of a result at least this extreme if H0 is true", "The chance that H0 is true", "The chance that Ha is true", "The size of the effect")),

                S("Testing a proportion",
                    new[] { "The z statistic", "Standard error under H0", "Two-sided at 5%" },
                    "How many standard errors is the sample away from what H0 says? z = (sample share - p0)/sqrt(p0(1 - p0)/n).\n" +
                    "The standard error uses p0 from H0, because the test pretends that H0 is true.\n" +
                    "In a two-sided test at 5%, reject H0 when z is above 1.96 or below -1.96.",
                    "H0: p = 0.5. Of 100 people 60 say yes. The standard error is 0.05, so z = (0.6 - 0.5)/0.05 = 2. That is beyond 1.96: reject H0.",
                    P(Q.Num("H0: p = 0.5. The sample share is 0.55, and the standard error is 0.025. What is z?", "2",
                            "(0.55 - 0.5)/0.025 = 2.")
                        .WithHint("How far is 0.55 from 0.5? How many standard errors is that?")
                        .Verify(() => (0.55 - 0.5) / 0.025)),
                    Q.Num("H0: p = 0.2, with n = 100. What is the standard error, in percentage points?", "4",
                        "sqrt(0.2 * 0.8/100) = 0.04, which is 4 percentage points.")
                        .Verify(() => Se(0.2, 100) * 100),
                    Q.Num("H0: p = 0.5. Of 64 people 40 say yes. What is z?", "2",
                        "The share is 0.625, and the standard error is 0.5/8 = 0.0625. So z = 0.125/0.0625 = 2.")
                        .Verify(() => (40 / 64.0 - 0.5) / Se(0.5, 64)),
                    Q.Num("H0: p = 0.1. Of 900 parts 117 are bad. What is z?", "3",
                        "The share is 0.13, and the standard error is 0.3/30 = 0.01. So z = 0.03/0.01 = 3.")
                        .Verify(() => (117 / 900.0 - 0.1) / Se(0.1, 900)),
                    Q.Choose("z = 1.2 in a two-sided test at the 5% level. What do you conclude?",
                        "1.2 is between -1.96 and 1.96, and that happens often by chance.",
                        "The evidence isn't strong enough to reject H0", "H0 is proven", "Ha is proven", "The sample was biased"),
                    Q.Choose("Why does the standard error in this test use p0, and not the share in the sample?",
                        "The test asks what would happen if H0 were true, so it takes everything from H0.",
                        "The test pretends that H0 is true", "The share in the sample is unknown", "p0 is always larger", "p0 comes from the sample")),

                S("Testing a mean",
                    new[] { "The t statistic", "Two groups and pairs", "Significant is not important" },
                    "For a mean, t = (sample mean - claimed mean)/(s/sqrt(n)), with n - 1 degrees of freedom.\n" +
                    "Two groups: divide the difference of their means by its standard error. Pairs, such as before and after: take each difference first, then test the differences.\n" +
                    "Significant only means: hard to explain by chance. It doesn't mean large or important.",
                    "The claim is 500 g. 25 bags have the mean 496 g, and s = 10 g. So t = -4/(10/5) = -2, with 24 degrees of freedom.",
                    P(Q.Num("The claim is 50. A sample of 36 has the mean 53 and s = 9. What is t?", "2",
                            "The standard error is 9/6 = 1.5, and 3/1.5 = 2.")
                        .WithHint("First the standard error: 9/sqrt(36).")
                        .Verify(() => (53 - 50) / (9 / Math.Sqrt(36)))),
                    Q.Num("The claim is 12. A sample of 16 has the mean 10 and s = 4. What is t?", "-2",
                        "The standard error is 4/4 = 1, and (10 - 12)/1 = -2.")
                        .Verify(() => (10 - 12) / (4 / Math.Sqrt(16))),
                    Q.Num("20 people are weighed before and after a diet, and their 20 differences are tested. How many degrees of freedom are there?", "19",
                        "20 differences, minus 1.")
                        .Verify(() => 20 - 1.0),
                    Q.Num("The means of two groups differ by 6 points, with a standard error of 2.4. What is t?", "5/2",
                        "6/2.4 = 2.5.")
                        .Verify(() => 6 / 2.4),
                    Q.Choose("Ten people run once in old shoes and once in new ones. What do you test?",
                        "Each runner is compared with themselves, so only the shoes differ.",
                        "The ten differences", "Two separate groups of ten", "The proportion of new shoes", "The mean of all twenty runs"),
                    Q.Choose("With a million people, a diet that takes off 10 grams is \"significant\". What does that mean?",
                        "Huge samples find tiny effects. Always ask how large the effect is, too.",
                        "The effect is probably real, but tiny", "The effect is large", "Everybody loses weight", "The p-value is large")),

                S("Errors, power and chi-square",
                    new[] { "Type I and type II errors", "Power", "The chi-square statistic" },
                    "Type I error: a false alarm, you reject an H0 that is true. Its probability is alpha. Type II error: a miss, something real isn't found.\n" +
                    "Power is the chance to find an effect that is really there. Larger samples have more power.\n" +
                    "Chi-square compares counts with what you'd expect: add up (observed - expected)^2/expected.",
                    "60 rolls of a fair die should bring about 10 sixes. You get 16: that alone adds (16 - 10)^2/10 = 3.6 to chi-square.",
                    P(Q.Num("You test at the 5% level, and H0 is true. What is the probability of a false alarm?", "0.05",
                            "That is exactly what the level alpha means.")
                        .WithHint("Alpha is the probability of a type I error.")
                        .Verify(() => 5 / 100.0)),
                    Q.Num("A test misses a real effect with probability 0.2. What is its power?", "0.8",
                        "Power is the chance not to miss it: 1 - 0.2 = 0.8.")
                        .Verify(() => 1 - 0.2),
                    Q.Num("A coin shows 60 heads and 40 tails. Expected are 50 and 50. What is chi-square?", "4",
                        "10^2/50 + 10^2/50 = 2 + 2 = 4.")
                        .Verify(() => 100 / 50.0 + 100 / 50.0),
                    Q.Num("You do 100 tests at the 5% level, and H0 is true in all of them. How many false alarms do you expect?", "5",
                        "100 * 0.05 = 5. If you test enough things, something always looks real.")
                        .Verify(() => 100 * 0.05),
                    Q.Choose("A smoke alarm goes off because of a slice of toast. Which error is that?",
                        "There was no fire, and it said there was.",
                        "Type I, a false alarm", "Type II, a miss", "No error at all", "Bias"),
                    Q.Choose("How does a test get more power?",
                        "More data make a real effect stand out from the noise.",
                        "With a larger sample", "With a smaller sample", "With a smaller alpha", "With a smaller effect")),
            },
            examPool: new[]
            {
                Q.Num("H0: p = 0.5. Of 100 people 65 say yes. What is z?", "3",
                    "(0.65 - 0.5)/0.05 = 3.")
                    .Verify(() => (0.65 - 0.5) / Se(0.5, 100)),
                Q.Num("The claim is 200. A sample of 25 has the mean 206 and s = 15. What is t?", "2",
                    "The standard error is 15/5 = 3, and 6/3 = 2.")
                    .Verify(() => (206 - 200) / (15 / Math.Sqrt(25))),
                Q.Num("Expected are 20, 20 and 20, observed are 26, 20 and 14. What is chi-square?", "3.6",
                    "36/20 + 0 + 36/20 = 3.6.")
                    .Verify(() => 36 / 20.0 + 0 + 36 / 20.0),
                Q.Num("The area right of z = 1.5 is 0.067. What is the p-value of a test in both directions?", "0.134",
                    "2 * 0.067 = 0.134.")
                    .Verify(() => 2 * (1 - Below(1.5))),
                Q.Num("A test has the power 0.9. What is the probability that it misses the effect?", "0.1",
                    "1 - 0.9 = 0.1.")
                    .Verify(() => 1 - 0.9),
                Q.Num("H0: p = 0.2. Of 400 people 96 say yes. What is z?", "2",
                    "The share is 0.24, and the standard error is 0.4/20 = 0.02. So z = 0.04/0.02 = 2.")
                    .Verify(() => (96 / 400.0 - 0.2) / Se(0.2, 400)),
            });
    }
}
