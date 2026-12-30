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
    /// One question drawn on the board: a header, the prompt, and either shuffled answer buttons or an
    /// <see cref="AnswerPad"/>. It reports what the learner picked or typed; the step decides what that means.
    /// </summary>
    public sealed class QuestionView
    {
        /// <summary>Board-local layout: the main column, and an optional side column for help and feedback.</summary>
        public struct Layout
        {
            public float Left, Top, Width;
            public float SideLeft, SideWidth;

            /// <summary>The whole board, with a side column to the right of the keypad for typed questions.</summary>
            public static Layout FullBoard(Board board) => new Layout
            {
                Left = -board.Size.x / 2 + 0.05f, Top = board.Size.y / 2 - 0.04f, Width = board.Size.x - 0.1f,
                SideLeft = -board.Size.x / 2 + 0.05f + AnswerPad.Width + 0.1f, SideWidth = board.Size.x - AnswerPad.Width - 0.25f,
            };
        }

        public const float PromptHeight = 0.034f, LineFactor = 1.6f, CharFactor = 0.78f;

        public readonly Question Question;
        public AnswerPad Pad { get; private set; }
        /// <summary>Picked choice, as an index into <see cref="Learning.Question.Choices"/> (0 is the right one).</summary>
        public event Action<int> ChoicePicked;
        public event Action<string> TextSubmitted;

        private readonly Layout _layout;
        private readonly int[] _order;               // display slot -> choice index
        private readonly List<WorldButton> _buttons = new List<WorldButton>();
        private readonly TextMesh _feedback, _help;
        private readonly Palette _palette;
        private Transform _mark;
        private bool _choicesLocked;

        public static int CharsFor(float width, float height) => Mathf.Max(20, Mathf.FloorToInt(width / (CharFactor * height)));

        public QuestionView(LessonContext ctx, Layout layout, Question question, string header, System.Random rng, string submitLabel = "Submit", bool help = true)
        {
            Question = question;
            _layout = layout;
            _palette = ctx.Palette;
            var parent = ctx.Board.Content;
            float y = layout.Top;
            if (!string.IsNullOrEmpty(header))
            {
                Draw.Text(parent, header, new Vector3(layout.Left, y - 0.015f, -0.01f), 0.022f, Palette.Muted, TextAnchor.MiddleLeft);
                y -= 0.055f;
            }
            var prompt = Draw.Wrap(question.Prompt, CharsFor(layout.Width, PromptHeight));
            Draw.Text(parent, prompt, new Vector3(layout.Left, y, -0.01f), PromptHeight, Palette.Text, TextAnchor.UpperLeft);
            int lines = prompt.Split('\n').Length;
            y -= lines * PromptHeight * LineFactor + 0.05f;

            if (question.IsTyped)
            {
                _order = Array.Empty<int>();
                // "1,250" is one number, except where the answer is a list of them.
                Func<string, string> preview = question.Answer.Kind == AnswerKind.NumberList ? null : text => AnswerPad.DefaultPreview(AnswerKey.WithoutThousands(text));
                Pad = new AnswerPad(parent, new Vector3(layout.Left, y, -0.01f), ctx.Palette, submitLabel, preview);
                Pad.Submitted += text => TextSubmitted?.Invoke(text);
                if (layout.SideWidth > 0.2f)
                {
                    int chars = CharsFor(layout.SideWidth, 0.024f);
                    _help = Draw.Text(parent, help ? Draw.Wrap(HelpText, chars) : "", new Vector3(layout.SideLeft, y - 0.02f, -0.01f), 0.024f, Palette.Muted, TextAnchor.UpperLeft);
                    _feedback = Draw.Text(parent, "", new Vector3(layout.SideLeft, y - 0.02f, -0.01f), 0.026f, Palette.Text, TextAnchor.UpperLeft);
                }
                else
                {
                    _feedback = Draw.Text(parent, "", new Vector3(layout.Left, y - AnswerPad.Height - 0.03f, -0.01f), 0.026f, Palette.Text, TextAnchor.UpperLeft);
                }
            }
            else
            {
                _order = Enumerable.Range(0, question.Choices.Count).OrderBy(_ => rng.Next()).ToArray();
                float bw = Mathf.Min(layout.Width, 1.9f);
                float cx = layout.Left + bw / 2;
                int chars = CharsFor(bw - 0.08f, 0.028f);
                for (int slot = 0; slot < _order.Length; slot++)
                {
                    int s = slot;
                    var label = $"{slot + 1}.  " + Draw.Wrap(question.Choices[_order[slot]], chars);
                    var b = WorldButton.Create(parent, label, new Vector3(cx, y - 0.05f - slot * 0.125f, -0.02f), new Vector2(bw, 0.105f), ctx.Palette, () => Pick(s),
                                               label.Contains("\n") ? 0.022f : 0.028f);
                    _buttons.Add(b);
                }
                float fy = y - 0.05f - _order.Length * 0.125f + 0.01f;
                _feedback = Draw.Text(parent, "", new Vector3(layout.Left, fy, -0.01f), 0.026f, Palette.Text, TextAnchor.UpperLeft);
            }
        }

        public const string HelpText =
            "Point at the keys and pull the trigger to type.\n\n" +
            "Or press Speak and say it: \"two x squared plus one\", \"negative three fourths\", \"does not exist\".\n\n" +
            "Write powers as x^2, roots as sqrt(x), and use pi, e^x, ln(x). Fractions are fine: 1/4.";

        /// <summary>Display slot of the right answer.</summary>
        public int CorrectSlot => Array.IndexOf(_order, 0);

        private void Pick(int slot)
        {
            if (_choicesLocked || slot < 0 || slot >= _buttons.Count || !_buttons[slot].Interactable) return;
            ChoicePicked?.Invoke(_order[slot]);
        }

        public void Tick()
        {
            Pad?.Tick();
#if ENABLE_INPUT_SYSTEM
            var kb = Keyboard.current;
            if (kb == null || _choicesLocked || _buttons.Count == 0) return;
            if (kb.digit1Key.wasPressedThisFrame || kb.numpad1Key.wasPressedThisFrame) Pick(0);
            else if (kb.digit2Key.wasPressedThisFrame || kb.numpad2Key.wasPressedThisFrame) Pick(1);
            else if (kb.digit3Key.wasPressedThisFrame || kb.numpad3Key.wasPressedThisFrame) Pick(2);
            else if (kb.digit4Key.wasPressedThisFrame || kb.numpad4Key.wasPressedThisFrame) Pick(3);
#endif
        }

        /// <summary>Puts a frame around the picked choice, for exams that mark nothing until the end. -1 takes it away.</summary>
        public void MarkChoice(int choiceIndex)
        {
            int slot = Array.IndexOf(_order, choiceIndex);
            if (_mark) _mark.gameObject.SetActive(slot >= 0);
            if (slot < 0) return;
            var button = _buttons[slot].transform;
            if (!_mark) _mark = Draw.Shape(PrimitiveType.Quad, button.parent, Vector3.zero, new Vector3(button.localScale.x + 0.02f, button.localScale.y + 0.016f, 1), _palette.Unlit(Palette.Highlight)).transform;
            _mark.localPosition = button.localPosition + new Vector3(0, 0, 0.012f);
        }

        /// <summary>One of the wrong choices that can still be picked, for a hint that crosses it out. -1 when none is left.</summary>
        public int WrongChoice(System.Random rng)
        {
            var wrong = Enumerable.Range(0, _order.Length).Where(slot => _order[slot] != 0 && _buttons[slot].Interactable).Select(slot => _order[slot]).ToList();
            return wrong.Count == 0 ? -1 : wrong[rng.Next(wrong.Count)];
        }

        /// <summary>Greys out one wrong choice so it can't be picked again (practice).</summary>
        public void DisableChoice(int choiceIndex)
        {
            int slot = Array.IndexOf(_order, choiceIndex);
            if (slot >= 0) _buttons[slot].Interactable = false;
        }

        /// <summary>Ends a choice question: the right answer turns green and the rest grey out.</summary>
        public void RevealChoices(int pickedChoice)
        {
            _choicesLocked = true;
            for (int slot = 0; slot < _buttons.Count; slot++)
            {
                bool right = _order[slot] == 0;
                _buttons[slot].Ready = right;
                _buttons[slot].Interactable = right || _order[slot] == pickedChoice;
            }
        }

        public void ShowFeedback(string text, Color color)
        {
            if (_help) _help.text = "";
            if (_feedback == null) return;
            float width = Question.IsTyped && _layout.SideWidth > 0.2f ? _layout.SideWidth : _layout.Width;
            _feedback.text = Draw.Wrap(text, CharsFor(width, 0.026f));
            _feedback.color = color;
        }

        public void Dispose()
        {
            Pad?.Dispose();
            Pad = null;
        }

        /// <summary>Feedback after a graded answer: right or wrong, what was read, the answer, and why.</summary>
        public static string GradedText(Question q, bool correct, string readAs, string note)
        {
            var parts = new List<string> { correct ? "Correct!" : "Not quite." };
            if (q.IsTyped && !string.IsNullOrEmpty(readAs)) parts.Add($"You answered: {readAs}");
            if (!correct || q.IsTyped) parts.Add($"Answer: {q.CorrectText}");
            parts.Add(q.Explanation);
            if (!string.IsNullOrEmpty(note)) parts.Add(note);
            return string.Join("\n", parts);
        }
    }
}
