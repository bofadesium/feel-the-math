using System;
using System.Collections.Generic;
using FeelTheMath.Learning;
using UnityEngine;

namespace FeelTheMath.Core
{
    /// <summary>
    /// A scored set of questions, one at a time: a quiz or a unit test. One try per question; after each, the
    /// right answer and the reason are shown. At the end the score goes to <c>onFinished</c>, which can record it
    /// and returns a message (such as "Unit mastered"). A Retake button draws a fresh set.
    /// </summary>
    public sealed class ScoredQuizStep : LessonStep
    {
        private readonly string _title, _intro;
        private readonly Func<System.Random, List<Question>, List<Question>> _draw;   // gets the questions of the attempt before, if any
        private readonly Func<int, int, string> _onFinished;
        private readonly System.Random _rng = new System.Random();

        private LessonContext _ctx;
        private List<Question> _questions;
        private QuestionView _view;
        private WorldButton _nextButton;
        private int _index, _correct, _answered;
        private bool _showingFeedback, _finished;
        private string _resultMessage = "";

        public ScoredQuizStep(string title, string intro, Func<System.Random, List<Question>, List<Question>> draw, Func<int, int, string> onFinished = null)
        {
            _title = title; _intro = intro; _draw = draw; _onFinished = onFinished;
        }

        /// <summary>What the student model is told this set is: a quiz (the default) or a unit test.</summary>
        public AnswerSource Kind { get; set; } = AnswerSource.Quiz;

        public override string Title => _title;
        public override string Instructions =>
            _intro + "\n\nOne try per question. After each one you'll see the right answer and why.\n\n" +
            "Point at an answer and pull the trigger. For typed answers use the keypad or Speak. A = next question.";
        public override bool RequiredToContinue => true;
        public override bool IsTest => !_finished;

        public override string Readout => _finished
            ? $"Score {_correct} / {_questions.Count}  ({CourseProgress.PercentOf(_correct, _questions.Count)}%)"
            : _questions == null ? "" : $"Question {_index + 1} of {_questions.Count}     score {_correct} / {_answered}";

        public override void Enter(LessonContext ctx)
        {
            _ctx = ctx;
            Begin();
        }

        private void Begin()
        {
            _questions = _draw(_rng, _questions);
            _index = 0; _correct = 0; _answered = 0; _finished = false; Completed = false;
            Debug.Log($"[FeelTheMath] {_title}: {_questions.Count} questions");
            ShowQuestion();
        }

        private void ShowQuestion()
        {
            _view?.Dispose();
            _ctx.Board.ClearContent();
            _showingFeedback = false;
            var q = _questions[_index];
            _view = new QuestionView(_ctx, QuestionView.Layout.FullBoard(_ctx.Board), q, $"Question {_index + 1} of {_questions.Count}   ·   {q.Skill}", _rng);
            _view.ChoicePicked += choice => Grade(choice == 0, q.Choices[choice], null, choice);
            _view.TextSubmitted += text =>
            {
                var r = q.Check(text);
                if (!r.Understood) { _view.Pad.SetStatus(r.Note); return; }   // a typo doesn't cost the question
                Grade(r.Correct, r.ReadAs, r.Note, -1);
            };
            var board = _ctx.Board;
            _nextButton = WorldButton.Create(board.Content, _index == _questions.Count - 1 ? "See results >" : "Next question >",
                new Vector3(board.Size.x / 2 - 0.3f, -board.Size.y / 2 + 0.06f, -0.02f), new Vector2(0.5f, 0.1f), _ctx.Palette, Advance);
            _nextButton.SetVisible(false);
        }

        private void Grade(bool correct, string readAs, string note, int choice)
        {
            if (_showingFeedback) return;
            var q = _questions[_index];
            _answered++;
            if (correct) _correct++;
            Debug.Log($"[FeelTheMath] {_title} Q{_index + 1}: {(correct ? "right" : "wrong")} ({readAs})");
            Tutor.RecordAnswer(q, correct, Kind);
            if (q.IsTyped) _view.Pad.Locked = true;
            else _view.RevealChoices(choice);
            _view.ShowFeedback(QuestionView.GradedText(q, correct, readAs, note), correct ? Palette.Area : Palette.Slope);
            _showingFeedback = true;
            _nextButton.SetVisible(true);
            _nextButton.Ready = true;
        }

        private void Advance()
        {
            if (!_showingFeedback) return;
            if (_index < _questions.Count - 1) { _index++; ShowQuestion(); }
            else ShowResults();
        }

        private void ShowResults()
        {
            _view?.Dispose(); _view = null;
            _ctx.Board.ClearContent();
            _finished = true;
            Completed = true;
            _resultMessage = _onFinished?.Invoke(_correct, _questions.Count) ?? "";
            int pct = CourseProgress.PercentOf(_correct, _questions.Count);
            var board = _ctx.Board;
            var c = board.Content;
            Draw.Text(c, _title + " complete", new Vector3(0, 0.45f, -0.01f), 0.05f, Palette.Text);
            Draw.Text(c, $"{_correct} / {_questions.Count}   ({pct}%)", new Vector3(0, 0.28f, -0.01f), 0.09f, pct >= CourseProgress.MasteryPercent ? Palette.Area : Palette.Slope);
            Draw.Text(c, Draw.Wrap(_resultMessage, 70), new Vector3(0, 0.08f, -0.01f), 0.032f, Palette.Text, TextAnchor.UpperCenter);
            WorldButton.Create(c, "Retake with new questions", new Vector3(-0.4f, -0.45f, -0.02f), new Vector2(0.7f, 0.11f), _ctx.Palette, Begin);
            Draw.Text(c, "or press Next to continue", new Vector3(0.35f, -0.45f, -0.01f), 0.026f, Palette.Muted, TextAnchor.MiddleLeft);
        }

