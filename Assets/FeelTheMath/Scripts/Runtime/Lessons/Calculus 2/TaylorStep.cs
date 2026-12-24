using System;
using System.Text;
using FeelTheMath.Core;
using UnityEngine;

namespace FeelTheMath.Lessons.Calc2
{
    /// <summary>
    /// Build sin(x) out of polynomials. Each trigger pull adds the next term of its Maclaurin series
    /// x - x^3/3! + x^5/5! - ..., and the orange polynomial hugs the blue sine curve over a wider stretch.
    /// Point anywhere on the graph to compare sin(x) with the polynomial there.
    /// </summary>
    public sealed class TaylorStep : LessonStep
    {
        internal const int MaxTerms = 8, TermsToFinish = 5;
        private const float XMin = -7, XMax = 7, YMin = -3, YMax = 3;

        /// <summary>The Maclaurin polynomial of sin with this many nonzero terms (degree 2 terms - 1).</summary>
        internal static double P(int terms, double x)
        {
            double sum = 0, term = x;
            for (int k = 0; k < terms; k++)
            {
                sum += term;
                term *= -x * x / ((2 * k + 2) * (2 * k + 3));
            }
            return sum;
        }

        private Plot2D _plot;
        private LineRenderer _poly, _probe;
        private TextMesh _formula, _note;
        private int _terms;
        private double _probeX = 2;
        private float _stickCooldown, _stickHold;

        public override string Title => "Build sin x from polynomials";
        public override string Instructions =>
            "Blue is sin(x). Orange is its Maclaurin polynomial.\n\n" +
            "Pull the trigger (or push the right stick up) to add the next term: x, then - x^3/3!, + x^5/5!, ... Stick down takes one away.\n\n" +
            $"Point at the graph (or push the right stick left / right) to compare the two at any x. Add terms until the polynomial has {TermsToFinish}.";

        public override string Readout
        {
            get
            {
                int degree = 2 * _terms - 1;
                double s = Math.Sin(_probeX), p = P(_terms, _probeX);
                return $"degree {degree}     at x = {Draw.F(_probeX, 1)}:  sin x = {Draw.F(s, 3)}   P(x) = {Draw.F(p, 3)}   error {Draw.F(Math.Abs(s - p), 3)}";
            }
        }

        public override void Enter(LessonContext ctx)
        {
            Completed = false; _terms = 1;
            var board = ctx.Board;
            _plot = board.AddPlot("Taylor", new Rect(0.04f, 0.18f, 0.66f, 0.74f), new Rect(XMin, YMin, XMax - XMin, YMax - YMin));
            _plot.Axes("x", "y", 1, 1);
            _plot.Curve(Math.Sin, Palette.Curve, 0.012f, 320);
            _poly = _plot.Curve(x => P(_terms, x), Palette.Slope, 0.01f, 320);
            _probe = Draw.Line(_plot.Root, Palette.Highlight, 0.004f);
            _formula = Draw.Text(board.Content, "", new Vector3(-board.Size.x * 0.46f, -board.Size.y * 0.37f, -0.01f), 0.03f, Palette.Slope, TextAnchor.MiddleLeft);
            _note = Draw.Text(board.Content, "", new Vector3(board.Size.x * 0.23f, board.Size.y * 0.38f, -0.01f), 0.026f, Palette.Text, TextAnchor.UpperLeft);
            SetTerms(1);
        }

        public override void Tick(LessonContext ctx, float dt)
        {
            var input = ctx.Input;
            _stickCooldown -= dt;
            if (input.TriggerDown && !input.TriggerConsumed) SetTerms(_terms >= MaxTerms ? 1 : _terms + 1);
            else if (_stickCooldown <= 0 && input.Stick.y > 0.6f) { SetTerms(_terms + 1); _stickCooldown = 0.35f; }
            else if (_stickCooldown <= 0 && input.Stick.y < -0.6f) { SetTerms(_terms - 1); _stickCooldown = 0.35f; }

            _stickHold -= dt;
            if (Mathf.Abs(input.Stick.x) > 0.1f)
            {
                _probeX = Math.Max(XMin, Math.Min(XMax, _probeX + input.Stick.x * dt * 3));
                _stickHold = 1.5f;   // gaze would otherwise move the probe straight back
            }
            else if (_stickHold <= 0 && _plot.TryPointer(input, out var p, 0f) && p.x >= XMin && p.x <= XMax) _probeX = p.x;
            Draw.SetPoints(_probe, new[] { _plot.Local(_probeX, YMin, 3), _plot.Local(_probeX, YMax, 3) });
        }

        private void SetTerms(int terms)
        {
            _terms = Mathf.Clamp(terms, 1, MaxTerms);
            _plot.SetCurve(_poly, x => P(_terms, x), 320, XMin, XMax);
            _formula.text = "P(x) = " + Formula(_terms);
            if (_terms >= TermsToFinish) Completed = true;
            _note.text = Draw.Wrap(Completed
                ? "Every term makes one more derivative at 0 match sin x, so the match spreads outward from 0. " +
                  "The Lagrange bound |x|^(n+1)/(n+1)! shrinks to 0 for any x as n grows: the full series equals sin x everywhere."
                : "Near x = 0 the polynomial already matches. Watch the good stretch grow with every term.", 24);
        }

        /// <summary>"x - x^3/3! + x^5/5!", shortened in the middle when long.</summary>
        internal static string Formula(int terms)
        {
            var sb = new StringBuilder("x");
            for (int k = 1; k < terms; k++)
            {
                if (terms > 4 && k == 2) { sb.Append(" + ..."); k = terms - 2; continue; }
                int d = 2 * k + 1;
                sb.Append(k % 2 == 1 ? " - " : " + ").Append($"x^{d}/{d}!");
            }
            return sb.ToString();
        }
    }
}
