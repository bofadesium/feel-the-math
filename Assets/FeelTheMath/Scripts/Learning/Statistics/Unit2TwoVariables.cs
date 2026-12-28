using System;
using static FeelTheMath.Learning.CourseParts;

namespace FeelTheMath.Learning.Statistics
{
    public static partial class StatisticsCourse
    {
        private static Unit Unit2() => new Unit(2, "Two variables", "Two variables",
            "Do two things go together, how strongly, and does one cause the other? Lines through clouds of dots, and the traps on the way.",
            quizAfter: new[] { 1, 3 },
            sections: new[]
            {
                S("Scatterplots and correlation",
                    new[] { "Reading a scatterplot", "The correlation r", "What r can't see" },
                    "A scatterplot draws one dot for each case: one variable runs across, the other up.\n" +
                    "The correlation r says how close the dots are to a line. r = 1 is a perfect line going up, r = -1 a perfect line going down, and r = 0 means no linear trend.\n" +
                    "r has no units, it doesn't care which variable is which, and it sees only lines, not curves.",
                    "Ice cream sales and temperature may have r = 0.9: a strong trend upward. The age of a car and its price may have r = -0.8: a strong trend downward.",
                    P(Q.Num("All dots lie exactly on a falling line. What is the correlation r?", "-1",
                            "A perfect line going down has r = -1, whatever its slope is.")
                        .WithHint("r is between -1 and 1. The sign says up or down.")
                        .Verify(() => -1)),
                    Q.Num("All dots lie exactly on the line y = 0.5x + 3. What is the correlation r?", "1",
                        "A perfect line going up has r = 1. The slope 0.5 is something else.")
                        .Verify(() => 1),
                    Q.Num("Height and weight have the correlation 0.7. Someone swaps the two axes. What is the correlation now?", "0.7",
                        "r doesn't care which variable is which.")
                        .Verify(() => 0.7),
                    Q.Num("Lengths in cm and weights have the correlation -0.4. The lengths are changed to inches. What is the correlation now?", "-0.4",
                        "r has no units, so other units don't change it.")
                        .Verify(() => -0.4),
                    Q.Choose("Which correlation shows the strongest linear trend?",
                        "The strength is the distance from 0. The sign only says up or down.",
                        "-0.9", "0.7", "0.2", "0"),
                    Q.Choose("The dots lie on a perfect U: y = x^2 for x from -5 to 5. What is r?",
                        "r sees only straight lines, and the falling half cancels the rising half.",
                        "0", "1", "-1", "2")),

                S("The least-squares line",
                    new[] { "Predicting", "Slope from r", "Through the means" },
                    "The least-squares line y = a + bx is the line with the smallest sum of squared vertical distances to the dots.\n" +
                    "The slope b says how much the predicted y changes when x grows by 1. It is b = r * (sd of y)/(sd of x).\n" +
                    "The line always goes through the point made of the two means.",
                    "Hours of study x and grade y give y = 52 + 4x. Each hour more predicts 4 points more, and 5 hours predict 72.",
                    P(Q.Num("The line is y = 12 + 3x. What does it predict for x = 6?", "30",
                            "12 + 3 * 6 = 30.")
                        .WithHint("Put 6 in for x.")
                        .Verify(() => 12 + 3 * 6.0)),
                    Q.Num("r = 0.8, the standard deviation of x is 2, and that of y is 5. What is the slope of the least-squares line?", "2",
                        "b = 0.8 * 5/2 = 2.")
                        .Verify(() => 0.8 * 5 / 2),
                    Q.Num("The mean of x is 10, the mean of y is 45, and the slope is 3. What is a in y = a + 3x?", "15",
                        "The line goes through the means: 45 = a + 30.")
                        .Verify(() => 45 - 3 * 10.0),
                    Q.Num("The air temperature is y = 20 - 6.5x degrees at a height of x km. What does the line predict at 2 km?", "7",
                        "20 - 13 = 7.")
                        .Verify(() => 20 - 6.5 * 2),
                    Q.Choose("y = 8 + 1.5x predicts a taxi fare y in dollars from the distance x in km. What does the 1.5 mean?",
                        "The slope is the change in y for one more x.",
                        "Each km more adds 1.5 dollars", "The ride starts at 1.5 dollars", "The ride is 1.5 km long", "The fare is wrong by 1.5 dollars"),
                    Q.Choose("What does the least-squares line make as small as possible?",
                        "That is what the name says: the squares of the vertical distances, added up.",
                        "The sum of the squared vertical distances to the dots", "Its own slope", "The number of dots", "The distance between the two means")),

                S("Residuals",
                    new[] { "Actual minus predicted", "Patterns in residuals", "r squared" },
                    "A residual is actual minus predicted. It is positive when the dot is above the line.\n" +
                    "A good line leaves residuals without a pattern. If they curve, a line is the wrong shape.\n" +
                    "r^2 says which share of the variation in y the line accounts for: r = 0.9 gives 81%.",
                    "The line predicts 72 for 5 hours of study. Somebody got 78. The residual is 78 - 72 = 6: they did 6 points better than predicted.",
                    P(Q.Num("The line predicts 40, and the actual value is 37. What is the residual?", "-3",
                            "Actual minus predicted: 37 - 40 = -3.")
                        .WithHint("Actual minus predicted. The dot is below the line.")
                        .Verify(() => 37 - 40.0)),
                    Q.Num("The line is y = 5 + 2x. What is the residual of the dot (4, 16)?", "3",
                        "The line predicts 13, and 16 - 13 = 3.")
                        .Verify(() => 16 - (5 + 2 * 4.0)),
                    Q.Num("r = -0.6. What is r^2?", "0.36",
                        "(-0.6)^2 = 0.36, so the line accounts for 36% of the variation.")
                        .Verify(() => 0.6 * 0.6),
                    Q.Num("A rising line accounts for 49% of the variation in y. What is r?", "0.7",
                        "r^2 = 0.49, and the line rises, so r = 0.7.")
                        .Verify(() => Math.Sqrt(0.49)),
                    Q.Choose("The residuals of a line form a clear U. What does that tell you?",
                        "A pattern in the residuals is something that the line missed.",
                        "A curve would fit better than a line", "The line fits perfectly", "r is 1", "There are too few dots"),
                    Q.Choose("A residual is positive. Where is the dot?",
                        "Actual is more than predicted, so the dot is higher than the line.",
                        "Above the line", "Below the line", "On the line", "At the mean")),

                S("Cause or coincidence",
                    new[] { "Correlation is not causation", "Lurking variables", "Experiments" },
                    "Two things can go together without one causing the other. Often a third thing drives both: a lurking variable.\n" +
                    "An observational study only watches. An experiment decides at random who gets the treatment, so that everything else evens out.\n" +
                    "To show that something is a cause, you need a randomized experiment.",
                    "Ice cream sales and drownings rise together. Ice cream doesn't drown anyone: hot weather drives both.",
                    P(Q.Choose("Towns with more storks have more babies. What is the most likely reason?",
                            "Large towns have more roofs for storks and more people for babies.",
                            "A third thing, such as the size of the town, drives both", "Storks bring babies", "Babies attract storks", "Nobody counted the storks")
                        .WithHint("What do large towns have more of?")),
                    Q.Num("60 people test a new medicine. Half of them, picked at random, get a placebo. How many get the medicine?", "30",
                        "The other half: 60/2 = 30.")
                        .Verify(() => 60 / 2.0),
                    Q.Num("The treated group improves by 14 points on average, the group without treatment by 9. How many points does the treatment seem to add?", "5",
                        "What both groups gain isn't due to the treatment: 14 - 9 = 5.")
                        .Verify(() => 14 - 9.0),
                    Q.Num("24 men and 36 women join an experiment. In each of the two groups, half get the treatment. How many women get it?", "18",
                        "Half of 36. Splitting each group on its own keeps men and women even.")
                        .Verify(() => 36 / 2.0),
                    Q.Choose("What can show that one thing causes another?",
                        "Only when chance decides who gets the treatment is everything else even.",
                        "A randomized experiment", "A correlation close to 1", "A very large survey", "A scatterplot without outliers"),
                    Q.Choose("Why does an experiment assign people to its groups at random?",
                        "Then age, health, habits and everything else spread evenly over the groups.",
                        "So that the groups are alike in everything else", "So that it goes faster", "So that everybody gets the treatment", "So that nobody drops out")),

                S("Two-way tables",
                    new[] { "Counts in a table", "Conditional shares", "Are they related?" },
                    "For two categories, count how often each pair occurs, in rows and columns.\n" +
                    "A conditional share looks at one row only, or one column only: of those who do this, how many do that?\n" +
                    "If the shares are the same in every row, the two categories have nothing to do with each other.",
                    "Of 80 cloudy days 60 had rain: 75%. Of 120 clear days 12 had rain: 10%. The shares differ a lot, so clouds and rain go together.",
                    P(Q.Num("40 of the 50 students who studied passed. What share of them passed, as a decimal?", "0.8",
                            "40/50 = 0.8.")
                        .WithHint("Only look at those who studied. How many of them passed?")
                        .Verify(() => 40 / 50.0)),
                    Q.Num("30 cats and 50 dogs like a new food, 20 cats and 50 dogs don't. What share of the cats likes it, as a decimal?", "0.6",
                        "Only the cats count: 30 of 50 is 0.6.")
                        .Verify(() => 30 / (30 + 20.0)),
                    Q.Num("Of 200 people 90 own a bike, and 36 of those also own a car. What share of the bike owners owns a car, as a decimal?", "0.4",
                        "Among the bike owners: 36/90 = 0.4.")
                        .Verify(() => 36 / 90.0),
                    Q.Num("Of 100 people 45 drink tea and 60 are adults. If tea had nothing to do with age, how many adults would drink tea?", "27",
                        "45% of the 60 adults: 0.45 * 60 = 27.")
                        .Verify(() => 45 * 60 / 100.0),
                    Q.Choose("Of those who exercise, 20% are often ill. Of those who don't, 20% are, too. What does this table say?",
                        "The shares are the same, so knowing one tells you nothing about the other.",
                        "Exercise and illness are not related here", "Exercise makes people ill", "Exercise keeps people healthy", "20% of all people exercise"),
                    Q.Choose("\"Of all dog owners, 70% walk every day.\" Which group is the 70% a part of?",
                        "The words after \"of\" name the whole.",
                        "Dog owners", "All people", "People who walk every day", "Dogs")),
            },
            examPool: new[]
            {
                Q.Num("r = 0.5, the standard deviation of x is 4, and that of y is 12. What is the slope of the least-squares line?", "3/2",
                    "b = 0.5 * 12/4 = 1.5.")
                    .Verify(() => 0.5 * 12 / 4),
                Q.Num("The line is y = 100 - 4x. What is the residual of the dot (10, 55)?", "-5",
                    "The line predicts 60, and 55 - 60 = -5.")
                    .Verify(() => 55 - (100 - 4 * 10.0)),
                Q.Num("r = 0.9. What percentage of the variation in y does the line account for?", "81",
                    "r^2 = 0.81.")
                    .Verify(() => 0.9 * 0.9 * 100),
                Q.Num("The least-squares line is y = 7 + 0.5x, and the mean of x is 20. What is the mean of y?", "17",
                    "The line goes through the means: 7 + 10 = 17.")
                    .Verify(() => 7 + 0.5 * 20),
                Q.Num("Of 150 nights 60 were windy, and 45 of the windy nights were clear. What share of the windy nights was clear, as a decimal?", "0.75",
                    "Among the windy nights: 45/60 = 0.75.")
                    .Verify(() => 45 / 60.0),
                Q.Num("y = 2 + 0.8x predicts y from x. By how much does the prediction grow when x grows by 10?", "8",
                    "The slope times 10: 0.8 * 10 = 8.")
                    .Verify(() => 0.8 * 10),
            });
    }
}