        public override bool OnNextPressed()
        {
            if (_finished) return false;
            if (_showingFeedback) Advance();
            return true;
        }

        private readonly BackGuard _guard = new BackGuard();
        public override bool OnBackPressed() => _guard.Holds(!_finished);
        public override string Hint => _finished ? null : _guard.Hint("this score");

        public override void Tick(LessonContext ctx, float dt) => _view?.Tick();

        public override void Exit(LessonContext ctx)
        {
            _view?.Dispose();
            _view = null;
        }
    }

    /// <summary>
    /// Practice with a typed or spoken answer. Try as often as you like; a wrong answer gets a hint, and after three
    /// tries the answer is shown so you can type it in. The step completes on a correct answer.
    /// </summary>
    public sealed class TypedPracticeStep : LessonStep
    {
        private readonly Question _q;
        private readonly System.Random _rng = new System.Random();
        private QuestionView _view;
        private int _tries;

        public TypedPracticeStep(Question q) { _q = q; }

        public override string Title => "Practice: " + _q.Skill;
        public override string Instructions =>
            "Answer the question on the board. Type it with the keypad, or press Speak and say it.\n\n" +
            "Try as often as you need. Get it right to continue.";
        public override bool RequiredToContinue => true;
        public override string Readout => Completed ? $"Correct{(_tries > 1 ? $" after {_tries} tries" : " first time")}!" : "Practice";

        public override void Enter(LessonContext ctx)
        {
            Completed = false; _tries = 0;
            _view = new QuestionView(ctx, QuestionView.Layout.FullBoard(ctx.Board), _q, "Practice", _rng, "Check");
            _view.TextSubmitted += OnSubmit;
        }

        private void OnSubmit(string text)
        {
            if (Completed) return;
            var r = _q.Check(text);
            if (!r.Understood) { _view.Pad.SetStatus(r.Note); return; }
            _tries++;
            Debug.Log($"[FeelTheMath] Practice '{_q.Skill}': {(r.Correct ? "right" : "wrong")} ({r.ReadAs})");
            if (_tries == 1) Tutor.RecordAnswer(_q, r.Correct, AnswerSource.Practice);   // the model learns from first tries only, as in training
            if (r.Correct)
            {
                Completed = true;
                _view.Pad.Locked = true;
                _view.ShowFeedback(QuestionView.GradedText(_q, true, r.ReadAs, r.Note), Palette.Area);
                return;
            }
            string msg = $"Not quite. You answered: {r.ReadAs}\n" + (r.Note != null ? r.Note + "\n" : "") + (_q.Hint ?? "Look back at the idea and try again.");
            if (_tries >= 3) msg += $"\n\nThe answer is {_q.CorrectText}. {_q.Explanation}\nType it in to continue.";
            _view.ShowFeedback(msg, Palette.Slope);
        }

        private readonly BackGuard _guard = new BackGuard();
        public override bool OnBackPressed() => _guard.Holds(!Completed && !string.IsNullOrWhiteSpace(_view?.Pad?.Text));
        public override string Hint => Completed ? null : _guard.Hint("your answer");

        public override void Tick(LessonContext ctx, float dt) => _view?.Tick();
        public override void Exit(LessonContext ctx) { _view?.Dispose(); _view = null; }
    }

    /// <summary>
    /// Practice with answer buttons: a wrong pick greys out with a hint, so you can try again; the right one turns
    /// green with the explanation. The step completes on the right answer.
    /// </summary>
    public sealed class ChoicePracticeStep : LessonStep
    {
        private readonly Question _q;
        private readonly System.Random _rng = new System.Random();
        private QuestionView _view;
        private int _tries;

        public ChoicePracticeStep(Question q) { _q = q; }

        public override string Title => "Practice: " + _q.Skill;
        public override string Instructions => "Answer the question on the board: point at an answer and pull the trigger.\n\nTry as often as you need. Get it right to continue.";
        public override bool RequiredToContinue => true;
        public override string Readout => Completed ? $"Correct{(_tries > 1 ? $" after {_tries} tries" : " first time")}!" : "Practice";

        public override void Enter(LessonContext ctx)
        {
            Completed = false; _tries = 0;
            _view = new QuestionView(ctx, QuestionView.Layout.FullBoard(ctx.Board), _q, "Practice", _rng);
            _view.ChoicePicked += OnPick;
        }

        private void OnPick(int choice)
        {
            if (Completed) return;
            _tries++;
            Debug.Log($"[FeelTheMath] Practice '{_q.Skill}': picked choice {choice} ({(choice == 0 ? "right" : "wrong")})");
            if (_tries == 1) Tutor.RecordAnswer(_q, choice == 0, AnswerSource.Practice);
            if (choice == 0)
            {
                Completed = true;
                _view.RevealChoices(0);
                _view.ShowFeedback("Right!  " + _q.Explanation, Palette.Area);
            }
            else
            {
                _view.DisableChoice(choice);
                _view.ShowFeedback("Not quite.  " + (_q.Hint ?? "Look back at the idea.") + "  Try again.", Palette.Slope);
            }
        }

        public override void Tick(LessonContext ctx, float dt) => _view?.Tick();
        public override void Exit(LessonContext ctx) { _view?.Dispose(); _view = null; }
    }

    public static class PracticeStep
    {
        public static LessonStep For(Question q) => q.IsTyped ? (LessonStep)new TypedPracticeStep(q) : new ChoicePracticeStep(q);
    }
}
