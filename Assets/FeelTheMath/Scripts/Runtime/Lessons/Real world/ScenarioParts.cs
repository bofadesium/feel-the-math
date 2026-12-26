using System;
using System.Collections.Generic;
using FeelTheMath.Core;
using UnityEngine;

namespace FeelTheMath.Lessons.RealWorld
{
    /// <summary>A number on the board with a button on each side to change it.</summary>
    public sealed class Dial
    {
        private readonly TextMesh _text;
        private readonly Func<double, string> _format;
        private readonly Action _changed;
        private readonly double _min, _max, _step;
        private readonly WorldButton _less, _more;
        public double Value { get; private set; }

        public Dial(LessonContext ctx, Vector2 at, double value, double min, double max, double step, Func<double, string> format, Action changed)
        {
            _min = min; _max = max; _step = step; _format = format; _changed = changed;
            var c = ctx.Board.Content;
            _text = Draw.Text(c, "", new Vector3(at.x, at.y, -0.01f), 0.029f, Palette.Highlight, TextAnchor.MiddleLeft);
            _less = WorldButton.Create(c, "-", new Vector3(at.x + 0.66f, at.y, -0.02f), new Vector2(0.12f, 0.09f), ctx.Palette, () => Nudge(-1), 0.04f);
            _more = WorldButton.Create(c, "+", new Vector3(at.x + 0.79f, at.y, -0.02f), new Vector2(0.12f, 0.09f), ctx.Palette, () => Nudge(+1), 0.04f);
            Show(value);
        }

        public void Nudge(int steps) => Set(Value + steps * _step);

        /// <summary>Sets the value within its limits and tells the lesson when it changed.</summary>
        public void Set(double value)
        {
            double before = Value;
            Show(value);
            if (Value != before) _changed();
        }

        /// <summary>Shows a value without telling the lesson.</summary>
        public void Show(double value)
        {
            Value = Math.Round(Math.Max(_min, Math.Min(_max, value)), 6);
            _text.text = _format(Value);
            _less.Interactable = Value > _min;
            _more.Interactable = Value < _max;
        }
    }

    /// <summary>What the situations share: a bench for the model below the board, and small drawing helpers.</summary>
    internal static class Scene
    {
        /// <summary>The board's right-hand column, where the numbers and buttons are (board metres).</summary>
        public const float Right = 0.21f;
        public static readonly Color AreaFill = new Color(Palette.Area.r * 0.5f, Palette.Area.g * 0.5f, Palette.Area.b * 0.5f);
        public static readonly Color LossFill = new Color(Palette.Slope.r * 0.5f, Palette.Slope.g * 0.5f, Palette.Slope.b * 0.5f);

        public const float BenchWidth = 1.5f;

        /// <summary>
        /// A demonstration bench in front of the learner, low enough to see the whole board over it. Returns the middle of
        /// its top; models on it stay under 0.25 m.
        /// </summary>
        public static Transform Bench(LessonContext ctx)
        {
            var at = ctx.Stage.InverseTransformPoint(ctx.InFront(1.35f, 0.74f));
            // Clear of the side panel and the previous page.
            at.x = Mathf.Clamp(at.x, -0.2f, -0.15f);
            at.z = Mathf.Min(at.z, 1.6f);
            var root = new GameObject("Bench").transform;
            root.SetParent(ctx.StepRoot, false);
            root.localPosition = at;
            float leg = Mathf.Max(0.1f, at.y - 0.04f);
            Draw.Boxes(root, ctx.Palette.Lit(Palette.Wood),
                (new Vector3(0, -0.02f, 0), new Vector3(BenchWidth, 0.04f, 0.46f)),
                (new Vector3(-0.68f, -0.04f - leg / 2, 0), new Vector3(0.05f, leg, 0.4f)),
                (new Vector3(0.68f, -0.04f - leg / 2, 0), new Vector3(0.05f, leg, 0.4f)));
            return root;
        }

        public static Transform Block(Transform parent, Material material, Vector3 center, Vector3 size) =>
            Draw.Shape(PrimitiveType.Cube, parent, center, size, material).transform;

