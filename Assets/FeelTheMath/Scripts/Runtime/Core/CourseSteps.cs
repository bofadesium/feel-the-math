using System;
using System.Collections.Generic;
using FeelTheMath.Learning;
using UnityEngine;

namespace FeelTheMath.Core
{
    /// <summary>A section's idea and worked example, written large on the board.</summary>
    public sealed class ConceptStep : LessonStep
    {
        private readonly Section _section;
        private readonly int _number, _count;

        public ConceptStep(Section section, int number, int count)
        {
            _section = section; _number = number; _count = count;
            Completed = true;
        }

        public override string Title => _section.Title;
        public override string Instructions =>
            "Read the idea and the worked example on the board.\n\nThen press Next to practise it. You need to get the practice right to move on.\n\n" +
            "Skills here:\n- " + string.Join("\n- ", _section.Skills);
        public override string Readout => $"Section {_number} of {_count}";

        public override void Enter(LessonContext ctx) => DrawIdea(ctx.Board, _section, "The idea");

        /// <summary>
        /// Writes a section's idea and worked example on the board (also used by smart practice to review a section).
        /// Returns the board-local y just below the text.
        /// </summary>
        public static float DrawIdea(Board board, Section section, string heading)
        {
            var c = board.Content;
            float left = -board.Size.x / 2 + 0.06f, width = board.Size.x - 0.12f;
            float y = board.Size.y / 2 - 0.04f;
            Draw.Text(c, heading, new Vector3(left, y, -0.01f), 0.026f, Palette.Curve, TextAnchor.MiddleLeft);
            y -= 0.05f;
            const float h = 0.033f;
            var idea = Draw.Wrap(section.Idea, QuestionView.CharsFor(width, h));
            Draw.Text(c, idea, new Vector3(left, y, -0.01f), h, Palette.Text, TextAnchor.UpperLeft);
            y -= idea.Split('\n').Length * h * QuestionView.LineFactor + 0.07f;
            Draw.Text(c, "Worked example", new Vector3(left, y, -0.01f), 0.026f, Palette.Highlight, TextAnchor.MiddleLeft);
            y -= 0.05f;
            var example = Draw.Wrap(section.Example, QuestionView.CharsFor(width, h));
            Draw.Text(c, example, new Vector3(left, y, -0.01f), h, Palette.Text, TextAnchor.UpperLeft);
            return y - example.Split('\n').Length * h * QuestionView.LineFactor;
        }
    }

    /// <summary>The first step of a unit: what's in it, and what it takes to master it.</summary>
    public sealed class UnitOverviewStep : LessonStep
    {
        private readonly Unit _unit;
        private readonly int _unitCount;
        private readonly string _exam;

        public UnitOverviewStep(Unit unit, int unitCount, string exam) { _unit = unit; _unitCount = unitCount; _exam = exam; Completed = true; }

        public override string Title => $"Unit {_unit.Number}: {_unit.Title}";
        public override string Instructions =>
            _unit.Summary + "\n\nHow it works: read each idea, practise until you get it right, take the quizzes, then the unit test.\n\n" +
            $"Score {CourseProgress.MasteryPercent}% or more on the unit test to master this unit" +
            (_unit.Number < _unitCount ? $" and unlock Unit {_unit.Number + 1}." : $" and unlock the {_exam}.");
        public override string Readout => $"{_unit.Sections.Count} sections · {_unit.QuizAfter.Count} quizzes · unit test";

        public override void Enter(LessonContext ctx)
        {
            var board = ctx.Board;
            var c = board.Content;
            float left = -board.Size.x / 2 + 0.08f;
            float y = board.Size.y / 2 - 0.06f;
            Draw.Text(c, "In this unit", new Vector3(left, y, -0.01f), 0.028f, Palette.Muted, TextAnchor.MiddleLeft);
            y -= 0.075f;
            int quiz = 0;
            var lines = new List<(string text, Color color)>();
            for (int i = 0; i < _unit.Sections.Count; i++)
            {
                var s = _unit.Sections[i];
                lines.Add(($"{i + 1}.  {s.Title}   ({s.Skills.Count} skill{(s.Skills.Count == 1 ? "" : "s")})", Palette.Text));
                if (quiz < _unit.QuizAfter.Count && _unit.QuizAfter[quiz] == i) lines.Add(($"      Quiz {++quiz}", Palette.Highlight));
            }
            lines.Add(($"      Unit test: {CourseProgress.MasteryPercent}% to master", Palette.Area));
            float step = Mathf.Min(0.075f, (board.Size.y - 0.2f) / lines.Count);
            foreach (var (text, color) in lines)
            {
                Draw.Text(c, text, new Vector3(left, y, -0.01f), Mathf.Min(0.032f, step * 0.45f), color, TextAnchor.MiddleLeft);
                y -= step;
            }
        }
    }

    /// <summary>A text step whose body is worked out when it is shown (for example, progress after a unit test).</summary>
    public sealed class LiveTextStep : LessonStep
    {
        private readonly string _title;
        private readonly Func<string> _body;
        private readonly Func<string> _boardText;

        public LiveTextStep(string title, Func<string> body, Func<string> boardText = null)
        {
            _title = title; _body = body; _boardText = boardText; Completed = true;
        }

        public override string Title => _title;
        public override string Instructions => _body();

        public override void Enter(LessonContext ctx)
        {
            if (_boardText == null) return;
            Draw.Text(ctx.Board.Content, Draw.Wrap(_boardText(), 60), new Vector3(0, 0.3f, -0.01f), 0.04f, Palette.Text, TextAnchor.UpperCenter);
        }
    }

    /// <summary>Saves course progress with PlayerPrefs, so mastery survives restarting the app.</summary>
    public sealed class PlayerPrefsProgressStore : IProgressStore
    {
        private const string Prefix = "FeelTheMath.";
        public int GetInt(string key, int fallback) => PlayerPrefs.GetInt(Prefix + key, fallback);
        public void SetInt(string key, int value) => PlayerPrefs.SetInt(Prefix + key, value);
        public void Save() => PlayerPrefs.Save();
    }
}
