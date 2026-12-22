using System;
using System.Collections.Generic;
using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace FeelTheMath.Core
{
    /// <summary>
    /// "Check yourself": a multiple-choice question after an activity. Answers are buttons on the board; a wrong
    /// answer explains why and greys out, so the learner can try again. The step completes on the right answer.
    /// Any module can use it; the optional picture callback draws on the left part of the board.
    /// </summary>
    public sealed class ChoiceQuizStep : LessonStep
    {
        public sealed class Choice
        {
            public readonly string Text, Feedback;
            public readonly bool Correct;
            public Choice(string text, bool correct, string feedback) { Text = text; Correct = correct; Feedback = feedback; }
        }

        private readonly string _title, _question;
        private readonly Choice[] _choices;
        private readonly Action<LessonContext, Board> _picture;
        private readonly List<WorldButton> _buttons = new List<WorldButton>();
        private TextMesh _feedback;
        private float _feedbackWidth;
        private int _tries;

        public ChoiceQuizStep(string title, string question, Action<LessonContext, Board> picture, params Choice[] choices)
        {
            _title = title; _question = question; _picture = picture; _choices = choices;
        }

        /// <summary>When true, Next stays off until the right answer is picked (mastery practice).</summary>
        public bool Required { get; set; }
        public override bool RequiredToContinue => Required;

        public override string Title => _title;
        public override string Instructions => _question + "\n\nPoint at an answer and pull the trigger.";
        public override string Readout => Completed ? $"Correct{(_tries > 1 ? $" after {_tries} tries" : " first time")}!" : "Check yourself";

        /// <summary>Picture area on the board, as a fraction of the board (left part).</summary>
        public static readonly Rect PictureArea = new Rect(0.05f, 0.12f, 0.5f, 0.72f);
        private const float FeedbackHeight = 0.03f;

        public override void Enter(LessonContext ctx)
        {
            Completed = false; _tries = 0; _buttons.Clear();
            var board = ctx.Board;
            bool hasPicture = _picture != null;
            if (hasPicture) _picture(ctx, board);

            float colX = hasPicture ? 0.32f * board.Size.x : 0f;
            float width = hasPicture ? 0.36f * board.Size.x : 0.6f * board.Size.x;
            float top = 0.3f * board.Size.y;
            for (int i = 0; i < _choices.Length; i++)
            {
                int index = i;
                var pos = new Vector3(colX, top - i * 0.16f, -0.02f);
                var b = WorldButton.Create(board.Content, $"{i + 1}.  {_choices[i].Text}", pos, new Vector2(width, 0.12f), ctx.Palette, () => Answer(index));
                _buttons.Add(b);
            }
            float fy = top - _choices.Length * 0.16f - 0.02f;
            _feedback = Draw.Text(board.Content, "", new Vector3(colX - width / 2, fy, -0.01f), FeedbackHeight, Palette.Text, TextAnchor.UpperLeft);
            _feedbackWidth = width;
        }

        public override void Tick(LessonContext ctx, float dt)
        {
#if ENABLE_INPUT_SYSTEM
            var kb = Keyboard.current;
            if (kb == null || Completed) return;
            if (kb.digit1Key.wasPressedThisFrame || kb.numpad1Key.wasPressedThisFrame) Answer(0);
            else if (kb.digit2Key.wasPressedThisFrame || kb.numpad2Key.wasPressedThisFrame) Answer(1);
            else if (kb.digit3Key.wasPressedThisFrame || kb.numpad3Key.wasPressedThisFrame) Answer(2);
            else if (kb.digit4Key.wasPressedThisFrame || kb.numpad4Key.wasPressedThisFrame) Answer(3);
#endif
        }

        private void Answer(int index)
        {
            if (Completed || index < 0 || index >= _choices.Length || !_buttons[index].Interactable) return;
            _tries++;
            var c = _choices[index];
            Debug.Log($"[FeelTheMath] Quiz '{_title}': answered {index + 1} ({(c.Correct ? "right" : "wrong")})");
            if (c.Correct)
            {
                Completed = true;
                for (int i = 0; i < _buttons.Count; i++) { _buttons[i].Ready = i == index; _buttons[i].Interactable = i == index; }
                SetFeedback("Right!  " + c.Feedback, Palette.Area);
            }
            else
            {
                _buttons[index].Interactable = false;
                SetFeedback("Not quite.  " + c.Feedback + "  Try again.", Palette.Slope);
            }
        }

        private void SetFeedback(string text, Color color)
        {
            if (_feedback == null) return;
            _feedback.text = Draw.WrapTo(text, _feedbackWidth, FeedbackHeight);
            _feedback.color = color;
        }
    }

    /// <summary>
    /// "Check yourself" by pointing: the learner points at a spot on a plotted curve and pulls the trigger.
    /// The step grades the x they picked, draws the tangent there as feedback, and completes on a correct spot.
    /// </summary>
    public sealed class PointQuizStep : LessonStep
    {
        private readonly string _title, _question;
        private readonly Func<double, double> _f;
        private readonly Rect _domain;
        private readonly Func<double, bool> _isCorrect;
        private readonly Func<double, string> _feedback;
        private Plot2D _plot;
        private Transform _marker;
        private LineRenderer _tangent;
        private TextMesh _text;
        private int _tries;

        /// <param name="feedback">Explanation for a picked x (shown for both right and wrong picks).</param>
        public PointQuizStep(string title, string question, Func<double, double> f, Rect domain,
                             Func<double, bool> isCorrect, Func<double, string> feedback)
        {
            _title = title; _question = question; _f = f; _domain = domain; _isCorrect = isCorrect; _feedback = feedback;
        }

        /// <summary>When true, Next stays off until a correct spot is picked (mastery practice).</summary>
        public bool Required { get; set; }
        public override bool RequiredToContinue => Required;

        public override string Title => _title;
        public override string Instructions => _question + "\n\nPoint at the curve and pull the trigger to answer. You can try as often as you like.";
        public override string Readout => Completed ? $"Correct{(_tries > 1 ? $" after {_tries} tries" : " first time")}!" : "Check yourself";

        public override void Enter(LessonContext ctx)
        {
            Completed = false; _tries = 0;
            _plot = ctx.Board.AddPlot("Quiz", new Rect(0.07f, 0.22f, 0.86f, 0.7f), _domain);
            _plot.Axes("x", "f(x)", 1, 1);
            _plot.Curve(_f, Palette.Curve, 0.012f);
            _tangent = Draw.Line(_plot.Root, Palette.Slope, 0.008f);
            _tangent.enabled = false;
            _marker = Draw.Shape(PrimitiveType.Sphere, _plot.Root, Vector3.zero, Vector3.one * 0.05f, ctx.Palette.Unlit(Palette.Highlight)).transform;
            _marker.gameObject.SetActive(false);
            _text = Draw.Text(ctx.Board.Content, "", new Vector3(0, -0.36f * ctx.Board.Size.y, -0.01f), 0.032f, Palette.Text);
        }

        public override void Tick(LessonContext ctx, float dt)
        {
            var input = ctx.Input;
            if (Completed || !input.TriggerDown || input.TriggerConsumed) return;
            if (!_plot.TryPointer(input, out var p, 0.3f)) return;
            double x = Maths.Calculus.Clamp(p.x, _domain.xMin, _domain.xMax);
            Pick(x);
        }

        private void Pick(double x)
        {
            _tries++;
            double y = _f(x);
            bool ok = _isCorrect(x);
            Debug.Log($"[FeelTheMath] Quiz '{_title}': picked x={x:F2} ({(ok ? "right" : "wrong")})");
            _marker.gameObject.SetActive(true);
            _marker.localPosition = _plot.Local(x, y, 2f);
            _tangent.enabled = true;
            _plot.SetSlopeLine(_tangent, x, y, Maths.Calculus.Derivative(_f, x), 0.9);
            _text.text = Draw.Wrap((ok ? "Right!  " : "Not quite.  ") + _feedback(x), 72);
            _text.color = ok ? Palette.Area : Palette.Slope;
            if (ok) Completed = true;
        }
    }
}