        /// <summary>Text on a bench or the floor, tilted back so it can be read from above.</summary>
        public static TextMesh Label(Transform parent, string text, Vector3 at, float height, Color color, float tilt = 45)
        {
            var t = Draw.Text(parent, text, at, height, color);
            t.transform.localRotation = Quaternion.Euler(tilt, 0, 0);
            return t;
        }

        /// <summary>Points for an arrow from tail to tip, drawn as one line.</summary>
        public static Vector3[] Arrow(Vector3 tail, Vector3 tip, float head = 0.03f)
        {
            var d = tip - tail;
            if (d.magnitude < 0.012f) return Array.Empty<Vector3>();
            head = Mathf.Min(head, d.magnitude * 0.6f);
            d.Normalize();
            var side = new Vector3(-d.y, d.x, 0) * (head * 0.55f);
            var back = tip - d * head;
            return new[] { tail, tip, back + side, tip, back - side };
        }
    }

    /// <summary>
    /// A number as an arrow in the room, with its name beside it. It points forward, or back when the number is negative.
    /// </summary>
    internal sealed class RoomArrow
    {
        private static Mesh _cone;
        private readonly Transform _shaft, _head;
        private readonly TextMesh _label;
        private readonly string _name, _unit;
        private readonly float _scale;

        /// <param name="at">Where it starts. The label goes on the outside: left of an arrow at the left.</param>
        /// <param name="scale">Metres of arrow for each unit.</param>
        public RoomArrow(Transform parent, Palette palette, Vector3 at, Color color, string name, string unit, float scale)
        {
            _name = name; _unit = unit; _scale = scale;
            var root = new GameObject(name).transform;
            root.SetParent(parent, false);
            root.localPosition = at;
            var material = palette.Unlit(color);
            _shaft = Scene.Block(root, material, Vector3.zero, Vector3.one);
            _head = Scene.Block(root, material, Vector3.zero, Vector3.one);
            _head.GetComponent<MeshFilter>().sharedMesh = Cone;
            float side = Mathf.Sign(at.x);
            _label = Draw.Text(root, "", new Vector3(side * 0.05f, 0, 0), 0.032f, color, side < 0 ? TextAnchor.MiddleRight : TextAnchor.MiddleLeft);
            _label.transform.localRotation = Quaternion.Euler(28, 0, 0);   // toward the eyes of someone standing
        }

        /// <param name="room">The longest it may be when it points forward, metres.</param>
        public void Set(double value, string number, float room)
        {
            _label.text = $"{_name}\n{number} {_unit}";
            float length = Mathf.Clamp((float)value * _scale, -0.6f, room), size = Mathf.Abs(length), sign = Mathf.Sign(length);
            bool show = size > 0.02f;
            _shaft.gameObject.SetActive(show);
            _head.gameObject.SetActive(show);
            if (!show) return;
            float head = Mathf.Min(0.07f, size), shaft = Mathf.Max(size - head, 0.001f);
            _shaft.localPosition = new Vector3(0, 0, sign * shaft / 2);
            _shaft.localScale = new Vector3(0.016f, 0.016f, shaft);
            _head.localPosition = new Vector3(0, 0, sign * (size - head / 2));
            _head.localRotation = Quaternion.Euler(0, sign > 0 ? 0 : 180, 0);
            _head.localScale = new Vector3(0.055f, 0.055f, head);
        }

        /// <summary>1 long and 1 wide, pointing along +z.</summary>
        private static Mesh Cone
        {
            get
            {
                if (_cone) return _cone;
                const int sides = 12, tip = sides, middle = sides + 1;
                var points = new Vector3[sides + 2];
                var triangles = new List<int>();
                points[tip] = new Vector3(0, 0, 0.5f);
                points[middle] = new Vector3(0, 0, -0.5f);
                for (int i = 0; i < sides; i++)
                {
                    float angle = i * 2 * Mathf.PI / sides;
                    points[i] = new Vector3(Mathf.Cos(angle) / 2, Mathf.Sin(angle) / 2, -0.5f);
                    int next = (i + 1) % sides;
                    triangles.AddRange(new[] { i, next, tip, i, middle, next });
                }
                _cone = new Mesh { name = "Cone", vertices = points, triangles = triangles.ToArray() };
                _cone.RecalculateNormals();
                return _cone;
            }
        }
    }

