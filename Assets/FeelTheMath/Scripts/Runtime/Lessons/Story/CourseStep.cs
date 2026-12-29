using System;
using System.Linq;
using FeelTheMath.Core;
using FeelTheMath.Learning.Story;
using UnityEngine;

namespace FeelTheMath.Lessons.Story
{
    /// <summary>The topics of a course, with the grades of their three exams. A topic opens when the one before it is passed.</summary>
    public sealed class CourseStep : LessonStep
    {
        private static readonly StoryExam[] Exams = { StoryExam.Choice, StoryExam.Short, StoryExam.Oral };
        private readonly StoryCourse _course;
        private ObservatoryModel _model;

        public CourseStep(StoryCourse course) { _course = course; }

        public override string Title => _course.Title;
        public override string Instructions => (StoryMode.Progress.IsDone(_course) ? _course.Ending : _course.Opening) +
            $"\n\nThis course has {_course.TopicCount} topics. Study one for as long as you like, then take its three exams. When you have passed all three, the next topic opens." +
            $"\n\n{_course.Level.Name}: every exam needs {_course.Level.Grade}%.";
        public override string Readout => StoryMode.Status;
        public override string Hint => StoryMode.Progress.IsDone(_course) ? "Every topic is passed." : "Next opens the green topic.";

        private StoryTopic Suggested => StoryMode.Progress.UpNext(_course) ?? _course.Topics[0];

        public override bool OnNextPressed()
        {
            if (StoryMode.Progress.IsDone(_course)) StoryMode.ShowMap(); else StoryMode.Show(Suggested);
            return true;
        }

        public override void Enter(LessonContext ctx)
        {
            var p = StoryMode.Progress;
            var c = ctx.Board.Content;
            _model = ObservatoryModel.Build(ctx, _course);
            ctx.Panel.Next.Label = p.IsDone(_course) ? "The map >" : "Go on >";
            ctx.Panel.Show(Title, Instructions, $"Story mode  ·  {_course.Level.Name}");
            const float left = -1.1f, wide = 0.84f, y0 = 0.595f;
            float Column(int i) => -0.07f + i * 0.325f;
            Draw.Text(c, "Topic", new Vector3(left, y0, -0.01f), 0.026f, Palette.Muted, TextAnchor.MiddleLeft);
            for (int i = 0; i < Exams.Length; i++) Draw.Text(c, StoryMode.NameOf(Exams[i]), new Vector3(Column(i), y0, -0.01f), 0.026f, Palette.Muted);
            Draw.Text(c, "Passes left", new Vector3(Column(3), y0, -0.01f), 0.026f, Palette.Muted);

            float y = 0.5f, pitch = Mathf.Min(0.135f, 1.02f / _course.TopicCount);
            foreach (var topic in _course.Topics)
            {
                bool open = p.IsOpen(topic), passed = p.IsPassed(topic);
                var button = WorldButton.Create(c, "", new Vector3(left + wide / 2, y, -0.02f), new Vector2(wide, 0.1f), ctx.Palette, () => StoryMode.Show(topic), 0.032f);
                button.FitLabel($"{topic.Number}. {topic.Title}", wide - 0.06f, 0.032f);
                button.Interactable = open;
                button.Ready = open && !passed && topic == Suggested;
                if (!open) Draw.Text(c, $"Opens when you have passed topic {topic.Number - 1}.", new Vector3(Column(0) - 0.13f, y, -0.01f), 0.026f, Palette.Muted, TextAnchor.MiddleLeft);
                else
                {
                    for (int i = 0; i < Exams.Length; i++)
                    {
                        int best = p.Best(topic, Exams[i]);
                        Draw.Text(c, best < 0 ? "-" : $"{best}%", new Vector3(Column(i), y, -0.01f), 0.034f, p.IsPassed(topic, Exams[i]) ? Palette.Area : best < 0 ? Palette.Muted : Palette.Slope);
                    }
                    Draw.Text(c, passed ? "done" : $"{p.PassesLeft(topic)} of {topic.Level.Passes}", new Vector3(Column(3), y, -0.01f), 0.03f, passed ? Palette.Area : Palette.Text);
                }
                y -= pitch;
            }
        }

        public override void Tick(LessonContext ctx, float dt) => _model.Tick(dt);
    }
}
