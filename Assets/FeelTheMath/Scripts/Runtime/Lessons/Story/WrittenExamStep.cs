using System;
using System.Collections.Generic;
using System.Linq;
using FeelTheMath.Core;
using FeelTheMath.Learning;
using FeelTheMath.Learning.Story;
using UnityEngine;

namespace FeelTheMath.Lessons.Story
{
    /// <summary>
    /// The multiple-choice exam and the short-answer exam of a topic. There is no time limit, nothing is marked until the
    /// learner hands it in, and whoever leaves early leaves no trace. Hints cost credits.
    /// </summary>
    public sealed class WrittenExamStep : LessonStep
    {
        private enum Part { Rules, Questions, Results }

        /// <summary>A question, and what the learner has done with it so far.</summary>
        private sealed class Item
        {
            public Question Question;
            public int Seed;   // the choices stand in the same order whenever the learner comes back
            public int Picked = -1;
            public string Typed = "";
            public readonly List<int> CrossedOut = new List<int>();
            public string Hint;
            public bool Right;
            public bool Answered => Question.IsTyped ? Typed.Length > 0 : Picked >= 0;
        }

        private const float ConfirmSeconds = 5;
        private readonly StoryTopic _topic;
        private readonly StoryExam _exam;
        private readonly IReadOnlyList<Question> _given;
        private readonly System.Random _rng = new System.Random();

        private LessonContext _ctx;
        private Part _part;
        private List<Item> _items = new List<Item>();
        private int _index;
        private QuestionView _view;
        private readonly List<WorldButton> _grid = new List<WorldButton>();
        private WorldButton _next, _handIn, _leave, _buy;
        private TextMesh _credits;
        private float _confirmUntil;
        private bool _sureToHandIn, _sureToLeave;
        private StoryResult _result;
        private Action _goOn;
        private readonly List<int> _reviewFrom = new List<int>();   // where each page of the review begins, in the list of misses
        private int _reviewPage;

        /// <param name="questions">What to ask; null draws the questions anew for every try.</param>
        public WrittenExamStep(StoryTopic topic, StoryExam exam, IReadOnlyList<Question> questions = null) { _topic = topic; _exam = exam; _given = questions; }

        public override string Title => StoryMode.NameOf(_exam);
        public override bool LocksNavigation => _part == Part.Questions;
        public override string Hint => _part == Part.Questions ? null : _part == Part.Rules ? "Back leads to the topic." : "Next does what is green.";
        public override string Instructions => _part == Part.Results
            ? "The board shows your grade and every question you missed, with the right answer."
            : _part == Part.Rules ? $"An exam about \"{_topic.Title}\".\n\nRead the rules on the board. When you are ready, press Begin."
            : (_exam == StoryExam.Choice ? "Pick one answer. The yellow frame shows which one you have picked, and you can change it.\n\n" : "Type each answer or say it, then press Save & next.\n\n") +
              "The numbers on the right lead to the other questions: the green ones have an answer. Nothing is marked until you press Hand in.\n\n" +
              $"A hint costs {StoryRules.HintPrice} credits.";
        public override string Readout => _part == Part.Questions ? $"Question {_index + 1} of {_items.Count}     ·     {_items.Count(i => i.Answered)} answered     ·     {StoryMode.Progress.Credits} credits" : "";

        private Item Now => _items[_index];

        public override void Enter(LessonContext ctx)
        {
            _ctx = ctx;
            ShowRules();
        }

        private void ShowRules()
        {
            Completed = false;
            _part = Part.Rules;
            Clear();
            ExamPages.Rules(_ctx, _topic, _exam, Begin);
            _ctx.Panel.Show(Title, Instructions, Where);
        }

        private string Where => $"Story mode  ·  {_topic.Course.Title}";

