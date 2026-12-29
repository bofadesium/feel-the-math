using System;
using System.Collections.Generic;
using System.Linq;
using FeelTheMath.Core;
using UnityEngine;
using UnityEngine.Rendering;

namespace FeelTheMath.Lessons.Story
{
    /// <summary>
    /// A chalk drawing: lines in a few colours, an eraser that takes away only what it touches, undo, and mirrors that
    /// repeat every line. All finished lines are one mesh with a part for each colour, so a full board stays cheap to draw.
    /// </summary>
    public sealed class Doodle
    {
        public enum Mirrors { Off, On, Snowflake }

        /// <summary>One line of chalk. It never changes once it is drawn, so an earlier state of the drawing can share it.</summary>
        public sealed class Stroke
        {
            public readonly Vector2[] Points;   // one point is a dot
            public readonly int Color;
            public readonly float Width;
            internal readonly Rect Box;

            public Stroke(Vector2[] points, int color, float width)
            {
                Points = points; Color = color; Width = width;
                Vector2 min = points[0], max = points[0];
                foreach (var p in points) { min = Vector2.Min(min, p); max = Vector2.Max(max, p); }
                Box = Rect.MinMaxRect(min.x - width / 2, min.y - width / 2, max.x + width / 2, max.y + width / 2);
            }
        }

        /// <summary>Points of a line are at least this far apart, metres; what is finished keeps only the points it needs to look the same.</summary>
        private const float Gap = 0.004f, Tolerance = 0.0004f;
        private const int LongestPart = 400;       // a line is finished in parts, so that a long one isn't built anew every frame
        private const int States = 40;             // to go back to with Undo
        public const int MostPoints = 60000;       // in the mesh: about as much as the headset draws without a stutter
        private const float Nearest = 0.006f, Layer = 0.00002f;   // each line lies a hair in front of the one before, metres

        private readonly Rect _area;
        private readonly int _colors;
        private List<Stroke> _strokes = new List<Stroke>();
        private readonly List<List<Stroke>> _before = new List<List<Stroke>>();
        private readonly List<Vector2> _live = new List<Vector2>();
        private int _points;

        public Doodle(Rect area, int colors) { _area = area; _colors = colors; }

        public IReadOnlyList<Stroke> Strokes => _strokes;
        public int Color { get; set; }
        public float Width { get; set; } = 0.009f;
        public Mirrors Mirror { get; set; }
        public bool CanUndo => _before.Count > 0;
        public bool IsFull => _points >= MostPoints;

        // ---------------------------------------------------------------- drawing

        /// <summary>The chalk touches the board. Everything until <see cref="End"/> is one step for Undo.</summary>
        public void Begin(Vector2 at)
        {
            Remember();
            _live.Clear();
            MoveTo(at);
        }

        public void MoveTo(Vector2 at)
        {
            if (!_area.Contains(at)) { Finish(); return; }   // over the edge: the line goes on where the chalk comes back
            if (IsFull || _live.Count > 0 && (at - _live[_live.Count - 1]).sqrMagnitude < Gap * Gap) return;
            _live.Add(at);
            if (_live.Count >= LongestPart)
            {
                Finish();
                _live.Add(at);
            }
            _liveChanged = true;
        }

        /// <summary>The chalk leaves the board.</summary>
        public void End() => Finish();

        private void Finish()
        {
            if (_live.Count == 0) return;
            foreach (var part in Copies(_live)) Add(new Stroke(Simplify(part), Color, Width));
            _live.Clear();
            _liveChanged = true;
        }

        private void Add(Stroke s)
        {
            _strokes.Add(s);
            _points += s.Points.Length;
            if (_mesh != null) Build(s, _strokes.Count - 1, _mesh);
            _changed = true;
        }

