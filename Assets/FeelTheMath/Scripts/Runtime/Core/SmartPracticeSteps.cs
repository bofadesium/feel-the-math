using System;
using System.Collections.Generic;
using System.Linq;
using FeelTheMath.Learning;
using UnityEngine;

namespace FeelTheMath.Core
{
    /// <summary>
    /// "What the model thinks you know": one row per open unit, each section a coloured block from orange (not yet)
    /// to green (solid), the chance of passing the unit test if taken now, and the weakest sections.
    /// </summary>
    public sealed class SkillReportStep : LessonStep
    {
        private readonly Course _course;
        private readonly Func<int, string> _unitLabel;
        private readonly Func<List<(Unit unit, int section)>> _open;

        public SkillReportStep(Course course, Func<int, string> unitLabel, Func<List<(Unit unit, int section)>> open)
        {
            _course = course; _unitLabel = unitLabel; _open = open; Completed = true;
        }

        public override string Title => "What the model thinks you know";
        public override string Instructions =>
            "A model trained on thousands of practice learners watches every answer you give in the course and estimates how likely you " +
            "are to get each section right now.\n\nEach block is one section: orange is not yet, green is solid. " +
            "\"Pass\" is its estimate of your chance of 80%+ on the unit test today.\n\nPress Next to practise your weakest sections.";

        public override void Enter(LessonContext ctx)
        {
            var learner = Tutor.For(_course.Id);
            var c = ctx.Board.Content;
            float left = -ctx.Board.Size.x / 2 + 0.08f;
            if (learner == null)
            {
                Draw.Text(c, "The student model isn't available in this build.", new Vector3(0, 0.1f, -0.01f), 0.04f, Palette.Muted);
                return;
            }
            var open = _open();
            var units = open.Select(o => o.unit).Distinct().ToList();
            float y = 0.52f;
            Draw.Text(c, $"Based on {learner.Answers.Count} answers so far", new Vector3(left, y, -0.01f), 0.03f, Palette.Muted, TextAnchor.MiddleLeft);
            y -= 0.1f;
            float barLeft = left + 0.7f, barWidth = 0.85f;
            foreach (var u in units)
            {
                var m = learner.UnitMastery(u);
                double pass = StudentModel.PassChance(m);
                Draw.Text(c, $"{u.Number}. {_unitLabel(u.Number)}", new Vector3(left, y, -0.01f), 0.026f, Palette.Text, TextAnchor.MiddleLeft);
                float w = barWidth / m.Length;
                for (int i = 0; i < m.Length; i++)
                {
                    float x0 = barLeft + i * w + 0.004f, x1 = barLeft + (i + 1) * w - 0.004f;
                    var col = Color.Lerp(Palette.Slope, Palette.Area, Mathf.InverseLerp(0.3f, 0.85f, (float)m[i]));
                    Draw.Line(c, col, 0.05f, new Vector3(x0, y, -0.012f), new Vector3(x1, y, -0.012f));
                }
                Draw.Text(c, $"pass {SmartPractice.Percent(pass)}", new Vector3(barLeft + barWidth + 0.05f, y, -0.01f), 0.024f,
                    pass >= 0.5 ? Palette.Area : Palette.Highlight, TextAnchor.MiddleLeft);
                y -= 0.085f;
                if (y < -0.3f) break;
            }
            var weakest = open.Select(o => (o.unit, o.section, m: learner.Mastery(o.unit.SectionKey(o.section))))
                              .OrderBy(t => t.m).Take(3).ToList();
            string weak = "Weakest right now: " + string.Join(";  ", weakest.Select(t => $"{t.unit.Sections[t.section].Title} ({SmartPractice.Percent(t.m)})"));
            Draw.Text(c, Draw.Wrap(weak, 80), new Vector3(left, Mathf.Min(y, -0.38f) - 0.02f, -0.01f), 0.024f, Palette.Text, TextAnchor.UpperLeft);
        }
    }

    /// <summary>
    /// Smart practice: questions chosen one at a time by the student model, always from the section it rates lowest
    /// among the units you have opened. One try per question, with the answer and the reason after it, and the
    /// model's estimate for that section before and after your answer. When the estimate is under even odds the
    /// section's idea and worked example come back on the board first. You can stop any time.
    /// </summary>
    public sealed class SmartPracticeStep : LessonStep
    {
        public const int Length = 10;

