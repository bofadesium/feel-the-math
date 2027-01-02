using System.Linq;
using FeelTheMath.Core;
using FeelTheMath.Learning.Story;
using UnityEngine;

namespace FeelTheMath.Lessons.Story
{
    /// <summary>The desk of a topic: what is going on at the observatory, the lessons, the three exams, and the way to the doodle board.</summary>
    public sealed class TopicDeskStep : LessonStep
    {
        private static readonly StoryExam[] Exams = { StoryExam.Choice, StoryExam.Short, StoryExam.Oral };
        private readonly StoryTopic _topic;
        private readonly StudyPlan _plan;

        public TopicDeskStep(StoryTopic topic) { _topic = topic; _plan = new StudyPlan(topic); }

        public override string Title => $"Topic {_topic.Number}: {_topic.Title}";
        public override string Instructions =>
            "Study for as long as you like: there is no time limit. Take the exams whenever you feel ready, in any order.\n\n" +
            $"Each of the three needs {_topic.Level.Grade}%. When you have passed all three, " + (_topic.Next == null ? $"{_topic.Course.Part} is repaired." : "the next topic opens.") +
            $"\n\nA failed exam uses up a pass, and you can try again with other questions. If you fail without a pass left, the topic starts over with {_topic.Level.Passes} new ones. Your credits stay.";
        public override string Readout => StoryMode.Status;
        public override string Hint => "Next does what is green.";

        /// <summary>The first section the learner hasn't practised yet; the last one stands for the words of the topic. -1 when all are done.</summary>
        private int NextSection => Enumerable.Range(0, _plan.StartOf.Length).Where(i => !StoryMode.Progress.HasStudied(_topic, i)).DefaultIfEmpty(-1).First();
        private int NextExam => System.Array.FindIndex(Exams, e => !StoryMode.Progress.IsPassed(_topic, e));

        public override bool OnNextPressed()
        {
            if (StoryMode.Progress.Clock.BreakDue) StoryMode.Doodle(() => StoryMode.Show(_topic));
            else if (StoryMode.Progress.IsPassed(_topic)) { if (_topic.Next == null) StoryMode.ShowMap(); else StoryMode.Show(_topic.Next); }
            else if (NextSection >= 0) StoryMode.Study(_topic, _plan.StartOf[NextSection]);
            else StoryMode.Take(_topic, Exams[NextExam]);
            return true;
        }

