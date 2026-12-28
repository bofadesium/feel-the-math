using System;
using static FeelTheMath.Learning.CourseParts;

namespace FeelTheMath.Learning.Statistics
{
    public static partial class StatisticsCourse
    {
        private static Unit Unit1() => new Unit(1, "Describing data", "Describing data",
            "What is typical, how much things vary, and which shape a pile of numbers has. Every claim in statistics starts with a good description.",
            quizAfter: new[] { 1, 3 },
            sections: new[]
            {
                S("Mean and median",
                    new[] { "Mean", "Median", "Outliers pull the mean" },
                    "The mean is the sum divided by how many there are: what everybody would get if all were shared out equally.\n" +
                    "The median is the one in the middle after sorting. With an even count, it is halfway between the two in the middle.\n" +
                    "One extreme number pulls the mean, but hardly moves the median.",
                    "3, 4, 4, 5, 84: the mean is 100/5 = 20, but the median is 4. One huge number pulled the mean away from everybody.",
                    P(Q.Num("Find the mean of 4, 8, 9 and 11.", "8",
                            "The sum is 32, and 32/4 = 8.")
                        .WithHint("Add them up, then divide by how many there are.")
                        .Verify(() => (4 + 8 + 9 + 11) / 4.0)),
                    Q.Num("Find the median of 7, 1, 12, 5 and 3.", "5",
                        "Sorted: 1, 3, 5, 7, 12. The one in the middle is 5.")
                        .Verify(() => 5),
                    Q.Num("Find the median of 2, 6, 10 and 20.", "8",
                        "Halfway between the two in the middle: (6 + 10)/2 = 8.")
                        .Verify(() => (6 + 10) / 2.0),
                    Q.Num("Five nights had a mean of 6 clear hours. How many clear hours were that in all?", "30",
                        "The mean times the count gives the sum: 6 * 5 = 30.")
                        .Verify(() => 6 * 5.0),
                    Q.Choose("Most houses in a street cost about 300000 dollars, and one costs 9 million. What describes a typical house better?",
                        "One extreme price pulls the mean far up. The median stays with the typical houses.",
                        "The median", "The mean", "The largest price", "The sum of all prices"),
                    Q.Choose("Every number in a list grows by 10. What happens to the mean?",
                        "Everybody moves up by 10, so the center does, too.",
                        "It grows by 10", "It stays the same", "It doubles", "It becomes 10")),

                S("Spread",
                    new[] { "Range", "Standard deviation", "Variance" },
                    "Two lists can have the same center and still look nothing alike. Spread says how far apart the numbers lie.\n" +
                    "The standard deviation is about the typical distance from the mean. Take each distance from the mean, square it, average the squares (that is the variance), and take the root.\n" +
                    "For a sample, divide by n - 1 instead of n.",
                    "A sample 2, 4, 6: the mean is 4, and the distances are -2, 0 and 2. Their squares are 4, 0 and 4. 8/(3 - 1) = 4, and the root is 2.",
                    P(Q.Num("What is the range of 12, 5, 21 and 9?", "16",
                            "Largest minus smallest: 21 - 5 = 16.")
                        .WithHint("The range is the distance from the smallest to the largest.")
                        .Verify(() => 21 - 5.0)),
                    Q.Num("A whole population is 2, 4, 4, 4, 5, 5, 7, 9. Its mean is 5. What is its standard deviation?", "2",
                        "The squared distances add up to 32. 32/8 = 4, and the root is 2.")
                        .Verify(() => Sd(false, 2, 4, 4, 4, 5, 5, 7, 9)),
                    Q.Num("A sample is 5, 8, 11. What is its standard deviation?", "3",
                        "The mean is 8, and the squares are 9, 0 and 9. 18/(3 - 1) = 9, and the root is 3.")
                        .Verify(() => Sd(true, 5, 8, 11)),
                    Q.Num("The variance of a list is 49. What is its standard deviation?", "7",
                        "The standard deviation is the root of the variance.")
                        .Verify(() => Math.Sqrt(49)),
                    Q.Choose("All numbers in a list are the same. What is the standard deviation?",
                        "Nobody is away from the mean, so the typical distance is 0.",
                        "0", "1", "That same number", "It has none"),
                    Q.Choose("Two machines fill bags with 500 g on average. Machine A has a standard deviation of 2 g, B of 15 g. What does that say?",
                        "A small standard deviation means that the bags are close to the mean.",
                        "A fills more evenly than B", "B fills more evenly than A", "A puts more into its bags", "Both fill equally evenly")),

                S("Shape",
                    new[] { "Histograms", "Skew", "Mean and median in skewed data" },
                    "A histogram sorts numbers into ranges and draws a bar for how many fall into each one. It shows the shape at a glance.\n" +
                    "A long tail to the right means skewed right: a few very large values. A long tail to the left means skewed left.\n" +
                    "The tail pulls the mean along. Skewed right, the mean is usually above the median.",
                    "Incomes: most people earn an ordinary wage, and a few earn millions. The tail runs to the right, so the mean income is above the median.",
                    P(Q.Num("A histogram has bars with the heights 3, 8, 6 and 3. How many numbers are in the data?", "20",
                            "Each bar counts the numbers in its range: 3 + 8 + 6 + 3 = 20.")
                        .WithHint("The height of a bar is a count. Add the counts.")
                        .Verify(() => 3 + 8 + 6 + 3.0)),
                    Q.Num("A histogram shows 50 nights. The bar for clear nights has the height 15. What fraction of the nights was clear?", "3/10",
                        "15 of 50 is 15/50 = 3/10.")
                        .Verify(() => 15 / 50.0),
                    Q.Num("Bars with the heights 2, 5, 9 and 4 stand for 0-10, 10-20, 20-30 and 30-40. How many numbers are above 20?", "13",
                        "The last two bars: 9 + 4 = 13.")
                        .Verify(() => 9 + 4.0),
                    Q.Num("In a histogram of 40 grades, the bar for grades under 60 has the height 6. What percentage of the grades is that?", "15",
                        "6/40 = 0.15, which is 15%.")
                        .Verify(() => 6 / 40.0 * 100),
                    Q.Choose("A histogram has a long tail to the right. What do you expect of the mean and the median?",
                        "The few large values pull the mean up, and the median doesn't care.",
                        "The mean is larger than the median", "The median is larger than the mean", "They are equal", "Both are 0"),
                    Q.Choose("What does the height of a bar in a histogram show?",
                        "The ranges are along the bottom, and the height counts.",
                        "How many numbers fall into its range", "How large the numbers are", "The mean of its range", "The order of the numbers")),

                S("Quartiles and box plots",
                    new[] { "Quartiles", "Interquartile range", "Outliers" },
                    "Quartiles cut the sorted data into four equal parts: a quarter lies below Q1, half below the median, three quarters below Q3.\n" +
                    "The interquartile range IQR = Q3 - Q1 is the width of the middle half. A box plot draws a box from Q1 to Q3, with a line at the median.\n" +
                    "Rule of thumb: more than 1.5 * IQR outside the box is an outlier.",
                    "1, 3, 5, 7, 9, 11, 13: the median is 7, Q1 = 3 and Q3 = 11. IQR = 8, so an outlier is below 3 - 12 = -9 or above 11 + 12 = 23.",
                    P(Q.Num("The box of a box plot goes from 20 to 32. What is the interquartile range?", "12",
                            "The box goes from Q1 to Q3, and its width is the IQR: 32 - 20 = 12.")
                        .WithHint("The box starts at Q1 and ends at Q3.")
                        .Verify(() => 32 - 20.0)),
                    Q.Num("Q1 = 10 and Q3 = 18. Above which number is a value an outlier? Use 1.5 * IQR.", "30",
                        "IQR = 8, and 18 + 1.5 * 8 = 30.")
                        .Verify(() => 18 + 1.5 * (18 - 10)),
                    Q.Num("Find Q1 of 2, 4, 6, 8, 10, 12, 14. Leave the median out of both halves.", "4",
                        "The median is 8. The lower half is 2, 4, 6, and its middle is 4.")
                        .Verify(() => 4),
                    Q.Num("Your score beats 120 of 160 scores. Which percentile is that?", "75",
                        "120/160 = 0.75, so 75% are below you.")
                        .Verify(() => 120 / 160.0 * 100),
                    Q.Choose("What share of the data lies inside the box of a box plot?",
                        "From Q1 to Q3: that is the middle half.",
                        "Half", "A quarter", "Three quarters", "All of it"),
                    Q.Choose("Why is the interquartile range often a better measure than the range?",
                        "The range is made of the two most extreme numbers, so a single outlier blows it up.",
                        "An outlier hardly changes it", "It is always below 1", "It uses the largest number", "It needs no sorting")),

                S("z-scores and the bell curve",
                    new[] { "z-scores", "The 68-95-99.7 rule", "Comparing different scales" },
                    "A z-score says how many standard deviations a value is from the mean: z = (x - mean)/sd. That way you can compare values from different scales.\n" +
                    "Many things follow the normal curve, a symmetric bell. About 68% lie within 1 standard deviation of the mean, 95% within 2, and 99.7% within 3.",
                    "Heights have a mean of 170 cm and a standard deviation of 8 cm. A height of 186 cm has z = 16/8 = 2, and only about 2.5% are taller.",
                    P(Q.Num("The mean is 50 and the standard deviation is 4. What is the z-score of 58?", "2",
                            "58 is 8 above the mean, and that is 2 standard deviations.")
                        .WithHint("How far is 58 from 50? How many fours is that?")
                        .Verify(() => (58 - 50) / 4.0)),
                    Q.Num("The mean is 100 and the standard deviation is 15. Which value has the z-score -2?", "70",
                        "Two standard deviations below the mean: 100 - 30 = 70.")
                        .Verify(() => 100 - 2 * 15.0),
                    Q.Num("Data follow a normal curve with mean 20 and standard deviation 3. About what percentage lies between 17 and 23?", "68",
                        "That is one standard deviation to each side.")
                        .Verify(() => 68),
                    Q.Num("Grades follow a normal curve with mean 500 and standard deviation 100. About what percentage is above 700?", "2.5",
                        "95% are within 2 standard deviations. Of the 5% outside, half are above.")
                        .Verify(() => (100 - 95) / 2.0),
                    Q.Choose("Ana has a z-score of 1.5 in math and 0.5 in art. What does that say?",
                        "Each z-score counts from the mean of its own test, so they can be compared.",
                        "Compared with the others, she did better in math", "Compared with the others, she did better in art",
                        "She got three times the points in math", "She was below the mean in both"),
                    Q.Choose("What does a z-score of 0 mean?",
                        "Zero standard deviations away from the mean is the mean itself.",
                        "The value is exactly the mean", "The value is 0", "The value is the smallest one", "The value is an outlier")),
            },
            examPool: new[]
            {
                Q.Num("Find the mean of 3, 5, 5, 7 and 10.", "6",
                    "The sum is 30, and 30/5 = 6.")
                    .Verify(() => (3 + 5 + 5 + 7 + 10) / 5.0),
                Q.Num("Find the median of 14, 3, 9, 8, 21 and 10.", "19/2",
                    "Sorted: 3, 8, 9, 10, 14, 21. Halfway between 9 and 10 is 9.5.")
                    .Verify(() => (9 + 10) / 2.0),
                Q.Num("The mean is 72 and the standard deviation is 6. What is the z-score of 63?", "-3/2",
                    "63 is 9 below the mean: -9/6 = -1.5.")
                    .Verify(() => (63 - 72) / 6.0),
                Q.Num("Q1 = 45 and Q3 = 61. Below which number is a value an outlier? Use 1.5 * IQR.", "21",
                    "IQR = 16, and 45 - 24 = 21.")
                    .Verify(() => 45 - 1.5 * (61 - 45)),
                Q.Num("A sample is 5, 5, 5, 9. What is its standard deviation?", "2",
                    "The mean is 6, and the squares are 1, 1, 1 and 9. 12/3 = 4, and the root is 2.")
                    .Verify(() => Sd(true, 5, 5, 5, 9)),
                Q.Num("Bags weigh 500 g on average, with a standard deviation of 5 g, on a normal curve. About what percentage weighs between 490 g and 510 g?", "95",
                    "That is two standard deviations to each side.")
                    .Verify(() => 95),
            });
    }
}
