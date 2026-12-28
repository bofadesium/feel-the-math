namespace FeelTheMath.Learning
{
    /// <summary>Short names for the parts of a course, so that a unit's file reads like its table of contents.</summary>
    internal static class CourseParts
    {
        /// <summary>A section: its idea, a worked example, practice with a hint, and the questions that quizzes and exams draw from.</summary>
        public static Section S(string title, string[] skills, string idea, string example, Question[] practice, params Question[] pool) =>
            new Section(title, skills, idea, example, practice, pool);

        public static Question[] P(params Question[] practice) => practice;
    }
}