        private readonly Func<List<(Unit unit, int section)>> _open;
        private readonly System.Random _rng = new System.Random();
        private readonly List<string> _skills = new List<string>();
        private readonly List<string> _recent = new List<string>();
        private readonly Dictionary<string, (string title, double start, double now)> _changes = new Dictionary<string, (string, double, double)>();

        private LessonContext _ctx;
        private SmartPractice.Pick _pick;
        private QuestionView _view;
        private WorldButton _nextButton;
        private int _index, _correct, _answered;
        private bool _showingFeedback, _finished, _reviewing;

        private readonly string _courseId;
        private Learner Learner => Tutor.For(_courseId);

        public SmartPracticeStep(Func<List<(Unit unit, int section)>> open, string courseId = Unit.Calc1Key) { _open = open; _courseId = courseId; }

        public override string Title => "Smart practice";
        public override string Instructions => "The model picks each question from the section it rates lowest. One try per question.";
        public override bool IsTest => !_finished;
        public override string Readout => _finished ? $"Smart practice done: {_correct} / {_answered}"
            : $"Question {_index + 1} of {Length}     score {_correct} / {_answered}";

        public override void Enter(LessonContext ctx)
        {
            _ctx = ctx;
            _index = 0; _correct = 0; _answered = 0; _finished = false; _reviewing = false; Completed = false;
            _skills.Clear(); _recent.Clear(); _changes.Clear();
            if (Learner == null)
            {
                Completed = true; _finished = true;
                Draw.Text(ctx.Board.Content, "The student model isn't available in this build.", new Vector3(0, 0.1f, -0.01f), 0.04f, Palette.Muted);
                return;
            }
            ShowQuestion();
        }

        private string Progress => $"Smart practice  ·  question {_index + 1} of {Length}";

        /// <summary>Picks the next question; for a section under even odds, shows its idea again before the question.</summary>
        private void ShowQuestion()
        {
            _view?.Dispose(); _view = null;
            _ctx.Board.ClearContent();
            _showingFeedback = false;
            _pick = SmartPractice.Next(Learner, _open(), _skills, _recent, _rng);
            var q = _pick.Question;
            _skills.Add(q.SkillKey);
            _recent.Add(q.Id);
            if (_recent.Count > 4) _recent.RemoveAt(0);
            Debug.Log($"[FeelTheMath] Smart practice {_index + 1}: {q.Id} ({_pick.Mastery:P0}){(_pick.ShowIdea ? ", idea first" : "")}");
            if (_pick.ShowIdea)
            {
                _reviewing = true;
                float bottom = ConceptStep.DrawIdea(_ctx.Board, _pick.Section, $"The idea again: {_pick.Section.Title}");
                var board = _ctx.Board;
                // Under the worked example when there's room, else in the bottom corner.
                float by = Mathf.Max(-board.Size.y / 2 + 0.06f, Mathf.Min(bottom - 0.08f, -board.Size.y / 2 + 0.2f));
                var b = WorldButton.Create(board.Content, "Show me the question >",
                    new Vector3(board.Size.x / 2 - 0.35f, by, -0.02f), new Vector2(0.6f, 0.1f), _ctx.Palette, AskQuestion);
                b.Ready = true;
                _ctx.Panel.Show("Smart practice", _pick.Reason + "\n\nRead the idea and the worked example on the board, then press A (or the button) for the question.", Progress);
                return;
            }
            AskQuestion();
        }

        private void AskQuestion()
        {
            _reviewing = false;
            _view?.Dispose();
            _ctx.Board.ClearContent();
            var q = _pick.Question;
            _ctx.Panel.Show("Smart practice", _pick.Reason +
                "\n\nPoint at an answer and pull the trigger, or type or speak it. A = next question. B = back to your skills.", Progress);

            _view = new QuestionView(_ctx, QuestionView.Layout.FullBoard(_ctx.Board), q,
                $"Smart practice {_index + 1} of {Length}   ·   Unit {q.Unit}: {q.Skill}", _rng);
            _view.ChoicePicked += choice => Grade(choice == 0, q.Choices[choice], null, choice);
            _view.TextSubmitted += text =>
            {
                var r = q.Check(text);
                if (!r.Understood) { _view.Pad.SetStatus(r.Note); return; }
                Grade(r.Correct, r.ReadAs, r.Note, -1);
            };
            var board = _ctx.Board;
            _nextButton = WorldButton.Create(board.Content, _index == Length - 1 ? "See results >" : "Next question >",
                new Vector3(board.Size.x / 2 - 0.3f, -board.Size.y / 2 + 0.06f, -0.02f), new Vector2(0.5f, 0.1f), _ctx.Palette, Advance);
            _nextButton.SetVisible(false);
        }

