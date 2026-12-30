using System;
using System.Collections.Generic;
using System.Text;
using FeelTheMath.Core;
using FeelTheMath.Maths;
using UnityEngine;

namespace FeelTheMath.Lessons.Calc1
{
    /// <summary>
    /// Stack blocks under a curve. Each trigger pull splits every block in two; the blocks' total area closes in
    /// on the true area under the curve. That limit is the integral.
    /// </summary>
    public sealed class IntegralStep : LessonStep
    {
        private const double A = 0, B = 6;
        private const int MaxBlocks = 64;
        private static double G(double x) => 1.0 + 0.5 * Math.Sin(1.2 * x) + 0.08 * x;

        private Plot2D _plot;
        private readonly List<Transform> _blocks = new List<Transform>();
        private readonly List<float> _targets = new List<float>();
        private readonly List<string> _history = new List<string>();
        private TextMesh _historyText;
        private int _n;
        private double _sum, _exact;
        private float _stickCooldown;
        private LessonContext _ctx;

        public override string Title => "Blocks become an integral";
        public override string Instructions =>
            "How much area is under the blue curve? Fill it with blocks.\n\n" +
            "Pull the trigger (or push the right stick up) to split every block in two. Stick down undoes.\n\n" +
            "Watch the total block area on the right close in on one number as the blocks get thinner. That number is the integral.";

        public override string Readout =>
            $"blocks {_n}     total block area {Draw.F(_sum, 3)}     true area {Draw.F(_exact, 3)}     gap {Draw.F(Math.Abs(_sum - _exact), 3)}";

        public override void Enter(LessonContext ctx)
        {
            _ctx = ctx;
            Completed = false;
            _history.Clear();
            _blocks.Clear(); _targets.Clear();
            _exact = Calculus.Integrate(G, A, B);
            _plot = ctx.Board.AddPlot("Area", new Rect(0.06f, 0.08f, 0.62f, 0.86f), new Rect((float)A, 0, (float)(B - A), 2.2f));
            _plot.Axes("x", "g(x)", 1, 0.5);
            // The curve floats just in front of the blocks so it stays visible over their tops.
            _plot.Curve(G, Palette.Curve, 0.012f).transform.localPosition = new Vector3(0, 0, -0.06f);
            Draw.Text(ctx.Board.Content, "total block area", new Vector3(ctx.Board.Size.x * 0.27f, ctx.Board.Size.y * 0.4f, -0.01f), 0.03f, Palette.Muted, TextAnchor.MiddleLeft);
            _historyText = Draw.Text(ctx.Board.Content, "", new Vector3(ctx.Board.Size.x * 0.27f, ctx.Board.Size.y * 0.34f, -0.01f), 0.027f, Palette.Text, TextAnchor.UpperLeft);
            _n = 0;
            SetBlocks(2);
        }

        private void SetBlocks(int n)
        {
            n = Mathf.Clamp(n, 1, MaxBlocks);
            if (n == _n) return;   // the stick is held at the most or the fewest
            _n = n;
            double dx = (B - A) / n;
            _sum = Calculus.RiemannSum(G, A, B, n, RiemannRule.Midpoint);

            while (_blocks.Count < n)
            {
                var c = _blocks.Count % 2 == 0 ? Palette.Area : Color.Lerp(Palette.Area, Palette.Background, 0.35f);
                var go = Draw.Shape(PrimitiveType.Cube, _plot.Root, Vector3.zero, Vector3.one, _ctx.Palette.Lit(c));
                _blocks.Add(go.transform);
                _targets.Add(0);
            }
            for (int i = 0; i < _blocks.Count; i++)
            {
                bool on = i < n;
                _blocks[i].gameObject.SetActive(on);
                if (!on) continue;
                double x0 = A + i * dx;
                double h = G(Calculus.BlockSampleX(A, dx, i, RiemannRule.Midpoint));
                var bl = _plot.Local(x0, 0, 1); var tr = _plot.Local(x0 + dx, h, 1);
                float w = Mathf.Abs(tr.x - bl.x) * 0.96f;
                _targets[i] = Mathf.Abs(tr.y - bl.y);
                var b = _blocks[i];
                b.localScale = new Vector3(w, Mathf.Max(0.001f, b.localScale.y * 0.3f), 0.05f);
                b.localPosition = new Vector3((bl.x + tr.x) / 2, bl.y + b.localScale.y / 2, -0.03f);
            }
            _history.Add($"{n,3} blocks:  {Draw.F(_sum, 3)}");
            if (_history.Count > 8) _history.RemoveAt(0);
            var sb = new StringBuilder();
            foreach (var h in _history) sb.AppendLine(h);
            sb.AppendLine();
            sb.Append(n >= 32 ? $"Thinner and thinner blocks\nhead for {Draw.F(_exact, 3)}.\nThat limit is the integral\nof g from 0 to 6." : "Keep splitting...");
            _historyText.text = sb.ToString();
            if (n >= 32) Completed = true;
        }

        public override void Tick(LessonContext ctx, float dt)
        {
            var input = ctx.Input;
            _stickCooldown -= dt;
            if (input.TriggerDown && !input.TriggerConsumed) SetBlocks(_n >= MaxBlocks ? 2 : _n * 2);
            else if (_stickCooldown <= 0 && input.Stick.y > 0.6f) { SetBlocks(_n * 2); _stickCooldown = 0.5f; }
            else if (_stickCooldown <= 0 && input.Stick.y < -0.6f) { SetBlocks(_n / 2); _stickCooldown = 0.5f; }

            // Blocks grow up from the axis, staggered left to right, like being stacked.
            float baseY = _plot.Local(0, 0).y;
            for (int i = 0; i < _n; i++)
            {
                var b = _blocks[i];
                float delay = (float)i / Mathf.Max(1, _n);
                float k = Mathf.Clamp01(dt * (10f - 6f * delay));
                float h = Mathf.Lerp(b.localScale.y, _targets[i], k);
                b.localScale = new Vector3(b.localScale.x, h, b.localScale.z);
                b.localPosition = new Vector3(b.localPosition.x, baseY + h / 2, b.localPosition.z);
            }
        }
    }
}
