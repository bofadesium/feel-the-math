using System;
using System.Collections.Generic;
using FeelTheMath.Core;
using UnityEngine;

namespace FeelTheMath.Lessons.RealWorld
{
    /// <summary>
    /// The learner works a tap: the flow is a rate they control, and the water in the tank is its integral. Blocks under
    /// the flow graph add up to the volume; draining counts as negative area.
    /// </summary>
    public sealed class FillATankStep : LessonStep
    {
        internal const double Full = 20, Goal = 12, Tolerance = 0.5;
        private const float Seconds = 30f, HoldSeconds = 1f;
        private const float Outlet = -0.08f;   // near the front, so the pipe stays clear of the mark's label
        private const int Blocks = 60;

        private Dial _tap;
        private Plot2D _flow, _volume;
        private AreaBlocks _area;
        private LineRenderer _curve;
        private GlassTank _tank;
        private Transform _inflow, _outflow;
        private TextMesh _note;
        private readonly double[] _added = new double[Blocks];   // litres in each block of time
        private readonly List<Vector3> _points = new List<Vector3>();
        private double _litres, _t, _still, _stick;
        private bool _started, _said;
        private string _told;

        public override string Title => "Fill a tank";
        public override string Instructions =>
            $"Work the tap (buttons, or right stick up and down). Bring the tank to the green mark at {Goal:F0} litres, then close the tap.\n\n" +
            "The flow is a rate: litres per second. Each block under the flow graph is rate x time, an amount of water. " +
            "All the blocks together are the water in the tank: the integral of the flow.\n\nA negative flow drains the tank, so its area counts as minus.";

        public override string Readout => $"t {Draw.F(_t, 1)} s     flow {Draw.F(Actual, 1)} L/s     area under the flow = {Draw.F(_litres, 1)} L in the tank";

        /// <summary>An empty tank can't drain, and a full one can't take more.</summary>
        private double Actual => _tap == null || _t >= Seconds || (_litres <= 0 && _tap.Value < 0) || (_litres >= Full && _tap.Value > 0) ? 0 : _tap.Value;

        public override void Enter(LessonContext ctx)
        {
            Completed = false;
            var c = ctx.Board.Content;
            _flow = ctx.Board.AddPlot("Flow", new Rect(0.06f, 0.57f, 0.43f, 0.33f), new Rect(0, -3, Seconds, 6));
            _flow.Axes("t (s)", "", 5, 1);
            Name(_flow, "flow (L/s)");
            _volume = ctx.Board.AddPlot("Volume", new Rect(0.06f, 0.08f, 0.43f, 0.36f), new Rect(0, 0, Seconds, (float)Full));
            _volume.Axes("t (s)", "", 5, 5);
            Name(_volume, "volume (L) = integral of the flow");
            Draw.Line(_volume.Root, Palette.Area, 0.005f, _volume.Local(0, Goal), _volume.Local(Seconds, Goal));
            _area = new AreaBlocks(_flow, ctx.Palette, Blocks);
            _curve = Draw.Line(_volume.Root, Palette.Curve, 0.01f);

            _tap = new Dial(ctx, new Vector2(Scene.Right, 0.56f), 0, -3, 3, 0.5, v => $"tap   {(v > 0 ? "+" : "")}{Draw.F(v, 1)} L/s", () => { });
            WorldButton.Create(c, "Close tap", new Vector3(Scene.Right + 0.2f, 0.42f, -0.02f), new Vector2(0.4f, 0.1f), ctx.Palette, () => _tap.Set(0), 0.03f);
            WorldButton.Create(c, "Start over", new Vector3(Scene.Right + 0.65f, 0.42f, -0.02f), new Vector2(0.4f, 0.1f), ctx.Palette, Restart, 0.03f);
            _note = Draw.Text(c, "", new Vector3(Scene.Right, 0.3f, -0.01f), 0.027f, Palette.Text, TextAnchor.UpperLeft);
            _told = null;

            var bench = Scene.Bench(ctx);
            _tank = new GlassTank(bench, ctx.Palette, Vector3.zero, new Vector3(0.42f, 0.22f, 0.24f), Full, new Color(0.2f, 0.55f, 0.85f));
            _tank.Mark(ctx.Palette, Goal, $"{Goal:F0} L", Palette.Area);
            Draw.Boxes(bench, ctx.Palette.Lit(new Color(0.6f, 0.62f, 0.65f)),
                (new Vector3(-0.3f, 0.12f, 0), new Vector3(0.03f, 0.24f, 0.03f)), (new Vector3(-0.22f, 0.24f, 0), new Vector3(0.19f, 0.025f, 0.03f)),
                (new Vector3(0.25f, 0.018f, Outlet), new Vector3(0.08f, 0.022f, 0.03f)));
            var water = ctx.Palette.Lit(new Color(0.35f, 0.7f, 0.95f));
            _inflow = Scene.Block(bench, water, Vector3.zero, Vector3.one);
            _outflow = Scene.Block(bench, water, Vector3.zero, Vector3.one);
            Restart();
        }