        private void Begin()
        {
            var questions = _given ?? (_exam == StoryExam.Choice ? StoryMode.Exams.DrawChoice(_topic) : StoryMode.Exams.DrawShort(_topic));
            _items = questions.Select(q => new Item { Question = q, Seed = _rng.Next() }).ToList();
            _part = Part.Questions;
            _ctx.Panel.Show(Title, Instructions, Where);
            Debug.Log($"[FeelTheMath] Story exam {_topic.Key} {_exam}: {_items.Count} questions");
            Go(0);
        }

        // ------------------------------------------------------------------ the questions

        private void Go(int index)
        {
            _index = Mathf.Clamp(index, 0, _items.Count - 1);
            Clear();
            var board = _ctx.Board;
            var c = board.Content;
            float left = -board.Size.x / 2 + 0.05f, side = board.Size.x / 2 - 0.55f, top = board.Size.y / 2;
            var item = Now;
            var layout = new QuestionView.Layout { Left = left, Top = top - 0.04f, Width = side - left - 0.08f };
            _view = new QuestionView(_ctx, layout, item.Question, $"Question {_index + 1} of {_items.Count}", new System.Random(item.Seed), "Save & next", help: false);
            if (item.Question.IsTyped)
            {
                _view.Pad.SetText(item.Typed);
                _view.TextSubmitted += _ => { Save(); NextOpen(); };
                if (item.Hint != null) _view.ShowFeedback("Hint: " + item.Hint, Palette.Highlight);
            }
            else
            {
                foreach (int choice in item.CrossedOut) _view.DisableChoice(choice);
                _view.MarkChoice(item.Picked);
                _view.ChoicePicked += choice => { item.Picked = choice; _view.MarkChoice(choice); };
                if (item.CrossedOut.Count > 0) _view.ShowFeedback(item.CrossedOut.Count == 1 ? "One wrong answer is crossed out." : $"{item.CrossedOut.Count} wrong answers are crossed out.", Palette.Highlight);
            }

            Draw.Text(c, "Questions", new Vector3(side, top - 0.055f, -0.01f), 0.024f, Palette.Muted, TextAnchor.MiddleLeft);
            const float cell = 0.12f, row = 0.095f;
            float x0 = side + cell / 2, y0 = top - 0.13f;
            for (int i = 0; i < _items.Count; i++)
            {
                int n = i;
                _grid.Add(WorldButton.Create(c, (i + 1).ToString(), new Vector3(x0 + i % 4 * cell, y0 - i / 4 * row, -0.02f), new Vector2(cell - 0.015f, 0.08f), _ctx.Palette, () => Leave(() => Go(n)), 0.028f));
            }
            Draw.Shape(PrimitiveType.Quad, c, _grid[_index].transform.localPosition + new Vector3(0, 0, 0.012f), new Vector3(cell + 0.004f, 0.098f, 1), _ctx.Palette.Unlit(Palette.Highlight));

            float mid = side + 0.235f, y = y0 - (_items.Count + 3) / 4 * row - 0.03f;
            WorldButton.Create(c, "< Prev", new Vector3(side + 0.115f, y, -0.02f), new Vector2(0.22f, 0.095f), _ctx.Palette, () => Leave(() => Go(_index - 1)), 0.028f).Interactable = _index > 0;
            _next = WorldButton.Create(c, "Next >", new Vector3(side + 0.355f, y, -0.02f), new Vector2(0.22f, 0.095f), _ctx.Palette, () => Leave(() => Go(_index + 1)), 0.028f);
            _next.Interactable = _index < _items.Count - 1;
            _handIn = WorldButton.Create(c, HandInLabel, new Vector3(mid, y - 0.125f, -0.02f), new Vector2(0.46f, 0.105f), _ctx.Palette, HandIn, 0.03f);
            _buy = WorldButton.Create(c, $"Hint: {StoryRules.HintPrice} credits", new Vector3(mid, y - 0.28f, -0.02f), new Vector2(0.46f, 0.105f), _ctx.Palette, BuyHint, 0.03f);
            _credits = Draw.Text(c, CreditsText, new Vector3(mid, y - 0.36f, -0.01f), 0.025f, Palette.Muted);
            _leave = WorldButton.Create(c, LeaveLabel, new Vector3(mid, y - 0.5f, -0.02f), new Vector2(0.46f, 0.085f), _ctx.Palette, LeaveExam, 0.026f);
            _sureToHandIn = _sureToLeave = false;
            Light();
        }

