using System;
using FeelTheMath.Core;
using FeelTheMath.Maths;
using UnityEngine;

namespace FeelTheMath.Lessons.RealWorld
{
    /// <summary>
    /// Cut a square from each corner of a sheet of card and fold up the sides. Small squares make a flat tray, big ones a
    /// narrow tower; the most volume is where the slope of V(x) is zero.
    /// </summary>
    public sealed class FoldABoxStep : LessonStep
    {
        private const float Scale = 0.0145f;   // metres on the bench for each centimetre: the largest sheet is 0.58 m long

        private Dial _length, _width, _cut;
        private Plot2D _plot;
        private LineRenderer _curve, _tangent;
        private Transform _dot;
        private TextMesh _formula, _note;
        private readonly Transform[] _box = new Transform[5], _sheet = new Transform[2], _corners = new Transform[4], _xBars = new Transform[2], _xNames = new Transform[2];

        private FoldedBox Now => new FoldedBox(_length.Value, _width.Value);

        public override string Title => "Fold a box";
        public override string Instructions =>
            "A box maker cuts a square from each corner of a sheet of card and folds up the sides.\n\n" +
            "Hold the trigger on the graph and slide to change the cut, or use the buttons. On the bench, the side x of each square becomes the height of the box.\n\n" +
            "Goal: find the cut that holds the most. Watch the tangent line there. Then try another sheet.";

        public override string Readout
        {
            get
            {
                if (_plot == null) return "";
                double x = _cut.Value;
                return $"cut x {Draw.F(x, 1)} cm     volume {Draw.F(Now.Volume(x), 0)} cm^3     dV/dx {Draw.F(Now.Slope(x), 0)} cm^3 per cm";
            }
        }

        public override void Enter(LessonContext ctx)
        {
            Completed = false;
            var c = ctx.Board.Content;
            _plot = ctx.Board.AddPlot("Volume", new Rect(0.07f, 0.1f, 0.41f, 0.78f), new Rect(0, 0, 15, 3200));
            _plot.Axes("x (cm)", "", 5, 1000);
            Draw.Text(_plot.Root, "volume V(x) (cm^3)", new Vector3(-_plot.Size.x / 2, _plot.Size.y / 2 + 0.045f, -0.004f), 0.03f, Palette.Axis, TextAnchor.MiddleLeft);
            _curve = Draw.Line(_plot.Root, Palette.Curve, 0.01f);
            _tangent = Draw.Line(_plot.Root, Palette.Slope, 0.008f);
            _dot = Draw.Shape(PrimitiveType.Sphere, _plot.Root, Vector3.zero, Vector3.one * 0.04f, ctx.Palette.Unlit(Palette.Highlight)).transform;

            _length = new Dial(ctx, new Vector2(Scene.Right, 0.58f), 40, 30, 40, 5, v => $"sheet length   {v:F0} cm", NewSheet);
            _width = new Dial(ctx, new Vector2(Scene.Right, 0.46f), 30, 20, 30, 5, v => $"sheet width   {v:F0} cm", NewSheet);
            _cut = new Dial(ctx, new Vector2(Scene.Right, 0.34f), 1, 0.1, 14.9, 0.1, v => $"cut x   {Draw.F(v, 1)} cm", Refresh);
            _formula = Draw.Text(c, "", new Vector3(Scene.Right, 0.24f, -0.01f), 0.027f, Palette.Text, TextAnchor.UpperLeft);
            _note = Draw.Text(c, "", new Vector3(Scene.Right, 0.06f, -0.01f), 0.027f, Palette.Text, TextAnchor.UpperLeft);

            var bench = Scene.Bench(ctx);
            // Shades of card painted on: the room's light would leave the inside of one wall almost black.
            Material Shade(Color color, float light) => ctx.Palette.Unlit(new Color(color.r * light, color.g * light, color.b * light));
            var card = new Color(0.72f, 0.69f, 0.60f);
            for (int i = 0; i < _sheet.Length; i++) _sheet[i] = Scene.Block(bench, Shade(card, 1), Vector3.zero, Vector3.one);
            for (int i = 0; i < _corners.Length; i++) _corners[i] = Scene.Block(bench, Shade(Palette.Highlight, 0.8f), Vector3.zero, Vector3.one);
            for (int i = 0; i < _box.Length; i++) _box[i] = Scene.Block(bench, Shade(card, i == 0 ? 1 : i < 3 ? 0.84f : 0.68f), Vector3.zero, Vector3.one);
            for (int i = 0; i < 2; i++)
            {
                _xBars[i] = Scene.Block(bench, ctx.Palette.Unlit(Palette.Highlight), Vector3.zero, Vector3.one);
                _xNames[i] = Scene.Label(bench, "x", Vector3.zero, 0.03f, Palette.Highlight, 30).transform;
            }
            NewSheet();
        }