        private static void Name(Plot2D plot, string text) =>
            Draw.Text(plot.Root, text, new Vector3(-plot.Size.x / 2, plot.Size.y / 2 + 0.035f, -0.004f), 0.028f, Palette.Axis, TextAnchor.MiddleLeft);

        private void Restart()
        {
            _litres = _t = _still = _stick = 0; _started = _said = false;
            Array.Clear(_added, 0, Blocks);
            _points.Clear(); _points.Add(_volume.Local(0, 0, 2));
            Draw.SetPoints(_curve, _points);
            _tap.Show(0);
            _area.Clear();
            Tell();
            Show();
        }

        private void Say(string text, Color color)
        {
            if (text == _told) return;
            _told = text;
            _note.text = Draw.Wrap(text, 44);
            _note.color = color;
        }

        /// <summary>Says what the tap is doing now.</summary>
        private void Tell()
        {
            if (!_started) Say("The clock starts when you open the tap.", Palette.Text);
            else if (_t >= Seconds) Say($"Time's up at {Draw.F(_litres, 1)} litres. Press Start over for another go.", Palette.Highlight);
            else if (_tap.Value > 0) Say(_litres >= Full ? "The tank is full, so nothing more flows in." : "Water runs in. Each block is flow x time: an amount of water.", Palette.Text);
            else if (_tap.Value < 0) Say(_litres <= 0 ? "The tank is empty, so nothing flows out." : "Water runs out, so these blocks count as minus.", Palette.Text);
            else Say($"Flow 0 adds nothing: the tank stays at {Draw.F(_litres, 1)} litres. " +
                     (_litres < Goal - Tolerance ? "Let more in." : _litres > Goal + Tolerance ? "Let some out." : "That's the mark!"), Palette.Text);
        }

        public override void Tick(LessonContext ctx, float dt)
        {
            // The stick turns the tap one notch at a time.
            float stick = ctx.Input.Stick.y;
            _stick = Mathf.Abs(stick) > 0.2f ? _stick + stick * dt * 5 : 0;
            if (Math.Abs(_stick) >= 1) { _tap.Nudge(Math.Sign(_stick)); _stick = 0; }

            if (_tap.Value != 0) _started = true;
            if (_started && _t < Seconds)
            {
                Flow(Math.Min(dt, Seconds - _t));
                _still = _tap.Value == 0 && Math.Abs(_litres - Goal) <= Tolerance ? _still + dt : 0;
                if (_still >= HoldSeconds && !_said)
                {
                    Completed = _said = true;
                    Say(Draw.F(_litres, 1) + (Array.Exists(_added, water => water < 0)
                        ? " litres: the green area minus the orange area. The flow is 0, so the volume graph is flat."
                        : " litres. The flow is 0, so the volume graph is flat. Now start over: go past the mark on purpose and drain back to it."), Palette.Area);
                    Debug.Log($"[FeelTheMath] Tank holds {_litres:F2} L after {_t:F1} s");
                }
            }
            if (!_said) Tell();
            Show();
        }

        /// <summary>Lets water run for a moment, split at the edges between blocks.</summary>
        internal void Flow(double dt)
        {
            while (dt > 1e-9)
            {
                int i = Math.Min(Blocks - 1, (int)(_t / _area.Width + 1e-6));
                double part = Math.Min(dt, Math.Max(1e-6, (i + 1) * _area.Width - _t));
                double before = _litres;
                _litres = Math.Max(0, Math.Min(Full, _litres + _tap.Value * part));
                _added[i] += _litres - before;
                _t += part; dt -= part;
                // The block's height is the average flow in it, so its area is exactly the water that ran.
                double wide = _t - i * _area.Width;
                if (wide > 1e-4) _area.Set(i, _t, _added[i] / wide);
            }
            var at = _volume.Local(_t, _litres, 2);
            if (_points.Count < 2 || (at - _points[_points.Count - 2]).magnitude > 0.008f) _points.Add(at);
            else _points[_points.Count - 1] = at;
            Draw.SetPoints(_curve, _points);
        }

        private void Show()
        {
            _tank.Set(_litres);
            double actual = _started ? Actual : 0;
            float level = _tank.HeightAt(_litres), width = 0.008f + 0.018f * Mathf.Abs((float)actual) / 3f;
            _inflow.gameObject.SetActive(actual > 0);
            _inflow.localPosition = new Vector3(-0.135f, (0.23f + level) / 2, 0);
            _inflow.localScale = new Vector3(width, Mathf.Max(0.001f, 0.23f - level), width);
            _outflow.gameObject.SetActive(actual < 0);
            _outflow.localPosition = new Vector3(0.31f, 0.012f, Outlet);
            _outflow.localScale = new Vector3(0.05f, width, width);
        }
    }
}
