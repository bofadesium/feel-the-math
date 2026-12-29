using System;
using FeelTheMath.Core;
using FeelTheMath.Learning.Story;
using UnityEngine;

namespace FeelTheMath.Lessons.Story
{
    /// <summary>
    /// The doodle board: ten minutes of drawing after fifty minutes at the books, or whenever the learner likes. Hold the
    /// trigger and draw. The drawing stays until the app closes.
    /// </summary>
    public sealed class DoodleStep : LessonStep
    {
        private static readonly Rect Area = Rect.MinMaxRect(-1.17f, -0.69f, 0.82f, 0.685f);
        private static readonly Color[] Chalks = { Palette.Chalk, Palette.Highlight, Palette.Curve, Palette.Slope, Palette.Area, Palette.Solid };
        private const float Thin = 0.009f, Thick = 0.024f, EraserSize = 0.045f, Follow = 30;

        private static readonly string[] Ideas =
        {
            "A snail. Its shell grows by nearly the same factor with every turn.",
            "The observatory at night, with as many stars as you like.",
            "A cat, in one line, without lifting the chalk.",
            "A snowflake. Press the mirror button until it says Snowflake, then draw any squiggle near the middle.",
            "Professor Quill, the way you imagine them.",
            "A robot made of nothing but triangles.",
            "A tree. Every branch splits into two smaller ones, until the chalk is thicker than the twigs.",
            "A spiral that never touches itself.",
            "A maze with exactly one way out.",
            "A face, with the mirror on.",
            "The moon, with a house on it.",
            "Your name, in letters as round as you can make them.",
            "The function you like best, as an animal.",
            "A tile that would cover the whole board without gaps.",
            "A planet with rings, and somebody who lives there.",
            "The thing you find hardest in math, as a monster. Then give it a silly hat.",
        };

        private static Doodle _drawing;
        private static int _idea = -1;
        private readonly Action _back;

        private LessonContext _ctx;
        private Transform _content, _frame, _eraserMark;
        private readonly Vector3[] _chalkAt = new Vector3[Chalks.Length];
        private WorldButton _eraser, _line, _mirror, _undo, _wipe, _done;
        private bool _erasing, _down;
        private Vector2 _at;   // where the chalk is: it follows the pointer smoothly, so a trembling hand draws a calm line

        public DoodleStep(Action back) { _back = back; }

        private static StudyClock Clock => StoryMode.Progress.Clock;

        public override string Title => "Doodle break";
        public override string Instructions =>
            $"Hold the trigger and draw, anything at all. {StoryRules.DoodleMinutes} minutes of this, and your head has room again.\n\n" +
            "If you want an idea:\n" + Ideas[Mathf.Max(0, _idea)] +
            "\n\nThe mirror repeats every line. Undo takes back the last one. You can go back to the books at any time.";
        public override string Readout => _drawing != null && _drawing.IsFull ? "The board is full. Erase something, or wipe it."
            : Clock.BreakOver ? "The break is over. Finish your drawing, then go on." : $"Doodle time left {StudyClock.Text(Clock.DoodleLeft)}";
        public override string Hint => "Next and Back lead away from the board.";

        public override bool OnNextPressed()
        {
            _back();
            return true;
        }