        /// <summary>The line and its mirror images, without what falls off the board.</summary>
        private IEnumerable<List<Vector2>> Copies(List<Vector2> line)
        {
            Vector2 middle = _area.center;
            int turns = Mirror == Mirrors.Snowflake ? 6 : 1;
            for (int k = 0; k < turns; k++)
            {
                float a = 2 * Mathf.PI * k / turns, cos = Mathf.Cos(a), sin = Mathf.Sin(a);
                for (int side = 1; side >= (Mirror == Mirrors.Off ? 1 : -1); side -= 2)
                {
                    var part = new List<Vector2>();
                    foreach (var p in line)
                    {
                        Vector2 d = p - middle;
                        d.x *= side;
                        Vector2 at = k == 0 && side == 1 ? p : middle + new Vector2(cos * d.x - sin * d.y, sin * d.x + cos * d.y);
                        if (_area.Contains(at)) { part.Add(at); continue; }
                        if (part.Count > 0) { yield return part; part = new List<Vector2>(); }
                    }
                    if (part.Count > 0) yield return part;
                }
            }
        }

        /// <summary>Leaves out the points that lie on the way between others, as far as anyone can see (Douglas and Peucker's way).</summary>
        internal static Vector2[] Simplify(IReadOnlyList<Vector2> line)
        {
            if (line.Count < 3) return line.ToArray();
            var keep = new bool[line.Count];
            keep[0] = keep[line.Count - 1] = true;
            var open = new Stack<(int from, int to)>();
            open.Push((0, line.Count - 1));
            while (open.Count > 0)
            {
                var (from, to) = open.Pop();
                float worst = Tolerance;
                int at = -1;
                for (int i = from + 1; i < to; i++)
                {
                    float off = Distance(line[i], line[from], line[to]);
                    if (off > worst) { worst = off; at = i; }
                }
                if (at < 0) continue;
                keep[at] = true;
                open.Push((from, at));
                open.Push((at, to));
            }
            return line.Where((_, i) => keep[i]).ToArray();
        }

        /// <summary>From a point to the nearest point between a and b.</summary>
        private static float Distance(Vector2 p, Vector2 a, Vector2 b)
        {
            Vector2 ab = b - a;
            float t = ab.sqrMagnitude < 1e-12f ? 0 : Mathf.Clamp01(Vector2.Dot(p - a, ab) / ab.sqrMagnitude);
            return (p - (a + ab * t)).magnitude;
        }

        // ---------------------------------------------------------------- taking away

        /// <summary>The eraser touches the board. Everything until it is lifted is one step for Undo.</summary>
        public void BeginErasing() => Remember();

        /// <summary>Wipes along a way, as wide as the eraser. Lines that it crosses are cut in two.</summary>
        public void Erase(Vector2 from, Vector2 to, float radius)
        {
            int steps = Mathf.Max(1, Mathf.CeilToInt((to - from).magnitude / (radius / 2)));
            bool any = false;
            var left = new List<Stroke>(_strokes.Count);
            for (int k = 0; k <= steps; k++)
            {
                Vector2 at = Vector2.Lerp(from, to, (float)k / steps);
                bool here = false;
                left.Clear();
                foreach (var s in _strokes) here |= CutOut(s, at, radius, left);
                if (!here) continue;
                (_strokes, left) = (left, _strokes);
                any = true;
            }
            if (any) Rebuild();
        }

