using System.Collections.Generic;
using FeelTheMath.Core;
using FeelTheMath.Learning;
using FeelTheMath.Learning.Story;
using UnityEngine;

namespace FeelTheMath.Lessons.Story
{
    /// <summary>The lesson of a topic: the idea and the practice of every section, then the words that the verbal exam asks about.</summary>
    internal sealed class StudyPlan
    {
        private const int WordQuestions = 4;

        public readonly LessonStep[] Pages;
        /// <summary>The page on which each section begins; the last entry is for the words of the topic.</summary>
        public readonly int[] StartOf;

        public StudyPlan(StoryTopic topic)
        {
            var pages = new List<StudyPage>();
            var starts = new List<int>();
            var sections = topic.Unit.Sections;
            void Add(LessonStep page) => pages.Add(new StudyPage(topic, pages.Count, page));
            for (int i = 0; i < sections.Count; i++)
            {
                starts.Add(pages.Count);
                Add(new ConceptStep(sections[i], i + 1, sections.Count));
                for (int k = 0; k < sections[i].Practice.Count; k++) Add(new StoryPracticeStep(topic, i, sections[i].Practice[k], k == sections[i].Practice.Count - 1));
            }
            starts.Add(pages.Count);
            Add(new WordsStep(topic));
            for (int k = 0; k < WordQuestions; k++) Add(new StoryPracticeStep(topic, sections.Count, null, k == WordQuestions - 1));
            pages[pages.Count - 1].IsLast = true;
            Pages = pages.ToArray();
            StartOf = starts.ToArray();
        }
    }

    /// <summary>
    /// A page of a story lesson: any lesson step, with the study clock running. When the 50 minutes are over it stays as
    /// long as the learner wants, but Next goes to the doodle board first, and from there to the next page.
    /// </summary>
    internal sealed class StudyPage : LessonStep
    {
        private readonly StoryTopic _topic;
        private readonly int _index;
        private readonly LessonStep _page;

        public StudyPage(StoryTopic topic, int index, LessonStep page) { _topic = topic; _index = index; _page = page; }

        public bool IsLast { get; set; }
        private static StudyClock Clock => StoryMode.Progress.Clock;

        public override string Title => _page.Title;
        public override string Instructions => _page.Instructions;
        public override string Readout => _page.Readout.Length == 0 ? StoryMode.Status : $"{_page.Readout}     ·     {StoryMode.Status}";
        public override bool OnBackPressed() => _page.OnBackPressed();
        public override Thumbstick Thumbstick => _page.Thumbstick;
        public override bool PhonePoints(LessonContext ctx, List<Vector3> points) => _page.PhonePoints(ctx, points);
        /// <summary>What B would lose comes first, even when it is time for a break.</summary>
        public override string Hint => (_page as StoryPracticeStep)?.HoldHint ?? (Clock.BreakDue ? $"{StoryRules.StudyMinutes} minutes are up. Next: time to doodle." : _page.Hint ?? "Next goes on, Back goes to the page before.");

        public override void Enter(LessonContext ctx)
        {
            Clock.EndBreak();   // whoever opens a lesson is done doodling
            _page.Enter(ctx);
            Completed = _page.Completed;
        }

        public override void Tick(LessonContext ctx, float dt)
        {
            Clock.Study(dt);
            _page.Tick(ctx, dt);
            Completed = _page.Completed;
        }

        public override bool OnNextPressed()
        {
            if (_page.OnNextPressed()) return true;
            if (!Clock.BreakDue) return false;
            StoryMode.Doodle(() => { if (IsLast) StoryMode.Show(_topic); else StoryMode.Study(_topic, _index + 1); });
            return true;
        }

        public override void Exit(LessonContext ctx)
        {
            Clock.Save();
            _page.Exit(ctx);
        }
    }

    /// <summary>
    /// A practice question. A right answer earns credits, however many tries it took; the hint costs some. After three wrong
    /// ones the answer is shown, and then it earns nothing. Nobody has to get it right to go on: that is what the exams are for.
    /// </summary>
    public sealed class StoryPracticeStep : LessonStep
    {
        private const int Tries = 3;

        private readonly StoryTopic _topic;
        private readonly int _section;
        private readonly Question _given;
        private readonly bool _last;
        private readonly System.Random _rng = new System.Random();
        private Question _q;
        private QuestionView _view;
        private WorldButton _buy;
        private int _tries;
        private bool _hinted, _over;

        /// <param name="section">The section it belongs to; one past the last stands for the words of the topic.</param>
        /// <param name="question">Null asks about one of the words, another one every time.</param>
        /// <param name="last">The last question of the section: whoever gets it right has studied it.</param>
        public StoryPracticeStep(StoryTopic topic, int section, Question question, bool last) { _topic = topic; _section = section; _given = question; _last = last; }

        public override string Title => "Practice: " + (_given == null ? "words of this topic" : _topic.Unit.Sections[_section].Title);
        public override string Instructions =>
            (_given != null && _given.IsTyped ? "Answer the question on the board: type it with the keypad, or press Speak and say it." : "Answer the question on the board: point at an answer and pull the trigger.") +
            $"\n\nA right answer earns {StoryRules.CreditsPerAnswer} credits, however many tries it takes.\n\nStuck? A hint costs {StoryRules.HintPrice} credits. After {Tries} wrong tries you see the answer. Or press Next to skip the question.";
        public override string Hint => _over ? "Press Next to go on." : HoldHint;