        public override void Enter(LessonContext ctx)
        {
            _ctx = ctx;
            _content = ctx.Board.Content;
            Clock.StartBreak();
            _drawing ??= new Doodle(Area, Chalks.Length) { Width = Thin };
            _drawing.Show(_content, ctx.Palette, Chalks);
            _erasing = _down = false;
            ctx.Panel.Next.Label = "Go on >";

            const float x = 1f, wide = 0.27f, tall = 0.088f;
            Draw.Line(_content, Palette.Grid, 0.004f, new Vector3(0.843f, Area.yMin, -0.004f), new Vector3(0.843f, Area.yMax, -0.004f));
            _frame = Draw.Shape(PrimitiveType.Quad, _content, Vector3.zero, new Vector3(0.141f, 0.107f, 1), ctx.Palette.Unlit(Palette.Text)).transform;
            for (int i = 0; i < Chalks.Length; i++)
            {
                int color = i;
                _chalkAt[i] = new Vector3(x + (i % 2 == 0 ? -0.07f : 0.07f), 0.625f - i / 2 * 0.112f, -0.02f);
                WorldButton.Create(_content, "", _chalkAt[i], new Vector2(0.125f, 0.091f), ctx.Palette, () => { _drawing.Color = color; _erasing = false; Show(); });
                Draw.Shape(PrimitiveType.Quad, _content, _chalkAt[i] + new Vector3(0, 0, -0.017f), new Vector3(0.085f, 0.05f, 1), ctx.Palette.Unlit(Chalks[i]));
            }
            float y = 0.285f;
            WorldButton Tool(string label, Action press)
            {
                var b = WorldButton.Create(_content, label, new Vector3(x, y, -0.02f), new Vector2(wide, tall), ctx.Palette, press, 0.028f);
                y -= 0.104f;
                return b;
            }
            _line = Tool("", () => { _drawing.Width = _drawing.Width > Thin ? Thin : Thick; Show(); });
            _eraser = Tool("Eraser", () => { _erasing = !_erasing; Show(); });
            _mirror = Tool("", () => { _drawing.Mirror = (Doodle.Mirrors)(((int)_drawing.Mirror + 1) % 3); Show(); });
            _undo = Tool("Undo", () => { _drawing.Undo(); Show(); });
            _wipe = Tool("Wipe", () => { _drawing.Wipe(); Show(); });
            Tool("New idea", NewIdea);
            _done = WorldButton.Create(_content, "Go on >", new Vector3(x, -0.6f, -0.02f), new Vector2(wide, 0.12f), ctx.Palette, () => _back(), 0.032f);

            _eraserMark = Draw.Shape(PrimitiveType.Sphere, _content, Vector3.zero, new Vector3(2 * EraserSize, 2 * EraserSize, 0.004f), ctx.Palette.Unlit(Palette.Muted)).transform;
            _eraserMark.gameObject.SetActive(false);
            NewIdea();
            Show();
        }

        private void NewIdea()
        {
            _idea = _idea < 0 ? UnityEngine.Random.Range(0, Ideas.Length) : (_idea + 1 + UnityEngine.Random.Range(0, Ideas.Length - 1)) % Ideas.Length;   // never the same twice
            _ctx.Panel.Show(Title, Instructions, "Story mode");
        }

        /// <summary>The tools, the way they are set now.</summary>
        private void Show()
        {
            _frame.localPosition = new Vector3(_chalkAt[_drawing.Color].x, _chalkAt[_drawing.Color].y, -0.003f);
            _frame.gameObject.SetActive(!_erasing);
            _eraser.Label = _erasing ? "Eraser: on" : "Eraser";
            _line.Label = _drawing.Width > Thin ? "Line: thick" : "Line: thin";
            _mirror.Label = _drawing.Mirror == Doodle.Mirrors.Off ? "Mirror: off" : _drawing.Mirror == Doodle.Mirrors.On ? "Mirror: on" : "Snowflake";
        }

        public override void Tick(LessonContext ctx, float dt)
        {
            Clock.Doodle(dt);
            Completed = Clock.BreakOver;
            _done.Ready = Completed;

            var input = ctx.Input;
            bool on = input.RaycastPlane(new Plane(-_content.forward, _content.position), out var hit);
            Vector2 aim = on ? (Vector2)_content.InverseTransformPoint(hit) : _at;
            if (_down && !input.TriggerHeld) Lift();
            if (!_down && input.TriggerDown && !input.TriggerConsumed && on && Area.Contains(aim))
            {
                _down = true;
                _at = aim;
                if (_erasing) { _drawing.BeginErasing(); _drawing.Erase(_at, _at, EraserSize); } else _drawing.Begin(_at);
            }
            else if (_down && on)
            {
                Vector2 before = _at;
                _at = Vector2.Lerp(_at, aim, 1 - Mathf.Exp(-dt * Follow));
                if (_erasing) _drawing.Erase(before, _at, EraserSize); else _drawing.MoveTo(_at);
            }
            if (_down && input.TriggerUp) Lift();
            _drawing.Refresh();

            _undo.Interactable = _drawing.CanUndo;
            _wipe.Interactable = _drawing.Strokes.Count > 0;
            bool mark = _erasing && on && Area.Contains(aim);
            _eraserMark.gameObject.SetActive(mark);
            if (mark) _eraserMark.localPosition = new Vector3(aim.x, aim.y, -0.03f);
        }

        private void Lift()
        {
            _down = false;
            if (!_erasing) _drawing.End();
        }

        public override void Exit(LessonContext ctx)
        {
            if (_down) Lift();
            _drawing.Hide();
            Clock.EndBreak();
        }
    }
}