        private void NewSheet()
        {
            var now = Now;
            _plot.SetCurve(_curve, now.Volume, 120, 0, now.MaxCut);
            _formula.text = $"V(x) = x ({now.Length:F0} - 2x)({now.Width:F0} - 2x)\ndV/dx = 12x^2 - {4 * (now.Length + now.Width):F0}x + {now.Length * now.Width:F0}";
            Refresh();
        }

        private void Refresh()
        {
            var now = Now;
            if (_cut.Value > now.MaxCut - 0.1) _cut.Show(now.MaxCut - 0.1);
            double x = _cut.Value, volume = now.Volume(x), slope = now.Slope(x);
            _dot.localPosition = _plot.Local(x, volume, 4);
            _plot.SetSlopeLine(_tangent, x, volume, slope, 2.5);

            bool best = Math.Abs(x - now.BestCut) < 0.1;
            if (best) Completed = true;
            _note.text = Draw.Wrap(best
                ? $"The biggest box: {Draw.F(volume, 0)} cm^3. The tangent is flat here: dV/dx = 0 at x = {Draw.F(now.BestCut)} cm."
                : slope > 0 ? "The tangent slopes up. A bigger cut makes taller walls, and that still wins. Cut more."
                : "The tangent slopes down. A bigger cut loses more floor than the taller walls give back. Cut less.", 44);
            _note.color = best ? Palette.Area : Palette.Text;
            Fold(x);
        }

        /// <summary>Left: the sheet with its corners cut. Right: the same sheet folded up.</summary>
        private void Fold(double cut)
        {
            const float thin = 0.004f, left = -0.40f, right = 0.38f;
            float x = (float)cut * Scale, l = (float)_length.Value * Scale, w = (float)_width.Value * Scale;
            void Put(Transform t, float cx, float cy, float cz, float sx, float sy, float sz)
            {
                t.localPosition = new Vector3(cx, cy, cz);
                t.localScale = new Vector3(sx, sy, sz);
            }
            // Two crossing strips leave the corners free; a hair's difference in height keeps them from flickering.
            Put(_sheet[0], left, thin / 2, 0, l, thin, w - 2 * x);
            Put(_sheet[1], left, thin / 2 + 0.001f, 0, l - 2 * x, thin, w);
            for (int i = 0; i < 4; i++)
                Put(_corners[i], left + (i < 2 ? -1 : 1) * (l - x) / 2, 0.002f, (i % 2 == 0 ? -1 : 1) * (w - x) / 2, x * 0.86f, 0.003f, x * 0.86f);
            float bl = l - 2 * x, bw = w - 2 * x;
            Put(_box[0], right, thin / 2, 0, bl, thin, bw);
            Put(_box[1], right, x / 2, -bw / 2, bl, x, thin);
            Put(_box[2], right, x / 2, bw / 2, bl, x, thin);
            Put(_box[3], right - bl / 2, x / 2, 0, thin, x, bw);
            Put(_box[4], right + bl / 2, x / 2, 0, thin, x, bw);
            // The same length twice: the side of a square on the sheet, and the height of the box.
            Put(_xBars[0], left - l / 2 - 0.012f, thin / 2, (x - w) / 2, thin, thin, x);
            Put(_xBars[1], right + bl / 2 + 0.012f, x / 2, -bw / 2, thin, x, thin);
            _xNames[0].localPosition = new Vector3(left - l / 2 - 0.034f, 0.012f, (x - w) / 2);
            _xNames[1].localPosition = new Vector3(right + bl / 2 + 0.034f, Mathf.Max(x / 2, 0.012f), -bw / 2);
        }

        public override void Tick(LessonContext ctx, float dt)
        {
            var input = ctx.Input;
            if (input.TriggerHeld && !input.TriggerConsumed && _plot.TryPointer(input, out var p, 0.02f)) _cut.Set(Math.Round(p.x, 1));
        }
    }
}
