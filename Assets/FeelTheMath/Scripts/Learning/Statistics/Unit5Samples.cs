using System;
using static FeelTheMath.Learning.CourseParts;

namespace FeelTheMath.Learning.Statistics
{
    public static partial class StatisticsCourse
    {
        private static Unit Unit5() => new Unit(5, "Sampling and confidence intervals", "Samples and estimates",
            "Ask a few to learn about all: which samples can be trusted, how far off they are, and how to say how sure you are.",
            quizAfter: new[] { 1, 3 },
            sections: new[]
            {
                S("Good and bad samples",
                    new[] { "Population and sample", "Random samples", "Bias" },
                    "The population is everyone you want to know about, and a sample is the part you ask. A number about the population is a parameter; a number from the sample is a statistic.\n" +
                    "In a simple random sample, chance decides who is asked, and everybody has the same chance.\n" +
                    "Bias is an error that always goes the same way. A larger sample doesn't cure it.",
                    "A website asks its visitors whether they use the internet. Even a million answers are worthless: people who don't use it were never asked.",
                    P(Q.Num("A school has 800 students. You ask 40 at random, and 10 of them ride a bike. How many bike riders do you estimate in the whole school?", "200",
                            "10/40 = 1/4, and 1/4 of 800 is 200.")
                        .WithHint("What share of your sample rides a bike? Take the same share of the school.")
                        .Verify(() => 10 / 40.0 * 800)),
                    Q.Num("You number 500 people and pick 25 at random. What is each person's chance to be picked, as a decimal?", "0.05",
                        "25/500 = 0.05.")
                        .Verify(() => 25 / 500.0),
                    Q.Num("60% of a town are women. A stratified sample of 50 people keeps that share. How many of them are women?", "30",
                        "0.6 * 50 = 30.")
                        .Verify(() => 0.6 * 50),
                    Q.Num("30 of 120 people in a random sample say yes. What is the sample proportion, as a decimal?", "0.25",
                        "30/120 = 0.25.")
                        .Verify(() => 30 / 120.0),
                    Q.Choose("You ask people in a gym, to find out how much sport the whole town does. What is wrong with that?",
                        "The place you ask at already picks people who do sport.",
                        "People in a gym do more sport than others", "You ask too many people", "Sport can't be measured", "Nothing, they come at random"),
                    Q.Choose("A survey is biased. What does a sample that is ten times larger do?",
                        "Bias comes from whom you ask, not from how many.",
                        "It gives the same wrong answer, only more precisely", "It removes the bias", "It makes the bias ten times smaller", "It makes the sample random")),

                S("From sample to sample",
                    new[] { "Sampling distribution", "Standard error", "The square root of n" },
                    "Draw another sample, and you get another mean. All the means you could get form the sampling distribution.\n" +
                    "Its center is the true mean. Its spread is the standard error: sd/sqrt(n) for a mean, sqrt(p(1 - p)/n) for a proportion.\n" +
                    "Larger samples have means that lie closer together. Four times the sample gives half the error.",
                    "Weights have a standard deviation of 12 kg. The mean of 36 people has the standard error 12/sqrt(36) = 2 kg.",
                    P(Q.Num("The standard deviation is 20 and n = 100. What is the standard error of the mean?", "2",
                            "20/sqrt(100) = 20/10 = 2.")
                        .WithHint("Divide the standard deviation by the root of n.")
                        .Verify(() => 20 / Math.Sqrt(100))),
                    Q.Num("p = 0.5 and n = 100. What is the standard error of the sample proportion?", "0.05",
                        "sqrt(0.5 * 0.5/100) = 0.5/10 = 0.05.")
                        .Verify(() => Se(0.5, 100)),
                    Q.Num("With n = 50 the standard error of a mean is 6. What is it with n = 200?", "3",
                        "Four times the sample, half the error.")
                        .Verify(() => 6 * Math.Sqrt(50 / 200.0)),
                    Q.Num("p = 0.2 and n = 400. What is the standard error of the sample proportion, in percentage points?", "2",
                        "sqrt(0.2 * 0.8/400) = 0.4/20 = 0.02, which is 2 percentage points.")
                        .Verify(() => Se(0.2, 400) * 100),
                    Q.Choose("What does the standard error measure?",
                        "It is the standard deviation of all the results you could have got.",
                        "How much the result changes from sample to sample", "How many mistakes were made", "How different the people are from each other", "How biased the sample is"),
                    Q.Choose("You want half the standard error. How much larger must the sample be?",
                        "The error shrinks with the root of n, and the root of 4 is 2.",
                        "Four times as large", "Twice as large", "Half as large", "Ten times as large")),

                S("The central limit theorem",
                    new[] { "Means become normal", "How large is large", "Why the bell is everywhere" },
                    "Whatever shape a population has, the means of large samples form a normal curve. That is the central limit theorem.\n" +
                    "Rules of thumb: at least 30 values for a mean, and at least 10 successes and 10 failures for a proportion.\n" +
                    "That's why the bell curve is everywhere: many things are the sum of many small chances.",
                    "One die has a flat histogram: all six numbers are equally likely. The mean of 40 dice is nearly always close to 3.5, and its histogram is a bell.",
                    P(Q.Num("A population has the mean 80. Around which number do the means of large random samples pile up?", "80",
                            "The sampling distribution is centered at the true mean.")
                        .WithHint("Some samples come out too high, some too low. What is in the middle?")
                        .Verify(() => 80)),
                    Q.Num("A population has the standard deviation 14. About 95% of the means of samples of 49 lie within how much of the true mean? Use 2 standard errors.", "4",
                        "The standard error is 14/7 = 2, and twice that is 4.")
                        .Verify(() => 2 * 14 / Math.Sqrt(49)),
                    Q.Num("Waiting times have the mean 10 and the standard deviation 10 minutes. A sample of 100 has the mean 12. How many standard errors is that above 10?", "2",
                        "The standard error is 10/10 = 1, so 12 is 2 standard errors above.")
                        .Verify(() => (12 - 10) / (10 / Math.Sqrt(100))),
                    Q.Num("p = 0.1. How large must a sample be so that you expect 10 successes?", "100",
                        "np = 10 gives n = 10/0.1 = 100.")
                        .Verify(() => 10 / 0.1),
                    Q.Choose("A population is strongly skewed. Which shape do the means of samples of 50 have?",
                        "The central limit theorem doesn't ask for a normal population.",
                        "Nearly a normal curve", "The same skewed shape", "A flat shape", "Two peaks"),
                    Q.Choose("What is the central limit theorem about?",
                        "A single large sample keeps the shape of the population. The means of many samples form the bell.",
                        "The means of many samples", "The single values in one sample", "The middle of a histogram", "The largest value in a sample")),

                S("Confidence intervals",
                    new[] { "Margin of error", "What 95% confident means", "Confidence and width" },
                    "An estimate alone doesn't say how sure you are. A confidence interval is estimate plus or minus margin of error, and the margin is z times the standard error.\n" +
                    "z = 1.96 for 95%, 1.645 for 90%, 2.576 for 99%.\n" +
                    "95% confident means: do this again and again, and about 95% of the intervals catch the true value.",
                    "Of 400 people 50% say yes. The standard error is sqrt(0.5 * 0.5/400) = 0.025. The 95% interval is 0.5 plus or minus 0.049: about 45% to 55%.",
                    P(Q.Num("An estimate is 64, and the margin of error is 3. What is the upper end of the interval?", "67",
                            "Estimate plus margin: 64 + 3 = 67.")
                        .WithHint("The interval goes from estimate minus margin to estimate plus margin.")
                        .Verify(() => 64 + 3.0)),
                    Q.Num("A 95% confidence interval goes from 20 to 28. What is the margin of error?", "4",
                        "The interval is 8 wide, and the margin is half of that.")
                        .Verify(() => (28 - 20) / 2.0),
                    Q.Num("The standard error is 5. What is the margin of error for 95%? Use z = 1.96.", "9.8",
                        "1.96 * 5 = 9.8.")
                        .Verify(() => 1.96 * 5),
                    Q.Num("A confidence interval goes from 0.32 to 0.40. What is the estimate it was built around?", "0.36",
                        "The estimate is in the middle.")
                        .Verify(() => (0.32 + 0.40) / 2),
                    Q.Choose("What does \"95% confident\" mean?",
                        "The true value is fixed. What changes from sample to sample is the interval.",
                        "About 95% of the intervals made this way catch the true value", "95% of the people are inside the interval", "The estimate is 95% of the true value", "The true value moves in 5% of all cases"),
                    Q.Choose("You want to be more confident, with the same sample. What happens to the interval?",
                        "To catch the true value more often, you need a wider net.",
                        "It gets wider", "It gets narrower", "It stays the same", "It moves up")),

                S("Means, and how many to ask",
                    new[] { "t instead of z", "Degrees of freedom", "Planning a sample" },
                    "For a mean, the standard deviation is usually unknown. Take the sample's own, and use t instead of z: a little larger, to pay for that. It depends on the degrees of freedom, n - 1.\n" +
                    "To plan a sample, solve the margin for n: n = (z * sd/margin)^2. For a proportion: n = z^2 * p(1 - p)/margin^2. Always round up.",
                    "How many people for a margin of 3% at 95%? With p = 0.5: 1.96^2 * 0.25/0.03^2 = 1067.1, so ask 1068 people.",
                    P(Q.Num("A sample has 16 values. How many degrees of freedom has its mean?", "15",
                            "n - 1 = 15.")
                        .WithHint("One less than the number of values.")
                        .Verify(() => 16 - 1.0)),
                    Q.Num("A sample of 25 has the standard deviation 15, and t = 2.064. What is the margin of error of its mean?", "6.192",
                        "The standard error is 15/5 = 3, and 2.064 * 3 = 6.192.")
                        .Verify(() => 2.064 * 15 / Math.Sqrt(25)),
                    Q.Num("The standard deviation is 10, and the margin should be 2. How many values do you need for 95%? Use z = 1.96 and round up.", "97",
                        "(1.96 * 10/2)^2 = 96.04, so 97.")
                        .Verify(() => Math.Ceiling(Math.Pow(1.96 * 10 / 2, 2))),
                    Q.Num("The margin of error is 4 with n = 100. What is it with n = 400?", "2",
                        "Four times the sample, half the margin.")
                        .Verify(() => 4 * Math.Sqrt(100 / 400.0)),
                    Q.Choose("Why do we use t instead of z for a mean?",
                        "The sample's standard deviation is itself only an estimate, and t allows for that.",
                        "The true standard deviation is unknown", "The sample is biased", "The mean is unknown", "t gives a narrower interval"),
                    Q.Choose("What happens to t when the sample gets very large?",
                        "A large sample knows the standard deviation well, so there is nothing left to pay for.",
                        "It comes close to z", "It grows without end", "It goes to 0", "It becomes negative")),
            },
            examPool: new[]
            {
                Q.Num("The standard deviation is 30 and n = 36. What is the standard error of the mean?", "5",
                    "30/6 = 5.")
                    .Verify(() => 30 / Math.Sqrt(36)),
                Q.Num("The standard error is 3 percentage points. What is the margin of error for 95%, in percentage points? Use z = 1.96.", "5.88",
                    "1.96 * 3 = 5.88.")
                    .Verify(() => 1.96 * 3),
                Q.Num("A confidence interval goes from 41 to 53. What is the estimate it was built around?", "47",
                    "(41 + 53)/2 = 47.")
                    .Verify(() => (41 + 53) / 2.0),
                Q.Num("p = 0.36 and n = 900. What is the standard error of the sample proportion, in percentage points?", "1.6",
                    "sqrt(0.36 * 0.64/900) = 0.48/30 = 0.016.")
                    .Verify(() => Se(0.36, 900) * 100),
                Q.Num("18 of 60 people in a random sample are left-handed. How many do you estimate among 1000 people?", "300",
                    "18/60 = 0.3, and 0.3 * 1000 = 300.")
                    .Verify(() => 18 / 60.0 * 1000),
                Q.Num("The margin of error is 6 with n = 50. What is it with n = 450?", "2",
                    "Nine times the sample, a third of the margin.")
                    .Verify(() => 6 * Math.Sqrt(50 / 450.0)),
            });
    }
}