        /// <summary>Adds what is left of a line outside a circle: the line itself, or its pieces. Returns true if the circle took something.</summary>
        private static bool CutOut(Stroke s, Vector2 c, float r, List<Stroke> to)
        {
            if (c.x + r < s.Box.xMin || c.x - r > s.Box.xMax || c.y + r < s.Box.yMin || c.y - r > s.Box.yMax) { to.Add(s); return false; }
            if (s.Points.Length == 1)
            {
                if ((s.Points[0] - c).sqrMagnitude < r * r) return true;
                to.Add(s);
                return false;
            }
            var pieces = new List<List<Vector2>>();
            var piece = new List<Vector2>();
            bool cut = false;
            void Close() { if (piece.Count > 1) pieces.Add(piece); piece = new List<Vector2>(); }
            for (int i = 0; i + 1 < s.Points.Length; i++)
            {
                Vector2 a = s.Points[i], d = s.Points[i + 1] - a, f = a - c;
                // Where |a + t d - c| = r.
                float A = d.sqrMagnitude, B = Vector2.Dot(f, d), C = f.sqrMagnitude - r * r, root = B * B - A * C;
                float t0 = 1, t1 = 1;   // the part between them is wiped away
                if (A < 1e-14f) { if (C < 0) t0 = 0; }
                else if (root > 0)
                {
                    root = Mathf.Sqrt(root);
                    t0 = Mathf.Clamp01((-B - root) / A);
                    t1 = Mathf.Clamp01((-B + root) / A);
                }
                bool hit = t1 > t0;
                if (piece.Count == 0 && (!hit || t0 > 0)) piece.Add(a);
                if (!hit) { piece.Add(a + d); continue; }
                cut = true;
                if (t0 > 0) piece.Add(a + d * t0);
                Close();
                if (t1 < 1) { piece.Add(a + d * t1); piece.Add(a + d); }
            }
            if (!cut) { to.Add(s); return false; }
            Close();
            foreach (var p in pieces) to.Add(new Stroke(p.ToArray(), s.Color, s.Width));
            return true;
        }

        /// <summary>A clean board. Undo brings the drawing back.</summary>
        public void Wipe()
        {
            if (_strokes.Count == 0) return;
            Remember();
            _strokes = new List<Stroke>();
            Rebuild();
        }

        private void Remember()
        {
            _before.Add(new List<Stroke>(_strokes));
            if (_before.Count > States) _before.RemoveAt(0);
        }

        public void Undo()
        {
            _live.Clear();
            _liveChanged = true;
            if (_before.Count == 0) return;
            _strokes = _before[_before.Count - 1];
            _before.RemoveAt(_before.Count - 1);
            Rebuild();
        }

        // ---------------------------------------------------------------- on the board

        /// <summary>The corners of a mesh, and its triangles for each colour.</summary>
        private sealed class Ribbons
        {
            public readonly List<Vector3> Corners = new List<Vector3>();
            public readonly List<int>[] Triangles;
            public Ribbons(int colors) { Triangles = Enumerable.Range(0, colors).Select(_ => new List<int>()).ToArray(); }

            public void Clear()
            {
                Corners.Clear();
                foreach (var t in Triangles) t.Clear();
            }

            public void Fill(Mesh mesh)
            {
                mesh.Clear();
                mesh.indexFormat = Corners.Count > 65535 ? IndexFormat.UInt32 : IndexFormat.UInt16;
                mesh.SetVertices(Corners);
                mesh.subMeshCount = Triangles.Length;
                for (int c = 0; c < Triangles.Length; c++) mesh.SetTriangles(Triangles[c], c, false);
                mesh.RecalculateBounds();
            }
        }

        private Ribbons _mesh, _liveMesh;
        private Mesh _done, _drawing;
        private GameObject _root;
        private bool _changed, _liveChanged;

        /// <summary>Puts the drawing under a transform whose x and y are the board's; the learner looks along z.</summary>
        public void Show(Transform parent, Palette palette, IReadOnlyList<Color> colors)
        {
            Hide();
            _root = new GameObject("Doodle");
            _root.transform.SetParent(parent, false);
            var materials = colors.Select(palette.Unlit).ToArray();
            Mesh Part(string name)
            {
                var mesh = new Mesh { name = name };
                mesh.MarkDynamic();
                var go = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
                go.transform.SetParent(_root.transform, false);
                go.GetComponent<MeshFilter>().sharedMesh = mesh;
                var r = go.GetComponent<MeshRenderer>();
                r.sharedMaterials = materials;
                r.shadowCastingMode = ShadowCastingMode.Off;
                r.receiveShadows = false;
                return mesh;
            }
            _done = Part("Drawing");
            _drawing = Part("Line being drawn");
            _mesh = new Ribbons(_colors);
            _liveMesh = new Ribbons(_colors);
            Rebuild();
            Refresh();
        }

