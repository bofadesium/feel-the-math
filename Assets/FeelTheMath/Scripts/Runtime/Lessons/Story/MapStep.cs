using System.Linq;
using FeelTheMath.Core;
using FeelTheMath.Learning.Story;
using UnityEngine;

namespace FeelTheMath.Lessons.Story
{
    /// <summary>The map of the story: three difficulties with three courses each. Every course repairs a part of the observatory.</summary>
    public sealed class MapStep : LessonStep
    {
        private ObservatoryModel _model;
        private bool _sure;

        public override string Title => StoryBook.Title;
        public override string Instructions => StoryMode.Progress.IsStoryDone ? StoryBook.Ending
            : StoryBook.Opening + "\n\nEach course repairs one part. Every topic ends with three exams: multiple choice, short answers, and one where you explain it out loud. " +
              "Right answers earn credits, and credits buy hints.\n\nThe model below the board shows what works again.";
        public override string Hint => "Next opens the green course.";
        public override string Readout
        {
            get
            {
                int parts = StoryBook.Courses.Count(StoryMode.Progress.IsDone);
                return $"{parts} of {StoryBook.Courses.Count()} parts repaired     ·     {StoryMode.Progress.Credits} credits";
            }
        }

        /// <summary>The course the learner opened last, or else the first one that isn't done yet.</summary>
        private static StoryCourse Suggested
        {
            get
            {
                var p = StoryMode.Progress;
                if (p.Latest != null && !p.IsDone(p.Latest)) return p.Latest;
                return StoryBook.Courses.FirstOrDefault(c => !p.IsDone(c) && p.IsOpen(c.Level)) ?? StoryBook.Courses.First();
            }
        }

        public override bool OnNextPressed()
        {
            StoryMode.Show(Suggested);
            return true;
        }

        public override void Enter(LessonContext ctx)
        {
            _sure = false;
            _model = ObservatoryModel.Build(ctx);
            ctx.Panel.Next.Label = "Go on >";
            ctx.Panel.Show(Title, Instructions, "Story mode");
            var p = StoryMode.Progress;
            var c = ctx.Board.Content;
            var suggested = Suggested;
            const float width = 0.7f, pitch = 0.75f, left = -1.1f;
            for (int l = 0; l < StoryBook.Levels.Count; l++)
            {
                var level = StoryBook.Levels[l];
                float x = left + l * pitch, y = 0.375f;
                Draw.Text(c, level.Name, new Vector3(x, 0.6f, -0.01f), 0.05f, Palette.Highlight, TextAnchor.MiddleLeft);
                Draw.Text(c, $"Every exam needs {level.Grade}%", new Vector3(x, 0.535f, -0.01f), 0.027f, Palette.Text, TextAnchor.MiddleLeft);
                Draw.Text(c, $"{level.Passes} passes for each topic", new Vector3(x, 0.49f, -0.01f), 0.027f, Palette.Muted, TextAnchor.MiddleLeft);
                foreach (var course in level.Courses)
                {
                    var button = WorldButton.Create(c, course.Title, new Vector3(x + width / 2, y, -0.02f), new Vector2(width, 0.115f), ctx.Palette, () => StoryMode.Show(course), 0.035f);
                    button.Interactable = p.IsOpen(level);
                    button.Ready = course == suggested && button.Interactable;
                    int done = p.PassedTopics(course);
                    bool repaired = done == course.TopicCount;
                    string part = char.ToUpperInvariant(course.Part[0]) + course.Part.Substring(1);
                    Draw.Text(c, part + (repaired ? ": repaired" : ""), new Vector3(x, y - 0.086f, -0.01f), 0.026f, repaired ? Palette.Area : Palette.Text, TextAnchor.MiddleLeft);
                    Draw.Text(c, $"{done} of {course.TopicCount} topics", new Vector3(x + width, y - 0.086f, -0.01f), 0.026f, repaired ? Palette.Area : Palette.Muted, TextAnchor.MiddleRight);
                    Bar(c, x, y - 0.122f, width, (float)done / course.TopicCount);
                    y -= 0.262f;
                }
            }

            Draw.Text(c, $"A right answer earns {StoryRules.CreditsPerAnswer} credits. A hint costs {StoryRules.HintPrice}.", new Vector3(left, -0.44f, -0.01f), 0.028f, Palette.Text, TextAnchor.MiddleLeft);
            Draw.Text(c, $"{StoryRules.StudyMinutes} minutes of studying, then {StoryRules.DoodleMinutes} minutes of doodling, and again.", new Vector3(left, -0.49f, -0.01f), 0.028f, Palette.Muted, TextAnchor.MiddleLeft);
            WorldButton.Create(c, "Doodle board", new Vector3(left + 0.25f, -0.59f, -0.02f), new Vector2(0.5f, 0.1f), ctx.Palette, () => StoryMode.Doodle(StoryMode.ShowMap), 0.03f);
            if (p.Latest == null) return;
            WorldButton over = null;
            over = WorldButton.Create(c, "Start the story over", new Vector3(left + 2 * pitch + width / 2, -0.59f, -0.02f), new Vector2(width, 0.08f), ctx.Palette, () =>
            {
                if (!_sure) { _sure = true; over.Label = "Sure? It clears everything. Press again"; return; }
                StoryMode.Progress.Reset();
                Debug.Log("[FeelTheMath] Story started over");
                StoryMode.ShowMap();
            }, 0.026f);
        }

        public override void Tick(LessonContext ctx, float dt) => _model.Tick(dt);

        /// <summary>How much of something is done, as a line that fills up.</summary>
        internal static void Bar(Transform parent, float x, float y, float width, float part)
        {
            Draw.Line(parent, Palette.Grid, 0.012f, new Vector3(x, y, -0.008f), new Vector3(x + width, y, -0.008f));
            if (part > 0) Draw.Line(parent, Palette.Area, 0.012f, new Vector3(x, y, -0.011f), new Vector3(x + width * Mathf.Min(1, part), y, -0.011f));
        }
    }
}