        public override void Enter(LessonContext ctx)
        {
            var p = StoryMode.Progress;
            var c = ctx.Board.Content;
            bool passed = p.IsPassed(_topic), pause = p.Clock.BreakDue;
            ctx.Panel.Next.Label = passed ? "Next topic >" : "Go on >";
            if (passed && _topic.Next == null) ctx.Panel.Next.Label = "The map >";
            ctx.Panel.Show(Title, Instructions, $"Story mode  ·  {_topic.Course.Title}");
            const float left = -1.1f, right = 0.08f, top = 0.385f;
            Vector3 At(float x, float y) => new Vector3(x, y, -0.01f);

            var scene = Draw.Text(c, "", At(left, 0.645f), 0.034f, Palette.Text, TextAnchor.UpperLeft);
            Draw.Fit(scene, _topic.Talk.Scene, 2.2f, 0.034f, 0.028f, maxTall: 0.2f);

            // The lessons.
            Draw.Text(c, "Study, with no time limit", At(left, top), 0.028f, Palette.Muted, TextAnchor.MiddleLeft);
            int next = passed || pause ? -1 : NextSection;
            float y = top - 0.075f, pitch = Mathf.Min(0.1f, 0.88f / _plan.StartOf.Length);
            const float wide = 0.92f;
            for (int i = 0; i < _plan.StartOf.Length; i++)
            {
                int page = _plan.StartOf[i];
                bool words = i == _topic.Unit.Sections.Count;
                var button = WorldButton.Create(c, "", new Vector3(left + wide / 2, y, -0.02f), new Vector2(wide, pitch - 0.014f), ctx.Palette, () => StoryMode.Study(_topic, page), 0.028f);
                button.FitLabel(words ? "Words of this topic" : $"{i + 1}. {_topic.Unit.Sections[i].Title}", wide - 0.05f, 0.028f);
                button.Ready = i == next;
                if (p.HasStudied(_topic, i)) Draw.Text(c, "done", At(left + wide + 0.02f, y), 0.025f, Palette.Area, TextAnchor.MiddleLeft);
                y -= pitch;
            }

            // The exams.
            Draw.Text(c, $"Three exams: each needs {_topic.Level.Grade}%", At(right, top), 0.028f, Palette.Muted, TextAnchor.MiddleLeft);
            y = top - 0.1f;
            for (int i = 0; i < Exams.Length; i++)
            {
                var exam = Exams[i];
                bool done = p.IsPassed(_topic, exam);
                int best = p.Best(_topic, exam);
                WorldButton.Create(c, StoryMode.NameOf(exam), new Vector3(right + 0.26f, y, -0.02f), new Vector2(0.52f, 0.115f), ctx.Palette, () => StoryMode.Take(_topic, exam), 0.034f)
                    .Ready = !passed && !pause && next < 0 && i == NextExam;
                Draw.Text(c, done ? $"passed with {best}%" : best < 0 ? "not tried yet" : $"best so far {best}%", At(right + 0.56f, y), 0.029f, done ? Palette.Area : best < 0 ? Palette.Muted : Palette.Slope, TextAnchor.MiddleLeft);
                y -= 0.14f;
            }
            if (!passed) Passes(ctx, c, right, y + 0.015f, p.PassesLeft(_topic));

            // The tutor.
            var tutored = p.Tutored(_topic);
            WorldButton.Create(c, "Learn with Quill", new Vector3(right + 0.26f, -0.335f, -0.02f), new Vector2(0.52f, 0.1f), ctx.Palette, () => StoryMode.Learn(_topic), 0.032f);
            var tutor = Draw.Text(c, "", At(right + 0.56f, -0.335f), 0.025f, tutored.Passed ? Palette.Area : Palette.Muted, TextAnchor.MiddleLeft);
            Draw.Fit(tutor, tutored.Passed ? $"Final passed. Skill map: {tutored.Percent}%." : tutored.Placed ? $"Go on. Skill map: {tutored.Percent}%."
                : "Professor Quill asks one question at a time, until you can do it.", 0.47f, 0.025f, 0.022f, maxLines: 3);

            // The break.
            WorldButton.Create(c, "Doodle break", new Vector3(right + 0.26f, -0.475f, -0.02f), new Vector2(0.52f, 0.1f), ctx.Palette, () => StoryMode.Doodle(() => StoryMode.Show(_topic)), 0.032f).Ready = pause;
            var about = Draw.Text(c, "", At(right + 0.56f, -0.475f), 0.025f, Palette.Muted, TextAnchor.MiddleLeft);
            Draw.Fit(about, pause ? "You have earned one." : $"Due after {StoryRules.StudyMinutes} minutes of studying, or whenever you like.", 0.47f, 0.025f, 0.022f, maxLines: 3);
        }

        /// <summary>"Passes left", with a dot for each one: bright while the learner still has it.</summary>
        private void Passes(LessonContext ctx, Transform c, float x, float y, int left)
        {
            Draw.Text(c, "Passes left", new Vector3(x, y, -0.01f), 0.029f, Palette.Text, TextAnchor.MiddleLeft);
            for (int i = 0; i < _topic.Level.Passes; i++)
                Draw.Shape(PrimitiveType.Sphere, c, new Vector3(x + 0.3f + i * 0.065f, y, -0.012f), new Vector3(0.04f, 0.04f, 0.008f), ctx.Palette.Unlit(i < left ? Palette.Highlight : Palette.Grid));
            string say = left == 0 ? "The next failed exam starts the topic over." : "";
            if (say.Length > 0) Draw.Text(c, say, new Vector3(x, y - 0.055f, -0.01f), 0.025f, Palette.Slope, TextAnchor.MiddleLeft);
        }
    }
}
