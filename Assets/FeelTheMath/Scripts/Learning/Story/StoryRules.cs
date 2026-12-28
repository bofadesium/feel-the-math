namespace FeelTheMath.Learning.Story
{
    /// <summary>
    /// The numbers of story mode in one place. The grades and passes of the three difficulties are in
    /// <see cref="StoryBook"/>, next to their courses.
    /// </summary>
    public static class StoryRules
    {
        /// <summary>One round: so long at the books, then so long at the doodle board. Then the next round begins.</summary>
        public const int StudyMinutes = 50, DoodleMinutes = 10;

        /// <summary>For every right answer: in practice, in an exam, and for each idea that comes across in the verbal exam.</summary>
        public const int CreditsPerAnswer = 10;
        public const int HintPrice = 30;

        /// <summary>Questions in the multiple-choice exam and in the short-answer exam.</summary>
        public const int ExamQuestions = 10;
        /// <summary>Hints that one multiple-choice question can have: each crosses out a wrong answer, and two answers stay.</summary>
        public const int HintsPerChoice = 2;

        /// <summary>True: medium opens after easy, and hard after medium. False: all three are open from the start.</summary>
        public static readonly bool LevelsInOrder = false;
    }
}
