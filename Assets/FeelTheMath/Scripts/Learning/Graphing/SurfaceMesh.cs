using System;
using System.Collections.Generic;

namespace FeelTheMath.Learning.Graphing
{
    /// <summary>
    /// The triangles and wire lines of z = f(x, y) inside the cube [-range, range]^3. A grid square that the surface only
    /// partly fills is cut where the surface leaves the cube or stops having a real value. Keeping or dropping whole
    /// triangles there would give the surface a saw-tooth edge. Pure C#, so it can be tested without Unity.
    /// </summary>
    public sealed class SurfaceMesh
    {
        /// <summary>Halvings of a grid edge when looking for the place where the surface ends.</summary>
        private const int MaxHalvings = 16;
        /// <summary>A cut this close to a grid point, as a share of the edge, uses the grid point: no sliver triangles.</summary>
        private const double Snap = 0.001;

        /// <summary>A straight piece may miss the true height by this share of the range before it is split: at the surface's edge, and inside.</summary>
        private const double MaxMissAtEdge = 0.02, MaxMissInside = 0.05;
        private const int MaxSplits = 6;

        private enum Place { NoValue, Below, Inside, Above }

        /// <summary>Points on the surface, in math coordinates.</summary>
        public readonly List<(double x, double y, double z)> Vertices = new List<(double x, double y, double z)>();
        /// <summary>Three indices into <see cref="Vertices"/> per triangle, all turning the same way seen from above.</summary>
        public readonly List<int> Triangles = new List<int>();
        /// <summary>Unbroken wire lines over the surface, each a list of indices into <see cref="Vertices"/>.</summary>
        public readonly List<List<int>> Wires = new List<List<int>>();

        private readonly Func<double, double, double> _f;
        private readonly double _range;
        private readonly int _n;
        private double[] _xs, _ys;   // where the grid lines run
        private double[] _z;         // height at each grid point
        private int[] _vertex;       // its index in Vertices, or -1 if it isn't inside the cube
        private readonly Dictionary<long, (int first, int second)> _cuts = new Dictionary<long, (int first, int second)>();
        private readonly List<int> _outline = new List<int>();

        /// <param name="height">z = f(x, y); NaN where there is no real value.</param>
        /// <param name="range">Half the cube's edge in math units.</param>
        /// <param name="n">Grid squares along each side.</param>
        /// <param name="wireEvery">A wire line on every this many grid lines.</param>
        public SurfaceMesh(Func<double, double, double> height, double range, int n, int wireEvery)
        {
            _f = height; _range = range; _n = n;
            var even = new double[n + 1];
            for (int k = 0; k <= n; k++) even[k] = -range + 2 * range * k / n;
            Build(even, even, wireEvery);
            var xs = Refine(true);
            var ys = Refine(false);
            if (xs.Length > n + 1 || ys.Length > n + 1) Build(xs, ys, wireEvery);
        }

        private void Build(double[] xs, double[] ys, int wireEvery)
        {
            _xs = xs; _ys = ys;
            Vertices.Clear(); Triangles.Clear(); Wires.Clear(); _cuts.Clear();
            int rows = xs.Length, cols = ys.Length;
            _z = new double[rows * cols];
            _vertex = new int[rows * cols];
            for (int k = 0; k < _z.Length; k++)
            {
                var (x, y) = At(k, k, 0);
                _z[k] = _f(x, y);
                _vertex[k] = PlaceOf(_z[k]) == Place.Inside ? Add(x, y, _z[k]) : -1;
            }

            for (int i = 0; i < rows - 1; i++)
            for (int j = 0; j < cols - 1; j++)
            {
                int a = i * cols + j, b = a + cols, c = a + 1, d = b + 1;
                Fill(a, c, d);
                Fill(a, d, b);
            }

            for (int line = 0; line <= _n; line += wireEvery)
            {
                double at = -_range + 2 * _range * line / _n;
                Wire(Array.IndexOf(ys, at), cols, rows);          // along x at a fixed y
                Wire(Array.IndexOf(xs, at) * cols, 1, cols);      // along y at a fixed x
            }
        }

