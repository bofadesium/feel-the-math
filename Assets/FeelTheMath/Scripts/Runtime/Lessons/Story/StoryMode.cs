using System;
using System.Collections.Generic;
using System.Linq;
using FeelTheMath.Core;
using FeelTheMath.Learning.Story;

namespace FeelTheMath.Lessons.Story
{
    /// <summary>
    /// Story mode's progress and exams, and the ways between its pages: the map, a course, the desk of a topic, and from
    /// there to the lessons, the three exams and the doodle board.
    /// </summary>
    public static class StoryMode
    {
        private static StoryProgress _progress;

        /// <summary>Kept on the device, apart from the progress in the free courses. The tests bring their own.</summary>
        public static StoryProgress Progress
        {
            get => _progress ??= new StoryProgress(new PlayerPrefsProgressStore()) { UnlockAll = App != null && App.EveryUnitOpen };
            set => _progress = value;
        }

        /// <summary>Remembers what was asked while the app runs, so that a new try brings new questions.</summary>
        public static StoryExams Exams { get; set; } = new StoryExams();

        /// <summary>A course that has just been finished: the model on the map shows its part with a jump.</summary>
        internal static StoryCourse JustRepaired;

        private static FeelTheMathApp App => FeelTheMathApp.Instance;

        // ---------------------------------------------------------------- the ways

        public static void ShowMap() => App.StartModule(new StoryModule());

        public static void Show(StoryCourse course)
        {
            Progress.Latest = course;
            App.StartModule(new StoryPages($"story.{course.Id}", "Story mode", ShowMap, new CourseStep(course)));
        }

        public static void Show(StoryTopic topic)
        {
            Progress.Latest = topic.Course;
            App.StartModule(new StoryPages($"story.{topic.Key}", topic.Course.Title, () => Show(topic.Course), new TopicDeskStep(topic)));
        }

        /// <param name="page">Which of the lesson's pages to open; see <see cref="StudyPlan"/>.</param>
        public static void Study(StoryTopic topic, int page = 0) =>
            App.StartModule(new StoryPages($"story.{topic.Key}.study", topic.Title, () => Show(topic), new StudyPlan(topic).Pages), page);

        /// <summary>The lesson with the tutor.</summary>
        public static void Learn(StoryTopic topic, string news = null, int raised = -1) =>
            App.StartModule(new StoryPages($"story.{topic.Key}.tutor", topic.Title, () => Show(topic), new TutorStep(topic, news, raised)));

        /// <summary>The learner explains a skill to the class, and then goes back to the tutor.</summary>
        public static void TeachSkill(StoryTopic topic, OralPrompt prompt) =>
            App.StartModule(new StoryPages($"story.{topic.Key}.teach", topic.Title, () => Learn(topic), new VerbalExamStep(topic, new[] { prompt }, exam => Taught(topic, exam))));

        private static void Taught(StoryTopic topic, OralExam exam)
        {
            var session = new TutorSession(topic, Progress, Exams);
            bool all = session.Taught(exam);
            var missing = exam.Answers.SelectMany(a => a.Prompt.Ideas.Where((_, i) => a.Marks[i] == OralMark.Missing)).Select(i => "- " + i.Idea);
            string skill = topic.Unit.Sections[session.Section].Title;
            Learn(topic, all ? $"Every idea came across. \"{skill}\" is at 5: you could teach it.\n\n+{session.Credits} credits"
                             : $"Some of it was missing:\n\n{string.Join("\n", missing)}\n\nAnswer another question about \"{skill}\", and then explain it once more.",
                  all ? session.Section : -1);
        }

        public static void Take(StoryTopic topic, StoryExam exam) =>
            App.StartModule(new StoryPages($"story.{topic.Key}.{exam}", topic.Title, () => Show(topic),
                                           exam == StoryExam.Oral ? (LessonStep)new VerbalExamStep(topic) : new WrittenExamStep(topic, exam)));

        /// <param name="back">Where the learner goes when they have had enough of it.</param>
        public static void Doodle(Action back) => App.StartModule(new StoryPages("story.doodle", "Story mode", back, new DoodleStep(back)));

        // ---------------------------------------------------------------- words they share

        public static string NameOf(StoryExam exam) => exam == StoryExam.Choice ? "Multiple choice" : exam == StoryExam.Short ? "Short answers" : "Verbal exam";

        public static string Count(int n, string one, string many) => n == 1 ? $"1 {one}" : $"{n} {many}";

        /// <summary>The line under the board: the clock and the credits.</summary>
        public static string Status => $"{ClockText}     ·     {Progress.Credits} credits";

        private static string ClockText => Progress.Clock.BreakDue ? "Time for a doodle break" : $"Study time left {StudyClock.Text(Progress.Clock.StudyLeft)}";
    }

    /// <summary>Pages of story mode, and where Back and Finish lead from them.</summary>
    internal sealed class StoryPages : ILessonModule, ILeadsBack
    {
        private readonly LessonStep[] _pages;
        private readonly Action _back;

        public StoryPages(string id, string title, Action back, params LessonStep[] pages) { Id = id; Title = title; _back = back; _pages = pages; }

        public string Id { get; }
        public string Title { get; }
        public string Subject => "Story mode";
        public string Summary => "";
        public int Order => 0;
        public IReadOnlyList<LessonStep> CreateSteps() => _pages;
        public void Leave() => _back();
    }

    /// <summary>The way in, from the menu: the map with the nine courses.</summary>
    [LessonModule]
    public sealed class StoryModule : ILessonModule
    {
        public string Id => "story";
        public string Title => "Story mode";
        public string Subject => "Story mode";
        public string Summary => StoryMode.Progress.Latest == null ? "Bring a dark observatory back to life. Nine courses: easy, medium and hard."
                                                                   : $"The Dark Observatory. Go on with {StoryMode.Progress.Latest.Title}.";
        /// <summary>The first tile on the menu.</summary>
        public int Order => -10;
        public IReadOnlyList<LessonStep> CreateSteps() => new LessonStep[] { new MapStep() };
    }
}