        private void Grade(bool correct, string readAs, string note, int choice)
        {
            if (_showingFeedback) return;
            var q = _pick.Question;
            _answered++;
            if (correct) _correct++;
            Tutor.RecordAnswer(q, correct, AnswerSource.SmartPractice);
            double after = Learner.Mastery(q.SkillKey);
            if (_changes.TryGetValue(q.SkillKey, out var ch)) _changes[q.SkillKey] = (ch.title, ch.start, after);
            else _changes[q.SkillKey] = ($"Unit {q.Unit}: {q.Skill}", _pick.Mastery, after);

            if (q.IsTyped) _view.Pad.Locked = true;
            else _view.RevealChoices(choice);
            string text = QuestionView.GradedText(q, correct, readAs, note) +
                          $"\nModel estimate for this section: {SmartPractice.Percent(_pick.Mastery)} -> {SmartPractice.Percent(after)}";
            _view.ShowFeedback(text, correct ? Palette.Area : Palette.Slope);
            _showingFeedback = true;
            _nextButton.SetVisible(true);
            _nextButton.Ready = true;
        }

        private void Advance()
        {
            if (!_showingFeedback) return;
            _index++;
            if (_index < Length) ShowQuestion();
            else ShowResults();
        }

        private void ShowResults()
        {
            _view?.Dispose(); _view = null;
            _ctx.Board.ClearContent();
            _finished = true;
            Completed = true;
            var c = _ctx.Board.Content;
            float left = -_ctx.Board.Size.x / 2 + 0.08f;
            Draw.Text(c, $"Smart practice: {_correct} / {_answered}", new Vector3(0, 0.5f, -0.01f), 0.05f, Palette.Text);
            float y = 0.36f;
            Draw.Text(c, "How the model's estimates moved", new Vector3(left, y, -0.01f), 0.028f, Palette.Muted, TextAnchor.MiddleLeft);
            y -= 0.07f;
            foreach (var kv in _changes.Values.OrderBy(v => v.now - v.start))
            {
                var col = kv.now >= kv.start ? Palette.Area : Palette.Slope;
                Draw.Text(c, Draw.Wrap(kv.title, 60), new Vector3(left, y, -0.01f), 0.024f, Palette.Text, TextAnchor.MiddleLeft);
                Draw.Text(c, $"{SmartPractice.Percent(kv.start)} -> {SmartPractice.Percent(kv.now)}", new Vector3(left + 1.55f, y, -0.01f), 0.024f, col, TextAnchor.MiddleLeft);
                y -= 0.06f;
                if (y < -0.4f) break;
            }
            WorldButton.Create(c, "10 more questions", new Vector3(-0.4f, -0.52f, -0.02f), new Vector2(0.6f, 0.1f), _ctx.Palette, () =>
            {
                _index = 0; _correct = 0; _answered = 0; _finished = false; _reviewing = false; Completed = false; _changes.Clear();
                ShowQuestion();
            });
            Draw.Text(c, "or press Next to finish", new Vector3(0.0f, -0.52f, -0.01f), 0.026f, Palette.Muted, TextAnchor.MiddleLeft);
            _ctx.Panel.Show("Smart practice", "Done! The board shows how each section's estimate moved.\n\nPress Next to finish, or do 10 more.", "Smart practice  ·  results");
        }

        public override bool OnNextPressed()
        {
            if (_finished) return false;
            if (_reviewing) AskQuestion();
            else if (_showingFeedback) Advance();
            return true;
        }

        private readonly BackGuard _guard = new BackGuard();
        public override bool OnBackPressed() => _guard.Holds(!_showingFeedback && !string.IsNullOrWhiteSpace(_view?.Pad?.Text));
        public override string Hint => _showingFeedback ? null : _guard.Hint("your answer");

        public override void Tick(LessonContext ctx, float dt) => _view?.Tick();

        public override void Exit(LessonContext ctx)
        {
            _view?.Dispose();
            _view = null;
        }
    }
}