        /// <summary>Shows what has changed since the last frame.</summary>
        public void Refresh()
        {
            if (_mesh == null) return;
            if (_changed) _mesh.Fill(_done);
            if (_liveChanged)
            {
                _liveMesh.Clear();
                if (_live.Count > 0) foreach (var part in Copies(_live)) Ribbon(part, Color, Width, _strokes.Count, _liveMesh);
                _liveMesh.Fill(_drawing);
            }
            _changed = _liveChanged = false;
        }

        /// <summary>Takes the drawing off the board; it can be shown again.</summary>
        public void Hide()
        {
            Finish();
            if (_done != null) Draw.Discard(_done);
            if (_drawing != null) Draw.Discard(_drawing);
            if (_root != null) Draw.Discard(_root);
            _done = _drawing = null;
            _root = null;
            _mesh = _liveMesh = null;
        }

        private void Rebuild()
        {
            _points = _strokes.Sum(s => s.Points.Length);
            _changed = true;
            if (_mesh == null) return;
            _mesh.Clear();
            for (int i = 0; i < _strokes.Count; i++) Build(_strokes[i], i, _mesh);
        }

        private static void Build(Stroke s, int layer, Ribbons to) => Ribbon(s.Points, s.Color, s.Width, layer, to);

        /// <summary>A flat band along a line, with round ends. At a sharp corner it ends and begins again, so the corner is round, too.</summary>
        private static void Ribbon(IReadOnlyList<Vector2> line, int color, float width, int layer, Ribbons to)
        {
            float z = -Nearest - layer * Layer, r = width / 2;
            var triangles = to.Triangles[color];
            int Corner(Vector2 p) { to.Corners.Add(new Vector3(p.x, p.y, z)); return to.Corners.Count - 1; }
            void Fan(Vector2 at, float from, float sweep, int parts)
            {
                int middle = Corner(at), last = -1;
                for (int i = 0; i <= parts; i++)
                {
                    float a = from - sweep * i / parts;   // clockwise, the way the learner sees it
                    int next = Corner(at + r * new Vector2(Mathf.Cos(a), Mathf.Sin(a)));
                    if (last >= 0) { triangles.Add(middle); triangles.Add(last); triangles.Add(next); }
                    last = next;
                }
            }
            if (line.Count == 1) { Fan(line[0], 0, 2 * Mathf.PI, 10); return; }

            Vector2 Along(int i) => (line[i + 1] - line[i]).normalized;
            void Cap(Vector2 at, Vector2 toward) => Fan(at, Mathf.Atan2(toward.y, toward.x) + Mathf.PI / 2, Mathf.PI, 5);   // the half round that points there
            Vector2 way = Along(0);
            Cap(line[0], -way);
            Vector2 side = new Vector2(-way.y, way.x) * r;
            int right = Corner(line[0] - side), left = Corner(line[0] + side);
            for (int i = 1; i < line.Count; i++)
            {
                bool end = i == line.Count - 1;
                Vector2 next = end ? way : Along(i);
                bool sharp = Vector2.Dot(way, next) < 0.5f;
                Vector2 half = sharp ? way : (way + next).normalized;
                side = new Vector2(-half.y, half.x) * (r / Mathf.Max(0.5f, Vector2.Dot(half, way)));
                int rightNow = Corner(line[i] - side), leftNow = Corner(line[i] + side);
                triangles.Add(right); triangles.Add(left); triangles.Add(leftNow);
                triangles.Add(right); triangles.Add(leftNow); triangles.Add(rightNow);
                right = rightNow; left = leftNow;
                if (end || sharp) Cap(line[i], way);
                if (sharp && !end)
                {
                    Cap(line[i], -next);
                    side = new Vector2(-next.y, next.x) * r;
                    right = Corner(line[i] - side); left = Corner(line[i] + side);
                }
                way = next;
            }
        }
    }
}