    /// <summary>
    /// Blocks between a graph and the time axis. Their area is the total so far: green above the axis, orange below.
    /// </summary>
    internal sealed class AreaBlocks
    {
        private readonly Plot2D _plot;
        private readonly Transform[] _blocks;
        private readonly Material _up, _down;

        public AreaBlocks(Plot2D plot, Palette palette, int count)
        {
            _plot = plot;
            Width = plot.Domain.width / count;
            _up = palette.Unlit(Scene.AreaFill); _down = palette.Unlit(Scene.LossFill);
            _blocks = new Transform[count];
            for (int i = 0; i < count; i++)
            {
                _blocks[i] = Draw.Shape(PrimitiveType.Quad, plot.Root, Vector3.zero, Vector3.one, _up).transform;
                _blocks[i].gameObject.SetActive(false);
            }
        }

        public int Count => _blocks.Length;
        /// <summary>Seconds in each block.</summary>
        public double Width { get; }

        /// <summary>Block i goes from its left edge to <paramref name="until"/> (at most its full width), as high as <paramref name="value"/>.</summary>
        public void Set(int i, double until, double value)
        {
            double from = _plot.Domain.xMin + i * Width, to = Math.Min(from + Width, until);
            value = Math.Max(_plot.Domain.yMin, Math.Min(_plot.Domain.yMax, value));
            bool show = to - from > 1e-6 && Math.Abs(value) > 1e-6;
            _blocks[i].gameObject.SetActive(show);
            if (!show) return;
            Vector3 a = _plot.Local(from, 0, 0.7f), b = _plot.Local(to, value, 0.7f);
            _blocks[i].localPosition = (a + b) / 2;
            _blocks[i].localScale = new Vector3(b.x - a.x, Mathf.Abs(b.y - a.y), 1);
            _blocks[i].GetComponent<Renderer>().sharedMaterial = value > 0 ? _up : _down;
        }

        public void Clear() { foreach (var b in _blocks) b.gameObject.SetActive(false); }
    }

    /// <summary>A tank on the bench, open at the front, with marks for the amounts that matter.</summary>
    internal sealed class GlassTank
    {
        private readonly Transform _water;
        private readonly float _width, _height, _depth;
        private readonly double _full;
        public readonly Transform Root;

        public GlassTank(Transform bench, Palette palette, Vector3 at, Vector3 size, double full, Color liquid)
        {
            _width = size.x; _height = size.y; _depth = size.z; _full = full;
            Root = new GameObject("Tank").transform;
            Root.SetParent(bench, false);
            Root.localPosition = at;
            const float wall = 0.008f;
            Draw.Boxes(Root, palette.Lit(new Color(0.38f, 0.48f, 0.52f)),
                (new Vector3(0, wall / 2, 0), new Vector3(_width + 2 * wall, wall, _depth + wall)),
                (new Vector3(0, _height / 2, _depth / 2), new Vector3(_width + 2 * wall, _height, wall)),
                (new Vector3(-(_width + wall) / 2, _height / 2, 0), new Vector3(wall, _height, _depth)),
                (new Vector3((_width + wall) / 2, _height / 2, 0), new Vector3(wall, _height, _depth)));
            _water = Scene.Block(Root, palette.Lit(liquid), Vector3.zero, Vector3.one);
            Set(0);
        }

        public float HeightAt(double amount) => _height * Mathf.Clamp01((float)(amount / _full));

        public void Set(double amount)
        {
            float h = HeightAt(amount);
            _water.gameObject.SetActive(h > 0.001f);
            _water.localPosition = new Vector3(0, h / 2, -0.002f);
            _water.localScale = new Vector3(_width, Mathf.Max(h, 0.001f), _depth);
        }

        /// <summary>A line across the tank at an amount, with its name to the right.</summary>
        public void Mark(Palette palette, double amount, string name, Color color)
        {
            float y = HeightAt(amount);
            Scene.Block(Root, palette.Unlit(color), new Vector3(0, y, -_depth / 2 - 0.004f), new Vector3(_width + 0.03f, 0.005f, 0.004f));
            Draw.Text(Root, name, new Vector3(_width / 2 + 0.03f, y, -_depth / 2 - 0.004f), 0.026f, color, TextAnchor.MiddleLeft);
        }
    }
}