        /// <summary>
        /// The grid lines along x (or y), with more of them where a steep surface bends within one square, as ln x does near 0. They are placed at even steps of height. Without them its last piece would be one long straight sheet.
        /// </summary>
        private double[] Refine(bool alongX)
        {
            var lines = alongX ? _xs : _ys;
            int cols = _ys.Length;
            var worst = new Dictionary<int, (double miss, double other, (double x, double y, double z) a, (double x, double y, double z) b)>();
            int stride = alongX ? cols : 1;
            for (int p = 0; p < _z.Length - stride; p++)
            {
                int q = p + stride;
                if (!alongX && p % cols == cols - 1) continue;
                int from = _vertex[p], to = _vertex[q];
                bool inside = from >= 0 && to >= 0;
                if (!inside)
                {
                    var (first, second) = Cuts(p, q);
                    if (from < 0) from = first;
                    if (to < 0) to = second >= 0 ? second : first;
                }
                if (from < 0 || to < 0 || from == to) continue;
                var a = Vertices[from]; var b = Vertices[to];
                double miss = Math.Abs(_f((a.x + b.x) / 2, (a.y + b.y) / 2) - (a.z + b.z) / 2);
                int strip = alongX ? p / cols : p % cols;
                if (!(miss > (inside ? MaxMissInside : MaxMissAtEdge) * _range) || worst.TryGetValue(strip, out var w) && w.miss >= miss) continue;
                worst[strip] = (miss, alongX ? a.y : a.x, a, b);
            }
            if (worst.Count == 0) return lines;

            var all = new SortedSet<double>(lines);
            int splits = Math.Max(1, Math.Min(MaxSplits, _n / worst.Count));
            double gap = 2 * _range / _n * Snap;
            foreach (var kv in worst)
            {
                var (_, other, a, b) = kv.Value;
                double last = alongX ? a.x : a.y;
                for (int k = 1; k <= splits; k++)
                {
                    double want = a.z + (b.z - a.z) * k / (splits + 1);
                    double s0 = alongX ? a.x : a.y, s1 = alongX ? b.x : b.y;
                    for (int h = 0; h < 2 * MaxHalvings; h++)
                    {
                        double s = (s0 + s1) / 2, z = alongX ? _f(s, other) : _f(other, s);
                        if (z < want == a.z < b.z) s0 = s; else s1 = s;
                    }
                    if (Math.Abs(s0 - last) < gap || Math.Abs(s0 - lines[kv.Key]) < gap || Math.Abs(s0 - lines[kv.Key + 1]) < gap) continue;
                    all.Add(last = s0);
                }
            }
            var result = new double[all.Count];
            all.CopyTo(result);
            return result;
        }

        // ------------------------------------------------------------------ grid

        private Place PlaceOf(double z) =>
            double.IsNaN(z) ? Place.NoValue : z > _range * 1.0000001 ? Place.Above : z < -_range * 1.0000001 ? Place.Below : Place.Inside;

        /// <summary>The (x, y) a share s of the way from grid point p to grid point q.</summary>
        private (double x, double y) At(int p, int q, double s)
        {
            int cols = _ys.Length;
            double x0 = _xs[p / cols], y0 = _ys[p % cols];
            return (x0 + s * (_xs[q / cols] - x0), y0 + s * (_ys[q % cols] - y0));
        }

        private double Height(int p, int q, double s)
        {
            var (x, y) = At(p, q, s);
            return _f(x, y);
        }

        private int Add(double x, double y, double z)
        {
            Vertices.Add((x, y, z));
            return Vertices.Count - 1;
        }

        // ------------------------------------------------------------------ triangles and wire

        /// <summary>Adds the part of one grid triangle that is inside the cube.</summary>
        private void Fill(int a, int b, int c)
        {
            _outline.Clear();
            Side(_outline, a, b);
            Side(_outline, b, c);
            Side(_outline, c, a);
            while (_outline.Count > 1 && _outline[_outline.Count - 1] == _outline[0]) _outline.RemoveAt(_outline.Count - 1);
            // The outline runs around the edge of a triangle, so it bulges outward everywhere and a fan fills it.
            for (int k = 2; k < _outline.Count; k++)
            {
                Triangles.Add(_outline[0]); Triangles.Add(_outline[k - 1]); Triangles.Add(_outline[k]);
            }
        }