        private readonly BackGuard _guard = new BackGuard();
        public override bool OnBackPressed() => _guard.Holds(!_over && !string.IsNullOrWhiteSpace(_view?.Pad?.Text));
        internal string HoldHint => _over ? null : _guard.Hint("your answer");

        public override void Enter(LessonContext ctx)
        {
            Completed = _hinted = _over = false;
            _tries = 0;
            _q = _given ?? StoryMode.Exams.DrawWord(_topic);
            _view = new QuestionView(ctx, QuestionView.Layout.FullBoard(ctx.Board), _q, "Practice", _rng, "Check");
            _view.TextSubmitted += Typed;
            _view.ChoicePicked += Picked;
            _buy = WorldButton.Create(ctx.Board.Content, $"Hint: {StoryRules.HintPrice} credits", new Vector3(0.83f, -0.595f, -0.02f), new Vector2(0.52f, 0.1f), ctx.Palette, BuyHint, 0.03f);
            Refresh();
        }

        private void Refresh() => _buy.Interactable = !_hinted && !_over && StoryMode.Progress.CanBuyHint;

        private void Typed(string text)
        {
            if (_over) return;
            var r = _q.Check(text);
            if (!r.Understood) { _view.Pad.SetStatus(r.Note); return; }   // a typo is no try
            if (!Judge(r.Correct)) { _view.ShowFeedback($"Not quite. You answered: {r.ReadAs}" + (r.Note == null ? "" : "\n" + r.Note) + "\n\nTry again.", Palette.Slope); return; }
            _view.Pad.Locked = true;
            _view.ShowFeedback(r.Correct ? $"{Earned}\nYou answered: {r.ReadAs}\nAnswer: {_q.CorrectText}\n{_q.Explanation}" + (r.Note == null ? "" : "\n" + r.Note) : $"The answer is {_q.CorrectText}.\n{_q.Explanation}", r.Correct ? Palette.Area : Palette.Slope);
        }

        private void Picked(int choice)
        {
            if (_over) return;
            bool right = choice == 0;
            if (!Judge(right)) { _view.DisableChoice(choice); _view.ShowFeedback("Not quite. Try again.", Palette.Slope); return; }
            _view.RevealChoices(choice);
            _view.ShowFeedback((right ? $"{Earned}  " : "The green one is right.  ") + _q.Explanation, right ? Palette.Area : Palette.Slope);
        }

        private static string Earned => $"Right! +{StoryRules.CreditsPerAnswer} credits.";

        /// <summary>Counts a try. Returns true when the question is over: answered, or the last try was wrong, too.</summary>
        private bool Judge(bool right)
        {
            _tries++;
            Debug.Log($"[FeelTheMath] Story practice {_q.Id}: {(right ? "right" : "wrong")}, try {_tries}");
            if (_tries == 1) Tutor.RecordAnswer(_q, right, AnswerSource.Practice);
            _over = right || _tries >= Tries;
            Completed = right;
            if (right)
            {
                StoryMode.Progress.Earn(1);
                if (_last) StoryMode.Progress.MarkStudied(_topic, _section);
            }
            Refresh();
            return _over;
        }

        private void BuyHint()
        {
            if (_hinted || _over || !StoryMode.Progress.BuyHint()) return;
            _hinted = true;
            if (_q.IsTyped || _q.Hint != null) _view.ShowFeedback("Hint: " + StoryHints.For(_q), Palette.Highlight);
            else
            {
                _view.DisableChoice(_view.WrongChoice(_rng));
                _view.ShowFeedback("One wrong answer is crossed out.", Palette.Highlight);
            }
            Refresh();
        }

        public override void Tick(LessonContext ctx, float dt) => _view?.Tick();
        public override void Exit(LessonContext ctx) { _view?.Dispose(); _view = null; }
    }

    /// <summary>The words of a topic and what they mean. The verbal exam asks about two of them.</summary>
    internal sealed class WordsStep : LessonStep
    {
        private readonly StoryTopic _topic;
        public WordsStep(StoryTopic topic) { _topic = topic; Completed = true; }

        public override string Title => "Words of this topic";
        public override string Instructions =>
            "The verbal exam asks you to explain an idea of this topic, two of these words, and what the math is good for.\n\n" +
            "Cover the board in your mind and say each word in your own words, out loud. If you get stuck, that is the one to read again.\n\nThen press Next: a few quick questions about them.";

        public override void Enter(LessonContext ctx)
        {
            var c = ctx.Board.Content;
            float left = -ctx.Board.Size.x / 2 + 0.06f, top = ctx.Board.Size.y / 2 - 0.04f;
            Draw.Text(c, "What they mean", new Vector3(left, top, -0.01f), 0.026f, Palette.Curve, TextAnchor.MiddleLeft);
            const float width = 1.02f, pitch = 0.305f;
            int rows = (_topic.Talk.Terms.Count + 1) / 2;
            for (int i = 0; i < _topic.Talk.Terms.Count; i++)
            {
                var term = _topic.Talk.Terms[i];
                float x = left + i / rows * 1.14f, y = top - 0.06f - i % rows * pitch;
                Draw.Text(c, term.Word, new Vector3(x, y, -0.01f), 0.036f, Palette.Highlight, TextAnchor.UpperLeft);
                var meaning = Draw.Text(c, "", new Vector3(x, y - 0.062f, -0.01f), 0.031f, Palette.Text, TextAnchor.UpperLeft);
                Draw.Fit(meaning, term.Meaning, width, 0.031f, 0.026f, maxTall: pitch - 0.09f);
            }
        }
    }
}
