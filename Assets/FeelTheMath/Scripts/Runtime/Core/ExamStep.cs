using System;
using System.Collections.Generic;
using System.Linq;
using FeelTheMath.Learning;
using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace FeelTheMath.Core
{
    /// <summary>
    /// A cumulative exam run like a real one. Every answer is typed or spoken (no multiple choice), nothing is
    /// marked until you submit, you can move between questions and change answers, and there is a time limit.
    /// When time runs out the exam is submitted as it stands. Results show the score, a per-unit breakdown and a
    /// review of every question you missed.
    /// </summary>
    public sealed class ExamStep : LessonStep
    {
        private enum Phase { Intro, Running, Results }

        private readonly string _title;
        private readonly Func<System.Random, List<Question>> _draw;
        private readonly Func<int, string> _unitName;
        private readonly Func<int, int, string> _onFinished;
        private readonly int _minutes, _passPercent;
        private readonly System.Random _rng = new System.Random();

        private LessonContext _ctx;
        private Phase _phase;
        private List<Question> _questions;
        private string[] _answers;
        private bool[] _graded;
        private int _index, _reviewPage, _correct;
        private float _endTime;
        private QuestionView _view;
        private readonly List<WorldButton> _grid = new List<WorldButton>();
        private Transform _gridMarker;
        private WorldButton _submitButton, _quitButton;
        private float _confirmUntil;
        private bool _confirmSubmit, _confirmQuit;
        private string _resultMessage = "";

        public ExamStep(string title, Func<System.Random, List<Question>> draw, Func<int, string> unitName, int minutes, int passPercent,
                        Func<int, int, string> onFinished, int unitCount = 8)
        {
            _title = title; _draw = draw; _unitName = unitName; _minutes = minutes; _passPercent = passPercent; _onFinished = onFinished;
            _unitCount = unitCount;
        }

        /// <summary>Units in the course, for the rules shown before the questions are drawn.</summary>
        private readonly int _unitCount;

        public override string Title => _title;
        public override bool RequiredToContinue => true;
        public override bool LocksNavigation => _phase == Phase.Running;

        public override string Instructions => _phase == Phase.Running
            ? "Exam in progress. Type or speak each answer, then Save & next.\n\nUse the numbered grid to jump between questions; green ones are answered. " +
              "Nothing is marked until you press Submit exam."
            : RulesText;

        private string RulesText =>
            $"Covers all {(_questions == null ? _unitCount : _questions.Select(q => q.Unit).Distinct().Count())} units of the course.\n\n" +
            $"- {(_questions?.Count ?? _unitCount * Course.ExamQuestionsPerUnit)} questions, {_minutes} minutes.\n" +
            "- Every answer is typed or spoken: no multiple choice.\n" +
            "- No feedback until you submit. You can go back and change answers.\n" +
            $"- {_passPercent}% passes. When time runs out, the exam is submitted as it is.";

        public override string Readout
        {
            get
            {
                if (_phase == Phase.Running)
                {
                    float left = Mathf.Max(0, _endTime - Time.time);
                    return $"Question {_index + 1} of {_questions.Count}     answered {Answered} / {_questions.Count}     time left {(int)left / 60}:{(int)left % 60:00}";
                }
                if (_phase == Phase.Results) return $"Score {_correct} / {_questions.Count}  ({CourseProgress.PercentOf(_correct, _questions.Count)}%)";
                return "Course challenge";
            }
        }

        private int Answered => _answers.Count(a => !string.IsNullOrWhiteSpace(a));

        public override void Enter(LessonContext ctx)
        {
            _ctx = ctx;
            Completed = false;
            _questions = _draw(_rng);
            ShowIntro();
        }

        // ------------------------------------------------------------------ intro

        private void ShowIntro()
        {
            _phase = Phase.Intro;
            Clear();
            var c = _ctx.Board.Content;
            Draw.Text(c, _title, new Vector3(0, 0.5f, -0.01f), 0.06f, Palette.Text);
            Draw.Text(c, RulesText, new Vector3(-0.75f, 0.32f, -0.01f), 0.034f, Palette.Text, TextAnchor.UpperLeft);
            Draw.Text(c, Draw.Wrap(QuestionView.HelpText, 80), new Vector3(-0.75f, -0.1f, -0.01f), 0.024f, Palette.Muted, TextAnchor.UpperLeft);
            WorldButton.Create(c, "Begin exam", new Vector3(0, -0.52f, -0.02f), new Vector2(0.6f, 0.12f), _ctx.Palette, Begin).Ready = true;
            _ctx.Panel.Show(Title, Instructions, "Course challenge");
        }

        private void Begin()
        {
            _phase = Phase.Running;
            _answers = new string[_questions.Count];
            _graded = new bool[_questions.Count];
            _index = 0;
            _endTime = Time.time + _minutes * 60f;
            Debug.Log($"[FeelTheMath] Exam started: {_questions.Count} questions, {_minutes} min");
            _ctx.Panel.Show(Title, Instructions, "Course challenge  ·  exam in progress");
            ShowQuestion();
        }

        // ------------------------------------------------------------------ running

        private void ShowQuestion()
        {
            Clear();
            var board = _ctx.Board;
            var c = board.Content;
            float left = -board.Size.x / 2 + 0.05f;
            float sideLeft = board.Size.x / 2 - 0.55f;
            var q = _questions[_index];
            var layout = new QuestionView.Layout { Left = left, Top = board.Size.y / 2 - 0.04f, Width = sideLeft - left - 0.08f };
            _view = new QuestionView(_ctx, layout, q, $"Question {_index + 1} of {_questions.Count}   ·   Unit {q.Unit}: {_unitName(q.Unit)}", _rng, "Save & next", help: false);
            _view.Pad.SetText(_answers[_index]);
            _view.Pad.Submitted += text => { Save(); Move(+1, preferUnanswered: true); };

            // Question grid: 4 per row, green when answered.
            _grid.Clear();
            Draw.Text(c, "Questions", new Vector3(sideLeft, board.Size.y / 2 - 0.05f, -0.01f), 0.024f, Palette.Muted, TextAnchor.MiddleLeft);
            const float cell = 0.12f;
            float gx0 = sideLeft + cell / 2, gy0 = board.Size.y / 2 - 0.13f;
            for (int i = 0; i < _questions.Count; i++)
            {
                int k = i;
                var pos = new Vector3(gx0 + (i % 4) * cell, gy0 - (i / 4) * 0.095f, -0.02f);
                var b = WorldButton.Create(c, (i + 1).ToString(), pos, new Vector2(cell - 0.015f, 0.08f), _ctx.Palette, () => Leave(() => Go(k)), 0.026f);
                b.Ready = !string.IsNullOrWhiteSpace(_answers[i]);
                _grid.Add(b);
            }
            var cur = _grid[_index].transform.localPosition;
            _gridMarker = Draw.Shape(PrimitiveType.Quad, c, cur + new Vector3(0, 0, 0.012f), new Vector3(cell + 0.004f, 0.098f, 1), _ctx.Palette.Unlit(Palette.Highlight)).transform;

            float by = gy0 - ((_questions.Count + 3) / 4) * 0.095f - 0.04f;
            WorldButton.Create(c, "< Prev", new Vector3(sideLeft + 0.115f, by, -0.02f), new Vector2(0.22f, 0.09f), _ctx.Palette, () => Leave(() => Move(-1)), 0.026f);
            WorldButton.Create(c, "Next >", new Vector3(sideLeft + 0.355f, by, -0.02f), new Vector2(0.22f, 0.09f), _ctx.Palette, () => Leave(() => Move(+1)), 0.026f);
            _submitButton = WorldButton.Create(c, "Submit exam", new Vector3(sideLeft + 0.235f, by - 0.12f, -0.02f), new Vector2(0.46f, 0.1f), _ctx.Palette, Submit, 0.026f);
            _submitButton.Ready = Answered == _questions.Count;
            _quitButton = WorldButton.Create(c, "Quit exam", new Vector3(sideLeft + 0.235f, by - 0.24f, -0.02f), new Vector2(0.46f, 0.09f), _ctx.Palette, Quit, 0.024f);
            _confirmSubmit = _confirmQuit = false;
        }

        private void Save()
        {
            if (_view?.Pad == null) return;
            _answers[_index] = _view.Pad.Text.Trim();
        }

        /// <summary>Keeps the answer and goes to another question, but not before the learner has seen what was understood of a spoken one.</summary>
        private void Leave(Action go)
        {
            if (_view?.Pad != null && _view.Pad.FinishSpeaking(() => Leave(go))) return;
            Save();
            go();
        }

        private void Go(int i)
        {
            _index = Mathf.Clamp(i, 0, _questions.Count - 1);
            ShowQuestion();
        }

        private void Move(int delta, bool preferUnanswered = false)
        {
            if (preferUnanswered)
            {
                for (int k = 1; k <= _questions.Count; k++)
                {
                    int j = (_index + k) % _questions.Count;
                    if (string.IsNullOrWhiteSpace(_answers[j])) { Go(j); return; }
                }
                // Everything answered: stay and point at Submit.
                ShowQuestion();
                _view.Pad.SetStatus("All questions answered. Check your answers, then press Submit exam.");
                return;
            }
            Go(Mathf.Clamp(_index + delta, 0, _questions.Count - 1));
        }

        private void Submit()
        {
            if (_view?.Pad != null && _view.Pad.FinishSpeaking(Submit)) return;
            Save();
            int blank = _questions.Count - Answered;
            if (blank > 0 && !_confirmSubmit)
            {
                _confirmSubmit = true; _confirmUntil = Time.time + 5f;
                _submitButton.Label = $"{blank} blank. Submit?";
                return;
            }
            Grade();
        }

        private void Quit()
        {
            if (!_confirmQuit)
            {
                _confirmQuit = true; _confirmUntil = Time.time + 5f;
                _quitButton.Label = "Quit? Answers are lost";
                return;
            }
            Debug.Log("[FeelTheMath] Exam quit");
            _phase = Phase.Intro;
            FeelTheMathApp.Instance.ShowMenu();
        }

        // ------------------------------------------------------------------ results

        private void Grade()
        {
            _correct = 0;
            for (int i = 0; i < _questions.Count; i++)
            {
                _graded[i] = !string.IsNullOrWhiteSpace(_answers[i]) && _questions[i].Check(_answers[i]).Correct;
                if (_graded[i]) _correct++;
                Tutor.RecordAnswer(_questions[i], _graded[i], AnswerSource.Exam);
            }
            Debug.Log($"[FeelTheMath] Exam submitted: {_correct}/{_questions.Count}");
            _phase = Phase.Results;
            Completed = true;
            _resultMessage = _onFinished?.Invoke(_correct, _questions.Count) ?? "";
            _reviewPage = 0;
            _ctx.Panel.Show(Title, "Your exam is marked. The board shows your score, how you did in each unit, and every question you missed with the right answer.\n\nPress Next when you're done.", "Course challenge  ·  results");
            ShowResults();
        }

        private void ShowResults()
        {
            Clear();
            var board = _ctx.Board;
            var c = board.Content;
            float left = -board.Size.x / 2 + 0.06f;
            int pct = CourseProgress.PercentOf(_correct, _questions.Count);
            bool passed = pct >= _passPercent;
            Draw.Text(c, $"{_correct} / {_questions.Count}  ({pct}%)", new Vector3(left, 0.55f, -0.01f), 0.07f, passed ? Palette.Area : Palette.Slope, TextAnchor.MiddleLeft);
            Draw.Text(c, Draw.Wrap(_resultMessage, 46), new Vector3(left, 0.44f, -0.01f), 0.026f, Palette.Text, TextAnchor.UpperLeft);

            // Per-unit breakdown.
            float y = 0.22f;
            Draw.Text(c, "By unit", new Vector3(left, y, -0.01f), 0.026f, Palette.Muted, TextAnchor.MiddleLeft);
            foreach (var unit in _questions.Select(q => q.Unit).Distinct().OrderBy(u => u))
            {
                y -= 0.07f;
                int total = _questions.Count(q => q.Unit == unit);
                int right = Enumerable.Range(0, _questions.Count).Count(i => _questions[i].Unit == unit && _graded[i]);
                Draw.Text(c, $"Unit {unit}  {_unitName(unit)}", new Vector3(left, y, -0.01f), 0.026f, Palette.Text, TextAnchor.MiddleLeft);
                Draw.Text(c, $"{right} / {total}", new Vector3(left + 0.85f, y, -0.01f), 0.026f, right == total ? Palette.Area : right == 0 ? Palette.Slope : Palette.Highlight, TextAnchor.MiddleRight);
            }

            // Review of missed questions, three per page.
            var missed = Enumerable.Range(0, _questions.Count).Where(i => !_graded[i]).ToList();
            float rx = left + 1.0f;
            float rw = board.Size.x / 2 - 0.06f - rx;
            if (missed.Count == 0)
            {
                Draw.Text(c, "Every question right. Outstanding!", new Vector3(rx, 0.55f, -0.01f), 0.034f, Palette.Area, TextAnchor.MiddleLeft);
            }
            else
            {
                const int perPage = 3;
                int pages = (missed.Count + perPage - 1) / perPage;
                _reviewPage = Mathf.Clamp(_reviewPage, 0, pages - 1);
                Draw.Text(c, $"Review: questions you missed ({_reviewPage + 1} of {pages})", new Vector3(rx, 0.58f, -0.01f), 0.026f, Palette.Muted, TextAnchor.MiddleLeft);
                float ry = 0.52f;
                int chars = QuestionView.CharsFor(rw, 0.022f);
                foreach (int i in missed.Skip(_reviewPage * perPage).Take(perPage))
                {
                    var q = _questions[i];
                    string yours = string.IsNullOrWhiteSpace(_answers[i]) ? "(blank)" : _answers[i];
                    var text = Draw.Wrap($"Q{i + 1} (Unit {q.Unit}): {q.Prompt}", chars) + "\n" +
                               Draw.Wrap($"You: {yours}    Answer: {q.CorrectText}", chars) + "\n" +
                               Draw.Wrap(q.Explanation, chars);
                    Draw.Text(c, text, new Vector3(rx, ry, -0.01f), 0.022f, Palette.Text, TextAnchor.UpperLeft);
                    ry -= text.Split('\n').Length * 0.022f * QuestionView.LineFactor + 0.04f;
                }
                if (pages > 1)
                {
                    WorldButton.Create(c, "< Prev page", new Vector3(rx + 0.2f, -0.5f, -0.02f), new Vector2(0.36f, 0.09f), _ctx.Palette, () => { _reviewPage--; ShowResults(); }, 0.024f).Interactable = _reviewPage > 0;
                    WorldButton.Create(c, "Next page >", new Vector3(rx + 0.6f, -0.5f, -0.02f), new Vector2(0.36f, 0.09f), _ctx.Palette, () => { _reviewPage++; ShowResults(); }, 0.024f).Interactable = _reviewPage < pages - 1;
                }
            }
            WorldButton.Create(c, "Retake (new questions)", new Vector3(left + 0.35f, -0.58f, -0.02f), new Vector2(0.7f, 0.1f), _ctx.Palette, () =>
            {
                _questions = _draw(_rng);
                Completed = false;
                ShowIntro();
            }, 0.026f);
        }

        // ------------------------------------------------------------------ frame

        public override bool OnNextPressed() => _phase == Phase.Running;

        public override void Tick(LessonContext ctx, float dt)
        {
            if (_phase != Phase.Running) return;
            _view?.Tick();
            if (Time.time >= _endTime)
            {
                _view?.Pad?.TakeWhatWasHeard();
                Save();
                Debug.Log("[FeelTheMath] Exam time is up");
                Grade();
                return;
            }
            if ((_confirmSubmit || _confirmQuit) && Time.time > _confirmUntil)
            {
                _confirmSubmit = _confirmQuit = false;
                if (_submitButton) _submitButton.Label = "Submit exam";
                if (_quitButton) _quitButton.Label = "Quit exam";
            }
            // Keep the grid colour in step with what's typed in the current box.
            if (_grid.Count > _index && _view?.Pad != null) _grid[_index].Ready = !string.IsNullOrWhiteSpace(_view.Pad.Text);
            if (_submitButton) _submitButton.Ready = Answered == _questions.Count;
#if ENABLE_INPUT_SYSTEM
            var kb = Keyboard.current;
            if (kb != null)
            {
                if (kb.pageDownKey.wasPressedThisFrame) Leave(() => Move(+1));
                else if (kb.pageUpKey.wasPressedThisFrame) Leave(() => Move(-1));
            }
#endif
        }

        private void Clear()
        {
            _view?.Dispose();
            _view = null;
            _grid.Clear();
            _ctx.Board.ClearContent();
        }

        public override void Exit(LessonContext ctx)
        {
            _view?.Dispose();
            _view = null;
        }
    }
}