        private static string CreditsText => $"You have {StoryMode.Progress.Credits}.";
        private const string HandInLabel = "Hand in", LeaveLabel = "Leave the exam";

        /// <summary>Which buttons are green, and whether a hint can be bought.</summary>
        private void Light()
        {
            bool typed = Now.Question.IsTyped, here = typed ? !string.IsNullOrWhiteSpace(_view.Pad.Text) : Now.Answered;
            for (int i = 0; i < _items.Count; i++) _grid[i].Ready = i == _index ? here : _items[i].Answered;
            bool all = here && _items.All(i => i == Now || i.Answered);
            _handIn.Ready = all;
            _next.Ready = !typed && here && !all;   // typed answers have their own green key
            _buy.Interactable = StoryMode.Progress.CanBuyHint && (typed ? Now.Hint == null : Now.CrossedOut.Count < StoryRules.HintsPerChoice);
        }

        private void Save() { if (_view?.Pad != null) Now.Typed = _view.Pad.Text.Trim(); }

        /// <summary>Keeps the answer and goes on, but not before the learner has seen what was understood of a spoken one.</summary>
        private void Leave(Action go)
        {
            if (_view?.Pad != null && _view.Pad.FinishSpeaking(() => Leave(go))) return;
            Save();
            go();
        }

        /// <summary>The next question without an answer; if there is none, this one stays.</summary>
        private void NextOpen()
        {
            for (int k = 1; k <= _items.Count; k++)
            {
                int i = (_index + k) % _items.Count;
                if (!_items[i].Answered) { Go(i); return; }
            }
            Go(_index);
            _view.Pad?.SetStatus("Every question has an answer. Check them, or press Hand in.");
        }

        private void BuyHint()
        {
            var item = Now;
            if (!_buy.Interactable || !StoryMode.Progress.BuyHint()) return;
            Debug.Log($"[FeelTheMath] Hint bought for {item.Question.Id}");
            if (item.Question.IsTyped) item.Hint = StoryHints.For(item.Question);
            else
            {
                int wrong = _view.WrongChoice(_rng);
                item.CrossedOut.Add(wrong);
                if (item.Picked == wrong) item.Picked = -1;
            }
            // Finishing to listen would keep the page until the learner has checked the words, and the hint is paid for.
            if (_view.Pad != null && _view.Pad.Listening)
            {
                _view.ShowFeedback("Hint: " + item.Hint, Palette.Highlight);
                _credits.text = CreditsText;
                Light();
                return;
            }
            Save();
            Go(_index);   // draws the hint
        }

        private void HandIn()
        {
            if (_view?.Pad != null && _view.Pad.FinishSpeaking(HandIn)) return;
            Save();
            int open = _items.Count(i => !i.Answered);
            if (open > 0 && !_sureToHandIn)
            {
                _sureToHandIn = true;
                _confirmUntil = Time.time + ConfirmSeconds;
                _handIn.Label = $"{open} open. Sure?";
                return;
            }
            Grade();
        }

        private void LeaveExam()
        {
            if (!_sureToLeave)
            {
                _sureToLeave = true;
                _confirmUntil = Time.time + ConfirmSeconds;
                _leave.Label = "Sure? Press again";
                return;
            }
            Debug.Log("[FeelTheMath] Left the exam");
            _part = Part.Rules;
            StoryMode.Show(_topic);
        }

        // ------------------------------------------------------------------ the grade