        /// <summary>Adds the first grid point if it is inside, then the cuts on the way to the second.</summary>
        private void Side(List<int> path, int p, int q)
        {
            if (_vertex[p] >= 0) Append(path, _vertex[p]);
            if (_vertex[p] >= 0 && _vertex[q] >= 0) return;
            var (first, second) = Cuts(p, q);
            if (first >= 0) Append(path, first);
            if (second >= 0) Append(path, second);
        }

        private static void Append(List<int> path, int vertex)
        {
            if (path.Count == 0 || path[path.Count - 1] != vertex) path.Add(vertex);
        }

        private void Wire(int start, int stride, int points)
        {
            var run = new List<int>();
            for (int s = 0; s < points; s++)
            {
                int p = start + s * stride, q = p + stride;
                bool more = s < points - 1;
                if (more) Side(run, p, q);
                else if (_vertex[p] >= 0) Append(run, _vertex[p]);
                if (more && _vertex[q] >= 0) continue;
                if (run.Count > 1) Wires.Add(run);
                run = new List<int>();
            }
        }

        // ------------------------------------------------------------------ cuts

        /// <summary>
        /// Where the surface enters or leaves the cube between two neighbouring grid points, in order from p to q; -1 for none.
        /// Each edge is worked out once, so the triangles on both sides of it share its vertices.
        /// </summary>
        private (int first, int second) Cuts(int p, int q)
        {
            if (p > q) { var (a, b) = Cuts(q, p); return b >= 0 ? (b, a) : (a, b); }
            long key = (long)p * _z.Length + q;
            if (_cuts.TryGetValue(key, out var cuts)) return cuts;

            Place atP = PlaceOf(_z[p]), atQ = PlaceOf(_z[q]);
            if (atP == Place.Inside) cuts = (Cut(p, q, 0, _z[p], 1, _z[q]), -1);
            else if (atQ == Place.Inside) cuts = (Cut(p, q, 1, _z[q], 0, _z[p]), -1);
            else if (atP != atQ) cuts = CutTwice(p, q, atP, atQ);
            else cuts = (-1, -1);
            _cuts[key] = cuts;
            return cuts;
        }

        /// <summary>
        /// The last point still inside the cube, going from an inside point (share s, height z) to an outside one.
        /// </summary>
        private int Cut(int p, int q, double inS, double inZ, double outS, double outZ)
        {
            double close = 0.01 * _range;   // near enough for a straight line between the two to be exact
            for (int k = 0; k < MaxHalvings && !(Math.Abs(outZ - inZ) < close); k++)
            {
                double s = (inS + outS) / 2, z = Height(p, q, s);
                if (PlaceOf(z) == Place.Inside) { inS = s; inZ = z; } else { outS = s; outZ = z; }
            }
            // Still far apart means the height jumps there, and NaN that it has no value: end at the last good point.
            if (Math.Abs(outZ - inZ) < close)
            {
                double face = outZ > 0 ? _range : -_range;
                inS += (outS - inS) * (face - inZ) / (outZ - inZ);
                inZ = face;
            }
            if (inS < Snap && _vertex[p] >= 0) return _vertex[p];
            if (inS > 1 - Snap && _vertex[q] >= 0) return _vertex[q];
            var (x, y) = At(p, q, inS);
            return Add(x, y, inZ);
        }

        /// <summary>
        /// The two cuts of an edge that passes through the inside between two points outside: from above the cube to below it, or
        /// from above or below to where there is no real value, like the rim of a tall dome. A surface this steep would
        /// otherwise fall apart into separate patches. None if the height jumps past the cube, as 1/x does at 0.
        /// </summary>
        private (int first, int second) CutTwice(int p, int q, Place atP, Place atQ)
        {
            double s0 = 0, z0 = _z[p], s1 = 1, z1 = _z[q];
            for (int k = 0; k < MaxHalvings; k++)
            {
                double s = (s0 + s1) / 2, z = Height(p, q, s);
                var place = PlaceOf(z);
                if (place == Place.Inside) return (Cut(p, q, s, z, s0, z0), Cut(p, q, s, z, s1, z1));
                if (place == Place.NoValue && atP != Place.NoValue && atQ != Place.NoValue) break;
                if (place == atP) { s0 = s; z0 = z; } else { s1 = s; z1 = z; }
            }
            return (-1, -1);
        }
    }
}
