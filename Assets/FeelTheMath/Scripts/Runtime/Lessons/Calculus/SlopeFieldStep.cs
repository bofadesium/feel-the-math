using System;
using System.Collections.Generic;
using FeelTheMath.Core;
using UnityEngine;

namespace FeelTheMath.Lessons.Calc1
{
    /// <summary>
    /// A slope field for dy/dx = x - y. Point anywhere and pull the trigger to drop a starting point; its solution
    /// curve is traced along the dashes in both directions. After three, every curve is seen bending toward the
    /// line y = x - 1, which is itself a solution.
    /// </summary>
    public sealed class SlopeFieldStep : LessonStep
    {
        internal static double Slope(double x, double y) => x - y;
        private const float XMin = -3, XMax = 3, YMin = -3, YMax = 3;
        private const int SeedsNeeded = 3;
        private const float NoteWidth = 0.4f, NoteHeight = 0.027f;   // the strip of board right of the graph

        private static readonly Color[] SeedColors = { Palette.Highlight, Palette.Area, Palette.Solid, Palette.Slope, Palette.Curve };

        private LessonContext _ctx;
        private Plot2D _plot;
        private Transform _cursor;
        private LineRenderer _cursorDash;
        private TextMesh _note;
        private int _seeds;
        private Vector2 _hover;
        private bool _hasHover;
        private Vector2 _stickCursor = new Vector2(-2, 2);

        public override string Title => "Follow the slope field";
        public override string Instructions =>
            "This is the slope field of dy/dx = x - y. Each dash shows the slope a solution has at that point.\n\n" +
            "Point anywhere on the field and pull the trigger to drop a starting point (or steer the yellow cursor with the right stick). " +
            "Its solution curve is traced along the dashes.\n\n" +
            $"Drop {SeedsNeeded}. What do all the curves do as x grows?";

        public override string Readout
        {
            get
            {
                var p = _hasHover ? _hover : _stickCursor;
                return $"point ({Draw.F(p.x, 1)}, {Draw.F(p.y, 1)})     slope there dy/dx = {Draw.F(Slope(p.x, p.y))}     curves {_seeds} / {SeedsNeeded}";
            }
        }

        public override void Enter(LessonContext ctx)
        {
            _ctx = ctx;
            Completed = false; _seeds = 0;
            var board = ctx.Board;
            _plot = board.AddPlot("SlopeField", new Rect(0.2f, 0.06f, 0.6f, 0.88f), new Rect(XMin, YMin, XMax - XMin, YMax - YMin));
            _plot.Axes("x", "y", 1, 1);
            for (float x = XMin + 0.25f; x < XMax; x += 0.5f)
                for (float y = YMin + 0.25f; y < YMax; y += 0.5f)
                    Dash(_plot.Root, x, y, 0.028f, Palette.Muted, 0.004f);

            _cursor = Draw.Shape(PrimitiveType.Sphere, _plot.Root, Vector3.zero, Vector3.one * 0.035f, ctx.Palette.Unlit(Palette.Highlight)).transform;
            _cursorDash = Draw.Line(_plot.Root, Palette.Highlight, 0.006f);
            _note = Draw.Text(board.Content, "", new Vector3(board.Size.x / 2 - NoteWidth, board.Size.y * 0.35f, -0.01f), NoteHeight, Palette.Text, TextAnchor.UpperLeft);
            Draw.Text(board.Content, "dy/dx = x - y", new Vector3(-board.Size.x * 0.48f, board.Size.y * 0.4f, -0.01f), 0.04f, Palette.Text, TextAnchor.MiddleLeft);
            UpdateCursor(_stickCursor);
        }

        /// <summary>A short dash through (x, y) with the field's slope, of fixed length on the board.</summary>
        private LineRenderer Dash(Transform parent, double x, double y, float halfLength, Color color, float width)
        {
            var c = _plot.Local(x, y, 1.5f);
            var d = _plot.Local(x + 0.1, y + 0.1 * Slope(x, y), 1.5f) - c;
            d.z = 0;
            d = d.normalized * halfLength;
            return Draw.Line(parent, color, width, c - d, c + d);
        }

        public override void Tick(LessonContext ctx, float dt)
        {
            var input = ctx.Input;
            _hasHover = _plot.TryPointer(input, out var p, 0f) && p.x >= XMin && p.x <= XMax && p.y >= YMin && p.y <= YMax;
            if (input.Stick.sqrMagnitude > 0.01f)
            {
                _stickCursor += input.Stick * (2f * dt);
                _stickCursor = new Vector2(Mathf.Clamp(_stickCursor.x, XMin, XMax), Mathf.Clamp(_stickCursor.y, YMin, YMax));
                _hasHover = false;
            }
            if (_hasHover) _hover = p;
            var at = _hasHover ? _hover : _stickCursor;
            UpdateCursor(at);
            if (input.TriggerDown && !input.TriggerConsumed) Plant(at.x, at.y);
        }

        private void UpdateCursor(Vector2 at)
        {
            _cursor.localPosition = _plot.Local(at.x, at.y, 4);
            var c = _plot.Local(at.x, at.y, 3);
            var d = _plot.Local(at.x + 0.1, at.y + 0.1 * Slope(at.x, at.y), 3) - c;
            d.z = 0;
            d = d.normalized * 0.06f;
            Draw.SetPoints(_cursorDash, new[] { c - d, c + d });
        }

        private void Plant(double x0, double y0)
        {
            var color = SeedColors[_seeds % SeedColors.Length];
            Draw.Shape(PrimitiveType.Sphere, _plot.Root, _plot.Local(x0, y0, 4), Vector3.one * 0.04f, _ctx.Palette.Unlit(color));
            var back = Trace(x0, y0, -1);
            back.Reverse();
            var pts = back;
            pts.AddRange(Trace(x0, y0, +1));
            Draw.SetPoints(Draw.Line(_plot.Root, color, 0.01f), pts);
            _seeds++;
            Debug.Log($"[FeelTheMath] Slope field: curve {_seeds} from ({x0:F2}, {y0:F2})");
            if (_seeds >= SeedsNeeded && !Completed)
            {
                Completed = true;
                _plot.Curve(x => x - 1, Palette.Text, 0.006f);
                _note.text = Draw.WrapTo("Every curve bends toward the white line y = x - 1. That line is a solution too: its slope is 1, and x - y = x - (x - 1) = 1.\n\nThe general solution is y = x - 1 + C e^(-x). The e^(-x) part dies away, whatever C is.", NoteWidth, NoteHeight);
            }
        }

        /// <summary>RK4 steps from (x0, y0) in one direction until the curve leaves the field.</summary>
        private List<Vector3> Trace(double x0, double y0, int direction)
        {
            var pts = new List<Vector3>();
            double x = x0, y = y0, h = 0.02 * direction;
            for (int i = 0; i < 2000; i++)
            {
                if (x < XMin || x > XMax || y < YMin || y > YMax) break;
                pts.Add(_plot.Local(x, y, 3));
                double k1 = Slope(x, y);
                double k2 = Slope(x + h / 2, y + h * k1 / 2);
                double k3 = Slope(x + h / 2, y + h * k2 / 2);
                double k4 = Slope(x + h, y + h * k3);
                y += h * (k1 + 2 * k2 + 2 * k3 + k4) / 6;
                x += h;
            }
            return pts;
        }
    }
}