        private void Grade()
        {
            foreach (var i in _items)
            {
                i.Right = i.Question.IsTyped ? i.Answered && i.Question.Check(i.Typed).Correct : i.Picked == 0;
                Tutor.RecordAnswer(i.Question, i.Right, AnswerSource.Exam);
            }
            _result = StoryMode.Progress.Record(_topic, _exam, _items.Count(i => i.Right), _items.Count);
            Debug.Log($"[FeelTheMath] Story exam {_topic.Key} {_exam}: {_result.Right}/{_result.Total}");
            _part = Part.Results;
            Completed = _result.Passed;
            _reviewFrom.Clear();
            _reviewPage = 0;
            _ctx.Panel.Show(Title, Instructions, Where);
            ShowResults();
        }

        private void ShowResults()
        {
            Clear();
            _goOn = ExamPages.Outcome(_ctx, _topic, _exam, _result, ShowRules);
            var c = _ctx.Board.Content;
            const float x = ExamPages.ReviewLeft, width = ExamPages.ReviewWidth, letters = 0.026f;
            var missed = Enumerable.Range(0, _items.Count).Where(i => !_items[i].Right).ToList();
            if (missed.Count == 0)
            {
                Draw.Text(c, "Every question right!", new Vector3(x, 0.53f, -0.01f), 0.045f, Palette.Area, TextAnchor.MiddleLeft);
                return;
            }
            // As many as fit on a page; the next page begins with the first that doesn't.
            if (_reviewFrom.Count == 0) _reviewFrom.Add(0);
            float y = ExamPages.ReviewTop;
            int k = _reviewFrom[_reviewPage];
            for (; k < missed.Count; k++)
            {
                var text = Draw.Text(c, "", new Vector3(x, y, -0.01f), letters, Palette.Text, TextAnchor.UpperLeft);
                float tall = Draw.Fit(text, Review(missed[k]), width, letters, letters);
                if (y - tall < ExamPages.ReviewBottom && k > _reviewFrom[_reviewPage]) { text.gameObject.SetActive(false); Draw.Discard(text.gameObject); break; }
                y -= tall + 0.04f;
            }
            bool more = k < missed.Count;
            if (more && _reviewFrom.Count == _reviewPage + 1) _reviewFrom.Add(k);
            Draw.Text(c, $"To look at again: {missed.Count} of {_items.Count}", new Vector3(x, 0.605f, -0.01f), 0.026f, Palette.Muted, TextAnchor.MiddleLeft);
            if (_reviewPage > 0) WorldButton.Create(c, "< Back", new Vector3(x + 0.36f, -0.59f, -0.02f), new Vector2(0.34f, 0.09f), _ctx.Palette, () => { _reviewPage--; ShowResults(); }, 0.028f);
            if (more) WorldButton.Create(c, "More >", new Vector3(x + 0.76f, -0.59f, -0.02f), new Vector2(0.34f, 0.09f), _ctx.Palette, () => { _reviewPage++; ShowResults(); }, 0.028f);
        }

        private string Review(int i)
        {
            var item = _items[i];
            var q = item.Question;
            string yours = !item.Answered ? "no answer" : q.IsTyped ? item.Typed : q.Choices[item.Picked];
            return $"{i + 1}. {q.Prompt}\nYou: {yours}\nRight: {q.CorrectText}" +
                   (q.SkillKey.EndsWith(".terms", StringComparison.Ordinal) ? "" : "\n" + q.Explanation);   // a word and its meaning say it all
        }

        // ------------------------------------------------------------------ frame

        public override bool OnNextPressed()
        {
            if (_part == Part.Rules) Begin();
            else if (_part == Part.Results) _goOn();
            else if (Now.Question.IsTyped) _view.Pad.Submit();
            else if (Now.Answered) NextOpen();
            return true;
        }

        public override void Tick(LessonContext ctx, float dt)
        {
            if (_part != Part.Questions) return;
            _view.Tick();
            if (_part != Part.Questions) return;   // Enter may have handed it in
            if ((_sureToHandIn || _sureToLeave) && Time.time > _confirmUntil)
            {
                _sureToHandIn = _sureToLeave = false;
                _handIn.Label = HandInLabel;
                _leave.Label = LeaveLabel;
            }
            Light();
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
